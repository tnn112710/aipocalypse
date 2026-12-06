using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Where this character's hand closes around a held item. Place it under the hand bone at the center of the fist:
    /// Z (blue) runs along the gripped object out of the thumb/index side, Y (green) points out of the back of the hand.
    /// Items align their <see cref="ItemGripPoint"/> to it, so a socket set up once works for every item.
    /// </summary>
    public class HandSocket : MonoBehaviour
    {
        private const string LogPrefix = "[HandSocket]";
        private const string RightSocketName = "Hand Socket (Right)";
        private const string LeftSocketName = "Hand Socket (Left)";

        private static readonly Color GizmoColor = new Color(1f, 0.6f, 0.2f);

        [Tooltip("Hand this socket belongs to. Used when fitting the socket to a humanoid rig.")]
        [SerializeField] private EquipHand hand = EquipHand.Right;

        [Tooltip("Fits the socket to the humanoid hand when the game starts. Leave off once the socket has been fitted or tuned by hand, so the tuning is kept.")]
        [SerializeField] private bool fitOnAwake;

        /// <summary>Hand this socket belongs to.</summary>
        public EquipHand Hand => hand;

        private void Awake()
        {
            if (fitOnAwake)
            {
                FitToHumanoid(GetComponentInParent<Animator>());
            }
        }

        /// <summary>Moves the socket to the palm of its hand on the given humanoid animator.</summary>
        /// <param name="animator">Humanoid animator of the character.</param>
        /// <returns>True if the socket was moved.</returns>
        public bool FitToHumanoid(Animator animator)
        {
            if (!HumanoidPalmSolver.TrySolve(animator, hand == EquipHand.Left, out Vector3 position, out Quaternion rotation, out bool usedFingerBones))
            {
                Debug.LogWarning($"{LogPrefix} '{name}' could not be fitted: a humanoid animator with hand bones is required.", this);
                return false;
            }

            transform.SetPositionAndRotation(position, rotation);
            if (!usedFingerBones)
            {
                Debug.LogWarning($"{LogPrefix} '{name}': the rig has no finger bones, so the palm direction is a guess. Rotate the socket so blue points out of the thumb side and green out of the back of the hand.", this);
            }

            return true;
        }

        /// <summary>
        /// Creates a socket under the hand bone of the given humanoid and fits it to the palm.
        /// </summary>
        /// <param name="animator">Humanoid animator of the character.</param>
        /// <param name="socketHand">Hand to create the socket on.</param>
        /// <returns>The new socket, or null if the hand bone could not be found.</returns>
        public static HandSocket CreateOnHumanoid(Animator animator, EquipHand socketHand)
        {
            if (animator == null || !animator.isHuman)
            {
                return null;
            }

            Transform handBone = animator.GetBoneTransform(socketHand == EquipHand.Left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (handBone == null)
            {
                return null;
            }

            var socketObject = new GameObject(socketHand == EquipHand.Left ? LeftSocketName : RightSocketName);
            socketObject.transform.SetParent(handBone, false);
            HandSocket socket = socketObject.AddComponent<HandSocket>();
            socket.hand = socketHand;
            socket.FitToHumanoid(animator);
            return socket;
        }

        private void OnDrawGizmos()
        {
            GripGizmo.Draw(transform, GizmoColor);
        }
    }
}
