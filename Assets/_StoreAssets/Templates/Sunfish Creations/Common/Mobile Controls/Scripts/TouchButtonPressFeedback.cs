using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// Visual feedback for on-screen buttons: shrinks and tints the button while a finger is on it.
    /// Works alongside any pointer-driven button component on the same GameObject, and restores the released look
    /// when disabled so a button hidden while held does not come back stuck in the pressed state.
    /// </summary>
    [DisallowMultipleComponent]
    public class TouchButtonPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float ReleasedProgress = 0f;
        private const float PressedProgress = 1f;
        private const float MinimumPressedScale = 0.5f;
        private const float MaximumPressedScale = 1f;
        private const bool IgnoreTimeScale = true;
        private const bool TintAlpha = true;
        private const float DefaultPressedScale = 0.88f;
        private const float DefaultTransitionDuration = 0.06f;
        private static readonly Color DefaultPressedTint = new Color(0.7f, 0.7f, 0.7f, 1f);

        [Tooltip("Transform scaled down while pressed. Uses this object's transform when empty.")]
        [SerializeField] private RectTransform scaleTarget;

        [Tooltip("Graphics tinted while pressed. Uses every graphic on this object and its children when empty.")]
        [SerializeField] private Graphic[] tintTargets;

        [Tooltip("Scale multiplier applied to the scale target while pressed.")]
        [Range(MinimumPressedScale, MaximumPressedScale)]
        [SerializeField] private float pressedScale = DefaultPressedScale;

        [Tooltip("Color multiplied over the tint targets while pressed.")]
        [SerializeField] private Color pressedTint = DefaultPressedTint;

        [Tooltip("Seconds the transition between the released and pressed look takes. Unaffected by time scale.")]
        [Min(0f)]
        [SerializeField] private float transitionDuration = DefaultTransitionDuration;

        private Vector3 releasedScale;
        private float currentProgress;
        private int pressingPointerCount;

        private void Awake()
        {
            if (scaleTarget == null)
            {
                scaleTarget = transform as RectTransform;
            }

            if (tintTargets == null || tintTargets.Length == 0)
            {
                tintTargets = GetComponentsInChildren<Graphic>(true);
            }

            releasedScale = scaleTarget.localScale;
        }

        private void OnDisable()
        {
            pressingPointerCount = 0;
            ApplyProgress(ReleasedProgress);
            ApplyTint(Color.white, 0f);
        }

        private void Update()
        {
            float targetProgress = pressingPointerCount > 0 ? PressedProgress : ReleasedProgress;
            if (Mathf.Approximately(currentProgress, targetProgress))
            {
                return;
            }

            float step = transitionDuration > 0f ? Time.unscaledDeltaTime / transitionDuration : PressedProgress;
            ApplyProgress(Mathf.MoveTowards(currentProgress, targetProgress, step));
        }

        /// <summary>Switches to the pressed look when the first finger touches the button.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            pressingPointerCount++;
            if (pressingPointerCount == 1)
            {
                ApplyTint(pressedTint, transitionDuration);
            }
        }

        /// <summary>Returns to the released look when the last finger leaves the button.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (pressingPointerCount == 0)
            {
                return;
            }

            pressingPointerCount--;
            if (pressingPointerCount == 0)
            {
                ApplyTint(Color.white, transitionDuration);
            }
        }

        private void ApplyProgress(float progress)
        {
            currentProgress = progress;
            if (scaleTarget != null)
            {
                scaleTarget.localScale = releasedScale * Mathf.Lerp(MaximumPressedScale, pressedScale, progress);
            }
        }

        // Tints through the canvas renderer, like Selectable does, so the graphics' own colors stay untouched.
        private void ApplyTint(Color tint, float duration)
        {
            if (tintTargets == null)
            {
                return;
            }

            foreach (Graphic graphic in tintTargets)
            {
                if (graphic != null)
                {
                    graphic.CrossFadeColor(tint, duration, IgnoreTimeScale, TintAlpha);
                }
            }
        }
    }
}
