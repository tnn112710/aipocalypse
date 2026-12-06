using System.Collections;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Runtime joint a hooked fish hangs from. The joint is moved along the pull path and later follows the hand,
    /// while the fish swings around its anchor point with physics.
    /// </summary>
    public class FishCatchJoint : MonoBehaviour
    {
        private const string JointObjectName = "Fish Joint";
        private const float FishAngularDamping = 1.5f;
        private const float FishLinearDamping = 0.1f;

        // Fraction of critical damping of the held-rotation spring. Below one, so the fish wobbles a little when the hand moves.
        private const float HoldDampingRatio = 0.4f;
        private const float CriticalDampingFactor = 2f;
        private const float HalfTurnDegrees = 180f;
        private const float FullTurnDegrees = 360f;

        private Transform holderTransform;
        private Rigidbody fishBody;
        private Coroutine blendRoutine;

        /// <summary>The fish hanging from this joint.</summary>
        public CaughtFish Fish { get; private set; }

        /// <summary>True once the joint was parented to the hand holder.</summary>
        public bool IsAttachedToHolder => holderTransform != null;

        /// <summary>True while the fish is sprung toward its held rotation instead of hanging freely.</summary>
        public bool KeepsHeldRotation => keepsHeldRotation;

        private bool keepsHeldRotation;

        /// <summary>
        /// Stops keeping the held rotation, so the fish hangs and swings freely from its Hang Point under gravity
        /// (for example while it is stored). Does nothing when the fish already hangs freely.
        /// </summary>
        public void LetHangFreely()
        {
            keepsHeldRotation = false;
            if (fishBody != null)
            {
                fishBody.useGravity = true;
            }
        }

        /// <summary>
        /// Creates a joint at the fish's anchor point and makes the fish hang from it.
        /// </summary>
        /// <param name="fish">Fish to hang. Its rigidbody becomes dynamic.</param>
        /// <returns>The created joint.</returns>
        public static FishCatchJoint Create(CaughtFish fish)
        {
            Vector3 anchorLocal = fish.Data.hangAnchorLocalPosition;
            GameObject jointObject = new GameObject(JointObjectName);
            jointObject.transform.position = fish.transform.TransformPoint(anchorLocal);
            jointObject.transform.rotation = fish.transform.rotation;

            Rigidbody jointBody = jointObject.AddComponent<Rigidbody>();
            jointBody.isKinematic = true;
            jointBody.useGravity = false;

            fish.SetPhysicsActive(true);
            Rigidbody fishBody = fish.EnsureRigidbody();
            fishBody.linearDamping = FishLinearDamping;
            fishBody.angularDamping = FishAngularDamping;

            ConfigurableJoint joint = jointObject.AddComponent<ConfigurableJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector3.zero;
            joint.connectedAnchor = anchorLocal;
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = ConfigurableJointMotion.Free;
            joint.angularYMotion = ConfigurableJointMotion.Free;
            joint.angularZMotion = ConfigurableJointMotion.Free;
            joint.enableCollision = false;
            joint.connectedBody = fishBody;

            FishCatchJoint catchJoint = jointObject.AddComponent<FishCatchJoint>();
            catchJoint.Fish = fish;
            return catchJoint;
        }

        /// <summary>Moves the joint to a world position, dragging the fish along.</summary>
        /// <param name="worldPosition">Target position of the joint.</param>
        public void MoveTo(Vector3 worldPosition)
        {
            transform.position = worldPosition;
        }

        /// <summary>Parents the joint to the hand holder and eases it onto the holder.</summary>
        /// <param name="holder">Hand holder transform.</param>
        /// <param name="blendDuration">Seconds to ease into place. Zero snaps instantly.</param>
        public void AttachToHolder(Transform holder, float blendDuration)
        {
            holderTransform = holder;
            transform.SetParent(holder, true);
            fishBody = Fish.EnsureRigidbody();
            // A fish that keeps its held rotation is supported by the hand, so gravity would only make it sag.
            keepsHeldRotation = Fish.Data.KeepsHeldRotation;
            fishBody.useGravity = !keepsHeldRotation;
            Vector3 target = Vector3.zero;
            if (blendDuration <= 0f)
            {
                transform.localPosition = target;
                return;
            }

            blendRoutine = StartCoroutine(BlendToLocalPosition(target, blendDuration));
        }

        /// <summary>Stops the fish swinging and removes the joint. The fish keeps its current pose.</summary>
        public void Release()
        {
            if (blendRoutine != null)
            {
                StopCoroutine(blendRoutine);
                blendRoutine = null;
            }

            if (Fish != null)
            {
                Fish.SetPhysicsActive(false);
            }

            Destroy(gameObject);
        }

        // Springs the held fish toward its held rotation relative to the hand. It still swings when the hand moves.
        private void FixedUpdate()
        {
            if (!keepsHeldRotation || holderTransform == null || fishBody == null || fishBody.isKinematic || Fish == null)
            {
                return;
            }

            float stiffness = Fish.Data.holdStiffness;
            Quaternion targetRotation = holderTransform.rotation * Quaternion.Euler(Fish.Data.heldRotationEuler);
            (targetRotation * Quaternion.Inverse(fishBody.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > HalfTurnDegrees)
            {
                angle -= FullTurnDegrees;
            }

            if (float.IsInfinity(axis.x))
            {
                return;
            }

            float damping = CriticalDampingFactor * Mathf.Sqrt(stiffness) * HoldDampingRatio;
            Vector3 angularAcceleration = axis * (angle * Mathf.Deg2Rad * stiffness) - fishBody.angularVelocity * damping;
            fishBody.AddTorque(angularAcceleration, ForceMode.Acceleration);
        }

        private IEnumerator BlendToLocalPosition(Vector3 target, float duration)
        {
            Vector3 start = transform.localPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.localPosition = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }

            transform.localPosition = target;
            blendRoutine = null;
        }
    }
}
