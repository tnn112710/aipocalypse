using System;
using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An attacker's situation when it picks an attack (AttackChoice): its tags and flight, and the inputs of the attacks'
    // Score curves. Built once per pick by EnemyCombat.Context; no allocation.
    public readonly struct AttackContext
    {
        public readonly bool Scored;
        public readonly CreatureTag Tags;
        public readonly bool Flying;
        // Degrees from its facing to the target (0 in front, 180 behind).
        public readonly float Angle;
        // Its health share (0..1).
        public readonly float Health;
        // Other enemies within AttackScore.AllyRadius.
        public readonly int Allies;
        // Metres the target stands above it.
        public readonly float Height;
        // Seconds since its last attack started.
        public readonly float SinceLast;

        public AttackContext(CreatureTag tags, bool flying, float angle, float health, int allies, float height, float sinceLast)
        {
            Scored = true;
            Tags = tags;
            Flying = flying;
            Angle = angle;
            Health = health;
            Allies = allies;
            Height = height;
            SinceLast = sinceLast;
        }

        // Its tags and flight allow `attack` (a default context allows anything that isn't air-only or needs a tag).
        public bool Allows(EnemyAttack attack) =>
            CreatureTags.Allows(Tags, attack.Requires, attack.BlockedBy) && attack.Mode switch
            {
                AttackMode.Ground => !Flying,
                AttackMode.Air => Flying,
                _ => true,
            };
    }

    // How much an attacker likes one attack now (124, utility scoring): each curve with keys maps one input to a multiplier
    // of the attack's Weight (1 = no change, 0 = never). Curves without keys are ignored, so the default changes nothing.
    [Serializable]
    public sealed class AttackScore
    {
        public const float AllyRadius = 6f;

        [Tooltip("x: metres to the target")] public AnimationCurve ByDistance = new();
        [Tooltip("x: degrees from its facing to the target (0 in front, 180 behind): a tail swipe likes 180")] public AnimationCurve ByAngle = new();
        [Tooltip("x: its health share (0..1): a desperate move likes low health")] public AnimationCurve ByHealth = new();
        [Tooltip("x: other enemies within 6 m: a sweep likes company, a lunge likes room")] public AnimationCurve ByAllies = new();
        [Tooltip("x: metres the target stands above it: a throw likes a target on a rock")] public AnimationCurve ByHeight = new();
        [Tooltip("x: seconds since its last attack: a big move waits a while")] public AnimationCurve BySinceLast = new();

        public bool IsSet => Has(ByDistance) || Has(ByAngle) || Has(ByHealth) || Has(ByAllies) || Has(ByHeight) || Has(BySinceLast);

        public float Evaluate(in AttackContext context, float distance) =>
            Apply(ByDistance, distance) * Apply(ByAngle, context.Angle) * Apply(ByHealth, context.Health)
            * Apply(ByAllies, context.Allies) * Apply(ByHeight, context.Height) * Apply(BySinceLast, context.SinceLast);

        static bool Has(AnimationCurve curve) => curve != null && curve.length > 0;

        static float Apply(AnimationCurve curve, float x) => Has(curve) ? Mathf.Max(0f, curve.Evaluate(x)) : 1f;
    }
}
