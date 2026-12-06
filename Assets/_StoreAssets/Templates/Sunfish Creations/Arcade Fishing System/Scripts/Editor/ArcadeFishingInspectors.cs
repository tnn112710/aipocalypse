using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    // Inspectors that hide what the current Arcade Fishing Global Settings do not use.
    // Add a type here when it gets GlobalSettingsCondition attributes.

    /// <summary>Fish data inspector. Opens the Fish Hold Preview to edit how the fish is held.</summary>
    [CustomEditor(typeof(FishData)), CanEditMultipleObjects]
    public class FishDataEditor : GlobalSettingsAwareEditor
    {
        private const string PreviewButtonLabel = "Preview In Hand";
        private const string PreviewButtonTooltip = "Opens the Fish Hold Preview to place this fish in a character's hand in Edit Mode and save its Hang Point and held scale.";

        /// <inheritdoc/>
        protected override void DrawAfterFields()
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(targets.Length != 1))
            {
                if (GUILayout.Button(new GUIContent(PreviewButtonLabel, PreviewButtonTooltip)))
                {
                    FishHoldPreviewWindow.Open((FishData)target);
                }
            }
        }
    }

    [CustomEditor(typeof(SwimmingFish)), CanEditMultipleObjects]
    public class SwimmingFishEditor : GlobalSettingsAwareEditor { }

    /// <summary>
    /// Fish spawner inspector. Lists the wander areas collected from the children, each with its own fish limit,
    /// and the live fish counts in Play Mode.
    /// </summary>
    [CustomEditor(typeof(FishSpawner)), CanEditMultipleObjects]
    public class FishSpawnerEditor : GlobalSettingsAwareEditor
    {
        private const string SpawnAreasPropertyName = "spawnAreas";
        private const string AreaPropertyName = "area";
        private const string MaxFishPropertyName = "maxFish";
        private const string WanderAreasHeader = "Wander Areas";
        private const string NoAreasMessage = "No Fish Wander Area children. Add child objects with a Fish Wander Area component; fish spawn and swim inside them.";
        private const string AutoFillHint = "Filled automatically from the Fish Wander Area children. Set how many fish each area holds.";
        private const string MultiEditMessage = "Select a single Fish Spawner to edit its areas.";
        private const string MaxFishLabel = "Max Fish";
        private const string MaxFishTooltip = "Most fish this area holds at once. Ticks never spawn past it.";
        private const string RuntimeHeader = "Runtime";
        private const float MaxFishLabelWidth = 58f;
        private const float MaxFishFieldWidth = 40f;
        private const float CountLabelWidth = 40f;

        private void OnEnable()
        {
            // Catches spawners whose children changed while no hierarchy event reached the collector (for example before an import).
            if (!Application.isPlaying)
            {
                foreach (Object spawnerObject in targets)
                {
                    FishSpawnerAreaCollector.Refresh(spawnerObject as FishSpawner);
                }
            }
        }

        /// <inheritdoc/>
        protected override void DrawBeforeFields()
        {
            EditorGUILayout.LabelField(WanderAreasHeader, EditorStyles.boldLabel);
            if (targets.Length != 1)
            {
                EditorGUILayout.HelpBox(MultiEditMessage, MessageType.None);
                EditorGUILayout.Space();
                return;
            }

            FishSpawner spawner = (FishSpawner)target;
            SerializedProperty areasProperty = serializedObject.FindProperty(SpawnAreasPropertyName);
            if (areasProperty.arraySize == 0)
            {
                EditorGUILayout.HelpBox(NoAreasMessage, MessageType.Warning);
            }
            else
            {
                for (int i = 0; i < areasProperty.arraySize; i++)
                {
                    DrawAreaRow(spawner, areasProperty.GetArrayElementAtIndex(i));
                }

                EditorGUILayout.LabelField(AutoFillHint, EditorStyles.wordWrappedMiniLabel);
            }

            if (Application.isPlaying)
            {
                EditorGUILayout.LabelField(RuntimeHeader, $"{spawner.TotalFishCount} fish alive");
                Repaint();
            }

            EditorGUILayout.Space();
        }

        private static void DrawAreaRow(FishSpawner spawner, SerializedProperty entryProperty)
        {
            FishWanderArea area = (FishWanderArea)entryProperty.FindPropertyRelative(AreaPropertyName).objectReferenceValue;
            SerializedProperty maxFishProperty = entryProperty.FindPropertyRelative(MaxFishPropertyName);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.ObjectField(area, typeof(FishWanderArea), true);
                }

                EditorGUILayout.LabelField(new GUIContent(MaxFishLabel, MaxFishTooltip), GUILayout.Width(MaxFishLabelWidth));
                maxFishProperty.intValue = Mathf.Max(0, EditorGUILayout.IntField(maxFishProperty.intValue, GUILayout.Width(MaxFishFieldWidth)));

                if (Application.isPlaying)
                {
                    EditorGUILayout.LabelField($"{spawner.GetFishCount(area)}/{maxFishProperty.intValue}", GUILayout.Width(CountLabelWidth));
                }
            }
        }
    }

    [CustomEditor(typeof(SpawnedRodFishingController)), CanEditMultipleObjects]
    public class SpawnedRodFishingControllerEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingTriggerArea)), CanEditMultipleObjects]
    public class FishingTriggerAreaEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingReeler)), CanEditMultipleObjects]
    public class FishingReelerEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingTugOfWar)), CanEditMultipleObjects]
    public class FishingTugOfWarEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingFinChase)), CanEditMultipleObjects]
    public class FishingFinChaseEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingFinChaseUI)), CanEditMultipleObjects]
    public class FishingFinChaseUIEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingCastAim)), CanEditMultipleObjects]
    public class FishingCastAimEditor : GlobalSettingsAwareEditor { }

    [CustomEditor(typeof(FishingCastPreview)), CanEditMultipleObjects]
    public class FishingCastPreviewEditor : GlobalSettingsAwareEditor { }

    /// <summary>Fishable area inspector. Explains where fish come from when Swimming Fish drive the bites.</summary>
    [CustomEditor(typeof(FishableArea)), CanEditMultipleObjects]
    public class FishableAreaEditor : GlobalSettingsAwareEditor
    {
        private const string SwimmingFishMessage = "Bite Source is Swimming Fish: fish come from Swimming Fish components swimming in this water, so the fish pool and the first-nibble delay are not used.";

        /// <inheritdoc/>
        protected override void DrawBeforeFields()
        {
            if (ArcadeFishingGlobalSettings.CurrentBiteSource == FishBiteSource.SwimmingFish)
            {
                DrawSettingsHelpBox(SwimmingFishMessage, MessageType.None);
            }
        }
    }

    /// <summary>Fishing session inspector. Shows the global rules the session follows.</summary>
    [CustomEditor(typeof(FishingSession)), CanEditMultipleObjects]
    public class FishingSessionEditor : GlobalSettingsAwareEditor
    {
        private const string RulesTitle = "Global Rules";
        private const string RulesHint = "These rules are shared by every character and are edited in the Global Settings.";
        private const string EditButtonLabel = "Edit Global Settings";

        /// <inheritdoc/>
        protected override void DrawBeforeFields()
        {
            ArcadeFishingEditorStyles.BeginCard(RulesTitle);
            EditorGUILayout.LabelField(RulesHint, ArcadeFishingEditorStyles.Description);
            DrawRule(GlobalSettingsNames.FishingMode, ArcadeFishingGlobalSettings.CurrentFishingMode.ToString());
            DrawRule(GlobalSettingsNames.CastMode, ArcadeFishingGlobalSettings.CurrentCastMode.ToString());
            DrawRule(GlobalSettingsNames.StartMode, ArcadeFishingGlobalSettings.CurrentStartMode.ToString());
            DrawRule(GlobalSettingsNames.BiteSource, ArcadeFishingGlobalSettings.CurrentBiteSource.ToString());
            if (GUILayout.Button(EditButtonLabel))
            {
                ArcadeFishingGlobalSettingsWindow.ShowWindow();
            }

            ArcadeFishingEditorStyles.EndCard();
            EditorGUILayout.Space();
        }

        private static void DrawRule(string settingName, string value)
        {
            EditorGUILayout.LabelField(settingName, GlobalSettingsNames.Nicify(value), EditorStyles.boldLabel);
        }
    }
}
