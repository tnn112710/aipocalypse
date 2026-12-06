using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Inspector of <see cref="ArcadeFishingGlobalSettings"/>: a banner, one card per rule with a segmented selector,
    /// a description of the selected option and the components it needs. Also hosted by the Global Settings window
    /// and the Project Settings page.
    /// </summary>
    [CustomEditor(typeof(ArcadeFishingGlobalSettings))]
    public class ArcadeFishingGlobalSettingsEditor : Editor
    {
        /// <summary>Title shown in the banner.</summary>
        public const string BannerTitle = "Arcade Fishing";

        /// <summary>Subtitle shown in the banner.</summary>
        public const string BannerSubtitle = "Global Settings  ·  Sunfish Creations";

        private const string CatchingTitle = "Catching";
        private const string CastingTitle = "Casting";
        private const string StartingTitle = "Starting";
        private const string FishBehaviourTitle = "Fish Behaviour";
        private const string TutorialTitle = "Tutorial";
        private const string ClearTutorialHistoryLabel = "Reset Shown Tutorials";
        private const string ClearTutorialHistoryTooltip = "Forgets which tutorials were already shown on this machine (PlayerPrefs) and in the current Play session, so they show again.";
        private const string ClearTutorialHistoryMessage = "Shown tutorials were reset.";
        private const string AssetTitle = "Settings Asset";
        private const string AssetLabel = "Asset";
        private const string SelectLabel = "Select";
        private const string PingLabel = "Ping";
        private const float SmallButtonWidth = 60f;

        private static readonly Dictionary<FishingMode, OptionInfo> FishingModeInfo = new Dictionary<FishingMode, OptionInfo>
        {
            { FishingMode.Simple, new OptionInfo("Press Use while the fish bites to hook it. The quickest, most casual loop.", null) },
            { FishingMode.Reeling, new OptionInfo("Hold Reel to drag the bobber to the shore. The fish is hooked once it is close enough.", "Fishing Reeler") },
            { FishingMode.TugOfWar, new OptionInfo("Like Reeling, but the fish alternates between Tired and Struggle. While it struggles it runs away and the player steers against it.", "Fishing Reeler, Fishing Tug Of War") },
            { FishingMode.FinChase, new OptionInfo("A fish moves up and down a bar. Hold Reel to keep the catch zone over it until the catch meter is full.", "Fishing Reeler, Fishing Fin Chase, Fishing Fin Chase UI") },
        };

        private static readonly Dictionary<FishingCastMode, OptionInfo> CastModeInfo = new Dictionary<FishingCastMode, OptionInfo>
        {
            { FishingCastMode.Fixed, new OptionInfo("Press Use to cast right away to a water spot picked in front of the character.", null) },
            { FishingCastMode.Aimed, new OptionInfo("Hold Use to charge while a preview shows where the bobber lands along the camera direction. Release to cast.", "Fishing Cast Aim next to the Fishing Session (a Fishing Cast Preview prefab is optional)") },
        };

        private static readonly Dictionary<FishingStartMode, OptionInfo> StartModeInfo = new Dictionary<FishingStartMode, OptionInfo>
        {
            { FishingStartMode.EquippedRod, new OptionInfo("Classic flow: the player equips a fishing rod item and uses it.", null) },
            { FishingStartMode.SpawnedRod, new OptionInfo("The player presses the fish prompt inside a trigger area and a rod is spawned in hand.", "Spawned Rod Fishing Controller (with a rod prefab), Fishing Trigger Area on the water") },
        };

        private static readonly Dictionary<FishBiteSource, OptionInfo> BiteSourceInfo = new Dictionary<FishBiteSource, OptionInfo>
        {
            { FishBiteSource.FishableWater, new OptionInfo("The Fishable Area the bobber lands in picks a fish from its pool by rarity. It nibbles after the area's initial delay, wherever the bobber is.", "A fish pool on each Fishable Area") },
            { FishBiteSource.SwimmingFish, new OptionInfo("Wandering fish notice the bobber and swim to it before they nibble. What you see is what you catch.", "Swimming Fish and Fish Wander AI on each fish in the water") },
        };

        private static readonly Dictionary<TutorialDisplayMode, OptionInfo> TutorialDisplayModeInfo = new Dictionary<TutorialDisplayMode, OptionInfo>
        {
            { TutorialDisplayMode.Always, new OptionInfo("The tutorial opens every time a rod is picked up or the fish prompt is pressed. Handy while testing.", "Fishing Tutorial UI assigned on the Spawned Rod Fishing Controller") },
            { TutorialDisplayMode.EverySession, new OptionInfo("The tutorial opens once per gameplay session and shows again after the game is restarted.", "Fishing Tutorial UI assigned on the Spawned Rod Fishing Controller") },
            { TutorialDisplayMode.PlayerPrefs, new OptionInfo("The tutorial opens once and is saved in PlayerPrefs, so returning players do not see it again.", "Fishing Tutorial UI assigned on the Spawned Rod Fishing Controller") },
            { TutorialDisplayMode.Never, new OptionInfo("The tutorial is never shown.", null) },
        };

        private SerializedProperty fishingModeProperty;
        private SerializedProperty castModeProperty;
        private SerializedProperty startModeProperty;
        private SerializedProperty biteSourceProperty;
        private SerializedProperty tutorialDisplayModeProperty;

        /// <summary>When true the banner is drawn. The asset's own Inspector already has a header, so it is off there.</summary>
        public bool DrawsBanner { get; set; }

        /// <summary>When true a card with the asset reference and Select / Ping buttons is drawn at the bottom.</summary>
        public bool DrawsAssetFooter { get; set; }

        private void OnEnable()
        {
            fishingModeProperty = serializedObject.FindProperty(ArcadeFishingGlobalSettings.FishingModeFieldName);
            castModeProperty = serializedObject.FindProperty(ArcadeFishingGlobalSettings.CastModeFieldName);
            startModeProperty = serializedObject.FindProperty(ArcadeFishingGlobalSettings.StartModeFieldName);
            biteSourceProperty = serializedObject.FindProperty(ArcadeFishingGlobalSettings.BiteSourceFieldName);
            tutorialDisplayModeProperty = serializedObject.FindProperty(ArcadeFishingGlobalSettings.TutorialDisplayModeFieldName);
        }

        /// <summary>Draws the settings.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if (DrawsBanner)
            {
                ArcadeFishingEditorStyles.DrawBanner(BannerTitle, BannerSubtitle);
            }

            EditorGUI.BeginChangeCheck();

            DrawRuleCard(CatchingTitle, GlobalSettingsNames.FishingMode, fishingModeProperty, FishingModeInfo);
            DrawRuleCard(CastingTitle, GlobalSettingsNames.CastMode, castModeProperty, CastModeInfo);
            DrawRuleCard(StartingTitle, GlobalSettingsNames.StartMode, startModeProperty, StartModeInfo);
            DrawRuleCard(FishBehaviourTitle, GlobalSettingsNames.BiteSource, biteSourceProperty, BiteSourceInfo);
            DrawTutorialCard();

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                // Component inspectors hide and show fields based on these values.
                InternalEditorUtility.RepaintAllViews();
            }

            if (DrawsAssetFooter)
            {
                DrawAssetFooter();
            }
        }

        private void DrawRuleCard<TEnum>(string title, string settingName, SerializedProperty property, Dictionary<TEnum, OptionInfo> optionInfo)
            where TEnum : struct, Enum
        {
            if (property == null)
            {
                return;
            }

            TEnum[] values = (TEnum[])Enum.GetValues(typeof(TEnum));
            string[] labels = values.Select(value => GlobalSettingsNames.Nicify(value.ToString())).ToArray();
            int currentIndex = Array.FindIndex(values, value => Convert.ToInt32(value) == property.intValue);

            ArcadeFishingEditorStyles.BeginCard(title);

            GUIContent label = new GUIContent(settingName, property.tooltip);
            int selectedIndex = ArcadeFishingEditorStyles.DrawSegmentedSelector(label, currentIndex, labels, property.hasMultipleDifferentValues);
            if (selectedIndex != currentIndex && selectedIndex >= 0)
            {
                property.intValue = Convert.ToInt32(values[selectedIndex]);
            }

            if (selectedIndex >= 0)
            {
                DrawOptionInfo(values[selectedIndex], optionInfo);
            }

            ArcadeFishingEditorStyles.EndCard();
        }

        // A dropdown instead of a segmented selector: the option names are too long to sit side by side.
        private void DrawTutorialCard()
        {
            if (tutorialDisplayModeProperty == null)
            {
                return;
            }

            ArcadeFishingEditorStyles.BeginCard(TutorialTitle);

            GUIContent label = new GUIContent(GlobalSettingsNames.TutorialDisplayMode, tutorialDisplayModeProperty.tooltip);
            EditorGUILayout.PropertyField(tutorialDisplayModeProperty, label);

            TutorialDisplayMode selectedMode = (TutorialDisplayMode)tutorialDisplayModeProperty.intValue;
            if (!tutorialDisplayModeProperty.hasMultipleDifferentValues)
            {
                DrawOptionInfo(selectedMode, TutorialDisplayModeInfo);
            }

            if (selectedMode == TutorialDisplayMode.PlayerPrefs || selectedMode == TutorialDisplayMode.EverySession)
            {
                GUILayout.Space(ArcadeFishingEditorStyles.DescriptionSpacing);
                if (GUILayout.Button(new GUIContent(ClearTutorialHistoryLabel, ClearTutorialHistoryTooltip)))
                {
                    FishingTutorialHistory.ClearHistory();
                    Debug.Log($"[{nameof(ArcadeFishingGlobalSettings)}] {ClearTutorialHistoryMessage}");
                }
            }

            ArcadeFishingEditorStyles.EndCard();
        }

        private static void DrawOptionInfo<TEnum>(TEnum value, Dictionary<TEnum, OptionInfo> optionInfo)
        {
            if (!optionInfo.TryGetValue(value, out OptionInfo info))
            {
                return;
            }

            ArcadeFishingEditorStyles.DrawOptionDescription(info.Description, info.Requirements);
        }

        private void DrawAssetFooter()
        {
            GUILayout.Space(ArcadeFishingEditorStyles.Spacing);
            ArcadeFishingEditorStyles.BeginCard(AssetTitle);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField(AssetLabel, target, typeof(ArcadeFishingGlobalSettings), false);
            }

            if (GUILayout.Button(SelectLabel, GUILayout.Width(SmallButtonWidth)))
            {
                Selection.activeObject = target;
            }

            if (GUILayout.Button(PingLabel, GUILayout.Width(SmallButtonWidth)))
            {
                EditorGUIUtility.PingObject(target);
            }

            EditorGUILayout.EndHorizontal();
            ArcadeFishingEditorStyles.EndCard();
        }

        private readonly struct OptionInfo
        {
            public readonly string Description;
            public readonly string Requirements;

            public OptionInfo(string description, string requirements)
            {
                Description = description;
                Requirements = requirements;
            }
        }
    }
}
