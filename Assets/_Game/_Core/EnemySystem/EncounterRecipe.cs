using System;
using System.Collections.Generic;
using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // A fight made of roles (F8): which kinds come together and how many, e.g. a shield guard leading two skirmishers. Its
    // threat (each kind's EnemyDefinition.Threat × count) is checked against a budget, so a recipe reads as a size. The Creature
    // Lab plays them (lab.encounter); raids and areas can use them later.
    [CreateAssetMenu(fileName = "Encounter", menuName = "Aipocalypse/Enemies/Encounter Recipe")]
    public sealed class EncounterRecipe : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public EnemySpawnCard Card;
            [Min(1)] public int Count;
        }

        [TextArea, Tooltip("What the fight asks of the player (for designers; not shown in game)")] public string Intent;
        [Tooltip("Who comes: kinds and counts")] public List<Entry> Entries = new();
        [Min(0f), Tooltip("Most threat points it may add up to (0 = no limit): the size class this recipe is meant to be")]
        public float Budget;

        // Threat points: each entry's kind threat × count; a card without a definition counts 1 each.
        public float Threat
        {
            get
            {
                float threat = 0f;
                foreach (Entry entry in Entries)
                    threat += Mathf.Max(1, entry.Count) * ThreatOf(entry.Card);
                return threat;
            }
        }

        public bool WithinBudget => Budget <= 0f || Threat <= Budget + 0.001f;

        static float ThreatOf(EnemySpawnCard card)
        {
            if (card == null)
                return 0f;
            foreach (var variant in card.Variants.Keys)
                if (variant != null && variant.TryGetComponent(out EnemyBrain brain) && brain.Definition != null)
                    return brain.Definition.Threat;
            return 1f;
        }
    }
}
