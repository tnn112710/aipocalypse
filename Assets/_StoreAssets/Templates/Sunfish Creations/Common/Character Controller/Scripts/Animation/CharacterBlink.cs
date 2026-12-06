using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Makes a character blink at random intervals by driving a "Blink" blendshape on its face mesh.
    /// Works on any character whose skinned mesh has a blendshape named "Blink" (0 = open, 100 = closed).
    /// </summary>
    public class CharacterBlink : MonoBehaviour
    {
        private const string BlinkBlendShapeName = "Blink";
        private const float OpenWeight = 0f;
        private const float ClosedWeight = 100f;

        // Share of a blink spent closing; the rest is spent opening, which reads more natural when slower.
        private const float ClosingShare = 0.4f;

        // Chance that a blink is immediately followed by a second one, and the open pause between them.
        private const float DoubleBlinkChance = 0.15f;
        private const float DoubleBlinkGap = 0.08f;

        private const float MinIntervalLimit = 0.5f;
        private const float MaxIntervalLimit = 15f;
        private const float MinDurationLimit = 0.05f;
        private const float MaxDurationLimit = 0.5f;

        [Tooltip("Skinned mesh with a \"Blink\" blendshape. Found on this object or its children when empty.")]
        [SerializeField] private SkinnedMeshRenderer faceRenderer;

        [Tooltip("Random time in seconds between blinks.")]
        [MinMaxRange(MinIntervalLimit, MaxIntervalLimit)]
        [SerializeField] private Vector2 blinkInterval = new Vector2(2f, 6f);

        [Tooltip("How long one blink takes, from open to closed and back, in seconds.")]
        [Range(MinDurationLimit, MaxDurationLimit)]
        [SerializeField] private float blinkDuration = 0.15f;

        private int blinkBlendShapeIndex = -1;
        private float timeUntilNextBlink;
        private float blinkElapsed;
        private bool isBlinking;
        private bool eyesHeldClosed;

        /// <summary>True while the eyes are being held closed by <see cref="SetEyesClosed"/>.</summary>
        public bool EyesHeldClosed => eyesHeldClosed;

        /// <summary>Starts a blink right away, unless the eyes are held closed.</summary>
        public void Blink()
        {
            if (blinkBlendShapeIndex < 0 || eyesHeldClosed)
            {
                return;
            }

            isBlinking = true;
            blinkElapsed = 0f;
        }

        /// <summary>Holds the eyes closed (for example for sleeping or cutscenes) or releases them back to normal blinking.</summary>
        /// <param name="closed">True to keep the eyes closed, false to resume blinking.</param>
        public void SetEyesClosed(bool closed)
        {
            eyesHeldClosed = closed;
            isBlinking = false;
            ScheduleNextBlink();
            ApplyWeight(closed ? ClosedWeight : OpenWeight);
        }

        private void OnEnable()
        {
            if (faceRenderer == null)
            {
                faceRenderer = FindRendererWithBlinkShape();
            }

            blinkBlendShapeIndex = faceRenderer != null && faceRenderer.sharedMesh != null
                ? faceRenderer.sharedMesh.GetBlendShapeIndex(BlinkBlendShapeName)
                : -1;

            if (blinkBlendShapeIndex < 0)
            {
                Debug.LogWarning($"{nameof(CharacterBlink)} on {name} needs a SkinnedMeshRenderer with a \"{BlinkBlendShapeName}\" blendshape.", this);
                enabled = false;
                return;
            }

            isBlinking = false;
            ScheduleNextBlink();
            ApplyWeight(eyesHeldClosed ? ClosedWeight : OpenWeight);
        }

        private void OnDisable()
        {
            // Play Mode can restart without a domain or scene reload, so never leave the eyes closed.
            isBlinking = false;
            ApplyWeight(OpenWeight);
        }

        private void LateUpdate()
        {
            if (eyesHeldClosed)
            {
                return;
            }

            if (!isBlinking)
            {
                timeUntilNextBlink -= Time.deltaTime;
                if (timeUntilNextBlink <= 0f)
                {
                    Blink();
                }

                return;
            }

            blinkElapsed += Time.deltaTime;
            float progress = blinkElapsed / Mathf.Max(blinkDuration, MinDurationLimit);

            if (progress >= 1f)
            {
                isBlinking = false;
                ApplyWeight(OpenWeight);

                bool doubleBlink = Random.value < DoubleBlinkChance;
                timeUntilNextBlink = doubleBlink ? DoubleBlinkGap : RandomInterval();
                return;
            }

            ApplyWeight(Mathf.Lerp(OpenWeight, ClosedWeight, EvaluateClosedAmount(progress)));
        }

        /// <summary>Closed amount (0 open, 1 closed) along a blink: a quick ease in to closed, then a slower ease back open.</summary>
        private static float EvaluateClosedAmount(float progress)
        {
            if (progress < ClosingShare)
            {
                return Mathf.SmoothStep(0f, 1f, progress / ClosingShare);
            }

            return 1f - Mathf.SmoothStep(0f, 1f, (progress - ClosingShare) / (1f - ClosingShare));
        }

        private void ScheduleNextBlink()
        {
            timeUntilNextBlink = RandomInterval();
        }

        private float RandomInterval()
        {
            return Random.Range(Mathf.Min(blinkInterval.x, blinkInterval.y), Mathf.Max(blinkInterval.x, blinkInterval.y));
        }

        private void ApplyWeight(float weight)
        {
            if (faceRenderer != null && blinkBlendShapeIndex >= 0)
            {
                faceRenderer.SetBlendShapeWeight(blinkBlendShapeIndex, weight);
            }
        }

        private SkinnedMeshRenderer FindRendererWithBlinkShape()
        {
            foreach (SkinnedMeshRenderer candidate in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (candidate.sharedMesh != null && candidate.sharedMesh.GetBlendShapeIndex(BlinkBlendShapeName) >= 0)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
