using UnityEngine;
using SunfishCreations.Controller;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Shows a <see cref="PromptUI"/> with a collect label while an item is inside the player's
    /// <see cref="InteractionAreaDetector"/>.
    /// </summary>
    public class ItemCollectPrompt : MonoBehaviour
    {
        private const string DefaultPromptLabel = "Collect";

        [Tooltip("Detector that reports items near the player. Resolved from this GameObject or its children if empty.")]
        [SerializeField] private InteractionAreaDetector areaDetector;

        [Tooltip("Prompt displayed while an item is in range. Use a different prompt than the fishing one so they do not fight over visibility. If empty, the scene prompt with the Item Collect role is used.")]
        [SerializeField] private PromptUI promptUI;

        [Tooltip("Text displayed on the prompt label.")]
        [SerializeField] private string promptLabel = DefaultPromptLabel;

        [Tooltip("Offset in canvas units (X right, Y up) from the player's screen position where the prompt is anchored.")]
        [SerializeField] private Vector2 promptOffset;

        private bool promptShown;

        private void Awake()
        {
            if (areaDetector == null)
            {
                areaDetector = GetComponentInChildren<InteractionAreaDetector>(true);
            }

            // A player added to a scene after its UI keeps working without linking it by hand.
            if (promptUI == null)
            {
                promptUI = PromptUI.FindInScene(PromptRole.ItemCollect);
            }
        }

        private void OnDisable()
        {
            HidePrompt();
        }

        private void Update()
        {
            if (promptUI == null || areaDetector == null)
            {
                return;
            }

            bool shouldShow = areaDetector.HasItemInRange;
            if (shouldShow)
            {
                promptUI.SetOffset(promptOffset);
            }

            if (shouldShow == promptShown)
            {
                return;
            }

            if (shouldShow)
            {
                promptShown = true;
                promptUI.Show(transform, promptOffset, promptLabel);
            }
            else
            {
                HidePrompt();
            }
        }

        private void HidePrompt()
        {
            promptShown = false;
            if (promptUI != null)
            {
                promptUI.Hide();
            }
        }
    }
}
