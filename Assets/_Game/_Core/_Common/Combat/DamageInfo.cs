using UnityEngine;

namespace MB13.Aipocalypse.Core.Combat
{
    public enum DamageType
    {
        Generic,
        Fall,
        Gunshot,
        Melee,
        // Thrown or shot by an enemy (a spear, an arrow).
        Projectile,
        // The player's finisher on a staggered enemy (it pays back health: PlayerKillPayout).
        Finisher,
        // The player's gun-butt shove: it can stagger, but its own stagger never opens a finisher.
        Shove,
    }

    // Where a hit landed on a body (the Hitbox it struck; Body when it has none).
    public enum HitZone
    {
        Body,
        Head,
        // An arm or a leg: less damage, and a leg hit can make it stumble (StaggerProfile).
        Limb,
        // A creature's weak point: a glowing core, an eye, a vent.
        WeakSpot,
        // Armour with its own health (ArmorPlate): a shield, a plate. Little gets through while it holds.
        Armor,
    }

    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly DamageType Type;
        public readonly Vector3 Point;
        // Knockback impulse (N·s, world space); the target decides how it moves. Zero = no push.
        public readonly Vector3 Force;
        // Root of whoever dealt it (the shooter, the swinger, the player for fall damage); null = the world.
        public readonly GameObject Source;
        // Landed on a critical hitbox (a head): shown as a critical hit.
        public readonly bool Critical;
        // How hard it rocks the target (its stagger meter, StaggerProfile): the weapon's stagger power. 0 = the push decides
        // (Force's magnitude), for blows that set no power of their own.
        public readonly float Stagger;
        public readonly HitZone Zone;

        public DamageInfo(float amount, DamageType type, Vector3 point, Vector3 force = default, GameObject source = null, bool critical = false,
            float stagger = 0f, HitZone zone = HitZone.Body)
        {
            Amount = amount;
            Type = type;
            Point = point;
            Force = force;
            Source = source;
            Critical = critical;
            Stagger = stagger;
            Zone = zone;
        }

        // Stagger power the target's meter takes: the set power, else the push.
        public float StaggerPower => Stagger > 0f ? Stagger : Force.magnitude;

        // The same hit landing on a hitbox: amount × its multiplier, critical if either is, in its zone.
        public DamageInfo OnHitbox(Hitbox hitbox) => OnHitbox(hitbox.DamageMultiplier, hitbox.Critical, hitbox.Zone);

        public DamageInfo OnHitbox(float multiplier, bool critical, HitZone zone = HitZone.Head) =>
            new(Amount * multiplier, Type, Point, Force, Source, Critical || critical, Stagger, zone);
    }

    // What a hit actually did: damage taken after the target's own rules, whether it emptied the target's health, and whether
    // it staggered the target (stopped it for a moment; enemies only).
    public readonly struct DamageResult
    {
        public readonly float Applied;
        public readonly bool Killed;
        public readonly bool Staggered;

        public DamageResult(float applied, bool killed, bool staggered = false)
        {
            Applied = applied;
            Killed = killed;
            Staggered = staggered;
        }
    }
}
