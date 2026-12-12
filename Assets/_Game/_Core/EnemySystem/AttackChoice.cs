using System.Collections.Generic;
using MB13.Aipocalypse.Core.RandomSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Picks an enemy's next attack (EnemyAttack weights): only those off cooldown, of the wanted kind; attacks it can start from
    // where it stands weigh InRangeBoost times more, so it answers the distance it's at rather than walking to a far favourite.
    public static class AttackChoice
    {
        public const float InRangeBoost = 3f;

        // Index into `attacks`, or -1. `readyAt[i]`: Time.time attack i is off cooldown (missing = ready). `maneuver`: pick among
        // Maneuvers (dodges) instead of attacks. `roll` in [0, 1); `weights` is a reused buffer. `rank`: the attacker's
        // (EnemyAttack.Ranks; 0 = unranked).
        // `context`: its situation for the attacks' tags, flight mode and Score curves (default: no tags, on the ground, neutral).
        public static int Pick(IReadOnlyList<EnemyAttack> attacks, IReadOnlyList<float> readyAt, float now, float distance, bool maneuver, float roll,
            List<float> weights, int rank = 0, in AttackContext context = default)
        {
            weights.Clear();
            for (int i = 0; i < attacks.Count; i++)
            {
                EnemyAttack attack = attacks[i];
                bool kind = maneuver ? attack.Kind == AttackKind.Maneuver : attack.Kind != AttackKind.Maneuver;
                bool ready = i >= readyAt.Count || now >= readyAt[i];
                float weight = kind && ready && attack.UsedAt(rank) && context.Allows(attack) ? Mathf.Max(0f, attack.Weight) : 0f;
                if (weight > 0f && !maneuver && attack.InRange(distance))
                    weight *= InRangeBoost;
                if (weight > 0f && context.Scored)
                    weight *= attack.Score.Evaluate(context, distance);
                weights.Add(weight);
            }
            return WeightedPick.Index(weights, roll);
        }
    }
}
