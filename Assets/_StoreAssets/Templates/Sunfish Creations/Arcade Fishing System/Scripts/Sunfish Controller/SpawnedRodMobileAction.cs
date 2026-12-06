using SunfishCreations.Controller;
using SunfishCreations.Controller.Mobile;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Offers the Spawned Rod fishing start on the Sunfish mobile context button, and hides the key prompt of the
    /// <see cref="SpawnedRodFishingController"/> while the mobile controls are active.
    /// </summary>
    public class SpawnedRodMobileAction : MonoBehaviour, IMobileContextAction
    {
        [Tooltip("Spawned Rod controller started by the mobile context button. Resolved from this GameObject if empty.")]
        [SerializeField] private SpawnedRodFishingController spawnedRodController;

        /// <summary>True while the player is in a trigger area and can start fishing.</summary>
        public bool IsAvailable => spawnedRodController != null && spawnedRodController.CanStartFishing();

        /// <summary>Icon of the spawned rod, shown on the mobile context button.</summary>
        public Sprite Icon
        {
            get
            {
                FishingRod rodPrefab = spawnedRodController != null ? spawnedRodController.RodPrefab : null;
                Item rodItem = rodPrefab != null ? rodPrefab.GetComponent<Item>() : null;
                return rodItem != null ? rodItem.ItemIcon : null;
            }
        }

        private void Awake()
        {
            if (spawnedRodController == null)
            {
                spawnedRodController = FishingComponentLookup.Find<SpawnedRodFishingController>(this);
            }
        }

        private void OnEnable()
        {
            MobileContextActions.Register(this);
        }

        private void OnDisable()
        {
            MobileContextActions.Unregister(this);
            if (spawnedRodController != null)
            {
                spawnedRodController.SuppressKeyPrompt = false;
            }
        }

        private void Update()
        {
            // The mobile controls offer a button instead of the key prompt.
            if (spawnedRodController != null)
            {
                spawnedRodController.SuppressKeyPrompt = MobileControlsController.AreControlsActive;
            }
        }

        /// <summary>Starts fishing when the mobile context button is tapped.</summary>
        public void Perform()
        {
            if (spawnedRodController != null)
            {
                spawnedRodController.BeginFishingFlow();
            }
        }
    }
}
