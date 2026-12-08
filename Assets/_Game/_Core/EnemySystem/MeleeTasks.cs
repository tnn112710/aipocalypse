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

    // Runs at the target (approach pace far away, sprint and fighting stance inside EngageRadius) until within attack range.
    // From afar it comes in from its own side (CrowdSpread.FlankPoint), straightening as it closes. Without a free attack
    // slot it waits at HoldDistance on its own spot round the target (CrowdSpread.RingPoint, picked again every
    // HoldShuffleTime), facing the target, so a crowd surrounds instead of queueing.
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

        EnemyBrain _brain;
        EnemyMover _mover;
        Vector3 _heading;
        Vector3 _spot;
        float _side;
        float _angle;
        float _nextShuffle;
        float _reaimInside;
        int _interruptions;
        bool _moving;
        bool _sprinting;
        bool _waiting;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart()
        {
            _moving = false;
            _waiting = false;
            _side = Random.Range(-1f, 1f);
            _sprinting = _brain.Engaged;
            ApplyPace();
        }

        public override TaskStatus OnUpdate()
        {
            ITargetable target = _brain.Target;
            if (target == null)
                return TaskStatus.Failure;
            MeleeSettings melee = _brain.Definition.Melee;
            Vector3 position = target.PointFor(_brain.transform.position);
            float sqrDistance = FlatMath.SqrDistance(_brain.transform.position, position);

            float engage = _brain.Engaged ? melee.EngageRadius * Slack : melee.EngageRadius;
            _brain.Engaged = sqrDistance <= engage * engage;
            if (_brain.Engaged != _sprinting)
            {
                _sprinting = _brain.Engaged;
                ApplyPace();
            }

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

        public override void OnEnd()
        {
            _mover.Halt();
            _brain.Stats.RemoveModifiers(this);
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

        void ApplyPace()
        {
            MeleeSettings melee = _brain.Definition.Melee;
            _brain.Stats.RemoveModifiers(this);
            _brain.Stats.AddModifier(new EnemyStatModifier(EnemyStat.MoveSpeed, this,
                multiply: _sprinting ? melee.ChaseSpeedMultiplier : melee.ApproachSpeedMultiplier));
        }
    }

    // Faces the target and swings once (after the cooldown since the last swing); a swing always finishes. First the warning
    // (MeleeSettings.WindUp): feet planted, eyes flared, a growl, the draw-back slowed down while it keeps turning to the
    // target; then the swing commits to its facing and the blow lands if the target is still within HitReach and HitArc.
    // Succeeds after the swing, or straight away when the target stepped out of range, the slot was lost or it was staggered
    // (the swing is cancelled), so the hunt chases again.
    [Category("Aipocalypse/Melee")]
    public sealed class MeleeAttack : ActionNode
    {
        // Slack on the attack range before a waiting enemy gives up and chases again.
        const float RangeSlack = 1.2f;

        EnemyBrain _brain;
        EnemyMover _mover;
        ITargetable _swingTarget;
        int _interruptions;
        float _swingEnd;
        float _hitAt;
        float _windUpEnd;
        bool _struck;
        bool _warning;

        public override void OnAwake()
        {
            _brain = GetComponent<EnemyBrain>();
            _mover = GetComponent<EnemyMover>();
        }

        public override void OnStart()
        {
            _swingEnd = 0f;
            _windUpEnd = 0f;
            _interruptions = _brain.Interruptions;
            _struck = false;
        }

        public override TaskStatus OnUpdate()
        {
            ITargetable target = _brain.Target;
            if (target == null)
                return TaskStatus.Failure;
            MeleeSettings melee = _brain.Definition.Melee;
            // Staggered (mid-swing or not): the swing is cancelled, back to the chase.
            if (_brain.Interruptions != _interruptions)
                return TaskStatus.Success;
            Vector3 position = target.PointFor(_brain.transform.position);
            // It tracks the target until the warning ends; the swing itself keeps its facing, so a sidestep can dodge it.
            if (_swingEnd <= 0f || _windUpEnd > 0f)
                _mover.Face(position);
            if (_windUpEnd > 0f && Time.time >= _windUpEnd)
                Commit();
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
            if (_brain.Animation != null)
                _brain.Animation.Attack(windUp > 0f ? clip / windUp : 1f);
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

        // The warning is over: the swing plays at full speed.
        void Commit()
        {
            _windUpEnd = 0f;
            EndWarning();
            if (_brain.Animation != null)
                _brain.Animation.SetAttackRate(1f);
            _brain.Voice.Swing(warned: true);
        }

        void EndWarning()
        {
            if (!_warning)
                return;
            _warning = false;
            _brain.Warn(false);
        }

        // Also on a stagger or an abort mid-warning: the eyes go back and the clip runs at full speed again.
        public override void OnEnd()
        {
            EndWarning();
            if (_windUpEnd > 0f && _brain.Animation != null)
                _brain.Animation.SetAttackRate(1f);
            _windUpEnd = 0f;
            _mover.Halt();
        }
    }
}
