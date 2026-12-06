using SunfishCreations.Controller;
using SunfishCreations.Controller.Mobile;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Shows a <see cref="FishingSession"/> on the Sunfish mobile controls: keeps the Use button available while the
    /// session runs, with the rod's icon, and shows the Reel button while the fish can be reeled in.
    /// </summary>
    public class FishingSessionMobileControls : MonoBehaviour, IMobileSessionControls
    {
        [Tooltip("Fishing session shown on the mobile controls. Resolved from this GameObject if empty.")]
        [SerializeField] private FishingSession session;

        /// <summary>True while the session runs, so the mobile Use button stays available to hook the fish.</summary>
        public bool IsSessionActive => session != null && session.IsActive;

        /// <summary>Icon of the rod in use, shown on the mobile Use button.</summary>
        public Sprite UseIcon
        {
            get
            {
                FishingRodBend rodBend = session != null ? session.RodBend : null;
                Item rodItem = rodBend != null ? rodBend.GetComponentInParent<Item>() : null;
                return rodItem != null ? rodItem.ItemIcon : null;
            }
        }

        /// <summary>True while the fish can be reeled in, so the mobile Secondary Action button is shown for reeling.</summary>
        public bool IsSecondaryActionAvailable => session != null && session.CanReel;

        private void Awake()
        {
            if (session == null)
            {
                session = FishingComponentLookup.Find<FishingSession>(this);
            }
        }

        private void OnEnable()
        {
            MobileContextActions.Register(this);
        }

        private void OnDisable()
        {
            MobileContextActions.Unregister(this);
        }
    }
}
