using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Point under the character's left hand where the hand pinches a caught fish. The fish hangs from it by its
    /// Hang Point (<see cref="FishData.hangAnchorLocalPosition"/>), so moving the holder changes how this character
    /// holds every fish.
    /// </summary>
    public class FishHolder : MonoBehaviour
    {
        /// <summary>Name given to holders created by <see cref="CreateOnHand"/>.</summary>
        public const string HolderObjectName = "Fish Holder";

        private const string LogPrefix = "[FishHolder]";

        // Extra distance toward the fingertips, as a fraction of the palm grip's distance from the wrist,
        // so the fish is pinched between the fingers instead of sitting in the fist.
        private const float PinchTowardFingersRatio = 0.35f;
        private const float GizmoSphereRadius = 0.025f;
        private const float GizmoHangLineLength = 0.25f;
        private static readonly Color GizmoColor = new Color(1f, 0.6f, 0.1f);

        /// <summary>Transform the held fish hangs from.</summary>
        public Transform AttachPoint => transform;

        /// <summary>
        /// Finds the holder under the character root, or creates a fitted one under the left hand.
        /// </summary>
        /// <param name="characterRoot">Root of the character.</param>
        /// <returns>The holder, or null if the left hand could not be resolved.</returns>
        public static FishHolder FindOrCreate(Transform characterRoot)
        {
            FishHolder existing = characterRoot.GetComponentInChildren<FishHolder>(true);
            if (existing != null)
            {
                return existing;
            }

            FishingCharacterBridge bridge = FishingCharacterBridge.Find(characterRoot);
            Transform leftHand = bridge != null ? bridge.LeftHand : null;
            if (leftHand == null)
            {
                Debug.LogWarning($"{LogPrefix} Left hand could not be resolved from '{characterRoot.name}'.", characterRoot);
                return null;
            }

            return CreateOnHand(leftHand, characterRoot.GetComponentInChildren<Animator>(true));
        }

        /// <summary>Creates a holder under the given hand and fits it to the humanoid palm when possible.</summary>
        /// <param name="leftHand">Left hand bone the holder is parented to.</param>
        /// <param name="animator">Humanoid animator used to fit the holder. Null leaves it at the hand bone origin.</param>
        /// <returns>The new holder.</returns>
        public static FishHolder CreateOnHand(Transform leftHand, Animator animator)
        {
            GameObject holderObject = new GameObject(HolderObjectName);
            holderObject.transform.SetParent(leftHand, false);
            FishHolder holder = holderObject.AddComponent<FishHolder>();
            if (animator != null && animator.isHuman)
            {
                holder.FitToHumanoid(animator);
            }

            return holder;
        }

        /// <summary>Moves the holder to the pinch point of the left hand on the given humanoid animator.</summary>
        /// <param name="animator">Humanoid animator of the character.</param>
        /// <returns>True if the holder was moved.</returns>
        public bool FitToHumanoid(Animator animator)
        {
            if (!HumanoidPalmSolver.TrySolve(animator, true, out Vector3 palmPosition, out Quaternion palmRotation, out _))
            {
                Debug.LogWarning($"{LogPrefix} '{name}' could not be fitted: a humanoid animator with a left hand is required.", this);
                return false;
            }

            Transform handBone = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Vector3 wristToPalm = palmPosition - handBone.position;
            transform.SetPositionAndRotation(palmPosition + wristToPalm * PinchTowardFingersRatio, palmRotation);
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Vector3 position = transform.position;
            Gizmos.DrawWireSphere(position, GizmoSphereRadius);
            // The fish always hangs down from the holder.
            Gizmos.DrawLine(position, position + Vector3.down * GizmoHangLineLength);
        }
    }
}
