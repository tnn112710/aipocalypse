using System.Collections.Generic;
using MB13.Aipocalypse.Core.Entities;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.BehaviorDesigner.Runtime.Tasks.Conditionals;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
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
        IEnemyLegs Legs => _brain.Legs;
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
                _attack = _brain.Combat.PendingAttack;
                if (_attack == null)
                    return TaskStatus.Success;
                if (_attack.Kind != AttackKind.Maneuver && !_brain.Combat.HoldsToken)
                {
                    _brain.Combat.PendingAttack = null;
                    return TaskStatus.Success;
                }
                Begin(target, now);
                return TaskStatus.Running;
            }

            if (_recoveryEnd > 0f && _swingEnd <= 0f)
                return now >= _recoveryEnd ? Finish(melee, now) : TaskStatus.Running;
            // It tracks the target until the warning ends; the attack itself keeps its facing, so a sidestep can dodge it.
            if (_windUpEnd > 0f || (_swingEnd <= 0f))
                Legs.Face(position);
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
                _brain.Combat.ReleaseToken();
                _brain.Combat.Committed = false;
                // A dodged charge: it stumbles past instead, open for longer (a stagger ends the task, so it's used first).
                if (_missed && _attack.MissStumble > 0f)
                {
                    float stumble = _attack.MissStumble;
                    Finish(melee, now);
                    _brain.Stagger(stumble);
                    return TaskStatus.Success;
                }
                _recoveryEnd = now + _attack.Recovery;
                Legs.Halt();
            }
            return TaskStatus.Running;
        }

        // The blow just made flows into its FollowUp (its rank's chance, the target still near enough): the blow counts as used.
        bool TryFollowUp(ITargetable target, MeleeSettings melee, Vector3 position, float now)
        {
            if (_chain >= MaxChain - 1 || string.IsNullOrEmpty(_attack.FollowUp) || target.IsDead || !ReferenceEquals(target, _swingTarget))
                return false;
            float chance = _attack.FollowUpChanceAt(_brain.Mods.Rank);
            if (chance <= 0f || _brain.NextRoll() >= chance)
                return false;
            EnemyAttack next = null;
            foreach (EnemyAttack attack in melee.Attacks)
                if (attack.Name == _attack.FollowUp)
                {
                    next = attack;
                    break;
                }
            if (next == null || !next.UsedAt(_brain.Mods.Rank)
                || Mathf.Sqrt(FlatMath.SqrDistance(_brain.transform.position, position)) > next.Range.y + FollowUpSlack)
                return false;
            int index = melee.Attacks.IndexOf(_attack);
            if (index >= 0)
                _brain.Combat.UsedAttack(index, _attack.Cooldown);
            _chain++;
            _swingEnd = 0f;
            _brain.Combat.Committed = false;
            _attack = next;
            _brain.Combat.PendingAttack = next;
            Begin(target, now);
            return true;
        }

        void Begin(ITargetable target, float now)
        {
            EnemyAttack attack = _attack;
            _swingTarget = target;
            _struck = attack.Kind == AttackKind.Maneuver;
            float rate = _brain.Combat.FightRate;
            _brain.Combat.Began(attack);
            if (attack.Kind == AttackKind.Maneuver)
            {
                // A hop back and to a side, the clip at full speed; no warning, no blow.
                _windUpEnd = 0f;
                _swingEnd = now + attack.Duration;
                _brain.Animation?.Attack(attack.Clip, 1f);
                Vector3 hop = -_brain.transform.forward * attack.Back + _brain.transform.right * (attack.Side * (_brain.NextRoll() < 0.5f ? -1f : 1f));
                float hopTime = Mathf.Max(0.1f, attack.Duration * HopShare);
                _brain.Combat.Lunge(hop / hopTime, hopTime);
                return;
            }
            float windUp = attack.WindUp / rate;
            float clip = Mathf.Min(attack.WindUpClip, attack.HitTime);
            float start = now + windUp;
            _swingEnd = start + attack.Duration - clip;
            _hitAt = start + attack.HitTime - clip;
            _brain.Combat.Committed = !attack.Interruptible || _brain.Mods.HoldsWindUp;
            _brain.Animation?.Attack(attack.Clip, windUp > 0f ? clip / windUp : 1f);
            _brain.Combat.MarkGround(attack, target.PointFor(_brain.transform.position), _hitAt - now);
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
            // In the air, a swoop hovers through its warning (the tell), then dives at the target to arrive for the blow and
            // climbs back after it (EnemyAttack.AirMove).
            if (_attack.AirMove == AirMove.Swoop && _brain.Flight is { Flying: true } flight && _swingTarget != null)
            {
                Vector3 at = _swingTarget.PointFor(_brain.transform.position) + Vector3.up * 0.8f;
                flight.Swoop(at, _hitAt, _hitAt + 0.35f);
                return;
            }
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
                _brain.Combat.Lunge(_brain.transform.forward * (lunge / travel), travel);
        }

        void Land(ITargetable target, Vector3 position)
        {
            if (_attack.Hazard != null)
                _brain.Combat.LeaveHazard(_attack.Hazard, _brain.transform.position);
            _brain.Combat.ApplyEffects(_attack, target, position);
            // A dive that ends on the ground (EnemyAttack.AirMove): it lands where it struck.
            if (_attack.AirMove == AirMove.DiveLand && _brain.Flight is { Flying: true } flight)
                flight.Land(position);
            if (_attack.Kind == AttackKind.Strike)
            {
                if (MeleeHit.Lands(_brain.transform.position, _brain.transform.forward, position, _attack.Reach, _attack.Arc, _brain.transform.lossyScale.y)
                    && _brain.Combat.ClearLineTo(target))
                    _brain.Combat.Strike(target, _attack.DamageScale, _attack.Push);
                else
                    _missed = true;
                return;
            }
            RangedSettings ranged = _attack.Throw;
            if (_attack.Kind != AttackKind.Throw || ranged == null || ranged.Projectile == null)
                return;
            _brain.Animation?.ShowHeldProjectile(false);
            Vector3 from = _brain.Combat.LaunchPoint;
            // A leading shot aims where the target is heading (RangedAim takes a RangedSettings.Lead share of its seen speed).
            Vector3 velocity = _attack.Leads ? _brain.Senses.SeenVelocity : Vector3.zero;
            if (!RangedAim.TryPlan(ranged, from, position + Vector3.up * ranged.AimHeight, velocity, _brain.transform, target.Transform, out RangedThrow plan))
                return;
            Vector3 landing = plan.AimPoint;
            landing.y = position.y;
            // A volley fans its shots round the aim, level.
            int shots = Mathf.Max(1, _attack.Shots);
            for (int i = 0; i < shots; i++)
            {
                float angle = (i - (shots - 1) * 0.5f) * _attack.ShotFan;
                _brain.Combat.Throw(new ProjectileShot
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
                _brain.Combat.UsedAttack(index, _attack.Cooldown);
            if (_attack.Kind != AttackKind.Maneuver)
            {
                _brain.Combat.NextAttackTime = now + melee.AttackCooldown / Mathf.Max(0.1f, _brain.Combat.FightRate);
                // The first swing of an exchange opens it; later ones don't stretch it, so it breaks off in the end.
                if (melee.PressTime > 0f && now >= _brain.Combat.PressUntil)
                    _brain.Combat.PressUntil = now + melee.PressTime;
            }
            if (_attack.Retreat)
            {
                _brain.Combat.RetreatUntil = now + melee.RetreatTime;
                _brain.Combat.RetreatDistance = 0f;
            }
            _brain.Combat.PendingAttack = null;
            _attack = null;
            return TaskStatus.Success;
        }

        // The plain swing (fences, the farm, kinds without an attack list): the warning, then the blow at HitTime.
        TaskStatus Swing(ITargetable target, MeleeSettings melee)
        {
            Vector3 position = target.PointFor(_brain.transform.position);
            if (_swingEnd <= 0f || _windUpEnd > 0f)
                Legs.Face(position);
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
                        _brain.Combat.Strike(target);
                }
                return Time.time >= _swingEnd ? TaskStatus.Success : TaskStatus.Running;
            }

            float reach = melee.AttackRange * RangeSlack;
            if (FlatMath.SqrDistance(_brain.transform.position, position) > reach * reach || !_brain.Combat.HoldsSlot)
                return TaskStatus.Success;
            // Its objective (the farm) isn't hit: it stands there until ChooseTarget drops it or the player turns up.
            if (target.Kind == TargetKind.Farm)
                return TaskStatus.Running;
            if (Time.time < _brain.Combat.NextAttackTime)
                return TaskStatus.Running;
            _swingTarget = target;
            float windUp = melee.WindUp;
            float clip = Mathf.Min(melee.WindUpClip, melee.HitTime);
            float start = Time.time + windUp;
            _swingEnd = start + melee.AttackDuration - clip;
            _hitAt = start + melee.HitTime - clip;
            _brain.Combat.NextAttackTime = _swingEnd + melee.AttackCooldown;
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
                _brain.Combat.Ended(_attack);
                if (_attack.Kind == AttackKind.Throw)
                    _brain.Animation?.HoldProjectileAfterThrow();
                _brain.Body?.StopLunge();
                _brain.Combat.ReleaseToken();
                _brain.Combat.PendingAttack = null;
            }
            _brain.Combat.Committed = false;
            _windUpEnd = 0f;
            _swingEnd = 0f;
            _attack = null;
            Legs.Halt();
        }
    }
}
