using System;

namespace MB13.Aipocalypse.Core.Combat
{
    // A creature's state as tags (an enemy's EnemyBrain.Tags): attacks need or are blocked by them (EnemyAttack.Requires /
    // BlockedBy), weak spots open while one is on (Hitbox.OpenWhile), broken parts grant one (PartBreak.Grants). Bit flags, so a
    // check is one AND. 32 bits (Unity serializes no 64-bit enums): never reorder or renumber (assets store the bits).
    [Flags]
    public enum CreatureTag : uint
    {
        None = 0,
        // Live state (the brain's, each think).
        Staggered = 1u << 0,
        Committed = 1u << 1,
        Alerted = 1u << 2,
        Searching = 1u << 3,
        Fleeing = 1u << 4,
        Airborne = 1u << 5,
        TakingOff = 1u << 6,
        Landing = 1u << 7,
        Downed = 1u << 8,
        // The monster loop (RageSettings).
        Enraged = 1u << 9,
        Tired = 1u << 10,
        // Routines and groups.
        Sleeping = 1u << 11,
        Leader = 1u << 12,
        Calming = 1u << 13,
        GuardBroken = 1u << 14,
        // An attack is showing its weak spot (EnemyAttack.Grants while it plays: a mouth open to breathe, a belly reared up).
        Exposed = 1u << 15,
        // Lying in wait out of sight (the Ambush tree: buried, still).
        Hidden = 1u << 16,
        // Broken parts (PartBreak.Grants).
        HeadBroken = 1u << 17,
        ArmBroken = 1u << 18,
        LegBroken = 1u << 19,
        WingBroken = 1u << 20,
        TailBroken = 1u << 21,
        ShieldBroken = 1u << 22,
        CapBroken = 1u << 23,
        HornBroken = 1u << 24,
        // Status effects (later: elements and ammo types).
        Burning = 1u << 25,
        Poisoned = 1u << 26,
        Chilled = 1u << 27,
        Stunned = 1u << 28,
        // Free for a kind's own use (an attack grants it, another needs it: a charged-up state, a phase marker).
        Custom1 = 1u << 29,
        Custom2 = 1u << 30,
        Custom3 = 1u << 31,
    }

    // Something with CreatureTags (an enemy): Hitbox and other combat parts read it from the collider's parents.
    public interface ITagged
    {
        CreatureTag Tags { get; }
    }

    public static class CreatureTags
    {
        public static bool HasAll(CreatureTag tags, CreatureTag required) => (tags & required) == required;
        public static bool HasAny(CreatureTag tags, CreatureTag any) => (tags & any) != 0;
        // An attack or rule with these needs is allowed with `tags`: all of `requires`, none of `blockedBy`.
        public static bool Allows(CreatureTag tags, CreatureTag requires, CreatureTag blockedBy) => HasAll(tags, requires) && !HasAny(tags, blockedBy);
    }
}
