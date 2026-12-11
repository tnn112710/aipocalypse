using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.EnvironmentSystem;
using MB13.Aipocalypse.Core.RandomSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using Opsive.BehaviorDesigner.Runtime;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's bridge to the enemy system: while enabled, its Manual tree runs and it's in the EnemyRegistry (ticked by
    // EnemyManager); each activation gets fresh EnemyStats from its EnemyDefinition. Spawned through SpawnService, which wakes
    // it from its pool (Spawnable) and returns it there when it disables.
    [RequireComponent(typeof(BehaviorTree), typeof(EnemyMover), typeof(Spawnable))]
    public sealed class EnemyBrain : MonoBehaviour, ISpawnable
    {
        // Seconds between two looks for the player; the sight slack keeps one it knows a little past SpotRange.
        const float SenseInterval = 0.2f;
        // Metres a lunge stops short of its target's surface point.
        const float MinTargetGap = 0.9f;
        const float KeepSightSlack = 1.5f;
        const string EliteStream = "elites";
        const string RankStream = "ranks";
        // Each life's stand-off distance and speed: replayable from the game's seed (timing jitter stays on UnityEngine.Random).
        const string RollStream = "enemies";

        [SerializeField, Tooltip("This enemy's kind: Content/Enemies/<Name>/<Name>.asset")] EnemyDefinition _definition;

        EnemyRegistry _registry;
        AstarPath _navigation;
        TargetRegistry _targetRegistry;
        TargetSelector _targets;
        AttackSlots _slots;
        AttackDirector _director;
        SpawnService _spawns;
        DamageService _damage;
        RandomService _random;
        RandomStream _rolls;
        ProjectileSystem _projectiles;
        HazardField _hazards;
        EliteLook _eliteLook;
        RankLook _rankLook;
        // This life's distance to throw from; 0 = not picked yet.
        float _standOff;
        GrassBendField _grassBending;
        EnemyEyes _eyes;
        EnemySystemSettings _system;
        ITargetable _target;
        float _nextRetarget;
        ITargetable _retaliate;
        float _retaliateUntil;
        float _retaliateReach;
        int _barrierVersion;
        readonly Awareness _awareness = new();
        float _nextSense;
        SpawnOrders _orders;
        Vector3 _restScale = Vector3.one;
        // This life's size: the prefab's scale times its kind's SizeRange roll (elites scale on top of it).
        Vector3 _lifeScale = Vector3.one;
        // Sources of the flinch's and the elite tier's modifiers.
        static readonly object FlinchSource = new();
        static readonly object HoldSource = new();
        static readonly object EliteSource = new();
        static readonly object RankSource = new();

        // Time.time its appear ends (0: not appearing); requested by the spawner, begun on activation.
        float _appearEnd;
        // Time.time a flinch or a stagger ends (0: none).
        float _flinchEnd;
        float _holdEnd;
        float _staggerEnd;
        float _resumeAt;
        bool _appearRequested;
        bool _engaged;
        // Shot at, hit or heard a shot: hunts the player even outside its territory until it forgets them.
        bool _provoked;
        readonly EnemySearch _search = new();
        readonly AttackCooldowns _cooldowns = new();
        readonly CorpseWatch _corpses = new();
        EnemyBodyManager _bodies;
        float _lastSenseAt;
        float _lastHitAt = float.NegativeInfinity;
        // Time.time its "spotted you" beat ends (0: none): it stands, faces the player and roars, and the tree waits.
        float _spottedEnd;
        bool _seesPlayer;
        float _ignoreUntil;
        float _glanceUntil;
        Vector3 _seenAt, _seenVelocity;
        float _seenTime;
        // Fastest player velocity a lost-sight lead uses (m/s), and how far a lead point may be off the navmesh.
        const float MaxLeadSpeed = 7f, LeadSnap = 3f;
        readonly ActivationGate _gate = new();

        public EnemyDefinition Definition => _definition;
        // This life's stats (base values + modifiers); null before the first activation.
        public EnemyStats Stats { get; private set; }
        // Null for enemies that can't be hurt.
        public EnemyBody Body { get; private set; }
        public bool IsDead => Body != null && Body.IsDead;
        public BehaviorTree Tree { get; private set; }
        public EnemyMover Mover { get; private set; }
        // Null for enemies without an animated model.
        public EnemyAnimator Animation { get; private set; }
        // Null until injected.
        public EnemyVoice Voice { get; private set; }
        // Where the current walk goes; set by the task that chooses it.
        public Vector3 Destination { get; set; }
        // What this enemy is hunting (chosen by the Melee subtree's ChooseTarget); null while it isn't. Changing it frees the
        // attack slot held on the previous one.
        public ITargetable Target
        {
            get => _target;
            set
            {
                if (ReferenceEquals(_target, value))
                    return;
                _slots?.Release(this);
                ReleaseToken();
                PendingAttack = null;
                _target = value;
                if (value == null)
                    Engaged = false;
                else
                    LastTarget = value;
            }
        }
        // The last target it hunted this life (kept after the hunt ends).
        public ITargetable LastTarget { get; private set; }
        // Hunting nothing because what it last hunted died (the Melee subtree celebrates).
        public bool TargetDefeated => _target == null && LastTarget != null && LastTarget.IsDead;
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

        public void EndSearch() => _search.End();

        // The search ran out without finding the player: it goes back to its own business, and comes back once later to check
        // the spot (RecheckDelay; not after a recheck).
        public void GiveUpSearch()
        {
            Vector2 delay = _definition.RecheckDelay;
            bool comeBack = !_search.Rechecking && delay.y > 0f;
            _search.GiveUp(Time.time, comeBack, comeBack ? Mathf.Lerp(delay.x, delay.y, Roll()) : 0f);
        }

        // Hit within the last `seconds`, or the player aims at it within `range`: it is under fire (ChaseTarget looks for cover).
        public bool UnderFire(float seconds, float aimAngle, float range) => Time.time - _lastHitAt <= seconds || IsAimedAt(aimAngle, range);

        // How crowded `point` is with other living enemies: the sum of (1 - distance / radius) over those within `radius`.
        public float Crowding(Vector3 point, float radius)
        {
            if (_registry == null || radius <= 0f)
                return 0f;
            float sum = 0f;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                if (other == this || other.IsDead)
                    continue;
                float distance = Mathf.Sqrt(FlatMath.SqrDistance(point, other.transform.position));
                if (distance < radius)
                    sum += 1f - distance / radius;
            }
            return sum;
        }
        // This life is elite (EnemyDefinition.Elite: rolled, or ordered by its spawner).
        public bool IsElite { get; private set; }
        // This life's rank (EnemyDefinition.Ranks: 1-3, picked or ordered by its spawner); 0 = an unranked kind.
        public int Rank { get; private set; }
        // Share of each hit's stagger power it takes (its rank's StaggerTaken; 1 = unranked).
        public float StaggerTaken { get; private set; } = 1f;
        // Loot rolls on top of its kind's (its rank's).
        public int ExtraLootRolls { get; private set; }
        // How fast the target was last seen moving (flat, m/s): a leading throw aims ahead by it.
        public Vector3 SeenVelocity => _seenVelocity;
        // Close to the target: fighting stance and sprint (set by ChaseTarget). Shouts when it starts.
        public bool Engaged
        {
            get => _engaged;
            set
            {
                if (_engaged == value)
                    return;
                _engaged = value;
                if (Animation != null)
                    Animation.SetCombat(value);
                if (value)
                    Voice?.Shout();
            }
        }
        // Earliest Time.time the next swing may start.
        public float NextAttackTime { get; set; }
        // EnemyManager's clock time of its next think while it's far from the player.
        internal float NextThinkAt { get; set; }
        // Slot in the registry's list; -1 while not registered.
        internal int RegistryIndex { get; set; } = -1;
        // Its spawn root: pool, life and whether it counts as alive.
        public Spawnable Spawnable { get; private set; }

        [Inject]
        void Construct(EnemyRegistry registry, AstarPath navigation, TargetRegistry targetRegistry, TargetSelector targets, AttackSlots slots,
            DamageService damage, RandomService random, AudioService audio, EffectPool effects, IObjectResolver resolver)
        {
            resolver.TryResolve(out _director);
            resolver.TryResolve(out _spawns);
            resolver.TryResolve(out _system);
            _registry = registry;
            _navigation = navigation;
            _targetRegistry = targetRegistry;
            _targets = targets;
            _slots = slots;
            _damage = damage;
            _random = random;
            _rolls = random?.Stream(RollStream);
            resolver.TryResolve(out EnemyVoiceBudget budget);
            Voice = new EnemyVoice(audio, transform, budget);
            resolver.TryResolve(out _grassBending);
            resolver.TryResolve(out _projectiles);
            resolver.TryResolve(out _hazards);
            resolver.TryResolve(out _bodies);
            PrewarmEffects(effects);
            if (_gate.OnConstructed(isActiveAndEnabled))
                Activate();
        }

        // First activation waits for Start, so the FollowerEntity and tree have woken up.
        void Start()
        {
            CacheParts();
            bool injected = _gate.OnStarted();
            if (_definition == null)
                Debug.LogError($"{name}: no EnemyDefinition assigned.", this);
            else if (injected)
                Activate();
            else
                Debug.LogError($"{name}: not injected; save the scene so its EnemyInstaller lists it, or spawn it through the SpawnService.", this);
        }

        void OnEnable()
        {
            if (_gate.OnEnabled() && _definition != null)
                Activate();
        }

        void OnDisable() => StopActing();

        // Killed (EnemyBody): stops thinking and walking; the body stays until it disables itself, and enabling revives it.
        static readonly Unity.Profiling.ProfilerMarker DieMarker = new("Aipocalypse.EnemyBrain.Die");
        static readonly Unity.Profiling.ProfilerMarker StopMarker = new("Aipocalypse.EnemyBrain.StopTree");
        static readonly Unity.Profiling.ProfilerMarker HazardMarker = new("Aipocalypse.EnemyBrain.DeathHazard");

        public void Die()
        {
            using var _ = DieMarker.Auto();
            if (_definition.DeathHazard != null)
                using (HazardMarker.Auto())
                    LeaveHazard(_definition.DeathHazard, transform.position);
            Rout();
            StopActing();
            Mover.StopAvoiding();
            if (Spawnable != null)
                Spawnable.Retire();
        }

        // A leader fell (MeleeSettings.Leads): the others near it that hunt the player run for RoutTime.
        void Rout()
        {
            MeleeSettings melee = _definition.Melee;
            if (melee == null || !melee.Leads || _registry == null)
                return;
            float radius = _definition.AlertRadius * 1.5f;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                if (other == this || other.IsDead || other.Definition.Melee == null || other.Definition.Melee.Leads
                    || FlatMath.SqrDistance(transform.position, other.transform.position) > radius * radius)
                    continue;
                other.Flee(melee.RoutTime, other.Definition.Melee.FleeDistance);
            }
        }

        // Spawned: the agent drops any old path at its new spot (a fresh instance starts there anyway), takes its spawner's
        // orders, then it appears.
        void ISpawnable.OnSpawned(in SpawnInfo info)
        {
            if (RegistryIndex >= 0)
                Mover.Teleport(transform.position);
            _orders = info.Handle?.Tag is SpawnOrders orders ? orders : default;
            // A fresh instance has no mover yet: Activate hands it the territory.
            if (Mover != null)
                Mover.Territory = _orders.Territory;
            if (Stats != null && _definition.Ranks != null)
            {
                // A pooled instance picked its rank when enabled, before these orders came.
                if (_orders.Rank > 0 && _orders.Rank != Rank)
                    MakeRank(_orders.Rank);
            }
            else
            {
                if (Stats != null && _orders.Elite && !IsElite && _definition.Elite != null)
                    MakeElite(_definition.Elite);
                // A pooled instance rolled its chance when enabled, before these orders came.
                if (_orders.NeverElite && IsElite)
                    ClearElite();
            }
            Appear();
            // A fresh instance (no mover yet) is told in Activate; its first activation can't play the spotted beat.
            if (_orders.Alerted && Mover != null)
                Notice(false);
        }

        void ISpawnable.OnDespawned() { }

        // Just spawned: plays its appear clip and stands still for AppearTime (+ jitter) before its tree first thinks. Called on
        // each spawn; a fresh instance begins it on its first activation.
        public void Appear()
        {
            _appearRequested = true;
            if (RegistryIndex >= 0)
                BeginAppear();
        }

        // Armour plates it lost this life (EnemyBody); a shield guard fights on without its guard.
        public int PlatesLost { get; private set; }
        public bool GuardBroken => PlatesLost > 0;

        public void LosePlate(ArmorPlate plate) => PlatesLost++;

        // Parts broken this life (BreakablePart), and the attacks they took away.
        public int PartsBroken { get; private set; }

        // A part broke: it reels (PartBreak.Stagger), limps for the rest of its life (SpeedMultiplier) and can't make the
        // attacks that needed the part.
        public void BreakPart(BreakablePart part)
        {
            PartBreak effect = part.Effect;
            PartsBroken++;
            if (effect.SpeedMultiplier < 1f)
                Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, part, multiply: effect.SpeedMultiplier));
            if (effect.DisablesAttacks != null && effect.DisablesAttacks.Length > 0)
            {
                _cooldowns.Lose(effect.DisablesAttacks, _definition.Melee);
                if (PendingAttack != null && _cooldowns.IsLost(PendingAttack.Name))
                {
                    PendingAttack = null;
                    ReleaseToken();
                }
            }
            if (effect.Stagger > 0f)
                Stagger(effect.Stagger);
        }

        public bool Appearing => _appearEnd > 0f;
        public bool Staggered => _staggerEnd > 0f;
        // Counts staggers and freezes: a task that walks or swings compares it with the count it started with and starts over
        // when it changed (the walk was halted; a swing in progress must not land).
        public int Interruptions { get; private set; }

        // A flinching hit (EnemyBody, StaggerProfile): MoveSpeed × `slow` for `seconds`, restarted by each such hit.
        public void Flinch(float slow, float seconds)
        {
            if (_flinchEnd <= 0f)
                Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, FlinchSource, multiply: slow));
            _flinchEnd = Mathf.Max(_flinchEnd, Time.time + seconds);
        }

        // A full-body hit clip plays (EnemyAnimator.Hit): it doesn't walk for `seconds`, so its still legs don't glide.
        public void Hold(float seconds)
        {
            if (_holdEnd <= 0f)
                Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, HoldSource, multiply: 0f));
            _holdEnd = Mathf.Max(_holdEnd, Time.time + seconds);
        }

        // A staggering hit: stops walking, its swing is cancelled, and the tree doesn't think for `seconds`.
        public void Stagger(float seconds)
        {
            _staggerEnd = Mathf.Max(Time.time + seconds, 0.0001f);
            Interruptions++;
            Mover.Halt();
            Body?.StopLunge();
            if (Animation != null)
            {
                Animation.CancelAttack();
                Animation.Stagger();
            }
        }

        // Frozen for testing (EnemyManager.Frozen): stops walking and drops its swing, like a stagger without an end; the
        // manager keeps it from thinking until unfrozen, and its tasks start over (Interruptions). It thinks again
        // `resumeIn` seconds after this call.
        public void Freeze(float resumeIn = 0f)
        {
            _resumeAt = Time.time + resumeIn;
            Interruptions++;
            Mover.Halt();
            if (Animation != null)
                Animation.CancelAttack();
        }

        // It knows the player is there at once (dev tools, tests): the first time it shouts, hunts them and, with `alarm`,
        // calls the enemies within AlertRadius to search near them.
        public void Notice(bool alarm)
        {
            if (_awareness.Notice(Time.time))
                Noticed(alarm);
        }

        // Winding up a blow (MeleeAttack): its eyes flare with the shared warning material, or go back to their own look.
        public void Warn(bool on)
        {
            if (_eyes != null)
                _eyes.SetWarning(on && _system != null ? _system.WarningEyes : null);
        }

        // Hit by `source`: a hit from the player (or from nothing known) makes it search for them (Provoke). A dog's bite or a
        // fence's thorns don't: the dog's bite makes it Retaliate instead.
        public void NoticeHitFrom(GameObject source)
        {
            _lastHitAt = Time.time;
            Provoke(source);
        }

        // Hit or shot at from `source` (the player, or nothing known): it doesn't know where they are, only roughly where the
        // shot came from (GuessError.y). It searches there in a hurry, calls its neighbours to the spot, and may follow the
        // player out of its territory (a lab fight area) until it loses track of them. Aware already, it keeps the hunt.
        public void Provoke(GameObject source)
        {
            ITargetable player = _targetRegistry != null ? _targetRegistry.Player : null;
            if (source != null && player != null && source != player.Transform.gameObject)
                return;
            Transform from = source != null ? source.transform : player?.Transform;
            _provoked = true;
            _ignoreUntil = 0f;
            if (_awareness.Alerted)
            {
                _awareness.Notice(Time.time);
                if (!_seesPlayer && from != null)
                    LastKnown = Guess(from.position, _definition.GuessError.y);
                return;
            }
            if (from == null)
                return;
            Vector3 guess = Guess(from.position, _definition.GuessError.y);
            Investigate(guess, urgent: true);
            CallNeighbours(guess);
        }

        // Heard something at `source` (a gunshot, footsteps; EnemyHearing): it searches roughly there (GuessError.x), walking
        // unless `urgent` (a shot line passing close). Aware already, it ignores it.
        public void Hear(Vector3 source, bool urgent)
        {
            if (_awareness.Alerted)
                return;
            if (urgent)
                _provoked = true;
            Investigate(Guess(source, urgent ? _definition.GuessError.y : _definition.GuessError.x), urgent);
        }

        // Searches `point`: a fresh search first stops and stares that way for ReactTime; a running one just moves the spot.
        public void Investigate(Vector3 point, bool urgent)
        {
            if (_awareness.Alerted || _definition.SearchTime <= 0f)
                return;
            float now = Time.time;
            if (_orders.Leashed)
                point = _orders.ClampToTerritory(point);
            bool fresh = !_search.IsActive(now);
            float stare = fresh ? Mathf.Lerp(_definition.ReactTime.x, _definition.ReactTime.y, Roll()) * (urgent ? 0.7f : 1f) : 0f;
            _search.Begin(point, urgent, now, _definition.SearchTime, stare);
            if (fresh)
                Voice?.Suspicious();
        }

        Vector3 Guess(Vector3 source, float errorPerMetre) =>
            Perception.Guess(transform.position, source, errorPerMetre, _definition.MaxGuessError, new Vector2(Roll(), Roll()));

        // One hop: unaware enemies within AlertRadius come to search `point` in a hurry (they don't pass it on).
        void CallNeighbours(Vector3 point)
        {
            if (_registry == null)
                return;
            float radius = _definition.AlertRadius;
            for (int i = 0; i < _registry.Count; i++)
            {
                EnemyBrain other = _registry[i];
                if (other != this && !other.IsDead && !other.Alerted
                    && FlatMath.SqrDistance(transform.position, other.transform.position) <= radius * radius)
                    other.Investigate(point, urgent: true);
            }
        }

        // One think (EnemyManager): ends a flinch that ran out; nothing while appearing or staggered, else a look for the
        // player and a tick of the tree.
        internal void Think()
        {
            float now = Time.time;
            if (_flinchEnd > 0f && now >= _flinchEnd)
            {
                _flinchEnd = 0f;
                Stats.RemoveModifiers(FlinchSource);
            }
            if (_holdEnd > 0f && now >= _holdEnd)
            {
                _holdEnd = 0f;
                Stats.RemoveModifiers(HoldSource);
            }
            if (now < _resumeAt)
                return;
            if (_staggerEnd > 0f)
            {
                if (now < _staggerEnd)
                    return;
                _staggerEnd = 0f;
            }
            if (_appearEnd > 0f)
            {
                if (Time.time < _appearEnd)
                    return;
                _appearEnd = 0f;
                if (Animation != null)
                    Animation.EndAppear();
            }
            if (now >= _nextSense)
                Sense(now);
            if (_search.TakeRecheck(now, !_awareness.Alerted && !Searching, out Vector3 recheck))
                Investigate(recheck, urgent: false);
            if (_spottedEnd > 0f)
            {
                if (now < _spottedEnd && _targetRegistry.Player is { } player)
                {
                    Mover.Face(player.Transform.position);
                    return;
                }
                _spottedEnd = 0f;
                // A roar still waiting for its state (a hit or attack was playing) must not start once it runs.
                if (Animation != null)
                    Animation.EndAppear();
            }
            Tree.Tick();
        }

        // Provoked (the dog bit it, or bit a neighbour): it may go for `target` until `until`, but only while it's within `reach`
        // (melee reach plus a little; a thrower's range): it never chases. Checked on every think in ChooseTarget.
        public void Retaliate(ITargetable target, float until, float reach)
        {
            _retaliate = target;
            _retaliateUntil = until;
            _retaliateReach = reach;
            _nextRetarget = 0f;
        }

        public bool Retaliating => _retaliate != null;

        public static bool KeepsRetaliating(Vector3 self, Vector3 target, float reach, float now, float until, bool targetable) =>
            targetable && now < until && FlatMath.SqrDistance(self, target) <= reach * reach;

        // Picks what to hunt (TargetSelector) every RetargetInterval, or at once when the current one can't be targeted any more,
        // a barrier started or stopped blocking (a gap opened: TargetSelector decides who goes through and who keeps breaking),
        // or it noticed or lost the player. Unaware, it goes for its orders' objective; arrived there, it roams there.
        public ITargetable ChooseTarget()
        {
            MeleeSettings melee = _definition.Melee;
            if (melee == null)
                return Target = null;
            // Withdrawn (a raid's dawn): it stops fighting and wanders until SpawnService takes it out of sight.
            if (Spawnable != null && Spawnable.State == SpawnState.Leaving)
            {
                _retaliate = null;
                return Target = null;
            }
            if (_retaliate != null)
            {
                if (KeepsRetaliating(transform.position, _retaliate.Transform.position, _retaliateReach, Time.time, _retaliateUntil, _retaliate.IsTargetable))
                    return Target = _retaliate;
                _retaliate = null;
                _nextRetarget = 0f;
            }
            if (_target != null && _target.IsTargetable && Time.time < _nextRetarget && _barrierVersion == _targets.BarrierVersion)
                return _target;
            _nextRetarget = Time.time + melee.RetargetInterval;
            _barrierVersion = _targets.BarrierVersion;
            var rules = new BreachRules(melee.BreachCandidates, melee.FinishBreachBlows * Stats.Get(EnemyStat.AttackDamage), melee.GapDetour,
                melee.BreakerShare, melee.MinBreakers, melee.GapSpacing, melee.GapNear, 2f * Mover.Radius);
            ITargetable objective = _orders.Objective == TargetKind.Farm ? _targetRegistry.Farm : null;
            ITargetable choice = _targets.Choose(this, transform.position, _definition.Targets, _target, rules, _awareness.Alerted, objective);
            if (choice != null && ReferenceEquals(choice, objective)
                && FlatMath.SqrDistance(transform.position, choice.Transform.position) <= melee.ObjectiveRadius * melee.ObjectiveRadius)
            {
                if (_target != null)
                    Mover.Rehome();
                choice = null;
            }
            return Target = choice;
        }

        // The attack it means to make next (ChaseTarget picks it and closes to its range; MeleeAttack makes it).
        public EnemyAttack PendingAttack { get; set; }
        // Time.time until which it backs off after a hit-and-run attack (EnemyAttack.Retreat).
        public float RetreatUntil { get; set; }
        // Time.time its current exchange in close ends (MeleeSettings.PressTime; ChaseTarget keeps it in until then).
        public float PressUntil { get; set; }
        // Metres from the target it backs off to while RetreatUntil lasts; 0 = its circling band (a hit-and-run).
        public float RetreatDistance { get; set; }
        // It fled this life (MeleeSettings.FleeBelow), and won't again.
        public bool Fled { get; private set; }

        // Runs from the target for `seconds` out to `distance` metres (badly hurt, or its leader fell), with a cry.
        public void Flee(float seconds, float distance)
        {
            RetreatUntil = Mathf.Max(RetreatUntil, Time.time + seconds);
            RetreatDistance = distance;
            PendingAttack = null;
            ReleaseToken();
            Voice?.Hurt();
        }

        // Badly hurt (EnemyBody): flees once a life when its health share falls below the kind's FleeBelow.
        public void CheckMorale(float healthShare)
        {
            MeleeSettings melee = _definition.Melee;
            if (Fled || melee == null || melee.FleeBelow <= 0f || healthShare > melee.FleeBelow || _target == null || _target.Kind != TargetKind.Player)
                return;
            Fled = true;
            Flee(melee.FleeTime, melee.FleeDistance);
        }

        // Earliest Time.time of its next dodge.
        public float NextDodgeAt { get; set; }
        // Committed to an attack that only a full stagger stops (EnemyAttack.Interruptible off): a stumble only flinches it.
        public bool Committed { get; set; }
        // This life's rank keeps its attacks going through stumbles and flinches (EnemyRankSettings.Rank.HoldsWindUp).
        public bool HoldsWindUp { get; private set; }
        // Hits don't slow, freeze or push it now: it's committed to a blow, or its rank holds its wind-up and it has its turn
        // (coming in for its attack). Only a full stagger stops it (user, 2026-12-12: rifle fire held every rusher short).
        public bool PushesThrough => Committed || (HoldsWindUp && PendingAttack != null && HoldsToken);
        // Its guard is broken (a shield lost): it moves and attacks faster (MeleeSettings.GuardBrokenMultiplier).
        public float FightRate => (GuardBroken && _definition.Melee != null ? _definition.Melee.GuardBrokenMultiplier : 1f)
            * (CurrentPhase != null ? CurrentPhase.AttackRate : 1f);

        // A boss's phase (EnemyDefinition.Boss); null for other kinds.
        public BossSettings.Phase CurrentPhase { get; private set; }
        public int PhaseIndex { get; private set; } = -1;
        // Unhurt (a boss roaring into a new phase): EnemyBody takes no damage.
        public bool Invulnerable => Time.time < _invulnerableUntil;
        float _invulnerableUntil;

        // A boss's health fell (EnemyBody): enters every phase whose threshold it passed, the last one with its roar and adds.
        public void CheckPhase(float healthShare)
        {
            BossSettings boss = _definition.Boss;
            if (boss == null)
                return;
            int next = PhaseIndex;
            while (next + 1 < boss.Phases.Count && healthShare < boss.Phases[next + 1].StartsBelow)
                next++;
            if (next != PhaseIndex)
                EnterPhase(next, true);
        }

        void EnterPhase(int index, bool announce)
        {
            BossSettings boss = _definition.Boss;
            PhaseIndex = index;
            CurrentPhase = boss.Phases[index];
            MeleeSettings melee = _definition.Melee;
            if (melee != null)
                _cooldowns.Gate(melee, CurrentPhase.Attacks, Time.time);
            PendingAttack = null;
            ReleaseToken();
            if (!announce)
                return;
            if (CurrentPhase.RoarTime > 0f)
            {
                _invulnerableUntil = Time.time + CurrentPhase.RoarTime;
                Stagger(CurrentPhase.RoarTime);
                Animation?.Appear();
                Voice?.Shout();
            }
            if (CurrentPhase.Adds != null && CurrentPhase.AddCount > 0 && _spawns != null)
                _spawns.Spawn(SpawnRequest.At(CurrentPhase.Adds, transform.position, CurrentPhase.AddCount)
                    .WithTag(new SpawnOrders(null, false, neverElite: true, alerted: true, territory: _orders.Territory)));
        }

        // Time.time each of its kind's attacks is off its cooldown (AttackChoice).
        public System.Collections.Generic.IReadOnlyList<float> AttackReadyTimes => _cooldowns.ReadyTimes;

        // 0..1 from the game's "enemies" stream: its gameplay rolls (which attack, when to dodge).
        public float NextRoll() => Roll();

        // Attack `index` of its kind's list is off its cooldown.
        public bool AttackReady(int index) => _cooldowns.IsReady(index, Time.time);

        public void UsedAttack(int index, float cooldown) => _cooldowns.Use(index, Time.time + cooldown / Mathf.Max(0.1f, FightRate));

        // An AttackDirector token on its target for `token` kind (held until ReleaseToken or the target changes).
        // A higher rank (an unranked kind counts as I) goes first: see AttackDirector.
        public bool TryTakeToken(AttackToken token) =>
            _director == null || _director.TryTake(this, _target, token, _definition.Melee != null ? _definition.Melee.TokenCost : 1, Time.time,
                Mathf.Max(1, Rank));

        public bool HoldsToken => _director == null || _director.Holds(this);
        public void ReleaseToken() => _director?.Release(this);

        // The player looks straight at it (within `angle` degrees of their facing) from closer than `range`.
        public bool IsAimedAt(float angle, float range)
        {
            ITargetable player = _targetRegistry != null ? _targetRegistry.Player : null;
            if (player == null)
                return false;
            Vector3 toMe = transform.position - player.Transform.position;
            toMe.y = 0f;
            Vector3 facing = player.Transform.forward;
            facing.y = 0f;
            return toMe.sqrMagnitude <= range * range && toMe.sqrMagnitude > 0.01f && Vector3.Angle(facing, toMe) <= angle;
        }

        // Nothing solid between its eyes and the target's chest: a blow or a throw would get through (not through a wall or a fence).
        public bool ClearLineTo(ITargetable target)
        {
            if (target == null)
                return false;
            Vector3 point = target.PointFor(transform.position) + Vector3.up * EnemySight.TargetHeight;
            return EnemySight.IsClear(transform.position + Vector3.up * EnemySight.EyeHeight, point, _definition.SightBlockers, transform, target.Transform);
        }

        // A lunge or hop moving it by `step` would run into another enemy or past arm's length of its target: it stops short.
        public bool LungeBlocked(Vector3 step)
        {
            Vector3 next = transform.position + step;
            float radius = Mover.Radius * 2f;
            if (_registry != null)
                for (int i = 0; i < _registry.Count; i++)
                {
                    EnemyBrain other = _registry[i];
                    if (other == this || other.IsDead)
                        continue;
                    Vector3 to = other.transform.position - transform.position;
                    if (Vector3.Dot(to, step) > 0f && FlatMath.SqrDistance(next, other.transform.position) < radius * radius)
                        return true;
                }
            return _target != null && Vector3.Dot(_target.Transform.position - transform.position, step) > 0f
                && FlatMath.SqrDistance(next, _target.PointFor(transform.position)) < MinTargetGap * MinTargetGap;
        }

        // Moves it at `velocity` (horizontal) for `seconds` on top of its walking: an attack's lunge or a dodge's hop.
        public void Lunge(Vector3 velocity, float seconds) => Body?.Lunge(velocity, seconds);

        // Holds one of the target's attack slots while true (AttackSlots).
        public bool TryHoldSlot() => _slots.TryTake(this, _target);
        public bool HoldsSlot => _slots.Holds(this, _target);
        public void ReleaseSlot() => _slots.Release(this);

        // A melee blow landing on `target`: AttackDamage through DamageService, and the impact sound (a barrier plays its own).
        // Ranged kinds: where a throw leaves from.
        public Vector3 LaunchPoint => Animation != null ? Animation.LaunchPoint : transform.position + Vector3.up * 1.2f;

        // 0..1 from the "enemies" stream (UnityEngine.Random only in tests that build a brain without the service).
        float Roll() => _rolls != null ? _rolls.Value : Random.value;

        // Metres from its target this life throws from: its own pick inside the kind's band, so a group doesn't line up.
        public float StandOff(RangedSettings ranged)
        {
            if (_standOff <= 0f)
                _standOff = Mathf.Lerp(ranged.StandOff.x, ranged.StandOff.y, Roll());
            return _standOff;
        }

        // No throw reached from where it stood: it stands closer from now on (never inside MinRange).
        public void CloseIn(RangedSettings ranged, float share) =>
            _standOff = Mathf.Max(ranged.MinRange + 1f, StandOff(ranged) * share);

        public void Throw(in ProjectileShot shot) => _projectiles?.Launch(shot);

        public void LeaveHazard(GroundHazard hazard, Vector3 at) => _hazards?.Spawn(hazard, at, gameObject);

        // One melee blow's damage: its AttackDamage × the attack's scale, capped at `max` (EnemyDefinition.MaxBlowDamage; 0 = none).
        public static float BlowDamage(float attackDamage, float damageScale, float max)
        {
            float damage = attackDamage * damageScale;
            return max > 0f ? Mathf.Min(damage, max) : damage;
        }

        public void Strike(ITargetable target, float damageScale = 1f, float push = 0f)
        {
            Vector3 point = target.PointFor(transform.position);
            Vector3 along = transform.forward;
            along.y = 0f;
            Vector3 force = push > 0f ? along.normalized * push : default;
            var blow = new DamageInfo(BlowDamage(Stats.Get(EnemyStat.AttackDamage), damageScale, _definition.MaxBlowDamage), DamageType.Melee, point, force, gameObject);
            DamageResult result = _damage.Deal(target, blow);
            if (result.Applied > 0f && target is not IBreachable)
                Voice.Impact(point);
        }

        // Looks for the player. Unaware, it fills the spot meter (Perception) while they are within SpotRange (NightSpotRange in
        // the dark), in its view cone or within FeelRange, with nothing solid between its eyes and their chest: faster up close
        // and while searching; a glimpse past SuspectAt makes it search the spot. Aware, it keeps them in sight all round
        // within 1.5 × that range.
        // SpotRange 0 = it always knows.
        void Sense(float now)
        {
            float deltaTime = _lastSenseAt > 0f ? Mathf.Min(now - _lastSenseAt, 0.5f) : SenseInterval;
            _lastSenseAt = now;
            _nextSense = now + SenseInterval;
            if (!_awareness.Alerted && _bodies != null && _corpses.Look(transform, Body, _bodies.Corpses, _definition, _system, now) is { } body)
                FoundBody(body);
            ITargetable player = _targetRegistry.Player;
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
                float spotRange = player is PlayerSystem.IPlayer lit ? Mathf.Lerp(_definition.SpotRange, Mathf.Min(_definition.NightSpotRange, _definition.SpotRange), lit.Darkness) : _definition.SpotRange;
                float range = spotRange * (alerted ? KeepSightSlack : 1f);
                Vector3 point = player.Transform.position + Vector3.up * EnemySight.TargetHeight;
                float sqrDistance = FlatMath.SqrDistance(transform.position, point);
                sees = _definition.SpotRange <= 0f || (sqrDistance <= range * range
                    && (alerted || Perception.InView(transform.forward, point - transform.position, _definition.SightAngle, _definition.FeelRange))
                    && EnemySight.IsClear(transform.position + Vector3.up * EnemySight.EyeHeight, point, _definition.SightBlockers, transform, player.Transform));
                if (sees)
                    spotRate = alerted || _definition.SpotRange <= 0f ? float.PositiveInfinity
                        : Perception.SpotRate(Mathf.Sqrt(sqrDistance), spotRange, _definition.SpotTime)
                          * Perception.SideFactor(transform.forward, point - transform.position, _definition.SightAngle, _definition.FeelRange, _definition.SideSpotShare)
                          * (Searching ? _definition.SuspiciousSpotMultiplier : 1f)
                          * Concealment(player);
            }
            // Outside its territory the player is out of its reach: never noticed there, dropped at once on leaving. A provoked
            // enemy (shot at, hit) follows them out.
            if (player != null && (!_provoked || _orders.Leashed) && !_orders.InTerritory(player.Transform.position))
            {
                if (_awareness.Alerted)
                {
                    _awareness.Reset();
                    Forgot();
                }
                return;
            }
            TrackSight(sees, player.Transform.position, now);
            // A calm one that glimpses the player stops and turns to look (the Wander tasks face GlancePoint while Glancing):
            // staying in view fills its meter, ducking out lets it go back to wandering (user, 2026-12-12 playtest).
            if (sees && !_awareness.Alerted && _definition.GlanceTime.y > 0f)
            {
                if (now >= _glanceUntil)
                    _glanceUntil = now + Mathf.Lerp(_definition.GlanceTime.x, _definition.GlanceTime.y, Roll());
                GlancePoint = player.Transform.position;
            }
            if (sees && _awareness.Alerted)
                LastKnown = player.Transform.position;
            float before = _awareness.Spotting;
            int change = _awareness.Sense(spotRate, deltaTime, now, _definition.LoseSightTime);
            if (change == 0 && sees && !_awareness.Alerted && before < _definition.SuspectAt && _awareness.Spotting >= _definition.SuspectAt)
                Investigate(Guess(player.Transform.position, _definition.GuessError.y), urgent: false);
            if (change > 0)
                Noticed(true);
            else if (change < 0)
            {
                Forgot();
                if (_definition.SearchTime > 0f)
                    _search.Extend(now, _definition.SearchTime);
            }
        }

        // A crouched player fills the spot meter slower, more so in grass (EnemySystemSettings → Concealment).
        float Concealment(ITargetable player) =>
            _system != null && _system.Concealment && player is PlayerSystem.IPlayer seen
                ? Perception.Concealment(seen.IsCrouching, seen.Cover, _system.CrouchSpotScale, _system.GrassSpotScale) : 1f;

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
                Vector3 lead = _seenAt + Vector3.ClampMagnitude(new Vector3(_seenVelocity.x, 0f, _seenVelocity.z), MaxLeadSpeed) * _definition.LostSightLead;
                LastKnown = Mover != null && Mover.OnGround(lead, LeadSnap, out Vector3 onMesh) ? onMesh : _seenAt;
            }
            _seesPlayer = sees;
        }

        // Saw the player at its last look (aware or not).
        public bool SeesPlayer => _seesPlayer;
        // Calm and looking towards a glimpse of the player (EnemyDefinition.GlanceTime) at GlancePoint.
        public bool Glancing => !_awareness.Alerted && Time.time < _glanceUntil;
        public Vector3 GlancePoint { get; private set; }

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
            if (_definition.SearchTime > 0f)
                _search.Extend(Time.time, _definition.SearchTime);
        }

        // Spotted the player: it shouts, hunts them, and with `alarm` calls the unaware enemies within AlertRadius to search
        // near where it saw them (they still have to spot the player themselves).
        void Noticed(bool alarm)
        {
            NoticedAt = Time.time;
            _nextRetarget = 0f;
            bool urgent = SearchUrgent;
            _search.Found();
            float beat = Mathf.Lerp(_definition.SpottedTime.x, _definition.SpottedTime.y, Roll()) * (urgent ? 0.6f : 1f);
            if (beat > 0f)
            {
                _spottedEnd = Time.time + beat;
                Mover.Halt();
                if (Animation != null)
                    Animation.Appear(beat);
            }
            if (_targetRegistry != null && _targetRegistry.Player is { } player)
            {
                LastKnown = player.Transform.position;
                _seenAt = LastKnown;
                _seenTime = Time.time;
                _seenVelocity = Vector3.zero;
                _seesPlayer = true;
            }
            Voice?.Shout();
            if (alarm)
                CallNeighbours(Guess(LastKnown, _definition.GuessError.y));
        }

        // Found a body (CorpseWatch): it searches round it in a hurry and calls its neighbours there. They still have to find
        // the killer.
        void FoundBody(EnemyBody body)
        {
            Vector3 at = body.transform.position;
            Voice?.Alarm();
            Investigate(at, urgent: true);
            CallNeighbours(at);
        }

        // Lost the player: drops them as a target and chooses again at once (its objective, or nothing). The bodies that fell
        // round it meanwhile are no news.
        void Forgot()
        {
            if (_bodies != null && _system != null)
                _corpses.FoundAllWithin(transform.position, Body, _bodies.Corpses, _definition.SpotRange * _system.BodySightShare);
            _provoked = false;
            _nextRetarget = 0f;
            if (_target != null && _target.Kind == TargetKind.Player)
                Target = null;
        }

        // Scale first: the mover's speed is set per body scale when the MoveSpeed modifier lands.
        void MakeElite(EliteSettings elite)
        {
            IsElite = true;
            transform.localScale = _lifeScale * elite.Scale;
            if (_eliteLook != null)
                _eliteLook.Apply(true);
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MaxHealth, EliteSource, multiply: elite.HealthMultiplier));
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.AttackDamage, EliteSource, multiply: elite.DamageMultiplier));
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, EliteSource, multiply: elite.SpeedMultiplier));
            if (_eyes != null)
                _eyes.SetMaterial(elite.EyeMaterial);
        }

        // This life's rank: size on top of its size roll, stat modifiers (replacing an earlier rank's), colour, eyes, stagger, loot.
        void MakeRank(int rank)
        {
            EnemyRankSettings.Rank row = _definition.Ranks.Get(rank);
            Rank = Mathf.Clamp(rank, 1, EnemyRankSettings.Count);
            transform.localScale = _lifeScale * row.Scale;
            Stats.RemoveModifiers(RankSource);
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MaxHealth, RankSource, multiply: row.HealthMultiplier));
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.AttackDamage, RankSource, multiply: row.DamageMultiplier));
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, RankSource, multiply: row.SpeedMultiplier));
            StaggerTaken = row.StaggerTaken;
            ExtraLootRolls = row.ExtraLootRolls;
            HoldsWindUp = row.HoldsWindUp;
            if (_rankLook != null)
                _rankLook.Apply(Rank);
            if (_eyes != null)
                _eyes.SetMaterial(row.EyeMaterial);
        }

        void ClearElite()
        {
            IsElite = false;
            transform.localScale = _lifeScale;
            if (_eliteLook != null)
                _eliteLook.Apply(false);
            Stats.RemoveModifiers(EliteSource);
            if (_eyes != null)
                _eyes.SetMaterial(null);
        }

        void CacheParts()
        {
            if (Mover != null)
                return;
            Mover = GetComponent<EnemyMover>();
            Tree = GetComponent<BehaviorTree>();
            Animation = GetComponent<EnemyAnimator>();
            Body = GetComponent<EnemyBody>();
            Spawnable = GetComponent<Spawnable>();
            _eyes = GetComponent<EnemyEyes>();
            _eliteLook = GetComponent<EliteLook>();
            _rankLook = GetComponent<RankLook>();
            _restScale = transform.localScale;
            if (Animation != null && Animation.Animator != null && Animation.Animator.transform != transform)
                Mover.SetModel(Animation.Animator.transform);
        }

        // Its kind's hit, critical and kill effects, made when the enemy is (prewarming makes them before a fight).
        void PrewarmEffects(EffectPool effects)
        {
            EnemyReactionSettings reaction = _definition != null ? _definition.Reaction : null;
            if (reaction == null)
                return;
            effects.Prewarm(reaction.HitEffect, reaction.EffectPrewarm);
            effects.Prewarm(reaction.CriticalEffect, reaction.EffectPrewarm);
            effects.Prewarm(reaction.KillEffect, reaction.EffectPrewarm);
        }

        void StopActing()
        {
            _appearRequested = false;
            _orders = default;
            Target = null;
            _slots?.Release(this);
            _targets?.Forget(this);
            ReleaseToken();
            PendingAttack = null;
            _registry?.Remove(this);
            if (_grassBending != null)
                _grassBending.Remove(transform);
            if (Tree != null)
                using (StopMarker.Auto())
                    Tree.StopBehavior(false);
            if (Mover != null)
                Mover.Halt();
        }

        void Activate()
        {
            if (RegistryIndex >= 0)
                return;
            CacheParts();
            NextAttackTime = 0f;
            PlatesLost = 0;
            PendingAttack = null;
            RetreatUntil = 0f;
            PressUntil = 0f;
            RetreatDistance = 0f;
            Fled = false;
            NextDodgeAt = 0f;
            _cooldowns.Reset(_definition.Melee != null ? _definition.Melee.Attacks.Count : 0);
            _invulnerableUntil = 0f;
            CurrentPhase = null;
            PhaseIndex = -1;
            if (_definition.Boss != null && _definition.Boss.Phases.Count > 0)
                EnterPhase(0, false);
            _standOff = 0f;
            _nextRetarget = 0f;
            _engaged = false;
            LastTarget = null;
            _appearEnd = 0f;
            _flinchEnd = 0f;
            _holdEnd = 0f;
            _staggerEnd = 0f;
            _awareness.Reset();
            _provoked = false;
            _search.Reset();
            _corpses.Reset(Time.time + Random.value);
            _spottedEnd = 0f;
            _glanceUntil = 0f;
            _seesPlayer = false;
            _seenVelocity = Vector3.zero;
            _ignoreUntil = 0f;
            _lastHitAt = float.NegativeInfinity;
            PartsBroken = 0;
            _lastSenseAt = 0f;
            _nextSense = Time.time + Random.value * SenseInterval;
            IsElite = false;
            Vector2 size = _definition.SizeRange;
            _lifeScale = _restScale * (size.x > 0f && size.y > 0f ? Mathf.Lerp(size.x, size.y, Roll()) : 1f);
            transform.localScale = _lifeScale;
            if (_eliteLook != null)
                _eliteLook.Apply(false);
            if (_eyes != null)
            {
                _eyes.SetMaterial(null);
                _eyes.SetWarning(null);
            }
            Stats = new EnemyStats(_definition);
            Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this,
                multiply: CrowdSpread.SpeedFactor(_definition.SpeedVariance, Roll())));
            Rank = 0;
            StaggerTaken = 1f;
            ExtraLootRolls = 0;
            HoldsWindUp = false;
            // A ranked kind is never elite: its rank is its tier (a fresh instance's orders came before Start; pooled ones get
            // theirs after, in OnSpawned, which re-ranks it).
            if (_definition.Ranks != null)
                MakeRank(_orders.Rank > 0 ? _orders.Rank : _definition.Ranks.Pick(_random != null ? _random.Stream(RankStream).Value : Random.value));
            else
            {
                if (_definition.Elite != null && !_orders.NeverElite && _random != null && _random.Stream(EliteStream).Chance(_definition.Elite.Chance))
                    MakeElite(_definition.Elite);
                // A fresh instance takes its orders before Start activates it (pooled ones get them after, in OnSpawned).
                if (_orders.Elite && !IsElite && _definition.Elite != null)
                    MakeElite(_definition.Elite);
            }
            if (_orders.Alerted)
                _awareness.Notice(Time.time);
            Stats.Changed += ApplyStat;
            Mover.Initialize(_navigation, _definition, Stats);
            Mover.Territory = _orders.Territory;
            if (Body != null)
                Body.Revive(Stats, _definition.Reaction);
            if (Animation != null)
                Animation.Initialize(_definition.Animation);
            Voice.Reset(_definition.Sounds);
            NoticedAt = float.NegativeInfinity;
            Tree.StartBehavior();
            // Woken off-stage while its pool prewarms: set up (the cost paid now) but not in play, so nothing ticks it.
            if (Spawnable != null && Spawnable.State == SpawnState.Warming)
                return;
            _registry.Add(this);
            if (_grassBending != null)
                _grassBending.Add(transform, _definition.GrassBendRadius);
            if (_appearRequested)
                BeginAppear();
        }

        void BeginAppear()
        {
            _appearRequested = false;
            _appearEnd = Mathf.Max(Time.time + _definition.AppearTime + Random.Range(0f, _definition.AppearJitter), 0.0001f);
            if (Animation != null)
                Animation.Appear();
        }

        void ApplyStat(EnemyStat stat)
        {
            switch (stat)
            {
                case EnemyStat.MoveSpeed:
                    Mover.SetSpeed(Stats.Get(stat));
                    break;
                case EnemyStat.MaxHealth:
                    if (Body != null)
                        Body.SetMaxHealth(Stats.Get(stat));
                    break;
            }
        }
    }
}
