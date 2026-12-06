using SunfishCreations.Common;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Applies saved <see cref="FishingRodIK"/> target transforms when Play Mode exits.</summary>
    [InitializeOnLoad]
    public static class FishingRodIKPlayModeHandler
    {
        // Editor updates to wait after returning to Edit Mode before applying, so the scene is fully restored.
        private const int ApplyDelayFrames = 3;
        // Extra attempts when a saved pose did not stick. The saved data is kept if every attempt fails.
        private const int MaxApplyRetries = 5;

        private static int pendingFrames;
        private static int retryAttempts;

        static FishingRodIKPlayModeHandler()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                EnsureAllSaveKeys();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                // EditorApplication.delayCall is not reliable right after Play Mode exits (it can never fire), so the
                // apply runs from EditorApplication.update instead.
                pendingFrames = ApplyDelayFrames;
                retryAttempts = 0;
                EditorApplication.update -= DelayedApplyAllSavedTargets;
                EditorApplication.update += DelayedApplyAllSavedTargets;
            }
        }

        private static void DelayedApplyAllSavedTargets()
        {
            if (pendingFrames > 0)
            {
                pendingFrames--;
                return;
            }

            bool allApplied = ApplyAllSavedTargets();
            if (!allApplied && retryAttempts < MaxApplyRetries)
            {
                retryAttempts++;
                pendingFrames = 1;
                return;
            }

            EditorApplication.update -= DelayedApplyAllSavedTargets;
            if (!allApplied)
            {
                Debug.LogWarning("[FishingRodIK] Some saved IK targets could not be applied after Play Mode. The saved data is kept: select the rod to see it.");
            }
        }

        private static void EnsureAllSaveKeys()
        {
            foreach (FishingRodIK rodIK in Object.FindObjectsByType<FishingRodIK>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                FishingRodIKEditor.EnsureOwnSaveKey(rodIK);
            }
        }

        // Returns false when a rod had saved data that did not take effect.
        private static bool ApplyAllSavedTargets()
        {
            bool allApplied = true;
            foreach (FishingRodIK rodIK in Object.FindObjectsByType<FishingRodIK>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (FishingRodIKEditor.HasSavedTargets(rodIK) && !FishingRodIKEditor.ApplySavedTargets(rodIK))
                {
                    allApplied = false;
                }
            }

            return allApplied;
        }
    }

    /// <summary>Inspector for <see cref="FishingRodIK"/> with the two exclusive IK configure mode buttons and Play Mode target saving.</summary>
    [CustomEditor(typeof(FishingRodIK))]
    public class FishingRodIKEditor : Editor
    {
        private const string LogPrefix = "[FishingRodIK] ";
        private const string KeyPrefix = "FishingRodIK_";
        private const string HasDataSuffix = "_hasData";
        private const string CountSuffix = "_count";
        private const string ValidSuffix = "_valid";
        private const string PositionXSuffix = "_px";
        private const string PositionYSuffix = "_py";
        private const string PositionZSuffix = "_pz";
        private const string RotationXSuffix = "_qx";
        private const string RotationYSuffix = "_qy";
        private const string RotationZSuffix = "_qz";
        private const string RotationWSuffix = "_qw";
        private const float ToggleButtonHeight = 28f;
        private const float ToggleButtonWidth = 240f;
        private const float ButtonSpacing = 6f;
        private const float SaveButtonHeight = 32f;
        private const string SaveKeyProperty = "saveGuid";
        private const string LoopConfigureModeProperty = "loopConfigureMode";
        private const string ReelingConfigureModeProperty = "reelingConfigureMode";
        private const string LoopConfigureOnLabel = "Loop IK: ON";
        private const string LoopConfigureOffLabel = "Loop IK: OFF";
        private const float SectionSpacing = 4f;
        private const string ConfigurationHeader = "Fishing Rod IK Configuration";
        private const string ConfigurationHelp =
            "Position the hand IK targets in Play Mode:\n" +
            "1. Turn on Loop IK (fishing pose) or Reeling IK (reel pose).\n" +
            "2. Enter Play Mode and cast (or reel a fish). The pose is held for you.\n" +
            "3. Move and rotate the visible targets in the Scene view until the hands look right.\n" +
            "4. Press Save Current Targets. The saved targets are applied when you exit Play Mode.\n" +
            "5. Turn the button off to resume or release the pose.";
        private const string ReelingConfigureOnLabel = "Reeling IK: ON";
        private const string ReelingConfigureOffLabel = "Reeling IK: OFF";
        private const string ToggleLoopUndoName = "Toggle Loop IK";
        private const string ToggleReelingUndoName = "Toggle Reeling IK";

        private static readonly string[] DefaultTargetProperties = { "leftHandTarget", "rightHandTarget" };
        private static readonly string[] ReelingTargetProperties = { "leftHandReelPoseTarget", "rightHandHandleTarget" };
        private static readonly string[] TargetNames = { "RightHandDefault", "RightHandHandle", "LeftHandDefault", "LeftHandReel" };
        private static readonly string[] ValueSuffixes =
        {
            PositionXSuffix, PositionYSuffix, PositionZSuffix,
            RotationXSuffix, RotationYSuffix, RotationZSuffix, RotationWSuffix,
        };
        private static readonly Color OnColor = new Color(0.4f, 0.9f, 0.4f);
        private static readonly Color OffColor = new Color(0.9f, 0.4f, 0.4f);

        private const int HelpBoxFontSize = 12;
        private const string InfoIconName = "console.infoicon";

        private static GUIStyle configurationHelpStyle;

        private FishingRodIK rodIK;

        private void OnEnable()
        {
            rodIK = (FishingRodIK)target;
            EnsureOwnSaveKey(rodIK);
            EditorApplication.update += HandleEditorUpdate;
        }

        /// <summary>
        /// Gives the rod a save key of its own, replacing one inherited from a prefab or copied from a duplicated rod,
        /// so rods never share saved targets. Prefab assets keep no key. Runs in Edit Mode only.
        /// </summary>
        /// <param name="rod">Rod to update.</param>
        public static void EnsureOwnSaveKey(FishingRodIK rod)
        {
            if (rod == null || Application.isPlaying)
            {
                return;
            }

            string ownKey = EditorObjectIdentity.GetOwnIdentity(rod);
            if (rod.SaveGuid == ownKey)
            {
                return;
            }

            SerializedObject serializedRod = new SerializedObject(rod);
            serializedRod.FindProperty(SaveKeyProperty).stringValue = ownKey;
            serializedRod.ApplyModifiedProperties();
        }

        private void OnDisable()
        {
            EditorApplication.update -= HandleEditorUpdate;
        }

        private void HandleEditorUpdate()
        {
            if (Application.isPlaying && rodIK != null)
            {
                Repaint();
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "m_Script", SaveKeyProperty);
            serializedObject.ApplyModifiedProperties();

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.Toggle("IK Active", rodIK.IsIKActive);
            }

            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(ConfigurationHeader, EditorStyles.boldLabel);
            EditorGUILayout.Space(SectionSpacing);
            DrawConfigurationHelp();
            EditorGUILayout.Space(SectionSpacing);
            DrawVisibilityButtons();

            if (Application.isPlaying && rodIK.IsConfigureFrozen)
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox("Character is frozen. Turn off Loop IK to resume.", MessageType.Warning);
            }

            if (Application.isPlaying && rodIK.IsReelPoseHeld)
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox("Character held in reel pose. Turn off Reeling IK to release.", MessageType.Warning);
            }

            DrawTargetSaving();
        }

        // Same look as an info HelpBox, but with a larger font so the steps are easy to read.
        private static void DrawConfigurationHelp()
        {
            if (configurationHelpStyle == null)
            {
                configurationHelpStyle = new GUIStyle(EditorStyles.helpBox) { fontSize = HelpBoxFontSize, richText = false };
            }

            GUIContent content = new GUIContent(ConfigurationHelp, EditorGUIUtility.IconContent(InfoIconName).image);
            GUILayout.Label(content, configurationHelpStyle);
        }

        private void DrawVisibilityButtons()
        {
            Color originalColor = GUI.backgroundColor;
            bool loopOn = rodIK.IsLoopConfigureModeOn;
            bool reelingOn = rodIK.IsReelingConfigureModeOn;

            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();

                GUI.backgroundColor = loopOn ? OnColor : OffColor;
                if (GUILayout.Button(loopOn ? LoopConfigureOnLabel : LoopConfigureOffLabel, GUILayout.Width(ToggleButtonWidth), GUILayout.Height(ToggleButtonHeight)))
                {
                    SetConfigureModes(!loopOn, false, ToggleLoopUndoName);
                }

                GUILayout.Space(ButtonSpacing);

                GUI.backgroundColor = reelingOn ? OnColor : OffColor;
                if (GUILayout.Button(reelingOn ? ReelingConfigureOnLabel : ReelingConfigureOffLabel, GUILayout.Width(ToggleButtonWidth), GUILayout.Height(ToggleButtonHeight)))
                {
                    SetConfigureModes(false, !reelingOn, ToggleReelingUndoName);
                }

                GUILayout.FlexibleSpace();
            }

            GUI.backgroundColor = originalColor;
        }

        // Draws a fixed-width button centered in the inspector, so it keeps its size when the window is widened.
        private static bool DrawCenteredButton(string label, float height = ToggleButtonHeight)
        {
            using (new GUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                bool clicked = GUILayout.Button(label, GUILayout.Width(ToggleButtonWidth), GUILayout.Height(height));
                GUILayout.FlexibleSpace();
                return clicked;
            }
        }

        // Sets both configure modes at once (at most one is on) and shows only the targets of the mode that is on.
        private void SetConfigureModes(bool loopOn, bool reelingOn, string undoName)
        {
            RecordRenderers(DefaultTargetProperties, undoName);
            RecordRenderers(ReelingTargetProperties, undoName);
            rodIK.SetDefaultTargetMarkersVisible(loopOn);
            rodIK.SetReelingTargetMarkersVisible(reelingOn);

            serializedObject.Update();
            serializedObject.FindProperty(LoopConfigureModeProperty).boolValue = loopOn;
            serializedObject.FindProperty(ReelingConfigureModeProperty).boolValue = reelingOn;
            serializedObject.ApplyModifiedProperties();
        }

        private void RecordRenderers(string[] targetPropertyNames, string undoName)
        {
            foreach (string propertyName in targetPropertyNames)
            {
                Transform targetTransform = serializedObject.FindProperty(propertyName).objectReferenceValue as Transform;
                if (targetTransform != null && targetTransform.TryGetComponent(out MeshRenderer meshRenderer))
                {
                    Undo.RecordObject(meshRenderer, undoName);
                    EditorUtility.SetDirty(meshRenderer);
                }
            }
        }

        private void DrawTargetSaving()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Target Transforms", EditorStyles.boldLabel);

            string sessionKey = GetSessionKey(rodIK);
            bool hasSavedData = sessionKey != null && SessionState.GetBool(sessionKey + HasDataSuffix, false);

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                string label = Application.isPlaying ? "Save Current Targets" : "Save Current Targets  (Play Mode only)";
                if (DrawCenteredButton(label, SaveButtonHeight))
                {
                    SaveTargets(rodIK);
                }
            }

            if (!hasSavedData)
            {
                return;
            }

            EditorGUILayout.Space(4f);
            int savedCount = SessionState.GetInt(sessionKey + CountSuffix, 0);
            for (int i = 0; i < savedCount && i < TargetNames.Length; i++)
            {
                if (!SessionState.GetBool(sessionKey + i + ValidSuffix, false))
                {
                    EditorGUILayout.LabelField(TargetNames[i], "(was null - skipped)");
                    continue;
                }

                Vector3 position = ReadPosition(sessionKey, i);
                Vector3 rotation = ReadRotation(sessionKey, i).eulerAngles;
                EditorGUILayout.LabelField(TargetNames[i], $"{position}  {rotation}");
            }

            EditorGUILayout.Space(ButtonSpacing);
            if (DrawCenteredButton("Clear Saved Targets"))
            {
                ClearSavedData(rodIK);
            }
        }

        private static string GetSessionKey(FishingRodIK rod)
        {
            return string.IsNullOrEmpty(rod.SaveGuid) ? null : KeyPrefix + rod.SaveGuid;
        }

        private static void SaveTargets(FishingRodIK rod)
        {
            string key = GetSessionKey(rod);
            if (key == null || IsKeySharedWithAnotherRod(rod))
            {
                EditorUtility.DisplayDialog("FishingRodIK - Cannot Save Targets",
                    $"'{rod.name}' was created at runtime (for example a spawned rod), so it has no scene object to receive the targets. Adjust a rod placed in the scene, or copy the values into the prefab.", "OK");
                return;
            }

            Transform[] targets = rod.GetTargetTransforms();
            SessionState.SetInt(key + CountSuffix, targets.Length);
            for (int i = 0; i < targets.Length; i++)
            {
                bool isValid = targets[i] != null;
                SessionState.SetBool(key + i + ValidSuffix, isValid);
                if (!isValid)
                {
                    continue;
                }

                WritePosition(key, i, targets[i].localPosition);
                WriteRotation(key, i, targets[i].localRotation);
            }

            SessionState.SetBool(key + HasDataSuffix, true);
            Debug.Log($"{LogPrefix}'{rod.name}' - {targets.Length} target transforms saved. They are applied when you exit Play Mode.", rod);
        }

        // A runtime clone (for example a spawned rod) copies the key of the object it was made from, so it would
        // overwrite that object's targets on exit. Saving is refused when another rod already uses the key.
        private static bool IsKeySharedWithAnotherRod(FishingRodIK rod)
        {
            foreach (FishingRodIK otherRod in Object.FindObjectsByType<FishingRodIK>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (otherRod != rod && otherRod.SaveGuid == rod.SaveGuid)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the rod has target poses saved in Play Mode that are waiting to be applied.</summary>
        /// <param name="rod">Rod to check.</param>
        public static bool HasSavedTargets(FishingRodIK rod)
        {
            string key = rod != null ? GetSessionKey(rod) : null;
            return key != null && SessionState.GetBool(key + HasDataSuffix, false);
        }

        /// <summary>
        /// Restores the saved target poses once back in Edit Mode (undoable, marks the scene dirty). The saved data is
        /// cleared only when every pose took effect, so a failed attempt can be retried.
        /// </summary>
        /// <param name="rod">Rod whose targets should be restored.</param>
        /// <returns>False when saved data exists but a pose did not take effect.</returns>
        public static bool ApplySavedTargets(FishingRodIK rod)
        {
            if (!HasSavedTargets(rod))
            {
                return true;
            }

            string key = GetSessionKey(rod);
            Transform[] targets = rod.GetTargetTransforms();
            int savedCount = SessionState.GetInt(key + CountSuffix, 0);
            bool allApplied = true;
            for (int i = 0; i < targets.Length && i < savedCount; i++)
            {
                if (targets[i] == null || !SessionState.GetBool(key + i + ValidSuffix, false))
                {
                    continue;
                }

                Vector3 savedPosition = ReadPosition(key, i);
                Quaternion savedRotation = ReadRotation(key, i);
                SerializedObject serializedTarget = new SerializedObject(targets[i]);
                serializedTarget.FindProperty("m_LocalPosition").vector3Value = savedPosition;
                serializedTarget.FindProperty("m_LocalRotation").quaternionValue = savedRotation;
                serializedTarget.ApplyModifiedProperties();

                if (targets[i].localPosition != savedPosition || targets[i].localRotation != savedRotation)
                {
                    allApplied = false;
                }
            }

            if (!allApplied)
            {
                return false;
            }

            ClearSavedData(rod);
            Debug.Log($"{LogPrefix}'{rod.name}' - saved target transforms applied after Play Mode exit.", rod);
            return true;
        }

        private static void ClearSavedData(FishingRodIK rod)
        {
            string key = GetSessionKey(rod);
            if (key == null)
            {
                return;
            }

            int count = SessionState.GetInt(key + CountSuffix, 0);
            for (int i = 0; i < count; i++)
            {
                foreach (string suffix in ValueSuffixes)
                {
                    SessionState.EraseFloat(key + i + suffix);
                }

                SessionState.EraseBool(key + i + ValidSuffix);
            }

            SessionState.EraseInt(key + CountSuffix);
            SessionState.EraseBool(key + HasDataSuffix);
        }

        private static void WritePosition(string key, int index, Vector3 position)
        {
            SessionState.SetFloat(key + index + PositionXSuffix, position.x);
            SessionState.SetFloat(key + index + PositionYSuffix, position.y);
            SessionState.SetFloat(key + index + PositionZSuffix, position.z);
        }

        private static void WriteRotation(string key, int index, Quaternion rotation)
        {
            SessionState.SetFloat(key + index + RotationXSuffix, rotation.x);
            SessionState.SetFloat(key + index + RotationYSuffix, rotation.y);
            SessionState.SetFloat(key + index + RotationZSuffix, rotation.z);
            SessionState.SetFloat(key + index + RotationWSuffix, rotation.w);
        }

        private static Vector3 ReadPosition(string key, int index)
        {
            return new Vector3(
                SessionState.GetFloat(key + index + PositionXSuffix, 0f),
                SessionState.GetFloat(key + index + PositionYSuffix, 0f),
                SessionState.GetFloat(key + index + PositionZSuffix, 0f));
        }

        private static Quaternion ReadRotation(string key, int index)
        {
            return new Quaternion(
                SessionState.GetFloat(key + index + RotationXSuffix, 0f),
                SessionState.GetFloat(key + index + RotationYSuffix, 0f),
                SessionState.GetFloat(key + index + RotationZSuffix, 0f),
                SessionState.GetFloat(key + index + RotationWSuffix, 1f));
        }
    }
}
