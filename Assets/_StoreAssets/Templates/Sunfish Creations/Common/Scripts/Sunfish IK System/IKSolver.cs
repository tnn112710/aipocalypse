using System.Collections;
using UnityEngine;

namespace SunfishCreations.IK
{
    /// <summary>
    /// Placed on the character. Applies two-bone hand IK in LateUpdate, after animation and constraints.
    /// Each solve starts from the clean animation pose, so the result never accumulates across frames.
    /// Pole vectors come from the character's orientation to avoid degenerate cross-product flips.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public class IKSolver : MonoBehaviour
    {
        private const int ExecutionOrder = 2000;
        private const float WeightCatchUpSpeed = 5f;
        private const float ReachEpsilon = 0.001f;
        private const float DegeneratePoleSqrMagnitude = 0.0001f;

        [Range(0f, 1f)]
        [Tooltip("Per-hand multiplier for the left hand. Set to 0 to disable left hand IK independently.")]
        [SerializeField] private float leftHandWeight = 1f;

        [Range(0f, 1f)]
        [Tooltip("Per-hand multiplier for the right hand. Set to 0 to disable right hand IK independently.")]
        [SerializeField] private float rightHandWeight = 1f;

        // Runtime weights eased toward the serialized target weights.
        private float currentLeftHandWeight;
        private float currentRightHandWeight;

        private IIKBridge activeBridge;
        private Animator animator;
        private Transform characterRoot;

        private Transform leftUpperArm;
        private Transform leftForearm;
        private Transform leftHand;
        private Transform rightUpperArm;
        private Transform rightForearm;
        private Transform rightHand;

        // Bind-pose bone lengths.
        private float leftUpperArmLength;
        private float leftLowerArmLength;
        private float rightUpperArmLength;
        private float rightLowerArmLength;

        // Post-animation local rotations, refreshed after each FixedUpdate.
        private Quaternion cachedLeftUpperArmRotation;
        private Quaternion cachedLeftForearmRotation;
        private Quaternion cachedLeftHandRotation;
        private Quaternion cachedRightUpperArmRotation;
        private Quaternion cachedRightForearmRotation;
        private Quaternion cachedRightHandRotation;

        private Coroutine cacheCoroutine;
        private Coroutine lerpCoroutine;

        // True while the weights ease to zero before the solver releases its bridge.
        private bool isFadingOut;

        /// <summary>Sets the left hand IK weight multiplier (0 to 1).</summary>
        public void SetLeftHandWeight(float weight) => leftHandWeight = weight;

        /// <summary>Returns the left hand IK weight multiplier.</summary>
        public float GetLeftHandWeight() => leftHandWeight;

        /// <summary>Sets the right hand IK weight multiplier (0 to 1).</summary>
        public void SetRightHandWeight(float weight) => rightHandWeight = weight;

        /// <summary>Returns the right hand IK weight multiplier.</summary>
        public float GetRightHandWeight() => rightHandWeight;

        private void Awake()
        {
            // The solver sits on the character root while the Animator usually lives on the model child.
            animator = GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                animator = GetComponentInParent<Animator>();
            }

            // Pole offsets are authored in the model's space, so keep using the Animator's transform.
            characterRoot = animator.transform;

            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftForearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);

            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightForearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);

            leftUpperArmLength = (leftForearm.position - leftUpperArm.position).magnitude;
            leftLowerArmLength = (leftHand.position - leftForearm.position).magnitude;
            rightUpperArmLength = (rightForearm.position - rightUpperArm.position).magnitude;
            rightLowerArmLength = (rightHand.position - rightForearm.position).magnitude;
        }

        /// <summary>Activates IK against the given bridge.</summary>
        public void Activate(IIKBridge bridge)
        {
            activeBridge = bridge;

            // Seed the cache so the first LateUpdate doesn't use zeroed quaternions.
            SnapshotRotations();

            StopLerp();
            isFadingOut = false;

            // Coroutines cannot start on an inactive object: snap to full weight and let OnEnable start the cache.
            if (!CanRunCoroutines)
            {
                currentLeftHandWeight = leftHandWeight;
                currentRightHandWeight = rightHandWeight;
                return;
            }

            StartCacheCoroutine();

            float lerpDuration = bridge.IKLerpDuration;
            if (lerpDuration > 0f)
            {
                lerpCoroutine = StartCoroutine(LerpWeights(leftHandWeight, rightHandWeight, lerpDuration, false));
            }
            else
            {
                currentLeftHandWeight = leftHandWeight;
                currentRightHandWeight = rightHandWeight;
            }
        }

        /// <summary>Deactivates IK, easing the weights to zero over the bridge's lerp duration.</summary>
        public void Deactivate()
        {
            StopLerp();

            // An inactive object cannot run the fade coroutine (for example during Play Mode exit), so snap off.
            float lerpDuration = activeBridge != null ? activeBridge.IKLerpDuration : 0f;
            if (lerpDuration > 0f && CanRunCoroutines)
            {
                isFadingOut = true;
                lerpCoroutine = StartCoroutine(LerpWeights(0f, 0f, lerpDuration, true));
            }
            else
            {
                FullyDeactivate();
            }
        }

        // While a hierarchy is being deactivated, isActiveAndEnabled stays true until this component's own OnDisable
        // runs, but activeInHierarchy is already false and StartCoroutine would fail.
        private bool CanRunCoroutines => isActiveAndEnabled && gameObject.activeInHierarchy;

        private void OnEnable()
        {
            // Resume an activation that was made, or kept, while this object was inactive.
            if (activeBridge != null)
            {
                StartCacheCoroutine();
            }
        }

        // Unity stops this object's coroutines on disable, so settle any running fade now: a fade-out completes,
        // a fade-in jumps to full weight. Otherwise the solver would stay half-faded with a stale bridge.
        private void OnDisable()
        {
            StopLerp();
            StopCacheCoroutine();

            if (isFadingOut)
            {
                FullyDeactivate();
            }
            else if (activeBridge != null)
            {
                currentLeftHandWeight = leftHandWeight;
                currentRightHandWeight = rightHandWeight;
            }
        }

        private void StartCacheCoroutine()
        {
            StopCacheCoroutine();
            cacheCoroutine = StartCoroutine(CacheRotationsAfterAnimation());
        }

        private void StopCacheCoroutine()
        {
            if (cacheCoroutine != null)
            {
                StopCoroutine(cacheCoroutine);
                cacheCoroutine = null;
            }
        }

        private void StopLerp()
        {
            if (lerpCoroutine != null)
            {
                StopCoroutine(lerpCoroutine);
                lerpCoroutine = null;
            }
        }

        private void FullyDeactivate()
        {
            currentLeftHandWeight = 0f;
            currentRightHandWeight = 0f;
            isFadingOut = false;

            StopCacheCoroutine();

            // Restore the clean animation pose so no stale IK result leaks into the next frame.
            RestoreRotations();

            activeBridge = null;
        }

        private IEnumerator LerpWeights(float toLeftHand, float toRightHand, float duration, bool deactivateWhenDone)
        {
            float fromLeftHand = currentLeftHandWeight;
            float fromRightHand = currentRightHandWeight;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Min(elapsed / duration, 1f);
                currentLeftHandWeight = Mathf.Lerp(fromLeftHand, toLeftHand, t);
                currentRightHandWeight = Mathf.Lerp(fromRightHand, toRightHand, t);
                yield return null;
            }

            currentLeftHandWeight = toLeftHand;
            currentRightHandWeight = toRightHand;
            lerpCoroutine = null;

            if (deactivateWhenDone)
            {
                FullyDeactivate();
            }
        }

        // Snapshots post-animation rotations after each FixedUpdate so LateUpdate can restore them before solving.
        private IEnumerator CacheRotationsAfterAnimation()
        {
            var waitFixed = new WaitForFixedUpdate();
            while (true)
            {
                yield return waitFixed;
                SnapshotRotations();
            }
        }

        private void SnapshotRotations()
        {
            cachedLeftUpperArmRotation = leftUpperArm.localRotation;
            cachedLeftForearmRotation = leftForearm.localRotation;
            cachedLeftHandRotation = leftHand.localRotation;

            cachedRightUpperArmRotation = rightUpperArm.localRotation;
            cachedRightForearmRotation = rightForearm.localRotation;
            cachedRightHandRotation = rightHand.localRotation;
        }

        private void RestoreRotations()
        {
            leftUpperArm.localRotation = cachedLeftUpperArmRotation;
            leftForearm.localRotation = cachedLeftForearmRotation;
            leftHand.localRotation = cachedLeftHandRotation;

            rightUpperArm.localRotation = cachedRightUpperArmRotation;
            rightForearm.localRotation = cachedRightForearmRotation;
            rightHand.localRotation = cachedRightHandRotation;
        }

        private void LateUpdate()
        {
            if (activeBridge == null)
            {
                return;
            }

            // When the Animator evaluates every frame before LateUpdate, the bones already hold the clean pose, so
            // take a fresh snapshot. Restoring the FixedUpdate cache would feed last frame's IK result back into
            // targets parented to the character (for example an item held in the hand).
            if (animator != null && animator.enabled && animator.updateMode != AnimatorUpdateMode.Fixed)
            {
                SnapshotRotations();
            }
            else
            {
                RestoreRotations();
            }

            if (lerpCoroutine == null)
            {
                float maxDelta = WeightCatchUpSpeed * Time.deltaTime;
                currentLeftHandWeight = Mathf.MoveTowards(currentLeftHandWeight, leftHandWeight, maxDelta);
                currentRightHandWeight = Mathf.MoveTowards(currentRightHandWeight, rightHandWeight, maxDelta);
            }

            if (currentLeftHandWeight > 0f)
            {
                Vector3 leftPole = characterRoot.TransformPoint(
                    characterRoot.InverseTransformPoint(leftUpperArm.position) + activeBridge.LeftElbowPoleLocal);

                SolveTwoBoneIK(
                    leftUpperArm, leftForearm, leftHand,
                    leftUpperArmLength, leftLowerArmLength,
                    activeBridge.LeftHandPosition, activeBridge.LeftHandRotation,
                    leftPole, currentLeftHandWeight);
            }

            if (currentRightHandWeight > 0f)
            {
                Vector3 rightPole = characterRoot.TransformPoint(
                    characterRoot.InverseTransformPoint(rightUpperArm.position) + activeBridge.RightElbowPoleLocal);

                SolveTwoBoneIK(
                    rightUpperArm, rightForearm, rightHand,
                    rightUpperArmLength, rightLowerArmLength,
                    activeBridge.RightHandPosition, activeBridge.RightHandRotation,
                    rightPole, currentRightHandWeight);
            }
        }

        // Two-bone IK with a pole vector for the bend direction, using cached bone lengths.
        private static void SolveTwoBoneIK(
            Transform root, Transform mid, Transform tip,
            float upperLength, float lowerLength,
            Vector3 targetPosition, Quaternion targetRotation,
            Vector3 poleWorldPosition, float weight)
        {
            Vector3 rootPosition = root.position;

            Vector3 rootToTarget = targetPosition - rootPosition;
            float targetDistance = Mathf.Clamp(rootToTarget.magnitude,
                Mathf.Abs(upperLength - lowerLength) + ReachEpsilon,
                upperLength + lowerLength - ReachEpsilon);
            Vector3 targetDirection = rootToTarget.normalized;

            // Law of cosines: angle at the root joint.
            float cosRoot = (upperLength * upperLength + targetDistance * targetDistance - lowerLength * lowerLength)
                / (2f * upperLength * targetDistance);
            cosRoot = Mathf.Clamp(cosRoot, -1f, 1f);
            float sinRoot = Mathf.Sqrt(1f - cosRoot * cosRoot);

            Vector3 rootToPole = poleWorldPosition - rootPosition;
            Vector3 bendDirection = rootToPole - Vector3.Dot(rootToPole, targetDirection) * targetDirection;
            if (bendDirection.sqrMagnitude < DegeneratePoleSqrMagnitude)
            {
                bendDirection = Vector3.Cross(targetDirection, Vector3.up);
            }
            bendDirection.Normalize();

            Vector3 desiredMidPosition = rootPosition
                + targetDirection * (cosRoot * upperLength)
                + bendDirection * (sinRoot * upperLength);

            // Swing the root so the mid joint reaches its desired position.
            Quaternion rootRotation = Quaternion.FromToRotation(mid.position - rootPosition, desiredMidPosition - rootPosition);
            root.rotation = Quaternion.Slerp(Quaternion.identity, rootRotation, weight) * root.rotation;

            // Aim the mid joint so the tip reaches the target.
            Quaternion midRotation = Quaternion.FromToRotation(tip.position - mid.position, targetPosition - mid.position);
            mid.rotation = Quaternion.Slerp(Quaternion.identity, midRotation, weight) * mid.rotation;

            tip.rotation = Quaternion.Slerp(tip.rotation, targetRotation, weight);
        }
    }
}
