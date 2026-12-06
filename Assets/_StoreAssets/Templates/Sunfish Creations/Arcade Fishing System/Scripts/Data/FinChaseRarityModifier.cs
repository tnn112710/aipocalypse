using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Scales Fin Chase difficulty by the rarity of the hooked fish.</summary>
    [CreateAssetMenu(fileName = "Fin Chase Rarity Modifier", menuName = "Sunfish Creations/Fishing/Fin Chase Rarity Modifier")]
    public class FinChaseRarityModifier : FinChaseModifier
    {
        private const float NoChange = 1f;
        private const float DefaultUncommonErratic = 1.25f;
        private const float DefaultUncommonZoneSize = 0.85f;
        private const float DefaultRareErratic = 1.6f;
        private const float DefaultRareZoneSize = 0.7f;

        /// <summary>Multipliers applied to the Fin Chase settings for one rarity tier.</summary>
        [System.Serializable]
        public struct RarityMultipliers
        {
            [Tooltip("Makes the fish wilder or calmer. 1 = no change, 1.5 = 50% wilder.")]
            public float erraticMultiplier;

            [Tooltip("Makes the catch zone bigger or smaller. 1 = no change, 0.7 = 30% smaller.")]
            public float catchZoneSizeMultiplier;

            /// <summary>Creates multipliers for the erratic value and the catch zone size.</summary>
            /// <param name="erratic">Erratic multiplier.</param>
            /// <param name="catchZoneSize">Catch zone size multiplier.</param>
            public RarityMultipliers(float erratic, float catchZoneSize)
            {
                erraticMultiplier = erratic;
                catchZoneSizeMultiplier = catchZoneSize;
            }
        }

        [Tooltip("Changes for Common fish.")]
        [SerializeField] private RarityMultipliers common = new RarityMultipliers(NoChange, NoChange);

        [Tooltip("Changes for Uncommon fish.")]
        [SerializeField] private RarityMultipliers uncommon = new RarityMultipliers(DefaultUncommonErratic, DefaultUncommonZoneSize);

        [Tooltip("Changes for Rare fish.")]
        [SerializeField] private RarityMultipliers rare = new RarityMultipliers(DefaultRareErratic, DefaultRareZoneSize);

        /// <summary>Multiplies Erratic and Catch Zone Size by the values set for the fish rarity.</summary>
        /// <param name="fish">Fish being chased. Nothing changes if null.</param>
        /// <param name="settings">Settings to adjust.</param>
        public override void Modify(FishData fish, ref FinChaseSettings settings)
        {
            if (fish == null)
            {
                return;
            }

            RarityMultipliers multipliers = GetMultipliers(fish.rarity);
            settings.Erratic *= multipliers.erraticMultiplier;
            settings.CatchZoneSize *= multipliers.catchZoneSizeMultiplier;
        }

        /// <summary>Returns the multipliers configured for the given rarity tier.</summary>
        /// <param name="rarity">Rarity tier.</param>
        public RarityMultipliers GetMultipliers(FishRarity rarity)
        {
            switch (rarity)
            {
                case FishRarity.Uncommon: return uncommon;
                case FishRarity.Rare: return rare;
                default: return common;
            }
        }
    }
}
