using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Computes where a closed fist holds an object on any humanoid rig, using only bone positions so it does not
    /// depend on how the rig's bone axes are oriented. The resulting pose follows the hand socket convention:
    /// Z runs along the gripped object out of the thumb/index side of the fist, Y points out of the back of the hand.
    /// </summary>
    public static class HumanoidPalmSolver
    {
        // Fraction of the wrist-to-knuckle distance where the gripped object passes through the fist.
        private const float GripAlongFingersRatio = 0.75f;

        // Fraction of the wrist-to-knuckle distance the gripped object sits in front of the palm.
        private const float GripPalmDepthRatio = 0.35f;

        // Hand length (wrist to knuckles) as a fraction of the forearm length, used when finger bones are missing.
        private const float HandToForearmRatio = 0.4f;

        private const float MinimumDirectionLength = 0.0001f;

        /// <summary>
        /// Computes the world pose of the palm grip for the given hand.
        /// </summary>
        /// <param name="animator">Humanoid animator of the character.</param>
        /// <param name="isLeftHand">True to solve the left hand, false for the right hand.</param>
        /// <param name="position">World position of the grip.</param>
        /// <param name="rotation">World rotation of the grip (socket convention).</param>
        /// <param name="usedFingerBones">False when the rig has no finger bones and a rougher fallback was used.</param>
        /// <returns>True if a pose could be computed.</returns>
        public static bool TrySolve(Animator animator, bool isLeftHand, out Vector3 position, out Quaternion rotation, out bool usedFingerBones)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            usedFingerBones = false;
            if (animator == null || !animator.isHuman)
            {
                return false;
            }

            Transform handBone = animator.GetBoneTransform(isLeftHand ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (handBone == null)
            {
                return false;
            }

            Transform middle = animator.GetBoneTransform(isLeftHand ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            Transform index = animator.GetBoneTransform(isLeftHand ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            Transform little = animator.GetBoneTransform(isLeftHand ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);

            Vector3 fingerDirection;
            Vector3 thumbSideDirection;
            float handLength;
            if (middle != null && index != null && little != null)
            {
                Vector3 wristToKnuckles = middle.position - handBone.position;
                handLength = wristToKnuckles.magnitude;
                fingerDirection = wristToKnuckles;
                thumbSideDirection = index.position - little.position;
                usedFingerBones = true;
            }
            else
            {
                Transform lowerArm = animator.GetBoneTransform(isLeftHand ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                if (lowerArm == null)
                {
                    return false;
                }

                Vector3 forearm = handBone.position - lowerArm.position;
                handLength = forearm.magnitude * HandToForearmRatio;
                fingerDirection = forearm;
                // Without fingers the palm orientation is unknown; the bone's forward is the best rig-provided guess.
                thumbSideDirection = Vector3.ProjectOnPlane(handBone.forward, forearm);
            }

            if (fingerDirection.sqrMagnitude < MinimumDirectionLength || thumbSideDirection.sqrMagnitude < MinimumDirectionLength)
            {
                return false;
            }

            fingerDirection.Normalize();
            // The two hands are mirror images, so the back-of-hand normal flips with the hand.
            Vector3 backOfHand = isLeftHand
                ? Vector3.Cross(fingerDirection, thumbSideDirection)
                : Vector3.Cross(thumbSideDirection, fingerDirection);
            if (backOfHand.sqrMagnitude < MinimumDirectionLength)
            {
                return false;
            }

            backOfHand.Normalize();
            Vector3 gripAxis = Vector3.ProjectOnPlane(thumbSideDirection, backOfHand).normalized;

            position = handBone.position
                + fingerDirection * (handLength * GripAlongFingersRatio)
                - backOfHand * (handLength * GripPalmDepthRatio);
            rotation = Quaternion.LookRotation(gripAxis, backOfHand);
            return true;
        }
    }
}
