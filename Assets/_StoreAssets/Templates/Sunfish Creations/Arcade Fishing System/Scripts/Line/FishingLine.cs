using System.Collections;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Draws a sagging fishing line between the rod tip and the bobber tip using a <see cref="LineRenderer"/>.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    [DefaultExecutionOrder(DefaultExecutionOrder)]
    public class FishingLine : MonoBehaviour
    {
        private const int DefaultExecutionOrder = 2001;
        private const float DefaultSagAmount = 0.15f;
        private const int DefaultLineSegments = 10;
        private const float DefaultFadeDuration = 0.4f;
        private const int MinLineSegments = 2;
        private const float SagReferenceDistance = 10f;
        private const float ParabolaFactor = 4f;

        [Tooltip("The tip of the fishing rod where the line starts.")]
        [SerializeField] private Transform rodTip;

        [Tooltip("The tip of the bobber where the line ends.")]
        [SerializeField] private Transform bobberTip;

        [Tooltip("How much the fishing line droops (higher values = more sag).")]
        [Min(0f)]
        [SerializeField] private float sagAmount = DefaultSagAmount;

        [Tooltip("Number of segments used to draw the line curve (more segments = smoother curve).")]
        [Min(MinLineSegments)]
        [SerializeField] private int lineSegments = DefaultLineSegments;

        [Tooltip("Seconds to wait after the bobber starts retracting before the line begins to fade. Zero fades immediately.")]
        [Min(0f)]
        [SerializeField] private float fadeStartDelay;

        [Tooltip("How long the fade-out takes, in seconds. The line gets thinner and more transparent over this time.")]
        [Min(0f)]
        [SerializeField] private float fadeDuration = DefaultFadeDuration;

        private LineRenderer line;
        private Coroutine fadeRoutine;
        private bool baseCaptured;
        private float baseWidthMultiplier;
        private Color baseStartColor;
        private Color baseEndColor;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = lineSegments;
            line.enabled = false;
        }

        /// <summary>Sets the two transforms the line is drawn between.</summary>
        /// <param name="newRodTip">Start of the line.</param>
        /// <param name="newBobberTip">End of the line.</param>
        public void SetEndpoints(Transform newRodTip, Transform newBobberTip)
        {
            rodTip = newRodTip;
            bobberTip = newBobberTip;
        }

        /// <summary>Shows or hides the line.</summary>
        /// <param name="visible">True to render the line.</param>
        public void SetVisible(bool visible)
        {
            if (line == null)
            {
                line = GetComponent<LineRenderer>();
            }

            StopFade();
            ApplyFade(1f);
            line.enabled = visible;
            if (visible)
            {
                DrawCurvedLine();
            }
        }

        /// <summary>
        /// Fades the line out (alpha and thickness) and then hides it, using the configured delay and duration.
        /// Does nothing if the line is hidden or already fading.
        /// </summary>
        public void FadeOut()
        {
            if (line == null)
            {
                line = GetComponent<LineRenderer>();
            }

            if (!line.enabled || fadeRoutine != null)
            {
                return;
            }

            if ((fadeDuration <= 0f && fadeStartDelay <= 0f) || !isActiveAndEnabled)
            {
                SetVisible(false);
                return;
            }

            fadeRoutine = StartCoroutine(FadeRoutine(fadeStartDelay, fadeDuration));
        }

        private IEnumerator FadeRoutine(float delay, float duration)
        {
            float waited = 0f;
            while (waited < delay)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                ApplyFade(1f - Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            fadeRoutine = null;
            line.enabled = false;
            ApplyFade(1f);
        }

        private void StopFade()
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
        }

        private void ApplyFade(float alpha)
        {
            if (!baseCaptured)
            {
                baseWidthMultiplier = line.widthMultiplier;
                baseStartColor = line.startColor;
                baseEndColor = line.endColor;
                baseCaptured = true;
            }

            line.widthMultiplier = baseWidthMultiplier * alpha;
            Color start = baseStartColor;
            Color end = baseEndColor;
            start.a *= alpha;
            end.a *= alpha;
            line.startColor = start;
            line.endColor = end;
        }

        private void LateUpdate()
        {
            if (line.enabled)
            {
                DrawCurvedLine();
            }
        }

        private void DrawCurvedLine()
        {
            if (rodTip == null || bobberTip == null)
            {
                return;
            }

            if (line.positionCount != lineSegments)
            {
                line.positionCount = lineSegments;
            }

            Vector3 startPosition = rodTip.position;
            Vector3 endPosition = bobberTip.position;
            float currentSag = sagAmount * (Vector3.Distance(startPosition, endPosition) / SagReferenceDistance);

            for (int i = 0; i < lineSegments; i++)
            {
                float t = (float)i / (lineSegments - 1);
                Vector3 point = Vector3.Lerp(startPosition, endPosition, t);
                point.y -= currentSag * ParabolaFactor * t * (1f - t);
                line.SetPosition(i, point);
            }
        }
    }
}
