using System.Collections;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>A rod bend pose that can be previewed in Play Mode from the <see cref="FishingRodBend"/> inspector.</summary>
    public enum FishingRodBendPose
    {
        Windup,
        Release,
        PostCast,
        HardBite,
        PullBack
    }

    /// <summary>
    /// Bends the rod bones for the cast, the fish bite and the catch pull. Driven by <see cref="FishingSession"/>.
    /// In Play Mode its inspector previews each bend pose live while the values are tuned.
    /// </summary>
    public class FishingRodBend : MonoBehaviour
    {
        private const float AngleTolerance = 0.1f;
        private const float FrameRateReference = 60f;
        private const float OvershootFactor = 0.2f;
        private const float OvershootHoldSeconds = 0.05f;
        private const float AxisThreshold = 0.5f;

        [Header("Rod Bones")]
        [Tooltip("Rod bones ordered from the handle to the tip.")]
        [SerializeField] private Transform[] rodBones;

        [Tooltip("How the bend spreads along the rod (0 = handle, 1 = tip).")]
        [SerializeField] private AnimationCurve bendDistribution = AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f);

        [Tooltip("Local axis of the bones that is rotated to bend the rod (X, Y or Z set to 1).")]
        [SerializeField] private Vector3 bendAxis = Vector3.up;

        [Header("Cast Bend")]
        [Tooltip("Maximum angle the rod bends backward during the windup.")]
        [Range(10f, 60f)]
        [SerializeField] private float maxWindupBend = 20f;

        [Tooltip("Maximum angle the rod bends forward during the release.")]
        [Range(15f, 90f)]
        [SerializeField] private float maxReleaseBend = 15f;

        [Tooltip("How fast the rod bends back during the windup.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float windupSpeed = 1.29f;

        [Tooltip("How fast the rod snaps forward during the release.")]
        [Range(0.1f, 15f)]
        [SerializeField] private float releaseSpeed = 1f;

        [Tooltip("How fast the rod returns to neutral.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float returnSpeed = 0.39f;

        [Tooltip("Pause in seconds at full windup before the release.")]
        [Range(0f, 1f)]
        [SerializeField] private float windupPauseDuration = 0.425f;

        [Tooltip("Multiplier for the cast bend angles.")]
        [Range(0.1f, 3f)]
        [SerializeField] private float castStrength = 1f;

        [Tooltip("Multiplier for the cast bend speeds.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float castSpeed = 5.35f;

        [Header("Post Cast Bend")]
        [Tooltip("Keep the rod slightly bent after the cast, as if the line is under tension.")]
        [SerializeField] private bool enablePostCastBend = true;

        [Tooltip("Forward angle kept after the cast.")]
        [Range(0f, 30f)]
        [SerializeField] private float postCastBendAngle = 8f;

        [Tooltip("How fast the rod settles into the post cast bend.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float postCastSettleSpeed = 2f;

        [Header("Fish Bite")]
        [Tooltip("Forward angle when a fish bites.")]
        [Range(0f, 60f)]
        [SerializeField] private float hardBiteBendAngle = 35f;

        [Tooltip("How fast the rod bends to the bite angle.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float hardBiteSpeed = 1.43f;

        [Header("Catch Pull")]
        [Tooltip("Forward angle when the fish is pulled in.")]
        [Range(15f, 60f)]
        [SerializeField] private float pullBackBendAngle = 35f;

        [Tooltip("How fast the rod bends during the pull.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float pullBackSpeed = 1.5f;

        [Tooltip("Seconds the pull bend is held.")]
        [Range(0.1f, 3f)]
        [SerializeField] private float pullBackHoldDuration = 0.1f;

        [Tooltip("How fast the rod returns after the pull.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float pullBackReturnSpeed = 10f;

        private Vector3[] originalRotations;
        private Coroutine activeRoutine;

        /// <summary>True while the rod holds a pose set by <see cref="PreviewBend"/>. Any real bend ends the preview.</summary>
        public bool IsPreviewing { get; private set; }

        private void Awake()
        {
            CacheOriginalRotations();
        }

        private void OnDisable()
        {
            ResetToNeutral();
        }

        /// <summary>Plays the windup, release and settle sequence of a cast.</summary>
        public void PlayCastBend()
        {
            StartRoutine(CastRoutine());
        }

        /// <summary>
        /// Bends the rod back for the windup of a cast and holds it there until <see cref="PlayCastReleaseBend"/>.
        /// For casts whose windup length is driven from outside, such as a charged aim.
        /// </summary>
        public void PlayCastWindupBend()
        {
            StartRoutine(CastWindupRoutine());
        }

        /// <summary>Snaps the rod forward from its current bend for the release of a cast, then settles it.</summary>
        public void PlayCastReleaseBend()
        {
            StartRoutine(CastReleaseRoutine());
        }

        /// <summary>Bends the rod to the bite angle and holds it.</summary>
        public void PlayHardBiteBend()
        {
            StartRoutine(BendToAngleRoutine(hardBiteBendAngle, hardBiteSpeed));
        }

        /// <summary>Bends the rod for the catch pull, holds it briefly, then returns to neutral.</summary>
        public void PlayPullBackBend()
        {
            StartRoutine(PullBackRoutine());
        }

        /// <summary>Smoothly returns the rod to its neutral pose.</summary>
        public void ReturnToNeutral()
        {
            StartRoutine(ReturnToNeutralRoutine());
        }

        /// <summary>Stops any bend and snaps the rod back to its neutral pose.</summary>
        public void ResetToNeutral()
        {
            IsPreviewing = false;
            StopActiveRoutine();
            ApplyNeutralPose();
        }

        /// <summary>
        /// Holds the rod at a fraction of a bend pose, for tuning the bend values in Play Mode.
        /// Stops any running bend. The preview lasts until a real bend starts or <see cref="ResetToNeutral"/> is called.
        /// </summary>
        /// <param name="pose">The bend pose to show.</param>
        /// <param name="amount">0 = neutral, 1 = the full angle of the pose.</param>
        public void PreviewBend(FishingRodBendPose pose, float amount)
        {
            if (!isActiveAndEnabled || rodBones == null)
            {
                return;
            }

            CacheOriginalRotations();
            StopActiveRoutine();
            IsPreviewing = true;
            ApplyBend(GetPoseAngle(pose) * Mathf.Clamp01(amount));
        }

        /// <summary>Returns the full angle in degrees of a bend pose with the current values. Negative bends backward.</summary>
        public float GetPoseAngle(FishingRodBendPose pose)
        {
            switch (pose)
            {
                case FishingRodBendPose.Windup:
                    return -maxWindupBend * castStrength;
                case FishingRodBendPose.Release:
                    return maxReleaseBend * castStrength;
                case FishingRodBendPose.PostCast:
                    return enablePostCastBend ? postCastBendAngle : 0f;
                case FishingRodBendPose.HardBite:
                    return hardBiteBendAngle;
                case FishingRodBendPose.PullBack:
                    return pullBackBendAngle;
                default:
                    return 0f;
            }
        }

        private void StartRoutine(IEnumerator routine)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            IsPreviewing = false;
            CacheOriginalRotations();
            StopActiveRoutine();
            activeRoutine = StartCoroutine(routine);
        }

        private void StopActiveRoutine()
        {
            if (activeRoutine != null)
            {
                StopCoroutine(activeRoutine);
                activeRoutine = null;
            }
        }

        private IEnumerator CastRoutine()
        {
            yield return WindupBend(0f);
            yield return new WaitForSeconds(windupPauseDuration);
            yield return ReleaseBend(-maxWindupBend * castStrength);
            activeRoutine = null;
        }

        private IEnumerator CastWindupRoutine()
        {
            yield return WindupBend(GetCurrentBend());
            activeRoutine = null;
        }

        private IEnumerator CastReleaseRoutine()
        {
            yield return ReleaseBend(GetCurrentBend());
            activeRoutine = null;
        }

        // Bends back to the windup angle and stays there.
        private IEnumerator WindupBend(float startBend)
        {
            float currentBend = startBend;
            float targetBend = -maxWindupBend * castStrength;
            while (Mathf.Abs(currentBend) < Mathf.Abs(targetBend))
            {
                currentBend = MoveBend(currentBend, targetBend, windupSpeed * castSpeed);
                ApplyBend(currentBend);
                yield return null;
            }
        }

        // Snaps forward past the release angle, then settles into the post cast bend or neutral.
        private IEnumerator ReleaseBend(float startBend)
        {
            float currentBend = startBend;
            float targetBend = maxReleaseBend * castStrength;
            while (Mathf.Abs(currentBend - targetBend) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, targetBend, releaseSpeed * castSpeed);
                ApplyBend(currentBend);
                yield return null;
            }

            ApplyBend(targetBend + targetBend * OvershootFactor);
            yield return new WaitForSeconds(OvershootHoldSeconds);

            float finalTarget = enablePostCastBend ? postCastBendAngle : 0f;
            float settleSpeed = (enablePostCastBend ? postCastSettleSpeed : returnSpeed) * castSpeed;
            while (Mathf.Abs(currentBend - finalTarget) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, finalTarget, settleSpeed);
                ApplyBend(currentBend);
                yield return null;
            }

            if (!enablePostCastBend)
            {
                ApplyNeutralPose();
            }
        }

        private IEnumerator BendToAngleRoutine(float targetAngle, float speed)
        {
            float currentBend = GetCurrentBend();
            while (Mathf.Abs(currentBend - targetAngle) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, targetAngle, speed);
                ApplyBend(currentBend);
                yield return null;
            }

            activeRoutine = null;
        }

        private IEnumerator PullBackRoutine()
        {
            float currentBend = GetCurrentBend();
            while (Mathf.Abs(currentBend - pullBackBendAngle) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, pullBackBendAngle, pullBackSpeed);
                ApplyBend(currentBend);
                yield return null;
            }

            yield return new WaitForSeconds(pullBackHoldDuration);

            while (Mathf.Abs(currentBend) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, 0f, pullBackReturnSpeed);
                ApplyBend(currentBend);
                yield return null;
            }

            ApplyNeutralPose();
            activeRoutine = null;
        }

        private IEnumerator ReturnToNeutralRoutine()
        {
            float currentBend = GetCurrentBend();
            while (Mathf.Abs(currentBend) > AngleTolerance)
            {
                currentBend = MoveBend(currentBend, 0f, returnSpeed * castSpeed);
                ApplyBend(currentBend);
                yield return null;
            }

            ApplyNeutralPose();
            activeRoutine = null;
        }

        private static float MoveBend(float current, float target, float speed)
        {
            return Mathf.MoveTowards(current, target, speed * Time.deltaTime * FrameRateReference);
        }

        private void CacheOriginalRotations()
        {
            if (originalRotations != null && originalRotations.Length == rodBones.Length)
            {
                return;
            }

            originalRotations = new Vector3[rodBones.Length];
            for (int i = 0; i < rodBones.Length; i++)
            {
                originalRotations[i] = rodBones[i] != null ? rodBones[i].localEulerAngles : Vector3.zero;
            }
        }

        private void ApplyBend(float bendAngle)
        {
            for (int i = 0; i < rodBones.Length; i++)
            {
                if (rodBones[i] == null)
                {
                    continue;
                }

                float normalizedPosition = rodBones.Length > 1 ? (float)i / (rodBones.Length - 1) : 1f;
                float boneBend = bendAngle * bendDistribution.Evaluate(normalizedPosition);
                Vector3 rotation = originalRotations[i];

                if (bendAxis.y > AxisThreshold)
                {
                    rotation.y += boneBend;
                }
                else if (bendAxis.x > AxisThreshold)
                {
                    rotation.x += boneBend;
                }
                else if (bendAxis.z > AxisThreshold)
                {
                    rotation.z += boneBend;
                }

                rodBones[i].localEulerAngles = rotation;
            }
        }

        private float GetCurrentBend()
        {
            if (rodBones.Length == 0 || rodBones[rodBones.Length - 1] == null)
            {
                return 0f;
            }

            int tip = rodBones.Length - 1;
            Vector3 current = rodBones[tip].localEulerAngles;
            Vector3 original = originalRotations[tip];

            if (bendAxis.y > AxisThreshold)
            {
                return Mathf.DeltaAngle(original.y, current.y);
            }

            if (bendAxis.x > AxisThreshold)
            {
                return Mathf.DeltaAngle(original.x, current.x);
            }

            return bendAxis.z > AxisThreshold ? Mathf.DeltaAngle(original.z, current.z) : 0f;
        }

        private void ApplyNeutralPose()
        {
            if (originalRotations == null)
            {
                return;
            }

            for (int i = 0; i < rodBones.Length && i < originalRotations.Length; i++)
            {
                if (rodBones[i] != null)
                {
                    rodBones[i].localEulerAngles = originalRotations[i];
                }
            }
        }
    }
}
