using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // How a kind scores candidate spots round its target (122; EnemyDefinition.Spots, else EnemySystemSettings.DefaultSpots).
    // Like Killzone's position picking or Unreal's EQS: points on rings round the target, each scored by these weights; the
    // best reachable one wins.
    [CreateAssetMenu(fileName = "Spots", menuName = "Aipocalypse/Enemies/Spot Weights")]
    public sealed class SpotWeights : ScriptableObject
    {
        [Header("Candidates")]
        [Range(4, 24), Tooltip("Directions round the target")] public int Directions = 12;
        [Range(1, 3), Tooltip("Rings (distances spread over the range band)")] public int Rings = 2;

        [Header("Hold / Flank: distance from the target")]
        public Vector2 HoldRange = new(3.5f, 6f);
        [Header("Shoot")]
        public Vector2 ShootRange = new(9f, 16f);
        [Header("Hide")]
        public Vector2 HideRange = new(8f, 18f);

        [Header("Weights (score = sum of weight × term)")]
        [Tooltip("Inside the purpose's range band (1), falling off outside it")] public float Range = 2f;
        [Tooltip("The target has sight of the spot (Shoot wants it; Hide wants it negative)")] public float Sight = 1.5f;
        [Tooltip("Per metre the spot is above the target (archers on rocks)")] public float Height = 0.3f;
        [Tooltip("Away from the target's facing (1 behind it, 0 in front): flankers")] public float Behind = 0.5f;
        [Tooltip("Crowding by other enemies within Spacing metres (negative: keep apart)")] public float Crowding = -1.5f;
        [Min(0.5f)] public float Spacing = 3f;
        [Tooltip("Per metre it would travel to get there (negative: prefer near)")] public float Travel = -0.05f;
        [Tooltip("A world spot (EnemySpot) of a fitting kind there")] public float MarkedSpot = 2f;

        public Vector2 RangeFor(SpotPurpose purpose) => purpose switch
        {
            SpotPurpose.Shoot => ShootRange,
            SpotPurpose.Hide => HideRange,
            _ => HoldRange,
        };
    }
}
