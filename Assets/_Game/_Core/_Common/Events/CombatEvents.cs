using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.Events
{
    // A hit that landed (published by DamageService). Info.Source is who dealt it; Result says how much and whether it killed.
    public readonly struct DamageDealt
    {
        public readonly IDamageable Target;
        public readonly DamageInfo Info;
        public readonly DamageResult Result;

        public DamageDealt(IDamageable target, in DamageInfo info, in DamageResult result)
        {
            Target = target;
            Info = info;
            Result = result;
        }
    }

    // Something heavy hit the ground (a giant's step, a slam; EnemySoundManager): the player's view shakes with `Strength`
    // (0..1 trauma) fading to nothing at `Radius` metres.
    public readonly struct GroundShook
    {
        public readonly Vector3 Position;
        public readonly float Strength;
        public readonly float Radius;

        public GroundShook(Vector3 position, float strength, float radius)
        {
            Position = position;
            Strength = strength;
            Radius = radius;
        }

        // Trauma it gives a listener `distance` metres away.
        public float At(float distance) => Radius > 0f ? Strength * Mathf.Clamp01(1f - distance / Radius) : 0f;
    }

    // A gun went off (HeldGun, once per shot, not per pellet): what farm animals nearby scatter from and enemies hear.
    public readonly struct ShotFired
    {
        public readonly Vector3 Position;
        // Who fired (the user's root).
        public readonly GameObject Source;
        // How far it carries, as a share of a normal shot (a suppressor's is lower): listeners scale their reach by it.
        public readonly float Loudness;
        // Where the shot flies (normalized; zero = unknown) and how far (m): its line, for whoever it passes close to.
        public readonly Vector3 Direction;
        public readonly float Range;

        public ShotFired(Vector3 position, GameObject source, float loudness = 1f, Vector3 direction = default, float range = 0f)
        {
            Position = position;
            Source = source;
            Loudness = loudness;
            Direction = direction;
            Range = range;
        }
    }

    public readonly struct PlayerDied
    {
        public readonly Vector3 Position;
        public readonly DamageType Cause;

        public PlayerDied(Vector3 position, DamageType cause)
        {
            Position = position;
            Cause = cause;
        }
    }

    // The death sequence has played out (lying, looking up): the point to fade out and respawn.
    public readonly struct PlayerDeathSequenceEnded
    {
        public readonly Vector3 Position;

        public PlayerDeathSequenceEnded(Vector3 position) => Position = position;
    }
}
