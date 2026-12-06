using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>Outcome of <see cref="FisherBuilder.CreateFisherVariant"/>.</summary>
    public sealed class FisherBuildResult
    {
        /// <summary>The saved fisher prefab variant, or null if the build failed or the fisher was built in the scene only.</summary>
        public GameObject Prefab;

        /// <summary>The fisher built directly in a scene by <see cref="FisherBuilder.CreateSceneFisher"/>, or null.</summary>
        public GameObject SceneInstance;

        /// <summary>Height of the new character divided by the reference height of the template (its capsule height).</summary>
        public float HeightRatio = 1f;

        /// <summary>Whether the capsule and body helpers were scaled to a different body size.</summary>
        public bool WasRescaled;

        /// <summary>Things worth checking on the new fisher.</summary>
        public readonly List<string> Warnings = new List<string>();

        /// <summary>Why the build failed, or null.</summary>
        public string Error;
    }

    /// <summary>
    /// Turns any Humanoid model into a fisher for a character controller: creates a variant (or scene instance) of the
    /// controller option's template and lets the option replace the template's character with the model, set up its
    /// Animator, create the hand sockets and the fish holder and fit everything that depends on the body to its size.
    /// Every fishing animation is Humanoid, so it plays on the new model as it is. Without an option, the built-in
    /// Sunfish Creations controller (Player Fisher template) is used.
    /// </summary>
    public static class FisherBuilder
    {
        /// <summary>Extension of prefab assets.</summary>
        public const string PrefabExtension = ".prefab";

        /// <summary>Shown when the Player Fisher template cannot be found.</summary>
        public const string MissingTemplateMessage = "The Player Fisher template prefab is missing from the project. Reimport Arcade Fishing System.";

        private const string SaveFailedFormat = "Could not save '{0}'.";
        private const string ModelWithoutAnimatorMessage = "The model has no Animator.";

        /// <summary>
        /// Creates (or overwrites) a fisher prefab variant built from a Humanoid model. If the build fails, the prefab
        /// that was at <paramref name="savePath"/> is restored (or the new file removed) and the exception, if any, is rethrown.
        /// </summary>
        /// <param name="model">Humanoid model asset or scene object. Check it with <see cref="FisherModelValidator"/> first.</param>
        /// <param name="rod">Rod the fisher spawns when fishing starts. Null keeps the template's rod.</param>
        /// <param name="savePath">Project-relative path of the prefab, ending in ".prefab".</param>
        /// <param name="option">Character controller to build for. Null builds a Sunfish Creations fisher.</param>
        /// <param name="avatarOverride">Avatar the fisher's character uses instead of the model's own (for example an
        /// optimized copy from <see cref="FisherMuscleSettings"/>), or null to keep the model's avatar.</param>
        /// <returns>The saved prefab and anything worth checking on it.</returns>
        public static FisherBuildResult CreateFisherVariant(GameObject model, FishingRod rod, string savePath, FisherControllerOption option = null,
            Avatar avatarOverride = null)
        {
            option ??= CreateDefaultOption();
            var result = new FisherBuildResult();
            GameObject template = option.LoadTemplate();
            result.Error = CheckInputs(option, template, model);
            if (result.Error != null)
            {
                return result;
            }

            if (option.NeedsHeadMeshReadWrite)
            {
                FisherCharacterSetup.EnableHeadMeshReadWrite(model, result.Warnings);
            }

            FisherEditorUtility.EnsureFolder(Path.GetDirectoryName(savePath));

            // The empty variant is written before the character is built, so a failed build (an error, a failed save or
            // an exception) puts back the fisher that was there, or removes the new file. Scenes using an existing
            // fisher keep a working prefab.
            string fullPath = GetFullPath(savePath);
            byte[] previousContents = File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
            bool succeeded = false;
            try
            {
                if (!SaveEmptyVariant(template, savePath, Path.GetFileNameWithoutExtension(savePath)))
                {
                    result.Error = string.Format(SaveFailedFormat, savePath);
                    return result;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(savePath);
                try
                {
                    option.BuildCharacter(root, model, rod, result);
                    if (result.Error == null)
                    {
                        ApplyAvatarOverride(root, model, avatarOverride);
                        result.Prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath, out bool saved);
                        if (!saved)
                        {
                            result.Error = string.Format(SaveFailedFormat, savePath);
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }

                succeeded = result.Error == null;
                return result;
            }
            finally
            {
                if (!succeeded)
                {
                    result.Prefab = null;
                    RestorePreviousAsset(savePath, fullPath, previousContents);
                }
            }
        }

        /// <summary>
        /// Builds a fisher from a Humanoid model directly in a scene, without saving any prefab asset. The fisher is an
        /// instance of the option's template with the character added as overrides; a model asset stays linked as a
        /// nested prefab.
        /// </summary>
        /// <param name="model">Humanoid model asset or scene object. Check it with <see cref="FisherModelValidator"/> first.</param>
        /// <param name="rod">Rod the fisher spawns when fishing starts. Null keeps the template's rod.</param>
        /// <param name="scene">Scene the fisher is created in.</param>
        /// <param name="fisherName">Name of the new fisher GameObject.</param>
        /// <param name="option">Character controller to build for. Null builds a Sunfish Creations fisher.</param>
        /// <param name="avatarOverride">Avatar the fisher's character uses instead of the model's own (for example an
        /// optimized copy from <see cref="FisherMuscleSettings"/>), or null to keep the model's avatar.</param>
        /// <returns>The scene fisher (in <see cref="FisherBuildResult.SceneInstance"/>) and anything worth checking on it.</returns>
        public static FisherBuildResult CreateSceneFisher(GameObject model, FishingRod rod, Scene scene, string fisherName, FisherControllerOption option = null,
            Avatar avatarOverride = null)
        {
            option ??= CreateDefaultOption();
            var result = new FisherBuildResult();
            GameObject template = option.LoadTemplate();
            result.Error = CheckInputs(option, template, model);
            if (result.Error != null)
            {
                return result;
            }

            if (option.NeedsHeadMeshReadWrite)
            {
                FisherCharacterSetup.EnableHeadMeshReadWrite(model, result.Warnings);
            }

            var root =(GameObject)PrefabUtility.InstantiatePrefab(template, scene);
            root.name = fisherName;
            bool succeeded = false;
            try
            {
                option.BuildCharacter(root, model, rod, result);
                succeeded = result.Error == null;
                if (succeeded)
                {
                    ApplyAvatarOverride(root, model, avatarOverride);
                }
            }
            finally
            {
                // A failed build (an error or an exception) must not leave a half-built fisher in the scene.
                if (!succeeded)
                {
                    Object.DestroyImmediate(root);
                }
            }

            if (succeeded)
            {
                result.SceneInstance = root;
            }

            return result;
        }

        /// <summary>Loads the Sunfish Creations Player Fisher template prefab, wherever the package folder was moved.</summary>
        /// <returns>The template, or null if it is missing.</returns>
        public static GameObject LoadTemplate()
        {
            return CreateDefaultOption().LoadTemplate();
        }

        /// <summary>Loads the default fishing rod prefab of Sunfish Creations fishers.</summary>
        /// <returns>The rod, or null if it is missing.</returns>
        public static FishingRod LoadDefaultRod()
        {
            return CreateDefaultOption().LoadDefaultRod();
        }

        private static FisherControllerOption CreateDefaultOption()
        {
            return new SunfishFisherControllerOption();
        }

        // Checked before anything is written, so rebuilding an existing fisher never leaves it half built.
        private static string CheckInputs(FisherControllerOption option, GameObject template, GameObject model)
        {
            if (template == null)
            {
                return option.MissingTemplateMessage;
            }

            string templateError = option.CheckTemplate(template);
            if (templateError != null)
            {
                return templateError;
            }

            if (model == null || FisherModelValidator.FindHumanoidAnimator(model) == null)
            {
                return ModelWithoutAnimatorMessage;
            }

            return null;
        }

        // Asset paths are relative to the project folder, which is the parent of Assets.
        // Points every Animator in the fisher that still uses the model's avatar at the override. The option may have
        // moved the model's Animator settings onto another object, so the whole fisher is searched.
        private static void ApplyAvatarOverride(GameObject root, GameObject model, Avatar avatarOverride)
        {
            Animator modelAnimator = FisherModelValidator.FindHumanoidAnimator(model);
            if (avatarOverride == null || modelAnimator == null)
            {
                return;
            }

            Avatar modelAvatar = modelAnimator.avatar;
            foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (animator.avatar == modelAvatar)
                {
                    animator.avatar = avatarOverride;
                }
            }
        }

        private static string GetFullPath(string assetPath)
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath));
        }

        // Puts back the prefab that was at the path before the build, keeping its GUID (the .meta file is never
        // touched), or removes the file the failed build created.
        private static void RestorePreviousAsset(string savePath, string fullPath, byte[] previousContents)
        {
            if (previousContents != null)
            {
                File.WriteAllBytes(fullPath, previousContents);
                AssetDatabase.ImportAsset(savePath, ImportAssetOptions.ForceUpdate);
            }
            else if (File.Exists(fullPath))
            {
                AssetDatabase.DeleteAsset(savePath);
            }
        }

        // A variant with no changes yet. Saving onto an existing fisher keeps its GUID, so scenes using it update.
        private static bool SaveEmptyVariant(GameObject template, string savePath, string fisherName)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(template, previewScene);
                instance.name = fisherName;
                PrefabUtility.SaveAsPrefabAsset(instance, savePath, out bool saved);
                return saved;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
