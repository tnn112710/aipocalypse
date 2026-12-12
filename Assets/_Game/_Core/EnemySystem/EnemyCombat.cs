using System.Collections.Generic;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's fight state (EnemyBrain.Combat): the attack it means to make, its cooldowns, its AttackDirector token and
    // attack slot, retreats and presses, and the blows, throws and hazards it deals. Plain C#, one per brain, reset each life.
    public sealed class EnemyCombat
    {
        // Metres a lunge stops short of its target's surface point.
        const float MinTargetGap = 0.9f;

        readonly EnemyBrain _brain;
        readonly AttackCooldowns _cooldowns = new();
        // This life's distance to throw from; 0 = not picked yet.
        float _standOff;
        bool _engaged;
        // Its summons' spawn requests (SummonEffect), to count how many are still alive.
        readonly SpawnHandle[] _summons = new SpawnHandle[4];
        int _nextSummon;

        public EnemyCombat(EnemyBrain brain) => _brain = brain;

        EnemyDefinition Definition => _brain.Definition;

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
        // Earliest Time.time of its next dodge.
        public float NextDodgeAt { get; set; }
        // Earliest Time.time the next swing may start.
        public float NextAttackTime { get; set; }
        // Time.time its last attack started (-infinity: none this life), for attack scoring.
        public float LastAttackAt { get; set; } = float.NegativeInfinity;
        // Committed to an attack that only a full stagger stops (EnemyAttack.Interruptible off): a stumble only flinches it.
        public bool Committed { get; set; }
        // Hits don't slow, freeze or push it now: it's committed to a blow, or its rank holds its wind-up and it has its turn
        // (coming in for its attack). Only a full stagger stops it (user, 2026-12-12: rifle fire held every rusher short).
        public bool PushesThrough => Committed || (_brain.Mods.HoldsWindUp && PendingAttack != null && HoldsToken);
        // Its guard is broken (a shield lost), its boss phase and its rage: it moves and attacks faster.
        public float FightRate => _brain.Mods.FightRate;

        // Close to the target: fighting stance and sprint (set by ChaseTarget). Shouts when it starts.
        public bool Engaged
        {
            get => _engaged;
            set
            {
                if (_engaged == value)
                    return;
                _engaged = value;
                if (_brain.Animation != null)
                    _brain.Animation.SetCombat(value);
                if (value)
                    _brain.Voice?.Shout();
            }
        }

        internal void Reset()
        {
            NextAttackTime = 0f;
            PendingAttack = null;
            RetreatUntil = 0f;
            PressUntil = 0f;
            RetreatDistance = 0f;
            Fled = false;
            NextDodgeAt = 0f;
            LastAttackAt = float.NegativeInfinity;
            Committed = false;
            _engaged = false;
            _standOff = 0f;
            System.Array.Clear(_summons, 0, _summons.Length);
            _cooldowns.Reset(Definition.Melee != null ? Definition.Melee.Attacks.Count : 0);
        }

        // Drops the attack it meant to make and its turn (target changed, phase changed, an attack was lost).
        public void DropPending()
        {
            PendingAttack = null;
            ReleaseToken();
        }

        // Runs from the target for `seconds` out to `distance` metres (badly hurt, or its leader fell), with a cry.
        public void Flee(float seconds, float distance)
        {
            RetreatUntil = Mathf.Max(RetreatUntil, Time.time + seconds);
            RetreatDistance = distance;
            DropPending();
            _brain.Voice?.Hurt();
        }

        // Badly hurt (EnemyBody): flees once a life when its health share falls below the kind's FleeBelow.
        public void CheckMorale(float healthShare)
        {
            MeleeSettings melee = Definition.Melee;
            ITargetable target = _brain.Target;
            if (Fled || melee == null || melee.FleeBelow <= 0f || healthShare > melee.FleeBelow || target == null || target.Kind != TargetKind.Player)
                return;
            Fled = true;
            Flee(melee.FleeTime, melee.FleeDistance);
        }

        // Time.time each of its kind's attacks is off its cooldown (AttackChoice).
        public IReadOnlyList<float> AttackReadyTimes => _cooldowns.ReadyTimes;

        // Attack `index` of its kind's list is off its cooldown (and not lost to a broken part or a phase).
        public bool AttackReady(int index) => _cooldowns.IsReady(index, Time.time);

        public bool AttackLost(string name) => _cooldowns.IsLost(name);

        public void UsedAttack(int index, float cooldown)
        {
            _cooldowns.Use(index, Time.time + cooldown / Mathf.Max(0.1f, FightRate));
            LastAttackAt = Time.time;
        }

        // Its kind's attacks named in `names` can't be used any more this life (a broken part).
        internal void LoseAttacks(string[] names)
        {
            _cooldowns.Lose(names, Definition.Melee);
            if (PendingAttack != null && _cooldowns.IsLost(PendingAttack.Name))
                DropPending();
        }

        // Only the attacks named in `names` are usable now (a boss phase); empty = all.
        internal void GateAttacks(List<string> names)
        {
            if (Definition.Melee != null)
                _cooldowns.Gate(Definition.Melee, names, Time.time);
            DropPending();
        }

        // An AttackDirector token on its target for `token` kind (held until ReleaseToken or the target changes).
        // A higher rank (an unranked kind counts as I) goes first: see AttackDirector.
        public bool TryTakeToken(AttackToken token) =>
            _brain.Director == null || _brain.Director.TryTake(_brain, _brain.Target, token, Definition.Melee != null ? Definition.Melee.TokenCost : 1, Time.time,
                Mathf.Max(1, _brain.Mods.Rank));

        public bool HoldsToken => _brain.Director == null || _brain.Director.Holds(_brain);
        public void ReleaseToken() => _brain.Director?.Release(_brain);

        // Holds one of the target's attack slots while true (AttackSlots).
        public bool TryHoldSlot() => _brain.Slots.TryTake(_brain, _brain.Target);
        public bool HoldsSlot => _brain.Slots.Holds(_brain, _brain.Target);
        public void ReleaseSlot() => _brain.Slots.Release(_brain);

        // Nothing solid between its eyes and the target's chest: a blow or a throw would get through (not through a wall or a fence).
        public bool ClearLineTo(ITargetable target)
        {
            if (target == null)
                return false;
            Transform self = _brain.transform;
            Vector3 point = target.PointFor(self.position) + Vector3.up * EnemySight.TargetHeight;
            return EnemySight.IsClear(_brain.EyePosition, point, Definition.SightBlockers, self, target.Transform);
        }

        // A lunge or hop moving it by `step` would run into another enemy or past arm's length of its target: it stops short.
        public bool LungeBlocked(Vector3 step)
        {
            Transform self = _brain.transform;
            Vector3 next = self.position + step;
            float radius = _brain.Legs.Radius * 2f;
            EnemyRegistry registry = _brain.Registry;
            if (registry != null)
                for (int i = 0; i < registry.Count; i++)
                {
                    EnemyBrain other = registry[i];
                    if (other == _brain || other.IsDead)
                        continue;
                    Vector3 to = other.transform.position - self.position;
                    if (Vector3.Dot(to, step) > 0f && FlatMath.SqrDistance(next, other.transform.position) < radius * radius)
                        return true;
                }
            ITargetable target = _brain.Target;
            return target != null && Vector3.Dot(target.Transform.position - self.position, step) > 0f
                && FlatMath.SqrDistance(next, target.PointFor(self.position)) < MinTargetGap * MinTargetGap;
        }

        // Moves it at `velocity` (horizontal) for `seconds` on top of its walking: an attack's lunge or a dodge's hop.
        public void Lunge(Vector3 velocity, float seconds) => _brain.Body?.Lunge(velocity, seconds);

        // How crowded `point` is with other living enemies: the sum of (1 - distance / radius) over those within `radius`.
        public float Crowding(Vector3 point, float radius)
        {
            EnemyRegistry registry = _brain.Registry;
            if (registry == null || radius <= 0f)
                return 0f;
            float sum = 0f;
            for (int i = 0; i < registry.Count; i++)
            {
                EnemyBrain other = registry[i];
                if (other == _brain || other.IsDead)
                    continue;
                float distance = Mathf.Sqrt(FlatMath.SqrDistance(point, other.transform.position));
                if (distance < radius)
                    sum += 1f - distance / radius;
            }
            return sum;
        }

        // Ranged kinds: where a throw leaves from.
        public Vector3 LaunchPoint => _brain.Animation != null ? _brain.Animation.LaunchPoint : _brain.transform.position + Vector3.up * 1.2f;

        // Metres from its target this life throws from: its own pick inside the kind's band, so a group doesn't line up.
        public float StandOff(RangedSettings ranged)
        {
            if (_standOff <= 0f)
                _standOff = Mathf.Lerp(ranged.StandOff.x, ranged.StandOff.y, _brain.NextRoll());
            return _standOff;
        }

        // No throw reached from where it stood: it stands closer from now on (never inside MinRange).
        public void CloseIn(RangedSettings ranged, float share) =>
            _standOff = Mathf.Max(ranged.MinRange + 1f, StandOff(ranged) * share);

        public void Throw(in ProjectileShot shot) => _brain.Projectiles?.Launch(shot);

        public void LeaveHazard(GroundHazard hazard, Vector3 at) => _brain.Hazards?.Spawn(hazard, at, _brain.gameObject);

        // One melee blow's damage: its AttackDamage × the attack's scale, capped at `max` (EnemyDefinition.MaxBlowDamage; 0 = none).
        public static float BlowDamage(float attackDamage, float damageScale, float max)
        {
            float damage = attackDamage * damageScale;
            return max > 0f ? Mathf.Min(damage, max) : damage;
        }

        // Its situation for picking an attack (AttackChoice): tags, flight and the Score curves' inputs.
        public AttackContext Context(ITargetable target)
        {
            Transform self = _brain.transform;
            Vector3 to = target != null ? target.PointFor(self.position) - self.position : self.forward;
            float height = to.y;
            to.y = 0f;
            float angle = to.sqrMagnitude > 0.0001f ? Vector3.Angle(self.forward, to) : 0f;
            float health = _brain.Body != null && _brain.Body.Health != null ? _brain.Body.Health.Normalized : 1f;
            int allies = Neighbours(self.position, AttackScore.AllyRadius);
            CreatureTag tags = _brain.Tags;
            return new AttackContext(tags, (tags & CreatureTag.Airborne) != 0 && _brain.Flight != null, angle, health, allies, height,
                Time.time - LastAttackAt);
        }

        int Neighbours(Vector3 point, float radius)
        {
            EnemyRegistry registry = _brain.Registry;
            if (registry == null)
                return 0;
            int count = 0;
            for (int i = 0; i < registry.Count; i++)
            {
                EnemyBrain other = registry[i];
                if (other != _brain && !other.IsDead && FlatMath.SqrDistance(point, other.transform.position) <= radius * radius)
                    count++;
            }
            return count;
        }

        // Shows where a big blow will land during its warning (135): a marker on the ground at `aim` for `seconds`, scaled to
        // the blow's reach. Every blow of a body MarkGroundFromScale tall, else attacks with MarksGround.
        public void MarkGround(EnemyAttack attack, Vector3 aim, float seconds)
        {
            EnemySystemSettings settings = _brain.System;
            if (settings == null || !settings.GroundMarkers || settings.GroundMarker == null || _brain.Effects == null || seconds <= 0.05f
                || attack.Kind != AttackKind.Strike || (!attack.MarksGround && _brain.transform.lossyScale.y < settings.MarkGroundFromScale))
                return;
            Transform self = _brain.transform;
            Vector3 forward = self.forward;
            forward.y = 0f;
            float distance = Mathf.Min(attack.Reach * 0.6f, Mathf.Sqrt(FlatMath.SqrDistance(self.position, aim)));
            Vector3 at = self.position + forward.normalized * distance;
            at.y = aim.y + 0.05f;
            Effects.PooledEffect marker = _brain.Effects.Spawn(settings.GroundMarker, at, Quaternion.LookRotation(forward.sqrMagnitude > 0.0001f ? forward : Vector3.forward), null, seconds);
            if (marker != null)
                marker.transform.localScale = Vector3.one * attack.Reach;
        }

        // An attack starts (MeleeAttack): it has the attack's Grants tags while it plays.
        public void Began(EnemyAttack attack)
        {
            LastAttackAt = Time.time;
            if (attack.Grants != CreatureTag.None)
                _brain.Mods.AddTag(attack.Grants, attack.TotalTime / Mathf.Max(0.1f, FightRate));
        }

        // The attack ended early (cancelled): its Grants tags go.
        public void Ended(EnemyAttack attack)
        {
            if (attack != null && attack.Grants != CreatureTag.None)
                _brain.Mods.RemoveTag(attack.Grants);
        }

        // The blow landed or the throw let go: its extra effects (EnemyAttack.Effects), hit or miss.
        public void ApplyEffects(EnemyAttack attack, ITargetable target, Vector3 at)
        {
            if (attack.Effects == null)
                return;
            for (int i = 0; i < attack.Effects.Count; i++)
                attack.Effects[i]?.Apply(_brain, target, at);
        }

        internal void Summon(SummonEffect effect)
        {
            SpawnService spawns = _brain.Spawns;
            if (spawns == null || effect.Card == null)
                return;
            int alive = 0;
            for (int i = 0; i < _summons.Length; i++)
                if (_summons[i] != null)
                    alive += _summons[i].Alive;
            int count = Mathf.Min(effect.Count, effect.MaxAlive - alive);
            if (count <= 0)
                return;
            _summons[_nextSummon] = spawns.Spawn(SpawnRequest.At(effect.Card, _brain.transform.position, count)
                .WithTag(new SpawnOrders(null, false, neverElite: true, alerted: true, territory: _brain.Orders.Territory)));
            _nextSummon = (_nextSummon + 1) % _summons.Length;
        }

        internal void Buff(BuffEffect effect)
        {
            _brain.Mods.AddTimedModifier(effect.Stat, effect.Multiply, effect.Seconds, effect);
            EnemyRegistry registry = _brain.Registry;
            if (effect.Radius <= 0f || registry == null)
                return;
            Vector3 self = _brain.transform.position;
            for (int i = 0; i < registry.Count; i++)
            {
                EnemyBrain other = registry[i];
                if (other != _brain && !other.IsDead && FlatMath.SqrDistance(self, other.transform.position) <= effect.Radius * effect.Radius)
                    other.Mods.AddTimedModifier(effect.Stat, effect.Multiply, effect.Seconds, effect);
            }
        }

        internal void Heal(float share, float radius)
        {
            HealOne(_brain, share);
            EnemyRegistry registry = _brain.Registry;
            if (radius <= 0f || registry == null)
                return;
            Vector3 self = _brain.transform.position;
            for (int i = 0; i < registry.Count; i++)
            {
                EnemyBrain other = registry[i];
                if (other != _brain && !other.IsDead && FlatMath.SqrDistance(self, other.transform.position) <= radius * radius)
                    HealOne(other, share);
            }
        }

        static void HealOne(EnemyBrain brain, float share)
        {
            if (brain.Body != null && brain.Body.Health != null)
                brain.Body.Health.Heal(brain.Body.Health.Max * share);
        }

        // A melee blow landing on `target`: AttackDamage through DamageService, and the impact sound (a barrier plays its own).
        public void Strike(ITargetable target, float damageScale = 1f, float push = 0f)
        {
            Transform self = _brain.transform;
            Vector3 point = target.PointFor(self.position);
            Vector3 along = self.forward;
            along.y = 0f;
            Vector3 force = push > 0f ? along.normalized * push : default;
            var blow = new DamageInfo(BlowDamage(_brain.Stats.Get(EnemyStat.AttackDamage), damageScale, Definition.MaxBlowDamage), DamageType.Melee, point, force,
                _brain.gameObject);
            DamageResult result = _brain.Damage.Deal(target, blow);
            if (result.Applied > 0f && target is not IBreachable)
                _brain.Voice.Impact(point);
        }
    }
}
