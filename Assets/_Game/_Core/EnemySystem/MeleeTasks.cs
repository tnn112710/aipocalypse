using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Tasks of the shared Melee subtree. Tuning comes from the enemy's definition (EnemyDefinition.Melee); the hunted target
    // is EnemyBrain.Target.
    [Category("Aipocalypse/Melee")]
    public sealed class ChooseTarget : ConditionalNode
    {
        EnemyBrain _brain;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();

        // Also the abort check: re-run every think while the hunt or the wander below it runs.
        public override TaskStatus OnUpdate() => _brain.ChooseTarget() != null ? TaskStatus.Success : TaskStatus.Failure;
    }

    // What it last hunted died (EnemyBrain.TargetDefeated).
    [Category("Aipocalypse/Melee")]
    public sealed class TargetDefeated : ConditionalNode
    {
        EnemyBrain _brain;

        public override void OnAwake() => _brain = GetComponent<EnemyBrain>();
        public override TaskStatus OnUpdate() => _brain.TargetDefeated ? TaskStatus.Success : TaskStatus.Failure;
    }

    // Stands where it is and celebrates (a random dance, repeated) until something aborts it (a new target).
    [Category("Aipocalypse/Melee")]
    public sealed class Celebrate : ActionNode
    {
        EnemyBrain _brain;
        EnemyMover _mover;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart()
        {
            _mover.Halt();
            if (_brain.Animation != null)
                _brain.Animation.Celebrate(true);
        }

        public override TaskStatus OnUpdate() => TaskStatus.Running;

        public override void OnEnd()
        {
            if (_brain.Animation != null)
                _brain.Animation.Celebrate(false);
        }
    }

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
        const float SideKeep = 1f;
        // Metres of a hit-and-run retreat beyond which it turns its back and runs instead of stepping back facing the target.
        const float TurnAwayDistance = 2.5f;
        // Metres from where it last saw the player at which, still not seeing them, it gives up the hunt and searches.
        const float LostTrackDistance = 1.5f;

        enum Pace { Approach, Chase, Circle, Guarded }

        readonly List<float> _weights = new();
        EnemyBrain _brain;
        EnemyMover _mover;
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
            _mover = GetComponent<EnemyMover>();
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
            _pace = _brain.Engaged ? Pace.Chase : Pace.Approach;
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
            _mover.Halt();
            _mover.StopFacing();
            _brain.Stats.RemoveModifiers(this);
        }

        TaskStatus Hunt(ITargetable target, MeleeSettings melee)
        {
            float now = Time.time;
            float sinceLast = Mathf.Clamp(now - _lastThink, 0f, 0.5f);
            _lastThink = now;
            Vector3 self = _brain.transform.position;
            Vector3 position = _brain.HuntPoint(target, self);
            float distance = Mathf.Sqrt(FlatMath.SqrDistance(self, position));

            // Lost sight of the player: it runs to where it last saw them (where they were heading), and searches from there.
            if (!_brain.SeesPlayer)
            {
                _brain.Engaged = false;
                _circling = false;
                if (distance <= LostTrackDistance)
                {
                    _brain.LoseTrack();
                    return TaskStatus.Failure;
                }
                SetPace(Pace.Chase);
                MoveTowards(position, melee, distance);
                return TaskStatus.Running;
            }
            float engage = _brain.Engaged ? melee.EngageRadius * Slack : melee.EngageRadius;
            _brain.Engaged = distance <= engage;
            // A stagger halted the walk: set off again.
            if (_brain.Interruptions != _interruptions)
            {
                _interruptions = _brain.Interruptions;
                _moving = false;
                _circling = false;
            }

            // Hit and run: back off to the far edge of its band before it comes again. A long way off it turns its back and
            // runs, then turns to face the target again; a short one it steps back facing it.
            if (now < _brain.RetreatUntil)
            {
                SetPace(Pace.Chase);
                float away = _brain.RetreatDistance > 0f ? _brain.RetreatDistance : melee.CircleBand.y > 0f ? melee.CircleBand.y : melee.HoldDistance + 2f;
                if (!Mathf.Approximately(_retreatFor, _brain.RetreatUntil))
                {
                    _retreatFor = _brain.RetreatUntil;
                    _turnAway = away - distance > TurnAwayDistance;
                }
                if (distance < away)
                    MoveAway(self, position, away, facing: !_turnAway);
                else
                    _mover.Face(position);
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
            if (melee.DodgeChance > 0f && now >= _brain.NextDodgeAt && _brain.PendingAttack == null && _brain.IsAimedAt(melee.AimedAngle, AimRange)
                && _brain.NextRoll() < 1f - Mathf.Exp(-melee.DodgeChance * sinceLast))
            {
                int dodge = AttackChoice.Pick(melee.Attacks, _brain.AttackReadyTimes, now, distance, true, _brain.NextRoll(), _weights, _brain.Rank);
                _brain.NextDodgeAt = now + melee.DodgeCooldown;
                if (dodge >= 0)
                {
                    _brain.PendingAttack = melee.Attacks[dodge];
                    return TaskStatus.Success;
                }
            }

            // Pressing an exchange in close: it doesn't back out for an attack that needs more room (the long lunge).
            bool pressing = now < _brain.PressUntil && distance < melee.CircleBand.x;
            if (_brain.PendingAttack == null && now >= _brain.NextAttackTime)
            {
                int pick = AttackChoice.Pick(melee.Attacks, _brain.AttackReadyTimes, now, distance, false, _brain.NextRoll(), _weights, _brain.Rank);
                _brain.PendingAttack = pick >= 0 ? melee.Attacks[pick] : null;
            }
            if (pressing && _brain.PendingAttack is { } far && far.Range.x > distance)
            {
                _brain.PendingAttack = null;
                _brain.ReleaseToken();
            }
            EnemyAttack attack = _brain.PendingAttack;
            if (attack != null && attack.Kind != AttackKind.Maneuver && distance <= Mathf.Max(attack.Range.y + TokenLead, melee.CircleBand.y + 1f)
                && (_brain.HoldsToken || _brain.TryTakeToken(attack.Token)))
            {
                _circling = false;
                float rise = Mathf.Abs(position.y - self.y);
                // A throw needs a clear line: blocked, it keeps circling for one instead.
                bool clear = attack.Kind != AttackKind.Throw || _brain.ClearLineTo(target);
                // Coming in from a free side, it swings once it gets there, not on the way past the others. A blow can't reach
                // up or down a ledge; a throw can.
                bool onSide = !_hasSide || FlatMath.SqrDistance(self, _sideSpot) <= SpotTolerance * SpotTolerance;
                if (attack.InRange(distance) && (attack.Kind == AttackKind.Throw || rise <= MeleeHit.MaxHeightDifference) && clear && onSide)
                {
                    _mover.Halt();
                    _mover.Face(position);
                    return TaskStatus.Success;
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
            if (pressing && attack != null && !_brain.HoldsToken)
            {
                _brain.PressUntil = 0f;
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
                    _mover.Halt();
                    _mover.Face(position);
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
                SetPace(distance > melee.EngageRadius || _brain.GuardBroken || _runIn ? Pace.Chase : Pace.Guarded);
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
            if (_circling && !_mover.Arrived)
            {
                _mover.KeepFacing(target);
                return;
            }
            if (_circling)
            {
                _circling = false;
                _pauseUntil = now + Mathf.Lerp(melee.Hesitation.x, melee.Hesitation.y, _brain.NextRoll());
            }
            if (now < _pauseUntil)
            {
                _mover.Halt();
                _mover.Face(target);
                return;
            }
            if (!TryCircleSpot(self, target, band, melee, out Vector3 spot))
            {
                // Nowhere to go round (a wall, a cliff): it holds and watches a little longer.
                _pauseUntil = now + melee.Hesitation.x;
                return;
            }
            _mover.MoveTo(spot, float.PositiveInfinity);
            _mover.KeepFacing(target);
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
            bool reachable = _mover.CanReach(position, ReachAcross, out Vector3 onMesh) && position.y - onMesh.y <= ReachUp;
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
            if (_brain.PendingAttack != null && (throwIndex < 0 || _brain.PendingAttack != melee.Attacks[throwIndex]))
            {
                _brain.PendingAttack = null;
                _brain.ReleaseToken();
            }

            if (throwIndex >= 0)
            {
                EnemyAttack toss = melee.Attacks[throwIndex];
                if (_brain.PendingAttack == null && _brain.AttackReady(throwIndex) && now >= _brain.NextAttackTime)
                    _brain.PendingAttack = toss;
                if (_brain.PendingAttack == toss && toss.InRange(distance) && _brain.ClearLineTo(target)
                    && (_brain.HoldsToken || _brain.TryTakeToken(toss.Token)))
                {
                    _mover.Halt();
                    _mover.Face(position);
                    return TaskStatus.Success;
                }
                SetPace(Pace.Circle);
                float keep = Mathf.Lerp(toss.Range.x, toss.Range.y, 0.35f);
                if (distance < toss.Range.x)
                    MoveAway(self, position, keep);
                else if (distance > toss.Range.y)
                    MoveTowards(position + (self - position).normalized * keep, melee, distance);
                else if (!_brain.ClearLineTo(target) && melee.CircleBand.y > 0f)
                    Circle(self, position, distance, melee, now);
                else
                {
                    _mover.Halt();
                    _mover.Face(position);
                }
                return TaskStatus.Running;
            }

            if (melee.OutOfReachGiveUp > 0f && now - _outOfReachSince >= melee.OutOfReachDelay + melee.OutOfReachGiveUp)
            {
                _brain.GiveUpOn(melee.OutOfReachIgnore);
                return TaskStatus.Failure;
            }
            if (!_backingOff)
            {
                _backingOff = true;
                _backOffSpot = BackOffSpot(self, position, melee);
                SetPace(Pace.Circle);
                _mover.StopFacing();
                _mover.MoveTo(_backOffSpot, float.PositiveInfinity);
                _moving = false;
            }
            if (_mover.Arrived || FlatMath.SqrDistance(self, _backOffSpot) < SpotTolerance * SpotTolerance)
                _mover.Face(position);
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
                if (!_mover.OnGround(CrowdSpread.RingPoint(target, angle + turn, radius), SpotTolerance, out Vector3 onGround))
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
            if (_brain.Crowding(CrowdSpread.RingPoint(target, own, reach), SurroundCrowd) <= 0.2f)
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
                if (!_mover.OnGround(spot, SpotTolerance, out _))
                    continue;
                float score = _brain.Crowding(spot, SurroundCrowd) + Mathf.Abs(Mathf.DeltaAngle(own, angle)) / 360f;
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
            float side = _brain.NextRoll() < 0.5f ? -1f : 1f;
            bool cover = melee.CoverWhenShot > 0f && _brain.UnderFire(melee.CoverWhenShot, melee.AimedAngle, AimRange);
            Vector3 view = _brain.Target.Transform.forward;
            view.y = 0f;
            float best = float.NegativeInfinity;
            spot = default;
            for (int i = 0; i < CircleTries; i++)
            {
                float step = melee.CircleStep * Mathf.Lerp(0.4f, 1f, _brain.NextRoll()) * (i % 2 == 0 ? side : -side);
                float radius = Mathf.Lerp(band.x, band.y, _brain.NextRoll());
                Vector3 candidate = CrowdSpread.RingPoint(target, angle + step, radius);
                if (!_mover.OnGround(candidate, SpotTolerance, out Vector3 onGround))
                    continue;
                Vector3 eye = onGround + Vector3.up * EnemySight.EyeHeight;
                bool seen = EnemySight.IsClear(eye, target + Vector3.up * EnemySight.TargetHeight, _brain.Definition.SightBlockers, _brain.transform, _brain.Target.Transform);
                if (!seen && !cover)
                    continue;
                Vector3 offset = onGround - target;
                offset.y = 0f;
                float outOfView = view.sqrMagnitude > 0.0001f && offset.sqrMagnitude > 0.0001f ? 0.5f - 0.5f * Vector3.Dot(view.normalized, offset.normalized) : 0.5f;
                float score = melee.FlankPreference * (outOfView - _brain.Crowding(onGround, CrowdRadius)) + (cover && !seen ? 2f : 0f)
                              + 0.1f * _brain.NextRoll();
                if (score <= best)
                    continue;
                best = score;
                spot = onGround;
            }
            return best > float.NegativeInfinity;
        }

        // Walking but not getting anywhere (pressed against something, a dead end) for StuckTime: it gives up that move and
        // picks a new one at the next think.
        void Unstick(float now)
        {
            bool trying = (_moving || _circling) && !_mover.Arrived;
            if (!trying || _mover.Velocity.sqrMagnitude > StuckSpeed * StuckSpeed)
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
            _mover.StopFacing();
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
            if (!_moving || (target - _heading).sqrMagnitude > repath * repath || _mover.Arrived)
            {
                Vector3 aim = far ? CrowdSpread.FlankPoint(_brain.transform.position, target, _side, melee.FlankAngle, melee.FlankFadeDistance, melee.EngageRadius)
                    : target;
                _mover.MoveTo(aim, float.PositiveInfinity);
                _heading = target;
                _moving = true;
            }
        }

        // A ranked rusher under fire jukes in (user, 2026-12-12: item 95): legs of JukeTime run JukeAngle off the straight line,
        // cutting the other way each time (now and then the same way twice), aimed past the target so it never slows to arrive,
        // so steady aim from afar has to chase it. True while it jukes.
        bool Juke(Vector3 target, MeleeSettings melee, float distance, float now)
        {
            if (melee.JukeFromRank <= 0 || Mathf.Max(1, _brain.Rank) < melee.JukeFromRank || distance <= melee.JukeMinDistance)
                return false;
            if (now < _jukeUntil)
                return true;
            if (!_brain.UnderFire(0.6f, melee.AimedAngle, AimRange))
                return false;
            _jukeSide = _brain.NextRoll() < 0.8f ? -_jukeSide : _jukeSide;
            Vector3 leg = CrowdSpread.FlankPoint(_brain.transform.position, target, _jukeSide, melee.JukeAngle, 0f, melee.JukeMinDistance);
            _mover.MoveTo(leg, float.PositiveInfinity);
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
            _mover.MoveTo(target + away.normalized * distance, float.PositiveInfinity);
            if (facing)
                _mover.KeepFacing(target);
            else
                _mover.StopFacing();
            _moving = false;
        }

        // The plain chase: fences, the farm, and kinds without an attack list.
        TaskStatus Chase(ITargetable target, MeleeSettings melee)
        {
            Vector3 position = target.PointFor(_brain.transform.position);
            float sqrDistance = FlatMath.SqrDistance(_brain.transform.position, position);

            float engage = _brain.Engaged ? melee.EngageRadius * Slack : melee.EngageRadius;
            _brain.Engaged = sqrDistance <= engage * engage;
            SetPace(_brain.Engaged ? Pace.Chase : Pace.Approach);

            float hold = _brain.HoldsSlot || _waiting ? melee.HoldDistance * Slack : melee.HoldDistance;
            bool waited = _waiting;
            _waiting = false;
            if (sqrDistance <= hold * hold)
            {
                if (!_brain.TryHoldSlot())
                {
                    Wait(melee, position, waited);
                    return TaskStatus.Running;
                }
            }
            else
                _brain.ReleaseSlot();

            float rise = Mathf.Abs(position.y - _brain.transform.position.y);
            if (sqrDistance <= melee.AttackRange * melee.AttackRange && rise <= MeleeHit.MaxHeightDifference && _brain.HoldsSlot)
                return TaskStatus.Success;
            float repath = Mathf.Max(melee.RepathDistance, 0.1f * Mathf.Sqrt(sqrDistance));
            bool reaim = _reaimInside > 0f && (sqrDistance < _reaimInside || _mover.Arrived);
            // A stagger halted the walk: set off again.
            bool interrupted = _brain.Interruptions != _interruptions;
            if (!_moving || reaim || interrupted || (position - _heading).sqrMagnitude > repath * repath)
            {
                Vector3 aim = CrowdSpread.FlankPoint(_brain.transform.position, position, _side, melee.FlankAngle,
                    melee.FlankFadeDistance, melee.EngageRadius);
                _mover.MoveTo(aim, float.PositiveInfinity);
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
                _mover.MoveTo(spot, float.PositiveInfinity);
            }
            else if (_mover.Arrived)
                _mover.Face(target);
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

    // Makes the attack ChaseTarget chose (EnemyBrain.PendingAttack), against the player: the warning (EnemyAttack.WindUp: feet
    // planted, eyes flared, a growl, the clip's draw-back slowed down while it keeps turning to the target), then it commits to
    // its facing, lunges if the attack covers ground, and at HitTime the blow lands if the target is still within Reach and Arc
    // (or the throw lets go, aimed afresh); its token goes back when the clip ends and it stands open for Recovery. A maneuver (a
    // dodge) is just the hop. Fences, the farm and kinds without attacks get the plain swing (MeleeSettings' Swing fields).
    // Succeeds after the attack, or at once when it was staggered (cancelled: no late blow) or lost its target or slot.
    [Category("Aipocalypse/Melee")]
    public sealed class MeleeAttack : ActionNode
    {
        // Slack on the attack range before a waiting enemy gives up and chases again.
        const float RangeSlack = 1.2f;
        // Share of a maneuver's clip its hop takes.
        const float HopShare = 0.6f;
        // Metres from the target a lunge stops at.
        const float LungeStop = 1.1f;
        // The most blows one combo chains (EnemyAttack.FollowUp), whatever the data says.
        const int MaxChain = 4;
        // Metres past a follow-up's range it still flows into it (the target stepped back during the blow).
        const float FollowUpSlack = 0.8f;

        EnemyBrain _brain;
        EnemyMover _mover;
        ITargetable _swingTarget;
        EnemyAttack _attack;
        int _interruptions;
        int _chain;
        float _swingEnd;
        float _hitAt;
        float _windUpEnd;
        float _recoveryEnd;
        bool _struck;
        // The blow just made didn't land (MissStumble).
        bool _missed;
        bool _warning;
        bool _started;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart()
        {
            _swingEnd = 0f;
            _windUpEnd = 0f;
            _recoveryEnd = 0f;
            _interruptions = _brain.Interruptions;
            _struck = false;
            _missed = false;
            _started = true;
            _attack = null;
            _chain = 0;
        }

        public override TaskStatus OnUpdate()
        {
            ITargetable target = _brain.Target;
            if (target == null)
                return TaskStatus.Failure;
            MeleeSettings melee = _brain.Definition.Melee;
            // Staggered (mid-swing or not): the attack is cancelled, back to the chase.
            if (_brain.Interruptions != _interruptions)
                return TaskStatus.Success;
            return target.Kind == TargetKind.Player && melee.Attacks.Count > 0 ? Perform(target, melee) : Swing(target, melee);
        }

        TaskStatus Perform(ITargetable target, MeleeSettings melee)
        {
            float now = Time.time;
            Vector3 position = target.PointFor(_brain.transform.position);
            if (_attack == null)
            {
                _attack = _brain.PendingAttack;
                if (_attack == null)
                    return TaskStatus.Success;
                if (_attack.Kind != AttackKind.Maneuver && !_brain.HoldsToken)
                {
                    _brain.PendingAttack = null;
                    return TaskStatus.Success;
                }
                Begin(target, now);
                return TaskStatus.Running;
            }

            if (_recoveryEnd > 0f && _swingEnd <= 0f)
                return now >= _recoveryEnd ? Finish(melee, now) : TaskStatus.Running;
            // It tracks the target until the warning ends; the attack itself keeps its facing, so a sidestep can dodge it.
            if (_windUpEnd > 0f || (_swingEnd <= 0f))
                _mover.Face(position);
            if (_windUpEnd > 0f && now >= _windUpEnd)
                Commit();
            if (!_struck && _swingEnd > 0f && now >= _hitAt)
            {
                _struck = true;
                if (ReferenceEquals(target, _swingTarget) && !target.IsDead)
                    Land(target, position);
            }
            if (_swingEnd > 0f && now >= _swingEnd)
            {
                // A combo's next blow follows at once, on the same token, with no recovery in between.
                if (TryFollowUp(target, melee, position, now))
                    return TaskStatus.Running;
                // The clip is over: its token goes back (the next attacker may start) and it stands open for its recovery.
                _swingEnd = 0f;
                _brain.ReleaseToken();
                _brain.Committed = false;
                // A dodged charge: it stumbles past instead, open for longer (a stagger ends the task, so it's used first).
                if (_missed && _attack.MissStumble > 0f)
                {
                    float stumble = _attack.MissStumble;
                    Finish(melee, now);
                    _brain.Stagger(stumble);
                    return TaskStatus.Success;
                }
                _recoveryEnd = now + _attack.Recovery;
                _mover.Halt();
            }
            return TaskStatus.Running;
        }

        // The blow just made flows into its FollowUp (its rank's chance, the target still near enough): the blow counts as used.
        bool TryFollowUp(ITargetable target, MeleeSettings melee, Vector3 position, float now)
        {
            if (_chain >= MaxChain - 1 || string.IsNullOrEmpty(_attack.FollowUp) || target.IsDead || !ReferenceEquals(target, _swingTarget))
                return false;
            float chance = _attack.FollowUpChanceAt(_brain.Rank);
            if (chance <= 0f || _brain.NextRoll() >= chance)
                return false;
            EnemyAttack next = null;
            foreach (EnemyAttack attack in melee.Attacks)
                if (attack.Name == _attack.FollowUp)
                {
                    next = attack;
                    break;
                }
            if (next == null || !next.UsedAt(_brain.Rank)
                || Mathf.Sqrt(FlatMath.SqrDistance(_brain.transform.position, position)) > next.Range.y + FollowUpSlack)
                return false;
            int index = melee.Attacks.IndexOf(_attack);
            if (index >= 0)
                _brain.UsedAttack(index, _attack.Cooldown);
            _chain++;
            _swingEnd = 0f;
            _brain.Committed = false;
            _attack = next;
            _brain.PendingAttack = next;
            Begin(target, now);
            return true;
        }

        void Begin(ITargetable target, float now)
        {
            EnemyAttack attack = _attack;
            _swingTarget = target;
            _struck = attack.Kind == AttackKind.Maneuver;
            float rate = _brain.FightRate;
            if (attack.Kind == AttackKind.Maneuver)
            {
                // A hop back and to a side, the clip at full speed; no warning, no blow.
                _windUpEnd = 0f;
                _swingEnd = now + attack.Duration;
                _brain.Animation?.Attack(attack.Clip, 1f);
                Vector3 hop = -_brain.transform.forward * attack.Back + _brain.transform.right * (attack.Side * (_brain.NextRoll() < 0.5f ? -1f : 1f));
                float hopTime = Mathf.Max(0.1f, attack.Duration * HopShare);
                _brain.Lunge(hop / hopTime, hopTime);
                return;
            }
            float windUp = attack.WindUp / rate;
            float clip = Mathf.Min(attack.WindUpClip, attack.HitTime);
            float start = now + windUp;
            _swingEnd = start + attack.Duration - clip;
            _hitAt = start + attack.HitTime - clip;
            _brain.Committed = !attack.Interruptible || _brain.HoldsWindUp;
            _brain.Animation?.Attack(attack.Clip, windUp > 0f ? clip / windUp : 1f);
            if (attack.Kind == AttackKind.Throw)
            {
                // The arrow nocked (or the spear in hand), and the draw heard (RangedSettings.WindUp: a bow drawn, a grunt).
                _brain.Animation?.ShowHeldProjectile(true);
                if (attack.Throw != null)
                    _brain.Voice.Play(attack.Throw.WindUp);
            }
            if (windUp > 0f)
            {
                _windUpEnd = start;
                _warning = true;
                _brain.Warn(true);
                _brain.Voice.Warn();
            }
            else
            {
                _brain.Voice.Swing();
                StartLunge();
            }
        }

        // The warning is over: the clip plays at full speed and a lunge carries it forward to the blow.
        void Commit()
        {
            _windUpEnd = 0f;
            EndWarning();
            _brain.Animation?.SetAttackRate(1f);
            _brain.Voice.Swing(warned: true);
            StartLunge();
        }

        // Carries it forward to the blow, never past arm's length of the target (it closed in during the warning).
        void StartLunge()
        {
            float travel = _attack.HitTime - Mathf.Min(_attack.WindUpClip, _attack.HitTime);
            if (_attack.Lunge <= 0f || travel <= 0.01f || _swingTarget == null)
                return;
            float room = Mathf.Sqrt(FlatMath.SqrDistance(_brain.transform.position, _swingTarget.PointFor(_brain.transform.position))) - LungeStop;
            float lunge = Mathf.Min(_attack.Lunge, room);
            if (lunge > 0.05f)
                _brain.Lunge(_brain.transform.forward * (lunge / travel), travel);
        }

        void Land(ITargetable target, Vector3 position)
        {
            if (_attack.Hazard != null)
                _brain.LeaveHazard(_attack.Hazard, _brain.transform.position);
            if (_attack.Kind == AttackKind.Strike)
            {
                if (MeleeHit.Lands(_brain.transform.position, _brain.transform.forward, position, _attack.Reach, _attack.Arc) && _brain.ClearLineTo(target))
                    _brain.Strike(target, _attack.DamageScale, _attack.Push);
                else
                    _missed = true;
                return;
            }
            RangedSettings ranged = _attack.Throw;
            if (_attack.Kind != AttackKind.Throw || ranged == null || ranged.Projectile == null)
                return;
            _brain.Animation?.ShowHeldProjectile(false);
            Vector3 from = _brain.LaunchPoint;
            // A leading shot aims where the target is heading (RangedAim takes a RangedSettings.Lead share of its seen speed).
            Vector3 velocity = _attack.Leads ? _brain.SeenVelocity : Vector3.zero;
            if (!RangedAim.TryPlan(ranged, from, position + Vector3.up * ranged.AimHeight, velocity, _brain.transform, target.Transform, out RangedThrow plan))
                return;
            Vector3 landing = plan.AimPoint;
            landing.y = position.y;
            // A volley fans its shots round the aim, level.
            int shots = Mathf.Max(1, _attack.Shots);
            for (int i = 0; i < shots; i++)
            {
                float angle = (i - (shots - 1) * 0.5f) * _attack.ShotFan;
                _brain.Throw(new ProjectileShot
                {
                    Definition = ranged.Projectile,
                    Origin = from,
                    Velocity = Quaternion.AngleAxis(angle, Vector3.up) * plan.Velocity,
                    Damage = _brain.Stats.Get(EnemyStat.AttackDamage) * _attack.DamageScale,
                    Source = _brain.gameObject,
                    Hurts = target.Kind,
                    Lobbed = plan.Lobbed,
                    LandingPoint = landing,
                });
            }
            _brain.Voice.Play(ranged.Launch);
        }

        TaskStatus Finish(MeleeSettings melee, float now)
        {
            int index = melee.Attacks.IndexOf(_attack);
            if (index >= 0)
                _brain.UsedAttack(index, _attack.Cooldown);
            if (_attack.Kind != AttackKind.Maneuver)
            {
                _brain.NextAttackTime = now + melee.AttackCooldown / Mathf.Max(0.1f, _brain.FightRate);
                // The first swing of an exchange opens it; later ones don't stretch it, so it breaks off in the end.
                if (melee.PressTime > 0f && now >= _brain.PressUntil)
                    _brain.PressUntil = now + melee.PressTime;
            }
            if (_attack.Retreat)
            {
                _brain.RetreatUntil = now + melee.RetreatTime;
                _brain.RetreatDistance = 0f;
            }
            _brain.PendingAttack = null;
            _attack = null;
            return TaskStatus.Success;
        }

        // The plain swing (fences, the farm, kinds without an attack list): the warning, then the blow at HitTime.
        TaskStatus Swing(ITargetable target, MeleeSettings melee)
        {
            Vector3 position = target.PointFor(_brain.transform.position);
            if (_swingEnd <= 0f || _windUpEnd > 0f)
                _mover.Face(position);
            if (_windUpEnd > 0f && Time.time >= _windUpEnd)
            {
                _windUpEnd = 0f;
                EndWarning();
                _brain.Animation?.SetAttackRate(1f);
                _brain.Voice.Swing(warned: true);
            }
            if (_swingEnd > 0f)
            {
                if (!_struck && Time.time >= _hitAt)
                {
                    _struck = true;
                    // Only the target the swing was aimed at: a new one may not have given this enemy a slot.
                    if (ReferenceEquals(target, _swingTarget) && !target.IsDead && MeleeHit.Lands(_brain.transform.position, _brain.transform.forward, position, melee.HitReach, melee.HitArc))
                        _brain.Strike(target);
                }
                return Time.time >= _swingEnd ? TaskStatus.Success : TaskStatus.Running;
            }

            float reach = melee.AttackRange * RangeSlack;
            if (FlatMath.SqrDistance(_brain.transform.position, position) > reach * reach || !_brain.HoldsSlot)
                return TaskStatus.Success;
            // Its objective (the farm) isn't hit: it stands there until ChooseTarget drops it or the player turns up.
            if (target.Kind == TargetKind.Farm)
                return TaskStatus.Running;
            if (Time.time < _brain.NextAttackTime)
                return TaskStatus.Running;
            _swingTarget = target;
            float windUp = melee.WindUp;
            float clip = Mathf.Min(melee.WindUpClip, melee.HitTime);
            float start = Time.time + windUp;
            _swingEnd = start + melee.AttackDuration - clip;
            _hitAt = start + melee.HitTime - clip;
            _brain.NextAttackTime = _swingEnd + melee.AttackCooldown;
            _brain.Animation?.Attack(windUp > 0f ? clip / windUp : 1f);
            if (windUp > 0f)
            {
                _windUpEnd = start;
                _warning = true;
                _brain.Warn(true);
                _brain.Voice.Warn();
            }
            else
                _brain.Voice.Swing();
            return TaskStatus.Running;
        }

        void EndWarning()
        {
            if (!_warning)
                return;
            _warning = false;
            _brain.Warn(false);
        }

        // Also on a stagger or an abort mid-attack: the eyes go back, the clip runs at full speed, the lunge stops, the token
        // goes back and the attack is dropped (it chooses again). OnEnd can run twice (BD's interrupted pass): guarded.
        public override void OnEnd()
        {
            if (!_started)
                return;
            _started = false;
            EndWarning();
            if ((_windUpEnd > 0f || _swingEnd > 0f) && _brain.Animation != null)
            {
                _brain.Animation.SetAttackRate(1f);
                if (_attack != null && Time.time < _swingEnd)
                    _brain.Animation.CancelAttack();
            }
            if (_attack != null)
            {
                if (_attack.Kind == AttackKind.Throw)
                    _brain.Animation?.HoldProjectileAfterThrow();
                _brain.Body?.StopLunge();
                _brain.ReleaseToken();
                _brain.PendingAttack = null;
            }
            _brain.Committed = false;
            _windUpEnd = 0f;
            _swingEnd = 0f;
            _attack = null;
            _mover.Halt();
        }
    }
}
