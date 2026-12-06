using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Animator parameters owned by the fishing system. They live on the character's Fishing layer, installed with
    /// the Project window right-click menu: Sunfish Creations > Install Fishing Layer.
    /// </summary>
    public static class FishingAnimationParameters
    {
        /// <summary>Name of the Animator Controller layer that holds the fishing states.</summary>
        public const string FishingLayerName = "Fishing";

        /// <summary>
        /// Name of the right-arm layer that holds the rod pose while a rod is in hand. It sits below the Fishing layer, so
        /// casting and reeling still drive the whole body.
        /// </summary>
        public const string RodHoldLayerName = "Fishing Rod Hold";

        /// <summary>Bool that is true while the character holds a fishing rod. It switches the Fishing Rod Hold layer on.</summary>
        public const string HoldingRodParameterName = "HoldingRod";

        /// <summary>Hash of <see cref="HoldingRodParameterName"/>.</summary>
        public static readonly int HoldingRodHash = Animator.StringToHash(HoldingRodParameterName);

        /// <summary>Trigger that plays the cast animation on the Fishing layer.</summary>
        public const string CastTriggerName = "FishingCast";

        /// <summary>Generic item use trigger of the character controller. Fishing withdraws it so the base layer does not play its use animation.</summary>
        public const string UseItemTriggerName = "UseItem";

        /// <summary>
        /// Float from 0 to 1 with the aimed cast charge. The Fishing_Cast_Charge state uses it as its motion time, so the
        /// wind-up pose follows how far the cast is aimed. While it is above zero the cast starts from the wind-up instead
        /// of playing its own.
        /// </summary>
        public const string CastChargeParameterName = "CastCharge";

        /// <summary>Hash of <see cref="CastTriggerName"/>.</summary>
        public static readonly int CastTriggerHash = Animator.StringToHash(CastTriggerName);

        /// <summary>Hash of <see cref="CastChargeParameterName"/>.</summary>
        public static readonly int CastChargeHash = Animator.StringToHash(CastChargeParameterName);

        /// <summary>Hash of <see cref="UseItemTriggerName"/>.</summary>
        public static readonly int UseItemTriggerHash = Animator.StringToHash(UseItemTriggerName);
    }
}
