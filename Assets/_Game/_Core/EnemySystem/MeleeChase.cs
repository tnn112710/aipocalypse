using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Closes in on the target. Against the player with an attack list (MeleeSettings.Attacks): it picks its next attack, takes an
    // AttackDirector token for it, then closes to (or backs off into) that attack's range; without a token it circles in its
    // CircleBand with hesitations (or walks in behind its guard and waits at HoldDistance), dodges when the player aims at it
    // (DodgeChance), and backs off after a hit-and-run attack. Fences and the farm, or a kind without attacks, get the plain
    // chase: run at it (approach pace far away, sprint inside EngageRadius), coming in from its own side (CrowdSpread.FlankPoint)
    // and, without an attack slot, waiting at HoldDistance on its own spot round the target (CrowdSpread.RingPoint).
    [Category("Aipocalypse/Melee")]
    public sealed class ChaseTarget : ActionNode
    {
        // Slack on EngageRadius and HoldDistance before letting go, so the stance and the slot don't flicker at the edge.
        const float Slack = 1.25f;
        // A flanking chase re-aims once its squared distance drops below this share of the last aim's. Must stay above
        // sin² of the widest FlankAngle (60°: 0.75), the closest its line to the aim passes the target.
        const float FlankReaim = 0.8f;
        // Metres its waiting spot may drift (the target moved) before it walks to it again, and how close counts as on it.
        const float SpotDrift = 0.75f;
        // Metres beyond an attack's range it asks for its token, so it doesn't stop to wait right next to the target.
        const float TokenLead = 3f;
        // Metres the player must be within for it to notice being aimed at.
        const float AimRange = 25f;
        // Circling spots tried per move, how far one may be off the navmesh, and when a walk counts as stuck.
        const int CircleTries = 6;
        // Metres round a circling spot within which other enemies make it less attractive (FlankPreference).
        const float CrowdRadius = 3f;
        const float SpotTolerance = 1.5f;
        const float StuckSpeed = 0.2f;
        const float StuckTime = 1.2f;
        // Seconds between two switches of side on a zig-zag approach (min, max).
        static readonly Vector2 ZigTime = new(0.8f, 1.6f);
        // Walking in behind its guard: a target that didn't come this many metres closer in ClosingWindow seconds is backing
        // away faster than it walks, so it runs in to HoldDistance instead.
        const float ClosingWindow = 1f;
        const float ClosingGain = 0.4f;
        // Out of reach: metres off the navmesh (across, and up) the player's spot may be and still count as reachable.
        const float ReachAcross = 1f;
        const float ReachUp = 1.2f;
        // Seconds an out-of-reach verdict outlives the hunt restarting (after an attack).
        const float ReachMemory = 2f;
        // Spots tried when backing off out of reach, and how far one may be off the navmesh.
        const int BackOffTries = 8;
        // Surrounding: within EngageRadius it comes in from a free side when another enemy is within this many metres of
        // where it would arrive; it keeps its side for SideKeep seconds.
        const float SurroundCrowd = 1.8f;
        // Seconds a shooting spot is kept before it looks again.
        const float ShootSpotKeep = 3f;
        Vector3 _shootSpot;
        float _shootSpotUntil;
        bool _hasShootSpot;
        EnemySpot _claimed;
        const float SideKeep = 1f;
        // Metres of a hit-and-run retreat beyond which it turns its back and runs instead of stepping back facing the target.
        const float TurnAwayDistance = 2.5f;
        // Metres from where it last saw the player at which, still not seeing them, it gives up the hunt and searches.
        const float LostTrackDistance = 1.5f;

        enum Pace { Approach, Chase, Circle, Guarded }

        readonly List<float> _weights = new();
        EnemyBrain _brain;
        IEnemyLegs Legs => _brain.Legs;
        Vector3 _heading;
        Vector3 _spot;
        float _side;
        float _angle;
        float _nextShuffle;
        float _reaimInside;
        float _pauseUntil;
        float _lastThink;
        float _stuckSince;
        float _zigAt;
        // A juke step under fire (MeleeSettings.JukeFromRank): walking it until _jukeUntil.
        float _jukeUntil;
        float _jukeSide = 1f;
        int _interruptions;
        bool _moving;
        bool _waiting;
        bool _circling;
        bool _runIn;
        bool _turnAway;
        float _retreatFor;
        float _outOfReachSince = -1f;
        float _reachCheckedAt = float.NegativeInfinity;
        bool _backingOff;
        Vector3 _backOffSpot;
        float _sideUntil;
        float _sideAngle;
        Vector3 _sideSpot;
        bool _hasSide;
        float _closingAt;
        float _closingFrom;
        Pace _pace;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
        }

        public override void OnStart()
        {
            _moving = false;
            _jukeUntil = 0f;
            _waiting = false;
            _circling = false;
            _runIn = false;
            _closingAt = 0f;
            // Out of reach survives the restart after each throw; a stale one (another hunt, another life) doesn't.
            if (Time.time - _reachCheckedAt > ReachMemory)
                _outOfReachSince = -1f;
            _backingOff = false;
            _hasSide = false;
            _pauseUntil = 0f;
            _lastThink = Time.time;
            _side = Random.Range(-1f, 1f);
            _pace = _brain.Combat.Engaged ? Pace.Chase : Pace.Approach;
            ApplyPace();
        }

        public override TaskStatus OnUpdate()
        {
            ITargetable target = _brain.Target;
            if (target == null)
                return TaskStatus.Failure;
            MeleeSettings melee = _brain.Definition.Melee;
            return target.Kind == TargetKind.Player && melee.Attacks.Count > 0 ? Hunt(target, melee) : Chase(target, melee);
        }

        public override void OnEnd()
        {
            Legs.Halt();
            Legs.StopFacing();
            _brain.Stats.RemoveModifiers(this);
            _shootSpotUntil = 0f;
            if (_claimed != null)
            {
                _claimed.Release(_brain);
                _claimed = null;
            }
        }

        TaskStatus Hunt(ITargetable target, MeleeSettings melee)
        {
            float now = Time.time;
            float sinceLast = Mathf.Clamp(now - _lastThink, 0f, 0.5f);
            _lastThink = now;
            Vector3 self = _brain.transform.position;
            Vector3 position = _brain.Senses.HuntPoint(target, self);
            float distance = Mathf.Sqrt(FlatMath.SqrDistance(self, position));

            // Lost sight of the player: it runs to where it last saw them (where they were heading), and searches from there.
            if (!_brain.Senses.SeesPlayer)
            {
                _brain.Combat.Engaged = false;
                _circling = false;
                if (distance <= LostTrackDistance)
                {
                    _brain.Senses.LoseTrack();
                    return TaskStatus.Failure;
                }
                SetPace(Pace.Chase);
                MoveTowards(position, melee, distance);
                return TaskStatus.Running;
            }
            float engage = _brain.Combat.Engaged ? melee.EngageRadius * Slack : melee.EngageRadius;
            _brain.Combat.Engaged = distance <= engage;
            // A stagger halted the walk: set off again.
            if (_brain.Interruptions != _interruptions)
            {
                _interruptions = _brain.Interruptions;
                _moving = false;
                _circling = false;
            }

            // Hit and run: back off to the far edge of its band before it comes again. A long way off it turns its back and
            // runs, then turns to face the target again; a short one it steps back facing it.
            if (now < _brain.Combat.RetreatUntil)
            {
                SetPace(Pace.Chase);
                float away = _brain.Combat.RetreatDistance > 0f ? _brain.Combat.RetreatDistance : melee.CircleBand.y > 0f ? melee.CircleBand.y : melee.HoldDistance + 2f;
                if (!Mathf.Approximately(_retreatFor, _brain.Combat.RetreatUntil))
                {
                    _retreatFor = _brain.Combat.RetreatUntil;
                    _turnAway = away - distance > TurnAwayDistance;
                }
                if (distance < away)
                    MoveAway(self, position, away, facing: !_turnAway);
                else
                    Legs.Face(position);
                return TaskStatus.Running;
            }

            // Never inside its personal space: pushed or slid too close, it steps back first, so it doesn't clip into the player.
            if (distance < melee.PersonalSpace)
            {
                MoveAway(self, position, melee.PersonalSpace + 0.3f);
                return TaskStatus.Running;
            }
            Unstick(now);

            // The player is up where it can't reach (a rock, a roof): a thrower keeps its throwing range and throws; the others
            // back off to cover and wait, and leave after OutOfReachGiveUp.
            if (OutOfReach(position, now, melee))
                return HoldOffReach(target, self, position, distance, melee, now);

            // Aimed at: a dodge, now and then (a chance per second, so it doesn't depend on the think rate).
            if (melee.DodgeChance > 0f && now >= _brain.Combat.NextDodgeAt && _brain.Combat.PendingAttack == null && _brain.Senses.IsAimedAt(melee.AimedAngle, AimRange)
                && _brain.NextRoll() < 1f - Mathf.Exp(-melee.DodgeChance * sinceLast))
            {
                int dodge = AttackChoice.Pick(melee.Attacks, _brain.Combat.AttackReadyTimes, now, distance, true, _brain.NextRoll(), _weights, _brain.Mods.Rank,
                    _brain.Combat.Context(target));
                _brain.Combat.NextDodgeAt = now + melee.DodgeCooldown;
                if (dodge >= 0)
                {
                    _brain.Combat.PendingAttack = melee.Attacks[dodge];
                    return TaskStatus.Success;
                }
            }

            // Pressing an exchange in close: it doesn't back out for an attack that needs more room (the long lunge).
            bool pressing = now < _brain.Combat.PressUntil && distance < melee.CircleBand.x;
            if (_brain.Combat.PendingAttack == null && now >= _brain.Combat.NextAttackTime)
            {
                int pick = AttackChoice.Pick(melee.Attacks, _brain.Combat.AttackReadyTimes, now, distance, false, _brain.NextRoll(), _weights, _brain.Mods.Rank,
                    _brain.Combat.Context(target));
                _brain.Combat.PendingAttack = pick >= 0 ? melee.Attacks[pick] : null;
            }
            if (pressing && _brain.Combat.PendingAttack is { } far && far.Range.x > distance)
            {
                _brain.Combat.PendingAttack = null;
                _brain.Combat.ReleaseToken();
            }
            EnemyAttack attack = _brain.Combat.PendingAttack;
            if (attack != null && attack.Kind != AttackKind.Maneuver && distance <= Mathf.Max(attack.Range.y + TokenLead, melee.CircleBand.y + 1f)
                && (_brain.Combat.HoldsToken || _brain.Combat.TryTakeToken(attack.Token)))
            {
                _circling = false;
                float rise = Mathf.Abs(position.y - self.y);
                // A throw needs a clear line: blocked, it keeps circling for one instead.
                bool clear = attack.Kind != AttackKind.Throw || _brain.Combat.ClearLineTo(target);
                // Coming in from a free side, it swings once it gets there, not on the way past the others. A blow can't reach
                // up or down a ledge; a throw can.
                bool onSide = !_hasSide || FlatMath.SqrDistance(self, _sideSpot) <= SpotTolerance * SpotTolerance;
                // A swoop comes down from the air for its blow: the height doesn't stop it.
                bool reachesUp = attack.Kind == AttackKind.Throw || attack.Kind == AttackKind.Cast || rise <= MeleeHit.MaxHeightDifference * Mathf.Max(1f, _brain.transform.lossyScale.y)
                    || (attack.AirMove != AirMove.None && _brain.Flight is { Flying: true });
                if (attack.InRange(distance) && reachesUp && clear && onSide)
                {
                    Legs.Halt();
                    Legs.Face(position);
                    return TaskStatus.Success;
                }
                // No line for a throw or a cast: a spot with one (a perch, high ground) in its range, else it circles for one.
                if (!clear && attack.Kind != AttackKind.Strike && TryShootSpot(target, attack, now, out Vector3 shootFrom))
                {
                    SetPace(Pace.Chase);
                    if (FlatMath.SqrDistance(self, shootFrom) > SpotTolerance * SpotTolerance)
                        MoveTowards(shootFrom, melee, distance);
                    else
                        Legs.Face(position);
                    return TaskStatus.Running;
                }
                if (!clear && melee.CircleBand.y > 0f)
                {
                    Circle(self, position, distance, melee, now);
                    return TaskStatus.Running;
                }
                SetPace(Pace.Chase);
                if (distance > attack.Range.y || !onSide)
                    MoveTowards(Surround(self, position, Mathf.Max(attack.Range.x + 0.3f, attack.Range.y * 0.85f), distance, melee, now), melee, distance);
                else
                    MoveAway(self, position, attack.Range.x + 0.5f);
                return TaskStatus.Running;
            }

            // Another holds the turn to swing: the exchange is over, it steps back to its circle instead of waiting in the
            // player's face.
            if (pressing && attack != null && !_brain.Combat.HoldsToken)
            {
                _brain.Combat.PressUntil = 0f;
                pressing = false;
            }

            // Pressing: guard up in close, following a step back, until its next swing is ready.
            if (pressing)
            {
                _circling = false;
                SetPace(Pace.Guarded);
                if (distance > melee.AttackRange)
                    MoveTowards(position, melee, distance);
                else
                {
                    Legs.Halt();
                    Legs.Face(position);
                }
                return TaskStatus.Running;
            }

            // No turn yet: circle in its band, or walk in behind its guard and wait at HoldDistance.
            if (melee.CircleBand.y > 0f)
                Circle(self, position, distance, melee, now);
            else if (distance > melee.HoldDistance * Slack)
            {
                // From afar it runs in; inside EngageRadius it walks behind its guard (until the guard is broken), and runs in
                // after a target that backs away faster than it walks.
                if (now >= _closingAt)
                {
                    _runIn |= _closingAt > 0f && distance > _closingFrom - ClosingGain;
                    _closingFrom = distance;
                    _closingAt = now + ClosingWindow;
                }
                SetPace(distance > melee.EngageRadius || _brain.Mods.GuardBroken || _runIn ? Pace.Chase : Pace.Guarded);
                MoveTowards(Surround(self, position, melee.HoldDistance, distance, melee, now), melee, distance);
            }
            else
            {
                _runIn = false;
                _closingAt = 0f;
                SetPace(Pace.Guarded);
                Wait(melee, position, _waiting);
            }
            return TaskStatus.Running;
        }

        // In its band: a move to a new spot round the target, then a pause facing it (the hesitation), and again. Outside the
        // band it walks back into it.
        void Circle(Vector3 self, Vector3 target, float distance, MeleeSettings melee, float now)
        {
            Vector2 band = melee.CircleBand;
            if (distance > band.y + 1f)
            {
                _circling = false;
                SetPace(Pace.Chase);
                MoveTowards(target, melee, distance);
                return;
            }
            if (distance < band.x - 0.5f)
            {
                _circling = false;
                SetPace(Pace.Circle);
                MoveAway(self, target, band.x);
                return;
            }
            SetPace(Pace.Circle);
            if (_circling && !Legs.Arrived)
            {
                Legs.KeepFacing(target);
                return;
            }
            if (_circling)
            {
                _circling = false;
                _pauseUntil = now + Mathf.Lerp(melee.Hesitation.x, melee.Hesitation.y, _brain.NextRoll());
            }
            if (now < _pauseUntil)
            {
                Legs.Halt();
                Legs.Face(target);
                return;
            }
            if (!TryCircleSpot(self, target, band, melee, out Vector3 spot))
            {
                // Nowhere to go round (a wall, a cliff): it holds and watches a little longer.
                _pauseUntil = now + melee.Hesitation.x;
                return;
            }
            Legs.MoveTo(spot, float.PositiveInfinity);
            Legs.KeepFacing(target);
            _circling = true;
            _moving = false;
            _stuckSince = now;
        }

        // A spot round the target in the band, on walkable ground, chosen from a few angles either way round. It must have the
        // target in sight (so it never circles behind a rock or a wall), unless it is under fire and takes cover
        // (CoverWhenShot): then a spot the player can't see scores best. Otherwise spots out of the player's view (their
        // sides and back) and away from other enemies score better (FlankPreference), so a pair splits and one flanks.
        // Whether the player has been up out of its reach (no navmesh under them within ReachAcross, or far above it) for
        // OutOfReachDelay; a short hop doesn't count.
        bool OutOfReach(Vector3 position, float now, MeleeSettings melee)
        {
            _reachCheckedAt = now;
            bool reachable = Legs.CanReach(position, ReachAcross, out Vector3 onMesh) && position.y - onMesh.y <= ReachUp;
            if (reachable)
            {
                _outOfReachSince = -1f;
                _backingOff = false;
                return false;
            }
            if (_outOfReachSince < 0f)
                _outOfReachSince = now;
            return now - _outOfReachSince >= melee.OutOfReachDelay;
        }

        TaskStatus HoldOffReach(ITargetable target, Vector3 self, Vector3 position, float distance, MeleeSettings melee, float now)
        {
            _circling = false;
            int throwIndex = -1;
            for (int i = 0; i < melee.Attacks.Count && throwIndex < 0; i++)
                if (melee.Attacks[i].Kind == AttackKind.Throw)
                    throwIndex = i;
            if (_brain.Combat.PendingAttack != null && (throwIndex < 0 || _brain.Combat.PendingAttack != melee.Attacks[throwIndex]))
            {
                _brain.Combat.PendingAttack = null;
                _brain.Combat.ReleaseToken();
            }

            if (throwIndex >= 0)
            {
                EnemyAttack toss = melee.Attacks[throwIndex];
                if (_brain.Combat.PendingAttack == null && _brain.Combat.AttackReady(throwIndex) && now >= _brain.Combat.NextAttackTime)
                    _brain.Combat.PendingAttack = toss;
                if (_brain.Combat.PendingAttack == toss && toss.InRange(distance) && _brain.Combat.ClearLineTo(target)
                    && (_brain.Combat.HoldsToken || _brain.Combat.TryTakeToken(toss.Token)))
                {
                    Legs.Halt();
                    Legs.Face(position);
                    return TaskStatus.Success;
                }
                SetPace(Pace.Circle);
                float keep = Mathf.Lerp(toss.Range.x, toss.Range.y, 0.35f);
                if (distance < toss.Range.x)
                    MoveAway(self, position, keep);
                else if (distance > toss.Range.y)
                    MoveTowards(position + (self - position).normalized * keep, melee, distance);
                else if (!_brain.Combat.ClearLineTo(target) && melee.CircleBand.y > 0f)
                    Circle(self, position, distance, melee, now);
                else
                {
                    Legs.Halt();
                    Legs.Face(position);
                }
                return TaskStatus.Running;
            }

            if (melee.OutOfReachGiveUp > 0f && now - _outOfReachSince >= melee.OutOfReachDelay + melee.OutOfReachGiveUp)
            {
                _brain.Senses.GiveUpOn(melee.OutOfReachIgnore);
                return TaskStatus.Failure;
            }
            if (!_backingOff)
            {
                _backingOff = true;
                _backOffSpot = BackOffSpot(self, position, melee);
                SetPace(Pace.Circle);
                Legs.StopFacing();
                Legs.MoveTo(_backOffSpot, float.PositiveInfinity);
                _moving = false;
            }
            if (Legs.Arrived || FlatMath.SqrDistance(self, _backOffSpot) < SpotTolerance * SpotTolerance)
                Legs.Face(position);
            return TaskStatus.Running;
        }

        // A spot OutOfReachBackOff from the player, on its own side, where the player can't see it if one is found.
        Vector3 BackOffSpot(Vector3 self, Vector3 target, MeleeSettings melee)
        {
            Vector3 from = self - target;
            float angle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            Vector3 fallback = self;
            bool hasFallback = false;
            for (int i = 0; i < BackOffTries; i++)
            {
                float turn = (i / 2 + (i % 2)) * 25f * (i % 2 == 0 ? 1f : -1f);
                float radius = Mathf.Lerp(melee.OutOfReachBackOff.x, melee.OutOfReachBackOff.y, _brain.NextRoll());
                if (!Legs.OnGround(CrowdSpread.RingPoint(target, angle + turn, radius), SpotTolerance, out Vector3 onGround))
                    continue;
                bool seen = EnemySight.IsClear(target + Vector3.up * EnemySight.TargetHeight, onGround + Vector3.up * EnemySight.EyeHeight,
                    _brain.Definition.SightBlockers, _brain.Target.Transform, _brain.transform);
                if (!seen)
                    return onGround;
                if (!hasFallback)
                {
                    fallback = onGround;
                    hasFallback = true;
                }
            }
            return fallback;
        }

        // Where to come in from, inside EngageRadius: straight at `target`, unless another enemy already stands near where it
        // would arrive (`reach` out on its own side); then the least crowded spot round the target nearest its own side.
        Vector3 Surround(Vector3 self, Vector3 target, float reach, float distance, MeleeSettings melee, float now)
        {
            if (distance > melee.EngageRadius)
            {
                _hasSide = false;
                return target;
            }
            Vector3 from = self - target;
            float own = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            if (_hasSide && now < _sideUntil)
                return _sideSpot = CrowdSpread.RingPoint(target, _sideAngle, reach);
            _sideUntil = now + SideKeep;
            if (_brain.Combat.Crowding(CrowdSpread.RingPoint(target, own, reach), SurroundCrowd) <= 0.2f)
            {
                _hasSide = false;
                return target;
            }
            float best = float.PositiveInfinity;
            _sideAngle = own;
            for (int i = 1; i <= 6; i++)
            {
                float angle = own + (i + 1) / 2 * 40f * (i % 2 == 0 ? 1f : -1f);
                Vector3 spot = CrowdSpread.RingPoint(target, angle, reach);
                if (!Legs.OnGround(spot, SpotTolerance, out _))
                    continue;
                float score = _brain.Combat.Crowding(spot, SurroundCrowd) + Mathf.Abs(Mathf.DeltaAngle(own, angle)) / 360f;
                if (score < best)
                {
                    best = score;
                    _sideAngle = angle;
                }
            }
            _hasSide = true;
            return _sideSpot = CrowdSpread.RingPoint(target, _sideAngle, reach);
        }

        bool TryCircleSpot(Vector3 self, Vector3 target, Vector2 band, MeleeSettings melee, out Vector3 spot)
        {
            Vector3 from = self - target;
            float angle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            // A pack's flanker keeps to its side and cares more about the player's blind side (EnemyPack.FlankSide).
            float packSide = _brain.Pack != null ? _brain.Pack.FlankSide(_brain) : 0f;
            float side = packSide != 0f ? packSide : _brain.NextRoll() < 0.5f ? -1f : 1f;
            float flank = melee.FlankPreference * (_brain.Role == PackRole.Flanker ? 2f : 1f);
            bool cover = melee.CoverWhenShot > 0f && _brain.Senses.UnderFire(melee.CoverWhenShot, melee.AimedAngle, AimRange);
            Vector3 view = _brain.Target.Transform.forward;
            view.y = 0f;
            float best = float.NegativeInfinity;
            spot = default;
            for (int i = 0; i < CircleTries; i++)
            {
                float step = melee.CircleStep * Mathf.Lerp(0.4f, 1f, _brain.NextRoll()) * (i % 2 == 0 ? side : -side);
                float radius = Mathf.Lerp(band.x, band.y, _brain.NextRoll());
                Vector3 candidate = CrowdSpread.RingPoint(target, angle + step, radius);
                if (!Legs.OnGround(candidate, SpotTolerance, out Vector3 onGround))
                    continue;
                Vector3 eye = onGround + Vector3.up * EnemySight.EyeHeight;
                bool seen = EnemySight.IsClear(eye, target + Vector3.up * EnemySight.TargetHeight, _brain.Definition.SightBlockers, _brain.transform, _brain.Target.Transform);
                if (!seen && !cover)
                    continue;
                Vector3 offset = onGround - target;
                offset.y = 0f;
                float outOfView = view.sqrMagnitude > 0.0001f && offset.sqrMagnitude > 0.0001f ? 0.5f - 0.5f * Vector3.Dot(view.normalized, offset.normalized) : 0.5f;
                float score = flank * (outOfView - _brain.Combat.Crowding(onGround, CrowdRadius)) + (cover && !seen ? 2f : 0f)
                              + 0.1f * _brain.NextRoll();
                if (score <= best)
                    continue;
                best = score;
                spot = onGround;
            }
            return best > float.NegativeInfinity;
        }

        // A spot to throw or cast `attack` from (SpotQuery, SpotPurpose.Shoot, the attack's range), kept for a few seconds; a
        // marked perch (EnemySpot) is claimed while it holds it.
        bool TryShootSpot(ITargetable target, EnemyAttack attack, float now, out Vector3 spot)
        {
            spot = _shootSpot;
            if (now < _shootSpotUntil)
                return _hasShootSpot;
            SpotQuery query = _brain.SpotQuery;
            SpotWeights weights = _brain.SpotWeights;
            if (query == null || weights == null)
                return false;
            if (!query.TryFind(_brain, target, SpotPurpose.Shoot, weights, out spot, out EnemySpot marked, attack.Range))
            {
                // Over this frame's query budget or nothing found: ask again shortly.
                _shootSpotUntil = now + 0.5f;
                return _hasShootSpot = false;
            }
            if (_claimed != null && _claimed != marked)
                _claimed.Release(_brain);
            _claimed = marked != null && marked.Claim(_brain) ? marked : null;
            _shootSpot = spot;
            _shootSpotUntil = now + ShootSpotKeep;
            return _hasShootSpot = true;
        }

        // Walking but not getting anywhere (pressed against something, a dead end) for StuckTime: it gives up that move and
        // picks a new one at the next think.
        void Unstick(float now)
        {
            bool trying = (_moving || _circling) && !Legs.Arrived;
            if (!trying || Legs.Velocity.sqrMagnitude > StuckSpeed * StuckSpeed)
            {
                _stuckSince = now;
                return;
            }
            if (now - _stuckSince < StuckTime)
                return;
            _stuckSince = now;
            _moving = false;
            _circling = false;
            _pauseUntil = 0f;
        }

        // Far out it zig-zags in (CrowdSpread.FlankPoint, switching sides every ZigTime), so it's no straight-line target; from
        // EngageRadius in it goes straight for the target.
        void MoveTowards(Vector3 target, MeleeSettings melee, float distance)
        {
            Legs.StopFacing();
            float now = Time.time;
            if (Juke(target, melee, distance, now))
                return;
            bool far = distance > melee.EngageRadius && melee.FlankAngle > 0f;
            if (far && now >= _zigAt)
            {
                _side = (_side >= 0f ? -1f : 1f) * Mathf.Lerp(0.5f, 1f, _brain.NextRoll());
                _zigAt = now + Mathf.Lerp(ZigTime.x, ZigTime.y, _brain.NextRoll());
                _moving = false;
            }
            float repath = Mathf.Max(melee.RepathDistance, 0.1f * distance);
            if (!_moving || (target - _heading).sqrMagnitude > repath * repath || Legs.Arrived)
            {
                Vector3 aim = far ? CrowdSpread.FlankPoint(_brain.transform.position, target, _side, melee.FlankAngle, melee.FlankFadeDistance, melee.EngageRadius)
                    : target;
                Legs.MoveTo(aim, float.PositiveInfinity);
                _heading = target;
                _moving = true;
            }
        }

        // A ranked rusher under fire jukes in (user, 2026-12-12: item 95): legs of JukeTime run JukeAngle off the straight line,
        // cutting the other way each time (now and then the same way twice), aimed past the target so it never slows to arrive,
        // so steady aim from afar has to chase it. True while it jukes.
        bool Juke(Vector3 target, MeleeSettings melee, float distance, float now)
        {
            if (melee.JukeFromRank <= 0 || Mathf.Max(1, _brain.Mods.Rank) < melee.JukeFromRank || distance <= melee.JukeMinDistance)
                return false;
            if (now < _jukeUntil)
                return true;
            if (!_brain.Senses.UnderFire(0.6f, melee.AimedAngle, AimRange))
                return false;
            _jukeSide = _brain.NextRoll() < 0.8f ? -_jukeSide : _jukeSide;
            Vector3 leg = CrowdSpread.FlankPoint(_brain.transform.position, target, _jukeSide, melee.JukeAngle, 0f, melee.JukeMinDistance);
            Legs.MoveTo(leg, float.PositiveInfinity);
            _jukeUntil = now + Mathf.Lerp(melee.JukeTime.x, melee.JukeTime.y, _brain.NextRoll());
            _moving = false;
            return true;
        }

        // Backs off along the line from the target until `distance` away.
        void MoveAway(Vector3 self, Vector3 target, float distance, bool facing = true)
        {
            Vector3 away = self - target;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = -_brain.transform.forward;
            Legs.MoveTo(target + away.normalized * distance, float.PositiveInfinity);
            if (facing)
                Legs.KeepFacing(target);
            else
                Legs.StopFacing();
            _moving = false;
        }

        // The plain chase: fences, the farm, and kinds without an attack list.
        TaskStatus Chase(ITargetable target, MeleeSettings melee)
        {
            Vector3 position = target.PointFor(_brain.transform.position);
            float sqrDistance = FlatMath.SqrDistance(_brain.transform.position, position);

            float engage = _brain.Combat.Engaged ? melee.EngageRadius * Slack : melee.EngageRadius;
            _brain.Combat.Engaged = sqrDistance <= engage * engage;
            SetPace(_brain.Combat.Engaged ? Pace.Chase : Pace.Approach);

            float hold = _brain.Combat.HoldsSlot || _waiting ? melee.HoldDistance * Slack : melee.HoldDistance;
            bool waited = _waiting;
            _waiting = false;
            if (sqrDistance <= hold * hold)
            {
                if (!_brain.Combat.TryHoldSlot())
                {
                    Wait(melee, position, waited);
                    return TaskStatus.Running;
                }
            }
            else
                _brain.Combat.ReleaseSlot();

            float rise = Mathf.Abs(position.y - _brain.transform.position.y);
            if (sqrDistance <= melee.AttackRange * melee.AttackRange && rise <= MeleeHit.MaxHeightDifference && _brain.Combat.HoldsSlot)
                return TaskStatus.Success;
            float repath = Mathf.Max(melee.RepathDistance, 0.1f * Mathf.Sqrt(sqrDistance));
            bool reaim = _reaimInside > 0f && (sqrDistance < _reaimInside || Legs.Arrived);
            // A stagger halted the walk: set off again.
            bool interrupted = _brain.Interruptions != _interruptions;
            if (!_moving || reaim || interrupted || (position - _heading).sqrMagnitude > repath * repath)
            {
                Vector3 aim = CrowdSpread.FlankPoint(_brain.transform.position, position, _side, melee.FlankAngle,
                    melee.FlankFadeDistance, melee.EngageRadius);
                Legs.MoveTo(aim, float.PositiveInfinity);
                _heading = position;
                // The aim sits beside the target, so it must be renewed on the way in or the chase would stop there.
                _reaimInside = aim != position ? sqrDistance * FlankReaim : 0f;
                _interruptions = _brain.Interruptions;
                _moving = true;
            }
            return TaskStatus.Running;
        }

        // No slot: stands on its own spot round the target (a new angle when it starts waiting and every HoldShuffleTime),
        // walking to it when the target moved it, else facing the target.
        void Wait(MeleeSettings melee, Vector3 target, bool waited)
        {
            _waiting = true;
            _moving = false;
            if (!waited || (melee.HoldShuffleTime > 0f && Time.time >= _nextShuffle))
            {
                _angle = Random.Range(0f, 360f);
                _nextShuffle = Time.time + melee.HoldShuffleTime;
                _spot = Vector3.positiveInfinity;
            }
            Vector3 spot = CrowdSpread.RingPoint(target, _angle, melee.HoldDistance);
            if (FlatMath.SqrDistance(spot, _spot) > SpotDrift * SpotDrift)
            {
                _spot = spot;
                Legs.MoveTo(spot, float.PositiveInfinity);
            }
            else if (Legs.Arrived)
                Legs.Face(target);
        }

        void SetPace(Pace pace)
        {
            if (pace == _pace)
                return;
            _pace = pace;
            ApplyPace();
        }

        void ApplyPace()
        {
            MeleeSettings melee = _brain.Definition.Melee;
            _brain.Stats.RemoveModifiers(this);
            float multiplier = _pace switch
            {
                Pace.Chase => melee.ChaseSpeedMultiplier,
                Pace.Circle => melee.CircleSpeedMultiplier,
                Pace.Guarded => melee.GuardedApproachMultiplier,
                _ => melee.ApproachSpeedMultiplier,
            };
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this, multiply: multiplier));
        }
    }
}
