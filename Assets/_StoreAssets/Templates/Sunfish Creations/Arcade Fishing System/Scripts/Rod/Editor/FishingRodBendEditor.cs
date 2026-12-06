using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Rod bend inspector. In Play Mode a collapsed Preview section bends the rod live to any pose,
    /// re-applies it while the bend values are edited, and plays the full cast, bite and pull sequences.
    /// </summary>
    [CustomEditor(typeof(FishingRodBend)), CanEditMultipleObjects]
    public class FishingRodBendEditor : GlobalSettingsAwareEditor
    {
        private const string PreviewFoldoutLabel = "Preview";
        private const string PreviewFoldoutTooltip = "Bend the rod live in Play Mode while you tune the values above.";
        private const string EditModeMessage = "Enter Play Mode to preview the rod bend.";
        private const string MultiEditMessage = "Select a single Fishing Rod Bend to preview it.";
        private const string PoseLabel = "Pose";
        private const string PoseTooltip = "Which bend pose the slider shows.";
        private const string AmountLabel = "Amount";
        private const string AmountTooltip = "How far into the pose the rod bends (0 = neutral, 1 = full angle). Values you change above update the pose live.";
        private const string AngleLabel = "Tip Angle";
        private const string AngleFormat = "{0:0.#}°";
        private const string SequencesLabel = "Play Sequence";
        private const string PlayCastLabel = "Cast";
        private const string PlayCastTooltip = "Plays the full windup, release and settle with the current values.";
        private const string PlayBiteLabel = "Bite";
        private const string PlayBiteTooltip = "Bends to the bite angle at the bite speed and holds.";
        private const string PlayPullLabel = "Pull";
        private const string PlayPullTooltip = "Plays the catch pull: bend, hold, return.";
        private const string ResetLabel = "Reset";
        private const string ResetTooltip = "Ends the preview and snaps the rod back to neutral.";
        private const string InactiveMessage = "The rod is inactive. Equip it to preview the bend.";

        private bool isPreviewExpanded;
        private FishingRodBendPose previewPose = FishingRodBendPose.Windup;
        private float previewAmount = 1f;
        private bool shouldApplyPreview;

        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            shouldApplyPreview = false;
            base.OnInspectorGUI();

            // Applied after the base inspector writes the edited values, so the pose reflects them this frame.
            FishingRodBend rodBend = target as FishingRodBend;
            if (shouldApplyPreview && rodBend != null)
            {
                rodBend.PreviewBend(previewPose, previewAmount);
            }
        }

        /// <inheritdoc/>
        protected override void DrawAfterFields()
        {
            EditorGUILayout.Space();
            isPreviewExpanded = EditorGUILayout.Foldout(isPreviewExpanded, new GUIContent(PreviewFoldoutLabel, PreviewFoldoutTooltip), true);
            if (!isPreviewExpanded)
            {
                return;
            }

            using (new EditorGUI.IndentLevelScope())
            {
                DrawPreviewSection();
            }
        }

        private void DrawPreviewSection()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox(EditModeMessage, MessageType.Info);
                return;
            }

            if (targets.Length != 1)
            {
                EditorGUILayout.HelpBox(MultiEditMessage, MessageType.None);
                return;
            }

            FishingRodBend rodBend = (FishingRodBend)target;
            if (!rodBend.isActiveAndEnabled)
            {
                EditorGUILayout.HelpBox(InactiveMessage, MessageType.Info);
                return;
            }

            EditorGUI.BeginChangeCheck();
            previewPose = (FishingRodBendPose)EditorGUILayout.EnumPopup(new GUIContent(PoseLabel, PoseTooltip), previewPose);
            previewAmount = EditorGUILayout.Slider(new GUIContent(AmountLabel, AmountTooltip), previewAmount, 0f, 1f);
            bool previewControlsChanged = EditorGUI.EndChangeCheck();

            // Keeps the pose live while the bend values are edited; a real bend from the game ends the preview.
            shouldApplyPreview = previewControlsChanged || rodBend.IsPreviewing;

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField(AngleLabel, string.Format(AngleFormat, rodBend.GetPoseAngle(previewPose) * previewAmount));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(SequencesLabel);
                if (GUILayout.Button(new GUIContent(PlayCastLabel, PlayCastTooltip), EditorStyles.miniButtonLeft))
                {
                    rodBend.PlayCastBend();
                    shouldApplyPreview = false;
                }

                if (GUILayout.Button(new GUIContent(PlayBiteLabel, PlayBiteTooltip), EditorStyles.miniButtonMid))
                {
                    rodBend.PlayHardBiteBend();
                    shouldApplyPreview = false;
                }

                if (GUILayout.Button(new GUIContent(PlayPullLabel, PlayPullTooltip), EditorStyles.miniButtonMid))
                {
                    rodBend.PlayPullBackBend();
                    shouldApplyPreview = false;
                }

                if (GUILayout.Button(new GUIContent(ResetLabel, ResetTooltip), EditorStyles.miniButtonRight))
                {
                    rodBend.ResetToNeutral();
                    shouldApplyPreview = false;
                }
            }
        }
    }
}
