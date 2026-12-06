using System.Collections.Generic;
using System.Linq;
using SunfishCreations.Controller.Editor;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>What <see cref="FisherModelValidator"/> found about a model: blocking errors and non-blocking warnings.</summary>
    public sealed class FisherModelReport
    {
        /// <summary>Problems that prevent building a fisher from the model.</summary>
        public readonly List<string> Errors = new List<string>();

        /// <summary>Problems the fisher can be built with, but that may need attention.</summary>
        public readonly List<string> Warnings = new List<string>();

        /// <summary>Whether a fisher can be built from the model.</summary>
        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>
    /// Checks that a model can become a fisher: a Humanoid avatar with every bone the character IK and the hand
    /// sockets need. Works on model assets and on scene objects.
    /// </summary>
    public static class FisherModelValidator
    {
        private const string MissingModelMessage = "Pick a humanoid model.";
        private const string MissingAnimatorMessage = "The model has no Animator. Select the model asset, open the Rig tab of its import settings and set Animation Type to Humanoid.";
        private const string MissingAvatarMessage = "The model's Animator has no Avatar. Set Animation Type to Humanoid in the Rig tab of the model's import settings and click Apply.";
        private const string GenericAvatarMessage = "The model's Avatar is not Humanoid. Set Animation Type to Humanoid in the Rig tab of the model's import settings and click Apply.";
        private const string InvalidAvatarMessage = "The model's Humanoid Avatar is not valid. Open Configure Avatar in the Rig tab and fix the bone mapping.";
        private const string MissingBonesFormat = "The Humanoid Avatar does not map these bones, which the fisher needs: {0}. Open Configure Avatar in the Rig tab and map them.";
        private const string MissingFingersMessage = "The rig has no finger bones, so the palm direction of the hand sockets is estimated. Check how the rod sits in the hand.";
        private const string AlreadyFisherMessage = "This model is already a fisher. Pick the plain character model instead.";
        private const string ReadWriteDisabledMessage = "Read/Write is off on the model. Creating the fisher will turn it on so the head can be hidden in first person.";
        private const string ForeignPhysicsFormat = "The model has its own {0}. It may fight the Sunfish controller; remove it from the fisher if the character behaves oddly.";

        // Bones IKSolver, the hand sockets, the fish holder and the first person view read without null checks.
        private static readonly HumanBodyBones[] RequiredBones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };

        // Used by the palm solver to find which way the palm faces.
        private static readonly HumanBodyBones[] FingerBones =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftLittleProximal,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightLittleProximal
        };

        /// <summary>Checks whether a fisher can be built from the model.</summary>
        /// <param name="model">Model asset or scene object.</param>
        /// <returns>The errors and warnings found.</returns>
        public static FisherModelReport Validate(GameObject model)
        {
            var report = new FisherModelReport();
            if (model == null)
            {
                report.Errors.Add(MissingModelMessage);
                return report;
            }

            if (model.GetComponentInChildren<FishingCharacterBridge>(true) != null)
            {
                report.Errors.Add(AlreadyFisherMessage);
                return report;
            }

            Animator[] animators = model.GetComponentsInChildren<Animator>(true);
            if (animators.Length == 0)
            {
                report.Errors.Add(MissingAnimatorMessage);
                return report;
            }

            // Same Animator the builder uses; the first one only reports why it is not humanoid.
            Animator animator = FindHumanoidAnimator(model) ?? animators[0];

            Avatar avatar = animator.avatar;
            if (avatar == null)
            {
                report.Errors.Add(MissingAvatarMessage);
                return report;
            }

            if (!avatar.isHuman)
            {
                report.Errors.Add(GenericAvatarMessage);
                return report;
            }

            if (!avatar.isValid)
            {
                report.Errors.Add(InvalidAvatarMessage);
                return report;
            }

            // The human description is read instead of the bone transforms so model assets that are not in a scene work too.
            var mappedBones = new HashSet<string>(avatar.humanDescription.human.Select(bone => bone.humanName));
            List<string> missing = RequiredBones.Select(BoneName).Where(name => !mappedBones.Contains(name)).ToList();
            if (missing.Count > 0)
            {
                report.Errors.Add(string.Format(MissingBonesFormat, string.Join(", ", missing)));
            }

            if (!FingerBones.Select(BoneName).Any(mappedBones.Contains))
            {
                report.Warnings.Add(MissingFingersMessage);
            }

            if (HeadMeshImportUtility.FindModelsNeedingReadWrite(animator).Count > 0)
            {
                report.Warnings.Add(ReadWriteDisabledMessage);
            }

            foreach (Component physics in FindForeignPhysics(model))
            {
                report.Warnings.Add(string.Format(ForeignPhysicsFormat, physics.GetType().Name));
            }

            return report;
        }

        /// <summary>
        /// Finds the Animator a fisher is built around: the first one in the hierarchy with a Humanoid Avatar. Works on
        /// model assets and on scene objects.
        /// </summary>
        /// <param name="root">Model, prefab or fisher to search.</param>
        /// <returns>The humanoid Animator, or null if there is none.</returns>
        public static Animator FindHumanoidAnimator(GameObject root)
        {
            return root.GetComponentsInChildren<Animator>(true).FirstOrDefault(candidate => candidate.avatar != null && candidate.avatar.isHuman);
        }

        private static string BoneName(HumanBodyBones bone)
        {
            return HumanTrait.BoneName[(int)bone];
        }

        // Physics from other character kits that would compete with the fisher's Rigidbody and capsule.
        private static IEnumerable<Component> FindForeignPhysics(GameObject model)
        {
            Component rigidbody = model.GetComponentInChildren<Rigidbody>(true);
            Component characterController = model.GetComponentInChildren<CharacterController>(true);
            return new[] { rigidbody, characterController }.Where(component => component != null);
        }
    }
}
