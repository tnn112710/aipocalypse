using System;
using MB13.Aipocalypse.Core.RandomSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // Ranks I, II, III of an enemy kind (EnemyDefinition.Ranks; user, 2026-12-12): each life is one rank, picked by weight or
    // ordered by its spawner (SpawnOrders.Rank). A rank scales the body and its stats, how hard it is to stagger and its loot;
    // its colour comes from the prefab's RankLook and its extra moves from the attacks' rank range (EnemyAttack.Ranks). Replaces
    // the elite roll for the kinds that have it. Shared by every ranked kind (Data/Enemies/).
    [CreateAssetMenu(fileName = "EnemyRanks", menuName = "Aipocalypse/Enemies/Rank Settings")]
    public sealed class EnemyRankSettings : ScriptableObject
    {
        public const int Count = 3;

        [Serializable]
        public sealed class Rank
        {
            [Min(0f), Tooltip("Relative chance a life is this rank when its spawner doesn't say (chance = weight / total)")]
            public float Weight = 1f;
            [Min(0f), Tooltip("MaxHealth multiplier")] public float HealthMultiplier = 1f;
            [Min(0f), Tooltip("AttackDamage multiplier")] public float DamageMultiplier = 1f;
            [Min(0f), Tooltip("MoveSpeed multiplier (the legs see speed ÷ size: a bigger body needs a little more to keep its stride)")]
            public float SpeedMultiplier = 1f;
            [Min(0.1f), Tooltip("Body scale on top of its size roll (hit colliders scale with it)")] public float Scale = 1f;
            [Range(0f, 1f), Tooltip("Share of each hit's stagger power it takes: 1 = normal, lower = harder to flinch and stagger")]
            public float StaggerTaken = 1f;
            [Min(0), Tooltip("Loot rolls added to its kind's LootRolls")] public int ExtraLootRolls;
            [Tooltip("Its attacks stop only for a full stagger: a stumble or a flinch no longer cancels the warning or the swing " +
                "(user, 2026-12-12: steady rifle fire kept every rank from landing a blow)")]
            public bool HoldsWindUp;
            [Tooltip("Its eyes' material (an EnemyEyeGlow material); empty = the kind's own")] public Material EyeMaterial;
        }

        [SerializeField] Rank[] _ranks = { new(), new(), new() };

        // 1-based (I, II, III), clamped.
        public Rank Get(int rank) => _ranks[Mathf.Clamp(rank, 1, Count) - 1];

        // A rank by weight; `roll` in [0, 1).
        public int Pick(float roll)
        {
            int index = WeightedPick.Index(_ranks, r => r.Weight, roll);
            return index < 0 ? 1 : index + 1;
        }

        public static string Numeral(int rank) => rank switch { 1 => "I", 2 => "II", 3 => "III", _ => "" };

        void OnValidate()
        {
            if (_ranks == null || _ranks.Length != Count)
                Array.Resize(ref _ranks, Count);
        }
    }
}
