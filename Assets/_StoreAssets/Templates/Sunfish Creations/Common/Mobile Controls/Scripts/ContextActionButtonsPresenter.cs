using UnityEngine;
using UnityEngine.UI;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// Chooses which context buttons are visible. Grab appears only while a collectable is in range and nothing is held,
    /// Use and Drop appear while an item is held, a running session keeps Use visible and can add Secondary Action, and a
    /// registered <see cref="IMobileContextAction"/> takes the Grab slot when nothing else needs it. The Jump button is always visible and is not managed here.
    /// </summary>
    public class ContextActionButtonsPresenter : MonoBehaviour
    {
        private const float PlayerSearchIntervalSeconds = 0.5f;

        [Tooltip("Button object that grabs the closest collectable. Shown only while a collectable is in range and no item is held.")]
        [SerializeField] private GameObject grabButton;

        [Tooltip("Button object that uses the held item. Shown while an item is held.")]
        [SerializeField] private GameObject useButton;

        [Tooltip("Image on the Use button that shows the held item icon. Keeps its own sprite when the held item has no icon.")]
        [SerializeField] private Image useButtonIcon;

        [Tooltip("Button object that performs the available context action, such as starting to fish. Shown when no collectable is in range and no item is held.")]
        [SerializeField] private ContextActionButton contextButton;

        [Tooltip("Image on the context button that shows the action icon. Keeps its own sprite when the action has no icon.")]
        [SerializeField] private Image contextButtonIcon;

        [Tooltip("Button object for the running session's secondary action. Shown while the session reports it is available.")]
        [SerializeField] private GameObject secondaryActionButton;

        [Tooltip("Button object that drops the held item. Shown while an item is held.")]
        [SerializeField] private GameObject dropButton;

        [Tooltip("Detects collectables near the player. Found in the scene automatically when empty.")]
        [SerializeField] private InteractionAreaDetector areaDetector;

        [Tooltip("Tracks the held item. Found in the scene automatically when empty.")]
        [SerializeField] private ItemManager itemManager;

        private float nextPlayerSearchTime;
        private Sprite defaultUseIcon;
        private Sprite defaultContextIcon;

        private void OnEnable()
        {
            nextPlayerSearchTime = 0f;
            if (useButtonIcon != null && defaultUseIcon == null)
            {
                defaultUseIcon = useButtonIcon.sprite;
            }

            if (contextButtonIcon != null && defaultContextIcon == null)
            {
                defaultContextIcon = contextButtonIcon.sprite;
            }

            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        /// <summary>Re-reads the player's state and updates which buttons are visible.</summary>
        public void Refresh()
        {
            ResolvePlayerReferences();

            bool hasItemInRange = areaDetector != null && areaDetector.HasItemInRange;
            bool isHoldingItem = itemManager != null && itemManager.HasEquippedItem;

            bool isInSession = MobileContextActions.TryGetActiveSession(out IMobileSessionControls session);

            SetVisible(grabButton, hasItemInRange && !isHoldingItem && !isInSession);
            SetVisible(useButton, isHoldingItem || isInSession);
            SetVisible(dropButton, isHoldingItem && !isInSession);
            SetVisible(secondaryActionButton, isInSession && session.IsSecondaryActionAvailable);
            UpdateUseIcon(isHoldingItem, session);
            UpdateContextButton(!hasItemInRange && !isHoldingItem && !isInSession);
        }

        // Offers the first available registered action while the Grab slot is free.
        private void UpdateContextButton(bool slotIsFree)
        {
            if (contextButton == null)
            {
                return;
            }

            IMobileContextAction action = null;
            bool hasAction = slotIsFree && MobileContextActions.TryGetAvailable(out action);
            SetVisible(contextButton.gameObject, hasAction);
            contextButton.Action = action;

            if (hasAction && contextButtonIcon != null)
            {
                Sprite icon = action.Icon != null ? action.Icon : defaultContextIcon;
                if (contextButtonIcon.sprite != icon)
                {
                    contextButtonIcon.sprite = icon;
                }
            }
        }

        // Shows the held item's own icon on the Use button, falling back to the default Use icon.
        private void UpdateUseIcon(bool isHoldingItem, IMobileSessionControls session)
        {
            if (useButtonIcon == null || (!isHoldingItem && session == null))
            {
                return;
            }

            // The held item's icon wins, then the running session's icon, then the default Use icon.
            Sprite icon = isHoldingItem ? itemManager.EquippedItem.ItemIcon : null;
            if (icon == null && session != null)
            {
                icon = session.UseIcon;
            }

            if (icon == null)
            {
                icon = defaultUseIcon;
            }

            if (useButtonIcon.sprite != icon)
            {
                useButtonIcon.sprite = icon;
            }
        }

        // The player can be spawned after the UI, so keep looking, but not every frame.
        private void ResolvePlayerReferences()
        {
            if ((areaDetector != null && itemManager != null) || Time.unscaledTime < nextPlayerSearchTime)
            {
                return;
            }

            nextPlayerSearchTime = Time.unscaledTime + PlayerSearchIntervalSeconds;

            if (areaDetector == null)
            {
                areaDetector = FindFirstObjectByType<InteractionAreaDetector>();
            }

            if (itemManager == null)
            {
                itemManager = FindFirstObjectByType<ItemManager>();
            }
        }

        private static void SetVisible(GameObject button, bool visible)
        {
            if (button != null && button.activeSelf != visible)
            {
                button.SetActive(visible);
            }
        }
    }
}
