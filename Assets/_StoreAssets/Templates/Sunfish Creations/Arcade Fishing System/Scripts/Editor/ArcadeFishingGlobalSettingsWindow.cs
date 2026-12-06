using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Editor window that edits the <see cref="ArcadeFishingGlobalSettings"/> asset, creating it when missing.
    /// The same page is available under Project Settings > Sunfish Creations > Arcade Fishing.
    /// </summary>
    public class ArcadeFishingGlobalSettingsWindow : EditorWindow
    {
        private const string MenuPath = "Tools/Sunfish Creations/Arcade Fishing/Global Settings";
        private const string WindowTitle = "Arcade Fishing";
        private const string WindowIconName = "Settings";
        private const string ProjectSettingsPath = "Project/Sunfish Creations/Arcade Fishing";
        // The package's own Resources folder, found by GUID so it still works after the package folder is moved.
        private const string PackageResourcesFolderGuid = "e788e8c922d546b59f9365c29377ae80";
        private const string FallbackResourcesFolder = "Assets/Resources";
        private const string AssetExtension = ".asset";
        private const string MissingAssetTitle = "No settings asset yet";
        private const string CreateButtonLabel = "Create Settings Asset";
        private const float CreateButtonHeight = 32f;
        private const float ContentPadding = 8f;
        private static readonly Vector2 MinimumWindowSize = new Vector2(380f, 420f);
        private static readonly string[] SearchKeywords = { "fishing", "bite", "cast", "reel", "tug of war", "fin chase", "spawned rod", "swimming fish" };

        private ArcadeFishingGlobalSettings settings;
        private ArcadeFishingGlobalSettingsEditor settingsEditor;
        private Vector2 scrollPosition;

        /// <summary>Opens the window.</summary>
        [MenuItem(MenuPath)]
        public static void ShowWindow()
        {
            ArcadeFishingGlobalSettingsWindow window = GetWindow<ArcadeFishingGlobalSettingsWindow>();
            window.titleContent = new GUIContent(WindowTitle, EditorGUIUtility.IconContent(WindowIconName).image);
            window.minSize = MinimumWindowSize;
            window.Show();
        }

        /// <summary>Loads the settings asset from Resources, or returns null when none exists.</summary>
        public static ArcadeFishingGlobalSettings LoadSettingsAsset()
        {
            return Resources.Load<ArcadeFishingGlobalSettings>(ArcadeFishingGlobalSettings.ResourceName);
        }

        /// <summary>Creates the settings asset in the default Resources folder and pings it.</summary>
        public static ArcadeFishingGlobalSettings CreateSettingsAsset()
        {
            string resourcesFolder = AssetDatabase.GUIDToAssetPath(PackageResourcesFolderGuid);
            if (string.IsNullOrEmpty(resourcesFolder) || !AssetDatabase.IsValidFolder(resourcesFolder))
            {
                resourcesFolder = FallbackResourcesFolder;
            }

            Directory.CreateDirectory(resourcesFolder);
            AssetDatabase.Refresh();

            ArcadeFishingGlobalSettings asset = CreateInstance<ArcadeFishingGlobalSettings>();
            string assetPath = $"{resourcesFolder}/{ArcadeFishingGlobalSettings.ResourceName}{AssetExtension}";
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
            return asset;
        }

        /// <summary>
        /// Draws the full settings page (banner, rule cards and asset footer), or the empty state with a create button.
        /// Shared by the window and the Project Settings page.
        /// </summary>
        /// <param name="settings">Settings asset to edit. Replaced when the user creates one.</param>
        /// <param name="settingsEditor">Cached editor for the asset. Created or replaced as needed.</param>
        public static void DrawSettingsPage(ref ArcadeFishingGlobalSettings settings, ref ArcadeFishingGlobalSettingsEditor settingsEditor)
        {
            if (settings == null)
            {
                DrawMissingAsset(ref settings);
                return;
            }

            Editor editor = settingsEditor;
            Editor.CreateCachedEditor(settings, typeof(ArcadeFishingGlobalSettingsEditor), ref editor);
            settingsEditor = (ArcadeFishingGlobalSettingsEditor)editor;
            settingsEditor.DrawsBanner = true;
            settingsEditor.DrawsAssetFooter = true;
            settingsEditor.OnInspectorGUI();
        }

        [SettingsProvider]
        private static SettingsProvider CreateProjectSettingsProvider()
        {
            ArcadeFishingGlobalSettings providerSettings = null;
            ArcadeFishingGlobalSettingsEditor providerEditor = null;

            return new SettingsProvider(ProjectSettingsPath, SettingsScope.Project)
            {
                label = WindowTitle,
                keywords = new HashSet<string>(SearchKeywords),
                activateHandler = (searchContext, rootElement) => providerSettings = LoadSettingsAsset(),
                deactivateHandler = () => DestroyEditor(ref providerEditor),
                guiHandler = searchContext => DrawSettingsPage(ref providerSettings, ref providerEditor)
            };
        }

        private static void DrawMissingAsset(ref ArcadeFishingGlobalSettings settings)
        {
            ArcadeFishingEditorStyles.DrawBanner(ArcadeFishingGlobalSettingsEditor.BannerTitle, ArcadeFishingGlobalSettingsEditor.BannerSubtitle);
            ArcadeFishingEditorStyles.BeginCard(MissingAssetTitle);
            EditorGUILayout.LabelField(
                $"No '{ArcadeFishingGlobalSettings.ResourceName}' asset was found in a Resources folder, so every rule uses its default. Create one to choose how your game fishes.",
                ArcadeFishingEditorStyles.Description);
            GUILayout.Space(ArcadeFishingEditorStyles.Spacing);
            if (GUILayout.Button(CreateButtonLabel, GUILayout.Height(CreateButtonHeight)))
            {
                settings = CreateSettingsAsset();
            }

            ArcadeFishingEditorStyles.EndCard();
        }

        private static void DestroyEditor(ref ArcadeFishingGlobalSettingsEditor editor)
        {
            if (editor != null)
            {
                DestroyImmediate(editor);
                editor = null;
            }
        }

        private void OnEnable()
        {
            settings = LoadSettingsAsset();
        }

        private void OnDisable()
        {
            DestroyEditor(ref settingsEditor);
        }

        private void OnProjectChange()
        {
            // Picks up an asset that was created, moved or deleted outside this window.
            settings = LoadSettingsAsset();
            Repaint();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            GUILayout.BeginHorizontal();
            GUILayout.Space(ContentPadding);
            GUILayout.BeginVertical();
            GUILayout.Space(ContentPadding);

            DrawSettingsPage(ref settings, ref settingsEditor);

            GUILayout.Space(ContentPadding);
            GUILayout.EndVertical();
            GUILayout.Space(ContentPadding);
            GUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }
    }
}
