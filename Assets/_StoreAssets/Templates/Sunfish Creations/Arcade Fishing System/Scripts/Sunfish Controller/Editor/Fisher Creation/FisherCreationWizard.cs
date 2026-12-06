using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Creates a fisher from any Humanoid model in one click, with the model as its character, placed in the open scene in
    /// place of the current fisher. A scene character is replaced where it stands. Optionally the fisher is also saved as a
    /// prefab variant of Player Fisher in the project's Assets/Arcade Fishing Fishers folder.
    /// When more than one <see cref="FisherControllerOption"/> is available (for example with the Starter Assets
    /// Integration), a Controller card picks which third person character controller the fisher is built for.
    /// </summary>
    public class FisherCreationWizard : EditorWindow
    {
        private const string WindowTitle = "Create Player";
        private const string ToolsMenuPath = "Tools/Sunfish Creations/Arcade Fishing/Create Player (Wizard)";
        private const string GameObjectMenuPath = "GameObject/Sunfish Creations/Create Player (Wizard)";
        private const int GameObjectMenuPriority = -100;
        private const string FisherNameSuffix = " Fisher";
        private const string SaveFolder = "Assets/Arcade Fishing Fishers";
        private const char InvalidFileNameReplacement = '_';
        private const string OverwriteTitle = "Replace Fisher?";
        private const string OverwriteFormat = "'{0}' already exists. Rebuild it from the model? Scenes using it keep their references.";
        private const string OverwriteConfirm = "Rebuild";
        private const string Cancel = "Cancel";
        private const string BuildFailedTitle = "Fisher Not Created";
        private const string Ok = "OK";
        private const string LogPrefix = "[Create Fisher]";
        private const string CreatedFormat = "{0} Created '{1}'.";
        private const string CreatedInSceneFormat = "{0} Created '{1}' in scene '{2}'.";
        private const string MusclesOptimizedFormat = "The arm muscle ranges of '{0}' were optimized so the arms clear the body.";
        private const string MusclesOptimizedCopyFormat = "The arm muscle ranges were optimized in a copy of the model's avatar, '{0}', so the original avatar stays untouched.";
        private const string MusclesNotSupportedMessage = "The arm muscle ranges were not optimized: the model's Humanoid avatar is not a saved asset that can be edited or copied.";
        private const string AvatarCopyFolderName = "Avatars";
        private const string ReadyMessage = "Ready.";
        private const string InfoMessageFormat = "Creates a {0} in the open scene with your model as the character.";
        private const string FallbackTemplateName = "fisher";
        private const string ControllerCardTitle = "Controller";
        // The controller card is only worth showing when there is a choice to make.
        private const int MinOptionsForControllerCard = 2;
        private const string ModelCardTitle = "Character";
        private const string ModelCardIcon = "Avatar Icon";
        private const float BuildButtonHeight = 30f;
        private const float WindowMinWidth = 360f;
        private const float WindowMinHeight = 240f;

        private static readonly GUIContent ControllerLabel = new GUIContent("Character Controller",
            "Which character controller moves the fisher. The fishing, item and input components are the same for both.");
        private static readonly GUIContent ModelLabel = new GUIContent("Humanoid Model",
            "The character model asset (FBX or prefab) or a character in the scene. Its Rig must be set to Humanoid.");
        private static readonly GUIContent RodLabel = new GUIContent("Starting Rod",
            "Rod the fisher uses. In Equipped Rod start mode the fisher starts the game holding it; in Spawned Rod mode it is spawned in hand when fishing starts.");
        private static readonly GUIContent SaveAsVariantLabel = new GUIContent("Save as Prefab Variant",
            "Also saves '<model> Fisher' as a prefab variant of the selected controller's template (Player Fisher for Sunfish Creations) in Assets/Arcade Fishing Fishers. When off, the fisher only exists in the open scene.");
        private static readonly GUIContent OptimizeMusclesLabel = new GUIContent("Optimize Muscle Settings",
            "Narrows the model's Arm Down-Up muscle range in its avatar settings so the fishing poses keep the hands clear of the hips and legs. Arms whose ranges you already customized are left as they are. Avatars made by character tools (such as Synty Sidekick) are not edited: the fisher gets an optimized copy saved in Assets/Arcade Fishing Fishers/Avatars.");
        private static readonly GUIContent BuildLabel = new GUIContent("Create Fisher",
            "Places '<model> Fisher' in the open scene in place of the current fisher, taking over its camera and UI links. A character picked from the scene is replaced where it stands.");

        [SerializeField] private GameObject model;
        [SerializeField] private FishingRod rod;
        [SerializeField] private bool saveAsPrefabVariant;
        [SerializeField] private bool optimizeMuscleSettings = true;
        // Stored by type name rather than by instance: options are plain classes recreated on every lookup, and the
        // name survives recompiles, domain reloads and editor restarts.
        [SerializeField] private string controllerOptionTypeName;

        private FisherModelReport report;
        // Refreshed from FisherControllerOptions.GetAvailable() on enable and on every GUI pass, never cached statically.
        private List<FisherControllerOption> controllerOptions;
        private FisherControllerOption selectedOption;

        /// <summary>Opens the wizard.</summary>
        [MenuItem(ToolsMenuPath)]
        public static void Open()
        {
            Open(null);
        }

        /// <summary>Opens the wizard with the given model picked.</summary>
        /// <param name="startModel">Model asset or scene object, or null.</param>
        public static void Open(GameObject startModel)
        {
            var window = GetWindow<FisherCreationWizard>(WindowTitle);
            window.minSize = new Vector2(WindowMinWidth, WindowMinHeight);
            if (startModel != null)
            {
                window.model = startModel;
            }

            window.Show();
        }

        [MenuItem(GameObjectMenuPath, false, GameObjectMenuPriority)]
        private static void OpenFromHierarchy(MenuCommand command)
        {
            Open(command.context as GameObject ?? Selection.activeGameObject);
        }

        private void OnEnable()
        {
            ResolveControllerOption();
            if (rod == null && selectedOption != null)
            {
                rod = selectedOption.LoadDefaultRod();
            }
        }

        private void OnGUI()
        {
            ResolveControllerOption();
            if (selectedOption == null)
            {
                return;
            }

            EditorGUILayout.HelpBox(GetInfoMessage(), MessageType.None);

            if (controllerOptions.Count >= MinOptionsForControllerCard)
            {
                DrawControllerCard();
                GUILayout.Space(ArcadeFishingEditorStyles.Spacing);
            }

            ArcadeFishingEditorStyles.BeginCard(ModelCardTitle, ModelCardIcon);
            model = (GameObject)EditorGUILayout.ObjectField(ModelLabel, model, typeof(GameObject), true);
            rod = (FishingRod)EditorGUILayout.ObjectField(RodLabel, rod, typeof(FishingRod), false);
            saveAsPrefabVariant = EditorGUILayout.Toggle(SaveAsVariantLabel, saveAsPrefabVariant);
            // Hidden for options that do not play the Sunfish arm poses. The stored value is kept, so switching back
            // restores the user's choice.
            if (selectedOption.SupportsMuscleOptimization)
            {
                optimizeMuscleSettings = EditorGUILayout.Toggle(OptimizeMusclesLabel, optimizeMuscleSettings);
            }

            // Rechecked every repaint, so fixing the model's import settings is picked up right away.
            report = model != null ? ValidateModel(model, selectedOption) : null;
            if (report != null)
            {
                DrawReport();
            }

            ArcadeFishingEditorStyles.EndCard();

            GUILayout.Space(ArcadeFishingEditorStyles.Spacing);
            using (new EditorGUI.DisabledScope(report == null || !report.IsValid))
            {
                if (GUILayout.Button(BuildLabel, GUILayout.Height(BuildButtonHeight)))
                {
                    // Deferred so the build, which may show dialogs, does not run in the middle of the layout pass.
                    EditorApplication.delayCall += Build;
                }
            }
        }

        // Matches the option stored by type name against the options available now. Falls back to the first option
        // without overwriting the stored name, so the choice comes back if its option is only missing temporarily.
        private void ResolveControllerOption()
        {
            controllerOptions = FisherControllerOptions.GetAvailable();
            selectedOption = null;
            foreach (FisherControllerOption option in controllerOptions)
            {
                if (option.GetType().FullName == controllerOptionTypeName)
                {
                    selectedOption = option;
                    break;
                }
            }

            if (selectedOption == null && controllerOptions.Count > 0)
            {
                selectedOption = controllerOptions[0];
            }
        }

        private void DrawControllerCard()
        {
            int currentIndex = controllerOptions.IndexOf(selectedOption);
            var optionLabels = new string[controllerOptions.Count];
            for (int i = 0; i < controllerOptions.Count; i++)
            {
                optionLabels[i] = controllerOptions[i].DisplayName;
            }

            ArcadeFishingEditorStyles.BeginCard(ControllerCardTitle);
            int newIndex = ArcadeFishingEditorStyles.DrawSegmentedSelector(ControllerLabel, currentIndex, optionLabels, false);
            if (newIndex != currentIndex && newIndex >= 0)
            {
                SelectControllerOption(controllerOptions[newIndex]);
            }

            ArcadeFishingEditorStyles.DrawOptionDescription(selectedOption.Description, selectedOption.Requirements);
            ArcadeFishingEditorStyles.EndCard();
        }

        // The rod follows the controller, unless the user already picked a rod other than the previous default.
        private void SelectControllerOption(FisherControllerOption option)
        {
            FisherControllerOption previousOption = selectedOption;
            selectedOption = option;
            controllerOptionTypeName = option.GetType().FullName;
            if (rod == null || (previousOption != null && rod == previousOption.LoadDefaultRod()))
            {
                rod = option.LoadDefaultRod();
            }
        }

        private string GetInfoMessage()
        {
            GameObject template = selectedOption.LoadTemplate();
            return string.Format(InfoMessageFormat, template != null ? template.name : FallbackTemplateName);
        }

        // The generic Humanoid checks, then the option's own checks and its template, so a broken template blocks
        // the build before anything is written.
        private static FisherModelReport ValidateModel(GameObject modelToCheck, FisherControllerOption option)
        {
            FisherModelReport modelReport = FisherModelValidator.Validate(modelToCheck);
            option.Validate(modelToCheck, modelReport);

            GameObject template = option.LoadTemplate();
            string templateError = template == null ? option.MissingTemplateMessage : option.CheckTemplate(template);
            if (templateError != null)
            {
                modelReport.Errors.Add(templateError);
            }

            return modelReport;
        }

        private void DrawReport()
        {
            foreach (string error in report.Errors)
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
            }

            foreach (string warning in report.Warnings)
            {
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
            }

            if (report.IsValid && report.Warnings.Count == 0)
            {
                EditorGUILayout.HelpBox(ReadyMessage, MessageType.Info);
            }
        }

        // Generated fishers sit next to the template they are variants of.
        private static string GetTemplateFolder(FisherControllerOption option)
        {
            GameObject template = option.LoadTemplate();
            return template != null ? Path.GetDirectoryName(AssetDatabase.GetAssetPath(template)).Replace('\\', '/') : null;
        }

        // New fishers go to a project folder outside the package, so updating Arcade Fishing never touches them.
        // A fisher that already sits next to the template (such as the demo fisher) is rebuilt where it is.
        private static string GetSavePath(string templateFolder, string fileName)
        {
            string templateFolderPath = FisherEditorUtility.CombineAssetPath(templateFolder, fileName);
            return AssetDatabase.LoadAssetAtPath<GameObject>(templateFolderPath) != null
                ? templateFolderPath
                : FisherEditorUtility.CombineAssetPath(SaveFolder, fileName);
        }

        private static string ToFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            var cleaned = new System.Text.StringBuilder(name.Length);
            foreach (char character in name)
            {
                cleaned.Append(System.Array.IndexOf(invalid, character) >= 0 ? InvalidFileNameReplacement : character);
            }

            return cleaned.ToString().Trim();
        }

        // Saves the fisher as a prefab variant, asking before rebuilding an existing one. Null when cancelled.
        private FisherBuildResult BuildPrefabVariant(string fisherName, FisherControllerOption option, Avatar avatarOverride)
        {
            string templateFolder = GetTemplateFolder(option);
            if (templateFolder == null)
            {
                EditorUtility.DisplayDialog(BuildFailedTitle, option.MissingTemplateMessage, Ok);
                return null;
            }

            string savePath = GetSavePath(templateFolder, ToFileName(fisherName) + FisherBuilder.PrefabExtension);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(savePath) != null
                && !EditorUtility.DisplayDialog(OverwriteTitle, string.Format(OverwriteFormat, savePath), OverwriteConfirm, Cancel))
            {
                return null;
            }

            return FisherBuilder.CreateFisherVariant(model, rod, savePath, option, avatarOverride);
        }

        private void Build()
        {
            // Resolved again because the build runs on a delayed call, after the GUI pass that requested it.
            ResolveControllerOption();
            FisherControllerOption option = selectedOption;
            if (model == null || option == null || report == null || !report.IsValid)
            {
                return;
            }

            var notes = new List<string>();
            Avatar avatarOverride = null;
            if (optimizeMuscleSettings && option.SupportsMuscleOptimization)
            {
                avatarOverride = OptimizeMuscles(notes);
            }

            GameObject sceneModel = EditorUtility.IsPersistent(model) ? null : model;
            string fisherName = model.name + FisherNameSuffix + option.PrefabNameSuffix;
            FisherBuildResult result = saveAsPrefabVariant
                ? BuildPrefabVariant(fisherName, option, avatarOverride)
                : FisherBuilder.CreateSceneFisher(model, rod, FisherSceneInstaller.GetTargetScene(sceneModel), fisherName, option, avatarOverride);
            if (result == null)
            {
                return;
            }

            if (result.Prefab == null && result.SceneInstance == null)
            {
                EditorUtility.DisplayDialog(BuildFailedTitle, result.Error, Ok);
                return;
            }

            notes.AddRange(result.Warnings);

            if (result.Prefab != null)
            {
                GameObject fisher = FisherSceneInstaller.AddToActiveScene(result.Prefab, sceneModel, notes, option);
                EditorGUIUtility.PingObject(result.Prefab);
                Debug.Log(string.Format(CreatedFormat, LogPrefix, AssetDatabase.GetAssetPath(result.Prefab)) + FormatNotes(notes), fisher);
                return;
            }

            GameObject sceneFisher = FisherSceneInstaller.InstallSceneFisher(result.SceneInstance, sceneModel, notes, option);
            EditorGUIUtility.PingObject(sceneFisher);
            Debug.Log(string.Format(CreatedInSceneFormat, LogPrefix, sceneFisher.name, sceneFisher.scene.name) + FormatNotes(notes), sceneFisher);
        }

        // Runs before the fisher is built. Edits the model's import settings so the fisher uses the reimported avatar, or,
        // for a standalone avatar made by a character tool, returns the optimized copy the fisher must use (else null).
        private Avatar OptimizeMuscles(List<string> notes)
        {
            string modelAssetPath = EditorUtility.IsPersistent(model) ? AssetDatabase.GetAssetPath(model) : null;
            string avatarCopyFolder = FisherEditorUtility.CombineAssetPath(SaveFolder, AvatarCopyFolderName);
            FisherMuscleSettingsResult outcome = FisherMuscleSettings.Optimize(model, avatarCopyFolder, out string editedPath, out Avatar fisherAvatar);
            switch (outcome)
            {
                case FisherMuscleSettingsResult.NotSupported:
                    notes.Add(MusclesNotSupportedMessage);
                    return null;
                case FisherMuscleSettingsResult.OptimizedCopy:
                    notes.Add(string.Format(MusclesOptimizedCopyFormat, editedPath));
                    return fisherAvatar;
                case FisherMuscleSettingsResult.Optimized:
                    break;
                default:
                    return null;
            }

            notes.Add(string.Format(MusclesOptimizedFormat, editedPath));
            // The reimport can replace the model asset's objects, so the picked asset is loaded again.
            if (modelAssetPath != null)
            {
                model = AssetDatabase.LoadMainAssetAtPath(modelAssetPath) as GameObject ?? model;
            }

            return null;
        }

        private static string FormatNotes(List<string> notes)
        {
            return notes.Count > 0 ? "\n" + string.Join("\n", notes) : string.Empty;
        }
    }
}
