using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Shows which render pipeline the project uses and which one Arcade Fishing's materials and demo scenes are set up
    /// for, and installs the support package of any pipeline. Installing a pipeline the project does not render with asks
    /// for confirmation first. Opens by itself when the two do not match.
    /// </summary>
    public class RenderPipelineWizard : EditorWindow
    {
        private const string MenuPath = "Tools/Sunfish Creations/Arcade Fishing/Render Pipeline";
        private const string WindowTitle = "Render Pipeline";
        private const string WindowIconName = "Shader Icon";
        private const float ContentPadding = 6f;
        private const float InstallButtonWidth = 90f;
        private const float InstallButtonHeight = 24f;
        private static readonly Vector2 MinimumWindowSize = new Vector2(340f, 300f);
        private const string MatchIconName = "TestPassed";
        private const string MatchMessage = "Your project renders with {0} and Arcade Fishing is set up for {0}. Nothing to install.";
        private const string MismatchMessage = "Your project renders with {1}, but Arcade Fishing is set up for {0}, so its materials render pink. Install {1} support below.";
        private const string CustomPipelineMessage = "Your project uses a custom render pipeline. Install the support package it is based on.";
        private const string UnknownInstalledMessage = "Your project renders with {0}, but Arcade Fishing's materials could not be recognised. Install {0} support below.";

        private const string ActiveBadge = "Your pipeline";
        private const string InstalledBadge = "Installed";
        private const string BadgeSeparator = " · ";
        private const string InstallButtonLabel = "Install";
        private const string ReinstallButtonLabel = "Reinstall";
        private const string MissingPackageTooltip = "The package file is missing. Reimport Arcade Fishing from the Package Manager.";

        private const string ConfirmTitle = "Install {0} support?";
        private const string ReplacedAssetsMessage =
            "This replaces Arcade Fishing's materials, demo scenes, their Volume Profiles and the camera prefab with the {0} versions. " +
            "Changes you made to those assets are lost.";
        private const string WrongPipelineTitle = "Your project doesn't use {0}";
        private const string WrongPipelineMessage =
            "Your project renders with {0}, not {1}.\n\nInstalling {1} support makes Arcade Fishing's materials render pink until you switch the project to {1}.\n\n";
        private const string InstallButton = "Install";
        private const string InstallAnywayButton = "Install Anyway";
        private const string CancelButton = "Cancel";

        private const string AutoOpenLabel = "Open when the materials don't match the pipeline";
        private const string AutoOpenTooltip = "Opens this window after an import or script reload whenever Arcade Fishing's materials are set up for a different pipeline than the project uses.";
        // Keyed by project path, since EditorPrefs is shared between projects.
        private const string AutoOpenPrefKeyPrefix = "SunfishCreations.ArcadeFishing.RenderPipelineWizard.AutoOpen.";
        private const string OpenedThisSessionKey = "SunfishCreations.ArcadeFishing.RenderPipelineWizard.OpenedThisSession";

        private RenderPipelineKind activePipeline;
        private RenderPipelineKind installedPipeline;
        private Vector2 scrollPosition;

        private static string AutoOpenPrefKey => AutoOpenPrefKeyPrefix + Application.dataPath;

        /// <summary>Opens the wizard.</summary>
        [MenuItem(MenuPath)]
        public static void ShowWindow()
        {
            GetWindow<RenderPipelineWizard>().Show();
        }

        /// <summary>Whether Arcade Fishing's materials are set up for a different pipeline than the project renders with.</summary>
        /// <returns>True when the materials need another support package to render.</returns>
        public static bool IsMismatched()
        {
            RenderPipelineKind active = RenderPipelineDetection.GetActivePipeline();
            RenderPipelineKind installed = RenderPipelineDetection.GetInstalledPipeline();
            return active != RenderPipelineKind.Unknown && installed != RenderPipelineKind.Unknown && active != installed;
        }

        [InitializeOnLoadMethod]
        private static void RegisterAutoOpen()
        {
            // Unsubscribe first so a script reload never leaves a duplicate handler behind.
            EditorApplication.delayCall -= OpenIfMismatched;
            EditorApplication.delayCall += OpenIfMismatched;
        }

        private static void OpenIfMismatched()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode
                || !EditorPrefs.GetBool(AutoOpenPrefKey, true) || SessionState.GetBool(OpenedThisSessionKey, false)
                || !IsMismatched())
            {
                return;
            }

            // Once per editor session, so a deliberate mismatch is not nagged about on every recompile.
            SessionState.SetBool(OpenedThisSessionKey, true);
            ShowWindow();
        }

        private void OnEnable()
        {
            // Set here rather than when opening, so the title and size survive a script reload.
            titleContent = new GUIContent(WindowTitle, EditorGUIUtility.IconContent(WindowIconName).image);
            minSize = MinimumWindowSize;
            RenderPipelineSupportPackage.Installed -= OnPackageInstalled;
            RenderPipelineSupportPackage.Installed += OnPackageInstalled;
            RefreshStatus();
        }

        private void OnDisable()
        {
            RenderPipelineSupportPackage.Installed -= OnPackageInstalled;
        }

        private void OnFocus()
        {
            RefreshStatus();
        }

        private void OnProjectChange()
        {
            RefreshStatus();
            Repaint();
        }

        private void OnPackageInstalled()
        {
            RefreshStatus();
            Repaint();
        }

        private void RefreshStatus()
        {
            activePipeline = RenderPipelineDetection.GetActivePipeline();
            installedPipeline = RenderPipelineDetection.GetInstalledPipeline();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            GUILayout.BeginHorizontal();
            GUILayout.Space(ContentPadding);
            GUILayout.BeginVertical();
            GUILayout.Space(ContentPadding);

            DrawStatus();
            foreach (RenderPipelineSupportPackage package in RenderPipelineSupportPackage.All)
            {
                DrawPackageCard(package);
            }

            DrawAutoOpenToggle();

            GUILayout.Space(ContentPadding);
            GUILayout.EndVertical();
            GUILayout.Space(ContentPadding);
            GUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }

        private void DrawStatus()
        {
            string activeName = RenderPipelineDetection.GetDisplayName(activePipeline);
            if (activePipeline == RenderPipelineKind.Unknown)
            {
                EditorGUILayout.HelpBox(CustomPipelineMessage, MessageType.Info);
            }
            else if (installedPipeline == RenderPipelineKind.Unknown)
            {
                EditorGUILayout.HelpBox(string.Format(UnknownInstalledMessage, activeName), MessageType.Warning);
            }
            else if (activePipeline == installedPipeline)
            {
                EditorGUILayout.HelpBox(new GUIContent(string.Format(MatchMessage, activeName), EditorGUIUtility.IconContent(MatchIconName).image));
            }
            else
            {
                string message = string.Format(MismatchMessage, RenderPipelineDetection.GetDisplayName(installedPipeline), activeName);
                EditorGUILayout.HelpBox(message, MessageType.Warning);
            }
        }

        // One card per pipeline: name and badges, a description, and the install button on the right.
        private void DrawPackageCard(RenderPipelineSupportPackage package)
        {
            string pipelineName = RenderPipelineDetection.GetDisplayName(package.Pipeline);
            bool isInstalled = package.Pipeline == installedPipeline;

            ArcadeFishingEditorStyles.BeginCard(null);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(pipelineName, ArcadeFishingEditorStyles.CardTitle, GUILayout.ExpandWidth(false));
            Color previousColor = GUI.contentColor;
            GUI.contentColor = ArcadeFishingEditorStyles.AccentColor;
            GUILayout.Label(BuildBadges(package.Pipeline == activePipeline, isInstalled), EditorStyles.miniBoldLabel);
            GUI.contentColor = previousColor;
            EditorGUILayout.EndHorizontal();
            GUILayout.Label(package.IsAvailable ? package.Description : MissingPackageTooltip, ArcadeFishingEditorStyles.Description);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(InstallButtonWidth));
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(!package.IsAvailable))
            {
                string buttonLabel = isInstalled ? ReinstallButtonLabel : InstallButtonLabel;
                if (GUILayout.Button(buttonLabel, GUILayout.Width(InstallButtonWidth), GUILayout.Height(InstallButtonHeight)))
                {
                    if (ConfirmInstall(package.Pipeline))
                    {
                        // Imported after this GUI pass, so the import never runs inside a layout.
                        EditorApplication.delayCall += package.Install;
                    }

                    // The modal dialog broke this pass's layout; start a fresh one.
                    GUIUtility.ExitGUI();
                }
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            ArcadeFishingEditorStyles.EndCard();
        }

        private static string BuildBadges(bool isActive, bool isInstalled)
        {
            if (isActive && isInstalled)
            {
                return ActiveBadge + BadgeSeparator + InstalledBadge;
            }

            if (isActive)
            {
                return ActiveBadge;
            }

            return isInstalled ? InstalledBadge : string.Empty;
        }

        private bool ConfirmInstall(RenderPipelineKind target)
        {
            string targetName = RenderPipelineDetection.GetDisplayName(target);
            string replacedAssets = string.Format(ReplacedAssetsMessage, targetName);

            // A custom pipeline cannot be compared, so it only gets the regular confirmation.
            if (activePipeline == RenderPipelineKind.Unknown || target == activePipeline)
            {
                return EditorUtility.DisplayDialog(string.Format(ConfirmTitle, targetName), replacedAssets, InstallButton, CancelButton);
            }

            string activeName = RenderPipelineDetection.GetDisplayName(activePipeline);
            string message = string.Format(WrongPipelineMessage, activeName, targetName) + replacedAssets;
            return EditorUtility.DisplayDialog(string.Format(WrongPipelineTitle, targetName), message, InstallAnywayButton, CancelButton);
        }

        private static void DrawAutoOpenToggle()
        {
            bool autoOpen = EditorPrefs.GetBool(AutoOpenPrefKey, true);
            bool newAutoOpen = EditorGUILayout.ToggleLeft(new GUIContent(AutoOpenLabel, AutoOpenTooltip), autoOpen);
            if (newAutoOpen != autoOpen)
            {
                EditorPrefs.SetBool(AutoOpenPrefKey, newAutoOpen);
            }
        }
    }
}
