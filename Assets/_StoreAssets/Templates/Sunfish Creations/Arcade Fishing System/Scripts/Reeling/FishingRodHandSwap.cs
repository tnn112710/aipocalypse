using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Moves the rod from the right-hand holder to the left-hand holder while the character is in the reel stance,
    /// so the left hand carries the rod and the right hand is free to follow the reel handle. The rod goes back to
    /// its original holder when the stance ends. Lives on the rod.
    /// </summary>
    public class FishingRodHandSwap : MonoBehaviour
    {
        private const string LogPrefix = "[FishingRodHandSwap]";
        private const float DefaultBlendDuration = 0.2f;

        [Tooltip("Socket on the left hand that carries the rod while reeling. Falls back to the character bridge's left item holder (its left Hand Socket) if empty.")]
        [SerializeField] private Transform leftHandHolder;

        [Tooltip("Seconds the rod takes to move between the right and left hand. Zero means instant.")]
        [Min(0f)]
        [SerializeField] private float blendDuration = DefaultBlendDuration;

        private FishingReeler reeler;
        private FishingRod rod;
        private Transform originalParent;
        private Vector3 originalLocalPosition;
        private Quaternion originalLocalRotation;
        private Vector3 originalLocalScale;
        private bool isInLeftHand;
        private bool isChangingParent;
        private bool warnedMissingHolder;

        // While blending, the rod rides on a transform that the hand IK never moves (the character's Animator), so the
        // hand IK targets on the rod do not drag the rod along with the hand that is reaching for them.
        private Transform blendCarrier;
        private Transform blendTargetParent;
        private Vector3 blendStartPosition;
        private Quaternion blendStartRotation;
        private Vector3 blendStartScale;
        private Vector3 blendTargetPosition;
        private Quaternion blendTargetRotation;
        private Vector3 blendTargetScale;
        private float blendElapsed;
        private bool isBlending;

        private void Awake()
        {
            rod = GetComponent<FishingRod>();
        }

        private void OnEnable()
        {
            ResolveReeler();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (isInLeftHand)
            {
                ReturnToOriginalHolder(true);
            }
            else if (isBlending)
            {
                FinishBlend();
            }
        }

        private void OnTransformParentChanged()
        {
            if (isChangingParent)
            {
                return;
            }

            // The rod was equipped, dropped or moved by something else: forget the swap state.
            isInLeftHand = false;
            isBlending = false;
            if (isActiveAndEnabled)
            {
                ResolveReeler();
            }
        }

        private void LateUpdate()
        {
            if (!isBlending)
            {
                return;
            }

            if (blendTargetParent == null || blendCarrier == null)
            {
                isBlending = false;
                return;
            }

            blendElapsed += Time.deltaTime;
            float t = blendDuration > 0f ? Mathf.Clamp01(blendElapsed / blendDuration) : 1f;
            if (t >= 1f)
            {
                FinishBlend();
                return;
            }

            // Runs before the IK solver, so the destination holder still has its animated pose: the blend ends
            // exactly where the rod will sit once it is parented to that holder.
            Vector3 goalPosition = blendCarrier.InverseTransformPoint(blendTargetParent.TransformPoint(blendTargetPosition));
            Quaternion goalRotation = Quaternion.Inverse(blendCarrier.rotation) * blendTargetParent.rotation * blendTargetRotation;
            Vector3 goalScale = ConvertScale(blendTargetScale, blendTargetParent, blendCarrier);

            transform.localPosition = Vector3.Lerp(blendStartPosition, goalPosition, t);
            transform.localRotation = Quaternion.Slerp(blendStartRotation, goalRotation, t);
            transform.localScale = Vector3.Lerp(blendStartScale, goalScale, t);
        }

        private void FinishBlend()
        {
            isBlending = false;
            if (blendTargetParent == null)
            {
                return;
            }

            SetParentSilently(blendTargetParent);
            transform.localPosition = blendTargetPosition;
            transform.localRotation = blendTargetRotation;
            transform.localScale = blendTargetScale;
        }

        private void ResolveReeler()
        {
            FishingReeler found = transform.root.GetComponentInChildren<FishingReeler>(true);
            if (found == reeler)
            {
                return;
            }

            Unsubscribe();
            reeler = found;
            if (reeler != null)
            {
                reeler.ReelStanceEntered += OnReelStanceEntered;
                reeler.ReelStanceExited += OnReelStanceExited;
                if (reeler.IsInReelStance)
                {
                    OnReelStanceEntered();
                }
            }
        }

        private void Unsubscribe()
        {
            if (reeler == null)
            {
                return;
            }

            reeler.ReelStanceEntered -= OnReelStanceEntered;
            reeler.ReelStanceExited -= OnReelStanceExited;
            reeler = null;
        }

        private void OnReelStanceEntered()
        {
            if (isInLeftHand || (rod != null && !rod.IsEquipped))
            {
                return;
            }

            Transform holder = ResolveLeftHolder();
            if (holder == null)
            {
                if (!warnedMissingHolder)
                {
                    warnedMissingHolder = true;
                    Debug.LogWarning($"{LogPrefix} No left hand holder available. The rod stays in the right hand.", this);
                }

                return;
            }

            if (isBlending && blendTargetParent != null)
            {
                // Still on the way back to the original holder: remember where it was going, not the blend carrier.
                originalParent = blendTargetParent;
                originalLocalPosition = blendTargetPosition;
                originalLocalRotation = blendTargetRotation;
                originalLocalScale = blendTargetScale;
            }
            else
            {
                originalParent = transform.parent;
                originalLocalPosition = transform.localPosition;
                originalLocalRotation = transform.localRotation;
                originalLocalScale = transform.localScale;
            }

            // Snap to the same left-hand pose the item would have if it were equipped in the left hand.
            Vector3 worldScale = transform.lossyScale;
            Vector3 gripPosition = Vector3.zero;
            Quaternion gripRotation = Quaternion.identity;
            FishingCharacterBridge bridge = FishingCharacterBridge.Find(transform);
            if (bridge != null && rod != null
                && bridge.TryGetGripPose(rod, FishingHand.Left, holder, out Vector3 posePosition, out Quaternion poseRotation, out Vector3 poseScale))
            {
                gripPosition = posePosition;
                gripRotation = poseRotation;
                worldScale = poseScale;
            }

            Vector3 gripScale = new Vector3(
                SafeDivide(worldScale.x, holder.lossyScale.x),
                SafeDivide(worldScale.y, holder.lossyScale.y),
                SafeDivide(worldScale.z, holder.lossyScale.z));

            BlendToParent(holder, gripPosition, gripRotation, gripScale);
            isInLeftHand = true;
        }

        private void OnReelStanceExited()
        {
            if (isInLeftHand)
            {
                ReturnToOriginalHolder(false);
            }
        }

        private void ReturnToOriginalHolder(bool instant)
        {
            isInLeftHand = false;
            if (originalParent == null || (rod != null && !rod.IsEquipped))
            {
                isBlending = false;
                return;
            }

            BlendToParent(originalParent, originalLocalPosition, originalLocalRotation, originalLocalScale, instant);
        }

        private void BlendToParent(Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, bool instant = false)
        {
            blendTargetParent = parent;
            blendTargetPosition = localPosition;
            blendTargetRotation = localRotation;
            blendTargetScale = localScale;

            Animator characterAnimator = parent.GetComponentInParent<Animator>();
            blendCarrier = characterAnimator != null ? characterAnimator.transform : null;

            if (instant || blendDuration <= 0f || blendCarrier == null)
            {
                FinishBlend();
                return;
            }

            // Keep the current world pose on the carrier, then blend toward the destination holder.
            Vector3 worldScale = transform.lossyScale;
            SetParentSilently(blendCarrier);
            transform.localScale = new Vector3(
                SafeDivide(worldScale.x, blendCarrier.lossyScale.x),
                SafeDivide(worldScale.y, blendCarrier.lossyScale.y),
                SafeDivide(worldScale.z, blendCarrier.lossyScale.z));

            blendStartPosition = transform.localPosition;
            blendStartRotation = transform.localRotation;
            blendStartScale = transform.localScale;
            blendElapsed = 0f;
            isBlending = true;
        }

        private void SetParentSilently(Transform parent)
        {
            if (transform.parent == parent)
            {
                return;
            }

            isChangingParent = true;
            transform.SetParent(parent, true);
            isChangingParent = false;
        }

        private static Vector3 ConvertScale(Vector3 localScale, Transform from, Transform to)
        {
            Vector3 fromScale = from.lossyScale;
            Vector3 toScale = to.lossyScale;
            return new Vector3(
                SafeDivide(localScale.x * fromScale.x, toScale.x),
                SafeDivide(localScale.y * fromScale.y, toScale.y),
                SafeDivide(localScale.z * fromScale.z, toScale.z));
        }

        private Transform ResolveLeftHolder()
        {
            if (leftHandHolder != null)
            {
                return leftHandHolder;
            }

            FishingCharacterBridge bridge = FishingCharacterBridge.Find(transform);
            return bridge != null ? bridge.GetItemHolder(FishingHand.Left) : null;
        }

        private static float SafeDivide(float value, float divisor)
        {
            return Mathf.Approximately(divisor, 0f) ? value : value / divisor;
        }
    }
}
