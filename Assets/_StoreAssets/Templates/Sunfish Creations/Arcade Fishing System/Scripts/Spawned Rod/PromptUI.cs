using UnityEngine;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Screen-space prompt with an icon and a custom label that follows a world target (the player's feet) while visible.
    /// The icon is an <see cref="InputActionIcon"/> child, which shows the button of the prompt's action.
    /// </summary>
    public class PromptUI : MonoBehaviour
    {
        [Tooltip("What this prompt is for. A player whose prompt is not assigned uses the prompt of the matching role found in the scene.")]
        [SerializeField] private PromptRole role = PromptRole.Fishing;

        [Tooltip("Rect that is moved to the target's screen position.")]
        [SerializeField] private RectTransform root;

        [Tooltip("Canvas group used to show and hide the prompt.")]
        [SerializeField] private CanvasGroup group;

        [Tooltip("Label that displays the prompt text.")]
        [SerializeField] private Text label;

        [Tooltip("Camera used to project the world position. Camera.main is used if empty.")]
        [SerializeField] private Camera uiCamera;

        private Transform followTarget;
        private Vector2 screenOffset;
        private Canvas parentCanvas;

        /// <summary>True while the prompt is visible.</summary>
        public bool IsVisible { get; private set; }

        /// <summary>What this prompt is used for.</summary>
        public PromptRole Role => role;

        /// <summary>Finds a prompt of the given role in the loaded scenes, including inactive ones.</summary>
        /// <param name="promptRole">Role the prompt must have.</param>
        /// <returns>The first matching prompt, or null if the scene has none.</returns>
        public static PromptUI FindInScene(PromptRole promptRole)
        {
            PromptUI[] prompts = FindObjectsByType<PromptUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (PromptUI prompt in prompts)
            {
                if (prompt.role == promptRole)
                {
                    return prompt;
                }
            }

            return null;
        }

        private void Awake()
        {
            if (root == null)
            {
                root = transform as RectTransform;
            }

            if (group == null)
            {
                group = GetComponent<CanvasGroup>();
            }

            parentCanvas = GetComponentInParent<Canvas>();
            ApplyVisibility(false);
        }

        /// <summary>Sets the text displayed by the prompt label.</summary>
        /// <param name="text">Text to display.</param>
        public void SetLabel(string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }

        /// <summary>Changes the screen offset of the prompt while it is following a target.</summary>
        /// <param name="offset">Offset in canvas units (X right, Y up) from the target's screen position.</param>
        public void SetOffset(Vector2 offset)
        {
            screenOffset = offset;
        }

        /// <summary>Shows the prompt and makes it follow the target.</summary>
        /// <param name="target">Transform to follow, usually the player root.</param>
        /// <param name="offset">Offset in canvas units (X right, Y up) from the target's screen position.</param>
        /// <param name="labelText">Text to display. The current label text is kept if null.</param>
        public void Show(Transform target, Vector2 offset, string labelText = null)
        {
            if (labelText != null)
            {
                SetLabel(labelText);
            }

            followTarget = target;
            screenOffset = offset;
            ApplyVisibility(true);
            UpdatePosition();
        }

        /// <summary>Hides the prompt.</summary>
        public void Hide()
        {
            followTarget = null;
            ApplyVisibility(false);
        }

        private void LateUpdate()
        {
            if (IsVisible)
            {
                UpdatePosition();
            }
        }

        private void ApplyVisibility(bool visible)
        {
            IsVisible = visible;
            if (group != null)
            {
                group.alpha = visible ? 1f : 0f;
            }
            else if (root != null)
            {
                root.gameObject.SetActive(visible);
            }
        }

        private void UpdatePosition()
        {
            Camera worldCamera = uiCamera != null ? uiCamera : Camera.main;
            if (followTarget == null || worldCamera == null || root == null)
            {
                return;
            }

            Vector3 screenPoint = worldCamera.WorldToScreenPoint(followTarget.position);
            if (screenPoint.z <= 0f)
            {
                // A zoomed-in camera can have the feet behind it. Keep the prompt visible at the bottom of the screen.
                screenPoint = new Vector3(Screen.width * 0.5f, 0f, 0f);
            }

            RectTransform parentRect = root.parent as RectTransform;
            bool overlay = parentCanvas == null || parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
            Camera canvasCamera = overlay ? null : parentCanvas.worldCamera;
            if (parentRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, canvasCamera, out Vector2 localPoint))
            {
                // Clamp inside the canvas: with the camera zoomed in, the feet fall below the bottom of the screen.
                Vector2 position = localPoint + screenOffset;
                Vector2 min = parentRect.rect.min + Vector2.Scale(root.rect.size, root.pivot);
                Vector2 max = parentRect.rect.max - Vector2.Scale(root.rect.size, Vector2.one - root.pivot);
                position.x = Mathf.Clamp(position.x, min.x, Mathf.Max(min.x, max.x));
                position.y = Mathf.Clamp(position.y, min.y, Mathf.Max(min.y, max.y));
                root.localPosition = new Vector3(position.x, position.y, root.localPosition.z);
            }
        }
    }
}
