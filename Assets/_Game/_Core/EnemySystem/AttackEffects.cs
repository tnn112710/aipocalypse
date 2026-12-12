using System;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Entities;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An attack's extra effect (117; EnemyAttack.Effects), applied when its blow lands or its throw lets go, hit or miss.
    // New kinds of attack (a summon, a war cry, a heal) are new effects, not new fields on EnemyAttack.
    [Serializable]
    public abstract class AttackEffect
    {
        public abstract void Apply(EnemyBrain attacker, ITargetable target, Vector3 at);
    }

    // It gets a tag for a while (a charged-up state another attack Requires).
    [Serializable]
    public sealed class TagEffect : AttackEffect
    {
        public CreatureTag Tag = CreatureTag.Custom1;
        [Min(0f), Tooltip("Seconds; 0 = for good")] public float Seconds = 5f;

        public override void Apply(EnemyBrain attacker, ITargetable target, Vector3 at) => attacker.Mods.AddTag(Tag, Seconds);
    }

    // Calls helpers (a brood's young, a war drum's band): Count of Card round it, alerted, up to MaxAlive at once.
    [Serializable]
    public sealed class SummonEffect : AttackEffect
    {
        public EnemySpawnCard Card;
        [Min(1)] public int Count = 2;
        [Min(1), Tooltip("No more of its summons alive at once than this")] public int MaxAlive = 6;

        public override void Apply(EnemyBrain attacker, ITargetable target, Vector3 at) => attacker.Combat.Summon(this);
    }

    // A war cry: a stat multiplier for a while on itself and, with Radius, on the enemies round it.
    [Serializable]
    public sealed class BuffEffect : AttackEffect
    {
        public EnemyStat Stat = EnemyStat.AttackDamage;
        [Min(0f)] public float Multiply = 1.25f;
        [Min(0f)] public float Seconds = 8f;
        [Min(0f), Tooltip("Metres round it the others get it too; 0 = itself only")] public float Radius;

        public override void Apply(EnemyBrain attacker, ITargetable target, Vector3 at) => attacker.Combat.Buff(this);
    }

    // Heals a share of max health on itself and, with Radius, the enemies round it.
    [Serializable]
    public sealed class HealEffect : AttackEffect
    {
        [Range(0f, 1f)] public float Share = 0.15f;
        [Min(0f), Tooltip("Metres round it the others are healed too; 0 = itself only")] public float Radius;

        public override void Apply(EnemyBrain attacker, ITargetable target, Vector3 at) => attacker.Combat.Heal(Share, Radius);
    }
}
