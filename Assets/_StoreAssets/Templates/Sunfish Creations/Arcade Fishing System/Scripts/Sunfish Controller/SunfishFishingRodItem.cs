using SunfishCreations.Controller;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Makes a <see cref="FishingRod"/> an <see cref="Item"/> of the Sunfish controller: it can be picked up, equipped and
    /// dropped, and the use button is forwarded to the rod. Holds the item data (name, icon, holder offset).
    /// </summary>
    [RequireComponent(typeof(FishingRod))]
    public class SunfishFishingRodItem : Item
    {
        private FishingRod rod;

        private FishingRod Rod
        {
            get
            {
                if (rod == null)
                {
                    rod = GetComponent<FishingRod>();
                }

                return rod;
            }
        }

        /// <inheritdoc />
        public override void OnEquipped()
        {
            base.OnEquipped();
            Rod.NotifyEquipped();
        }

        /// <inheritdoc />
        public override void OnUseStarted()
        {
            Rod.BeginUse();
        }

        /// <inheritdoc />
        public override void OnUseReleased()
        {
            Rod.EndUse();
        }

        /// <inheritdoc />
        public override void OnUseCancelled()
        {
            Rod.CancelUse();
        }

        /// <inheritdoc />
        public override void OnDropped()
        {
            base.OnDropped();
            Rod.NotifyDropped();
        }
    }
}
