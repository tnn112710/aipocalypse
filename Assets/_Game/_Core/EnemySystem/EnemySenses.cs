using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's perception (EnemyBrain.Senses): the spot meter, the search, bodies seen, hearing and being shot at, and the
    // "spotted you" beat. Plain C#, one per brain, reset each life; the brain ticks it from its think.
    public sealed class EnemySenses
    {
        // Seconds between two looks for the player; the sight slack keeps one it knows a little past SpotRange.
        const float SenseInterval = 0.2f;
        const float KeepSightSlack = 1.5f;
        // Fastest player velocity a lost-sight lead uses (m/s), and how far a lead point may be off the navmesh.
        const float MaxLeadSpeed = 7f, LeadSnap = 3f;

        readonly EnemyBrain _brain;
        readonly Awareness _awareness = new();
        readonly EnemySearch _search = new();
        readonly CorpseWatch _corpses = new();
        float _nextSense;
        float _lastSenseAt;
        float _lastHitAt = float.NegativeInfinity;
        // Time.time its "spotted you" beat ends (0: none): it stands, faces the player and roars, and the tree waits.
        float _spottedEnd;
        bool _seesPlayer;
        float _ignoreUntil;
        float _glanceUntil;
        Vector3 _seenAt, _seenVelocity;
        float _seenTime;
        // Shot at, hit or heard a shot: hunts the player even outside its territory until it forgets them.
        bool _provoked;

        public EnemySenses(EnemyBrain brain) => _brain = brain;

        EnemyDefinition Definition => _brain.Definition;
        Transform Transform => _brain.transform;

        // Knows the player is there (spotted, hit or alarmed); until then it goes for its objective or roams.
        public bool Alerted => _awareness.Alerted;
        // Where it last saw the player, or heard their shot (EnemyHearing), or felt their hit: where a search goes.
        public Vector3 LastKnown
        {
            get => _search.LastKnown;
            private set => _search.LastKnown = value;
        }
        // Lost the player a moment ago and looking for them (SearchLastKnown) until SearchTime runs out.
        public bool Searching => _search.IsActive(Time.time);
        // Searching hurriedly (shot at, hit, a neighbour's call): it runs to the spot instead of walking.
        public bool SearchUrgent => _search.Urgent;
        // Bumped each time LastKnown moves during a search (a new noise), so SearchLastKnown sets off again.
        public int SearchVersion => _search.Version;
        // Time.time until which it stands and stares towards a fresh noise before going to search it.
        public float StareUntil => _search.StareUntil;
        // How far it got towards spotting the player (0..1), for debug views.
        public float Spotting => _awareness.Spotting;
        // Time.time it last spotted the player (the HUD's "!"); -infinity until then this life.
        public float NoticedAt { get; private set; } = float.NegativeInfinity;
        // How fast the target was last seen moving (flat, m/s): a leading throw aims ahead by it.
        public Vector3 SeenVelocity => _seenVelocity;
        // Saw the player at its last look (aware or not).
        public bool SeesPlayer => _seesPlayer;
        // Calm and looking towards a glimpse of the player (EnemyDefinition.GlanceTime) at GlancePoint.
        public bool Glancing => !_awareness.Alerted && Time.time < _glanceUntil;
        public Vector3 GlancePoint { get; private set; }
        // Shot at or hit and not yet forgotten: may follow the player out of its territory (unless leashed).
        public bool Provoked => _provoked;
        // Time.time of the last hit it took (-infinity: none this life).
        public float LastHitAt => _lastHitAt;

        internal void Reset(float now)
        {
            _awareness.Reset();
            _provoked = false;
            _search.Reset();
            _corpses.Reset(now + Random.value);
            _spottedEnd = 0f;
            _glanceUntil = 0f;
            _seesPlayer = false;
            _seenVelocity = Vector3.zero;
            _ignoreUntil = 0f;
            _lastHitAt = float.NegativeInfinity;
            _lastSenseAt = 0f;
            _nextSense = now + Random.value * SenseInterval;
            NoticedAt = float.NegativeInfinity;
        }

        // Ordered alerted by its spawner: aware from the start, without the spotted beat.
        internal void StartAlerted(float now) => _awareness.Notice(now);

        public void EndSearch() => _search.End();

        // The search ran out without finding the player: it goes back to its own business, and comes back once later to check
        // the spot (RecheckDelay; not after a recheck).
        public void GiveUpSearch()
        {
            Vector2 delay = Definition.RecheckDelay;
            bool comeBack = !_search.Rechecking && delay.y > 0f;
            _search.GiveUp(Time.time, comeBack, comeBack ? Mathf.Lerp(delay.x, delay.y, _brain.NextRoll()) : 0f);
        }

        // Hit within the last `seconds`, or the player aims at it within `range`: it is under fire (ChaseTarget looks for cover).
        public bool UnderFire(float seconds, float aimAngle, float range) => Time.time - _lastHitAt <= seconds || IsAimedAt(aimAngle, range);

        // The player looks straight at it (within `angle` degrees of their facing) from closer than `range`.
        public bool IsAimedAt(float angle, float range)
        {
            ITargetable player = _brain.Targets != null ? _brain.Targets.Player : null;
            if (player == null)
                return false;
            Vector3 toMe = Transform.position - player.Transform.position;
            toMe.y = 0f;
            Vector3 facing = player.Transform.forward;
            facing.y = 0f;
            return toMe.sqrMagnitude <= range * range && toMe.sqrMagnitude > 0.01f && Vector3.Angle(facing, toMe) <= angle;
        }

        // It knows the player is there at once (dev tools, tests): the first time it shouts, hunts them and, with `alarm`,
        // calls the enemies within AlertRadius to search near them.
        public void Notice(bool alarm)
        {
            if (_awareness.Notice(Time.time))
                Noticed(alarm);
        }

        // Hit by `source`: a hit from the player (or from nothing known) makes it search for them (Provoke). A dog's bite or a
        // fence's thorns don't: the dog's bite makes it Retaliate instead.
        public void NoticeHitFrom(GameObject source)
        {
            _lastHitAt = Time.time;
            // Another creature hit it (a hostile faction): it fights back while that one stays near.
            if (source != null && source.TryGetComponent(out EnemyBody attacker) && attacker != _brain.Body)
            {
                float reach = _brain.System != null ? _brain.System.HostileRange : 20f;
                _brain.Retaliate(attacker, Time.time + 12f, reach);
                return;
            }
            Provoke(source);
        }

        // Hit or shot at from `source` (the player, or nothing known): it doesn't know where they are, only roughly where the
        // shot came from (GuessError.y). It searches there in a hurry, calls its neighbours to the spot, and may follow the
        // player out of its territory (a lab fight area) until it loses track of them. Aware already, it keeps the hunt.
        public void Provoke(GameObject source)
        {
            ITargetable player = _brain.Targets != null ? _brain.Targets.Player : null;
            if (source != null && player != null && source != player.Transform.gameObject)
                return;
            Transform from = source != null ? source.transform : player?.Transform;
            _provoked = true;
            _ignoreUntil = 0f;
            if (_awareness.Alerted)
            {
                _awareness.Notice(Time.time);
                if (!_seesPlayer && from != null)
                    LastKnown = Guess(from.position, Definition.GuessError.y);
                return;
            }
            if (from == null)
                return;
            Vector3 guess = Guess(from.position, Definition.GuessError.y);
            _brain.React(ReactionTrigger.ShotAt, guess);
        }

        // Heard something at `source` (a gunshot, footsteps; EnemyHearing): it searches roughly there (GuessError.x), walking
        // unless `urgent` (a shot line passing close). Aware already, it ignores it.
        public void Hear(Vector3 source, bool urgent)
        {
            if (_awareness.Alerted)
                return;
            if (urgent)
                _provoked = true;
            Vector3 guess = Guess(source, urgent ? Definition.GuessError.y : Definition.GuessError.x);
            _brain.React(urgent ? ReactionTrigger.NoiseClose : ReactionTrigger.Noise, guess);
        }

        // Searches `point`: a fresh search first stops and stares that way for ReactTime; a running one just moves the spot.
        public void Investigate(Vector3 point, bool urgent)
        {
            if (_awareness.Alerted || Definition.SearchTime <= 0f)
                return;
            float now = Time.time;
            if (_brain.Orders.Leashed)
                point = _brain.Orders.ClampToTerritory(point);
            bool fresh = !_search.IsActive(now);
            float stare = fresh ? Mathf.Lerp(Definition.ReactTime.x, Definition.ReactTime.y, _brain.NextRoll()) * (urgent ? 0.7f : 1f) : 0f;
            _search.Begin(point, urgent, now, Definition.SearchTime, stare);
            if (fresh)
                _brain.Voice?.Suspicious();
        }

        // A rough guess of where `source` is: off by `errorPerMetre` × its distance (capped at MaxGuessError).
        public Vector3 Guess(Vector3 source, float errorPerMetre) =>
            Perception.Guess(Transform.position, source, errorPerMetre, Definition.MaxGuessError, new Vector2(_brain.NextRoll(), _brain.NextRoll()));

        // The think gate: false while its spotted beat holds the tree (it faces the player meanwhile). Looks every SenseInterval.
        internal bool Tick(float now)
        {
            if (now >= _nextSense)
                Sense(now);
            if (_search.TakeRecheck(now, !_awareness.Alerted && !Searching, out Vector3 recheck))
                Investigate(recheck, urgent: false);
            if (_spottedEnd <= 0f)
                return true;
            if (now < _spottedEnd && _brain.Targets.Player is { } player)
            {
                _brain.Legs.Face(player.Transform.position);
                return false;
            }
            _spottedEnd = 0f;
            // A roar still waiting for its state (a hit or attack was playing) must not start once it runs.
            if (_brain.Animation != null)
                _brain.Animation.EndAppear();
            return true;
        }

        // Looks for the player. Unaware, it fills the spot meter (Perception) while they are within SpotRange (NightSpotRange in
        // the dark), in its view cone or within FeelRange, with nothing solid between its eyes and their chest: faster up close
        // and while searching; a glimpse past SuspectAt makes it search the spot. Aware, it keeps them in sight all round
        // within 1.5 × that range. SpotRange 0 = it always knows.
        void Sense(float now)
        {
            EnemyDefinition definition = Definition;
            float deltaTime = _lastSenseAt > 0f ? Mathf.Min(now - _lastSenseAt, 0.5f) : SenseInterval;
            _lastSenseAt = now;
            _nextSense = now + SenseInterval * _brain.SenseIntervalScale;
            if (!_awareness.Alerted && _brain.Bodies != null && _corpses.Look(Transform, _brain.Body, _brain.Bodies.Corpses, definition, _brain.System, now) is { } body)
                _brain.React(ReactionTrigger.BodyFound, body.transform.position);
            ITargetable player = _brain.Targets.Player;
            // It killed them (or saw them die): nothing to search for. It drops them and celebrates (TargetDefeated) where it
            // stands, instead of walking onto the body.
            if (player != null && player.IsDead)
            {
                if (_awareness.Alerted || Searching)
                {
                    _awareness.Reset();
                    EndSearch();
                    Forgot();
                }
                _seesPlayer = false;
                return;
            }
            // It gave up on a player out of its reach a moment ago: it doesn't look for them.
            if (now < _ignoreUntil)
            {
                _seesPlayer = false;
                return;
            }
            float spotRate = 0f;
            bool sees = false;
            if (player != null && player.IsTargetable)
            {
                bool alerted = _awareness.Alerted;
                // Light counts: the player in the dark is seen from NightSpotRange.
                float spotRange = player is PlayerSystem.IPlayer lit
                    ? Mathf.Lerp(definition.SpotRange, Mathf.Min(definition.NightSpotRange, definition.SpotRange), lit.Darkness) : definition.SpotRange;
                spotRange *= _brain.SpotRangeScale;
                float range = spotRange * (alerted ? KeepSightSlack : 1f);
                Vector3 point = player.Transform.position + Vector3.up * EnemySight.TargetHeight;
                Vector3 eye = _brain.EyePosition;
                float sqrDistance = (eye - point).sqrMagnitude;
                sees = definition.SpotRange <= 0f || (sqrDistance <= range * range
                    && (alerted || Perception.InView(Transform.forward, point - Transform.position, definition.SightAngle, definition.FeelRange))
                    && EnemySight.IsClear(eye, point, definition.SightBlockers, Transform, player.Transform)
                    && !_brain.CanopyHides(eye, point));
                if (sees)
                    spotRate = alerted || definition.SpotRange <= 0f ? float.PositiveInfinity
                        : Perception.SpotRate(Mathf.Sqrt(sqrDistance), spotRange, definition.SpotTime)
                          * Perception.SideFactor(Transform.forward, point - Transform.position, definition.SightAngle, definition.FeelRange, definition.SideSpotShare)
                          * (Searching ? definition.SuspiciousSpotMultiplier : 1f)
                          * Concealment(player);
            }
            // Outside its territory the player is out of its reach: never noticed there, dropped at once on leaving. A provoked
            // enemy (shot at, hit) follows them out.
            if (player != null && (!_provoked || _brain.Orders.Leashed) && !_brain.Orders.InTerritory(player.Transform.position))
            {
                if (_awareness.Alerted)
                {
                    _awareness.Reset();
                    Forgot();
                }
                return;
            }
            if (player == null)
                return;
            TrackSight(sees, player.Transform.position, now);
            // A calm one that glimpses the player stops and turns to look (the Wander tasks face GlancePoint while Glancing):
            // staying in view fills its meter, ducking out lets it go back to wandering (user, 2026-12-12 playtest).
            if (sees && !_awareness.Alerted && definition.GlanceTime.y > 0f)
            {
                if (now >= _glanceUntil)
                    _glanceUntil = now + Mathf.Lerp(definition.GlanceTime.x, definition.GlanceTime.y, _brain.NextRoll());
                GlancePoint = player.Transform.position;
            }
            if (sees && _awareness.Alerted)
                LastKnown = player.Transform.position;
            float before = _awareness.Spotting;
            int change = _awareness.Sense(spotRate, deltaTime, now, definition.LoseSightTime);
            if (change == 0 && sees && !_awareness.Alerted && before < definition.SuspectAt && _awareness.Spotting >= definition.SuspectAt)
                Investigate(Guess(player.Transform.position, definition.GuessError.y), urgent: false);
            if (change > 0)
                Noticed(true);
            else if (change < 0)
            {
                Forgot();
                if (definition.SearchTime > 0f)
                    _search.Extend(now, definition.SearchTime);
            }
        }

        // A crouched player fills the spot meter slower, more so in grass (EnemySystemSettings → Concealment).
        float Concealment(ITargetable player) =>
            _brain.System != null && _brain.System.Concealment && player is PlayerSystem.IPlayer seen
                ? Perception.Concealment(seen.IsCrouching, seen.Cover, _brain.System.CrouchSpotScale, _brain.System.GrassSpotScale) : 1f;

        // Whether it saw the player at the last look, and their velocity then: losing sight while aware, it heads for where
        // they were going (LostSightLead) instead of where they really are (HuntPoint).
        void TrackSight(bool sees, Vector3 position, float now)
        {
            if (sees)
            {
                if (_seesPlayer && now > _seenTime)
                    _seenVelocity = (position - _seenAt) / (now - _seenTime);
                _seenAt = position;
                _seenTime = now;
            }
            else if (_seesPlayer && _awareness.Alerted)
            {
                Vector3 lead = _seenAt + Vector3.ClampMagnitude(new Vector3(_seenVelocity.x, 0f, _seenVelocity.z), MaxLeadSpeed) * Definition.LostSightLead;
                LastKnown = _brain.Legs != null && _brain.Legs.OnGround(lead, LeadSnap, out Vector3 onMesh) ? onMesh : _seenAt;
            }
            _seesPlayer = sees;
        }

        // Where to hunt `target`: the player while it sees them, else where it last saw them (or guessed they went).
        public Vector3 HuntPoint(ITargetable target, Vector3 self) =>
            target.Kind == TargetKind.Player && !_seesPlayer && _awareness.Alerted ? LastKnown : target.PointFor(self);

        // Out of reach too long: it drops the player and goes back to its own business, and doesn't spot them again for
        // `seconds` (being hit or shot at still provokes it).
        public void GiveUpOn(float seconds)
        {
            _awareness.Reset();
            EndSearch();
            Forgot();
            _seesPlayer = false;
            _ignoreUntil = Time.time + seconds;
        }

        // Reached where it last saw the player and they aren't there: it forgets them now and searches round the spot.
        public void LoseTrack()
        {
            if (!_awareness.Alerted)
                return;
            _awareness.Reset();
            Forgot();
            if (Definition.SearchTime > 0f)
                _search.Extend(Time.time, Definition.SearchTime);
        }

        // Calms down (left its territory, its pack gave up): forgets the player and any search, without the give-up delay.
        public void CalmDown()
        {
            _awareness.Reset();
            EndSearch();
            Forgot();
            _seesPlayer = false;
        }

        // Spotted the player: it shouts, hunts them, and with `alarm` calls the unaware enemies within AlertRadius to search
        // near where it saw them (they still have to spot the player themselves).
        void Noticed(bool alarm)
        {
            NoticedAt = Time.time;
            _brain.RetargetNow();
            bool urgent = SearchUrgent;
            _search.Found();
            float beat = Mathf.Lerp(Definition.SpottedTime.x, Definition.SpottedTime.y, _brain.NextRoll()) * (urgent ? 0.6f : 1f);
            if (beat > 0f)
            {
                _spottedEnd = Time.time + beat;
                _brain.Legs.Halt();
                if (_brain.Animation != null)
                    _brain.Animation.Appear(beat);
            }
            if (_brain.Targets != null && _brain.Targets.Player is { } player)
            {
                LastKnown = player.Transform.position;
                _seenAt = LastKnown;
                _seenTime = Time.time;
                _seenVelocity = Vector3.zero;
                _seesPlayer = true;
            }
            _brain.Voice?.Shout();
            _brain.Pack?.Spotted(_brain, LastKnown);
            if (alarm)
                _brain.React(ReactionTrigger.SpottedPlayer, Guess(LastKnown, Definition.GuessError.y));
        }

        // Lost the player: drops them as a target and chooses again at once (its objective, or nothing). The bodies that fell
        // round it meanwhile are no news.
        void Forgot()
        {
            if (_brain.Bodies != null && _brain.System != null)
                _corpses.FoundAllWithin(Transform.position, _brain.Body, _brain.Bodies.Corpses, Definition.SpotRange * _brain.System.BodySightShare);
            _provoked = false;
            _brain.DropPlayer();
        }
    }
}
