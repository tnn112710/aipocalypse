using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Shows a notice only while a <see cref="FishingRodIK"/> has the character frozen in an IK configure mode
    /// (Loop IK time freeze or Reeling IK pose hold).
    /// Place it on an always-active object (such as the canvas root), since the notice itself starts hidden.
    /// </summary>
    public class FishingIKConfigureInfoUI : MonoBehaviour
    {
        [Tooltip("Object shown while the character is frozen for a Loop IK or Reeling IK adjustment, and hidden otherwise.")]
        [SerializeField] private GameObject configureInfo;

        private void OnEnable()
        {
            RefreshVisibility();
        }

        // Update still runs at time scale zero, so the notice appears as soon as the freeze starts.
        private void Update()
        {
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            if (configureInfo == null)
            {
                return;
            }

            bool shouldShow = FishingRodIK.IsAnyRodInConfigureMode;
            if (configureInfo.activeSelf != shouldShow)
            {
                configureInfo.SetActive(shouldShow);
            }
        }
    }
}
