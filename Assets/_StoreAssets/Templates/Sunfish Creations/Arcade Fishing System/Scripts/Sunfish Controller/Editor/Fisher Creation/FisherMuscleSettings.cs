using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>What <see cref="FisherMuscleSettings.Optimize"/> did to a model.</summary>
    public enum FisherMuscleSettingsResult
    {
        /// <summary>The arm ranges were changed in the model's import settings and the model was reimported.</summary>
        Optimized,

        /// <summary>
        /// The avatar is a standalone asset (built by a tool such as Synty Sidekick rather than imported from a model), so
        /// an optimized copy was saved instead and the original was left untouched. The fisher must use the copy.
        /// </summary>
        OptimizedCopy,

        /// <summary>The arm ranges were already optimized or set by hand, so nothing changed.</summary>
        Unchanged,

        /// <summary>The model has no saved Humanoid avatar that can be edited or copied.</summary>
        NotSupported
    }

    /// <summary>
    /// Tunes a Humanoid model's arm muscle ranges so the fisher's arm poses keep the hands clear of the hips and legs.
    /// Unity's default Arm Down-Up range lets retargeted poses pull the arms twice as far toward the body as on the
    /// character the poses were authored on.
    /// </summary>
    public static class FisherMuscleSettings
    {
        // Limit axes are Twist In-Out (x), Front-Back (y) and Down-Up (z), in degrees. Only Down-Up differs from Unity's
        // defaults (-60 minimum), matching the reference fisher the arm poses were authored on.
        private static readonly Vector3 UpperArmMinimum = new Vector3(-90f, -100f, -30f);
        private static readonly Vector3 UpperArmMaximum = new Vector3(90f, 100f, 100f);

        private const string AvatarCopySuffix = " (Fisher)";
        private const string AvatarAssetExtension = ".asset";

        private static readonly string[] UpperArmBoneNames =
        {
            HumanTrait.BoneName[(int)HumanBodyBones.LeftUpperArm],
            HumanTrait.BoneName[(int)HumanBodyBones.RightUpperArm]
        };

        /// <summary>
        /// Optimizes the upper arm muscle ranges of a model's Humanoid avatar. An avatar imported from a model is edited
        /// in that model's import settings and the model is reimported. A standalone avatar asset (one built by a tool, with
        /// no import settings behind it) is never edited: an optimized copy is saved in <paramref name="avatarCopyFolder"/>
        /// and returned in <paramref name="fisherAvatar"/>, so re-exporting the character from its tool cannot undo it.
        /// Arms whose ranges were already customized are left as they are.
        /// </summary>
        /// <param name="model">Model asset or scene object with a Humanoid Animator.</param>
        /// <param name="avatarCopyFolder">Project folder that receives optimized copies of standalone avatars.</param>
        /// <param name="editedPath">Path of the model or avatar copy that was written, or null when nothing was written.</param>
        /// <param name="fisherAvatar">The avatar copy the fisher must use instead of the model's own, or null.</param>
        /// <returns>What was done.</returns>
        public static FisherMuscleSettingsResult Optimize(GameObject model, string avatarCopyFolder, out string editedPath, out Avatar fisherAvatar)
        {
            editedPath = null;
            fisherAvatar = null;
            Animator animator = model != null ? FisherModelValidator.FindHumanoidAnimator(model) : null;
            if (animator == null)
            {
                return FisherMuscleSettingsResult.NotSupported;
            }

            Avatar avatar = animator.avatar;
            string avatarPath = AssetDatabase.GetAssetPath(avatar);
            if (string.IsNullOrEmpty(avatarPath))
            {
                return FisherMuscleSettingsResult.NotSupported;
            }

            // The built avatar's description is used because an auto-mapped model stores an empty bone list in its
            // import settings; writing the full description back is what Configure Avatar > Apply does as well.
            HumanDescription description = avatar.humanDescription;
            if (!OptimizeArmLimits(ref description))
            {
                return FisherMuscleSettingsResult.Unchanged;
            }

            if (AssetImporter.GetAtPath(avatarPath) is ModelImporter importer)
            {
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    return FisherMuscleSettingsResult.NotSupported;
                }

                importer.humanDescription = description;
                importer.SaveAndReimport();
                editedPath = avatarPath;
                return FisherMuscleSettingsResult.Optimized;
            }

            fisherAvatar = SaveAvatarCopy(animator.gameObject, avatar.name, description, avatarCopyFolder, out editedPath);
            return fisherAvatar != null ? FisherMuscleSettingsResult.OptimizedCopy : FisherMuscleSettingsResult.NotSupported;
        }

        // Narrows the upper arm ranges that still use Unity's defaults. False when there was nothing to change.
        private static bool OptimizeArmLimits(ref HumanDescription description)
        {
            HumanBone[] bones = description.human;
            bool changed = false;
            for (int index = 0; index < bones.Length; index++)
            {
                if (UpperArmBoneNames.Contains(bones[index].humanName) && bones[index].limit.useDefaultValues)
                {
                    bones[index].limit = CreateUpperArmLimit(bones[index].limit);
                    changed = true;
                }
            }

            description.human = bones;
            return changed;
        }

        // Builds an avatar from the description and saves it as "<source> (Fisher)". An existing copy is overwritten in
        // place, so fishers already using it keep their reference. Null when the description does not build a valid avatar.
        private static Avatar SaveAvatarCopy(GameObject avatarRoot, string sourceName, HumanDescription description, string folder, out string copyPath)
        {
            copyPath = null;
            // Bone rest poses come from description.skeleton, so the root only has to hold bones with matching names.
            Avatar built = AvatarBuilder.BuildHumanAvatar(avatarRoot, description);
            if (built == null || !built.isValid || !built.isHuman)
            {
                Object.DestroyImmediate(built);
                return null;
            }

            string copyName = sourceName + AvatarCopySuffix;
            built.name = copyName;
            FisherEditorUtility.EnsureFolder(folder);
            copyPath = FisherEditorUtility.CombineAssetPath(folder, copyName + AvatarAssetExtension);

            Avatar existing = AssetDatabase.LoadAssetAtPath<Avatar>(copyPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(built, copyPath);
                return built;
            }

            EditorUtility.CopySerialized(built, existing);
            existing.name = copyName;
            Object.DestroyImmediate(built);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        private static HumanLimit CreateUpperArmLimit(HumanLimit current)
        {
            return new HumanLimit
            {
                useDefaultValues = false,
                min = UpperArmMinimum,
                max = UpperArmMaximum,
                center = Vector3.zero,
                axisLength = current.axisLength
            };
        }
    }
}
