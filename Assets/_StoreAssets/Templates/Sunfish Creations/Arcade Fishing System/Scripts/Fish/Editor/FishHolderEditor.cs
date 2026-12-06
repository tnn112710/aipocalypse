using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Adds fitting and preview tools to <see cref="FishHolder"/>.</summary>
    [CustomEditor(typeof(FishHolder))]
    public class FishHolderEditor : UnityEditor.Editor
    {
        private const string HelpMessage = "Where the left hand pinches a caught fish. Every fish hangs from this point by its own Hang Point, so moving it changes how this character holds every fish.";
        private const string FitButtonLabel = "Fit To Humanoid Hand";
        private const string FitButtonTooltip = "Moves the holder to the pinch point of the character's humanoid left hand.";
        private const string PreviewButtonLabel = "Open Fish Hold Preview";
        private const string PreviewButtonTooltip = "Shows a fish hanging from this holder in Edit Mode.";
        private const string FitUndoName = "Fit Fish Holder";

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox(HelpMessage, MessageType.Info);

            var holder = (FishHolder)target;
            Animator animator = holder.GetComponentInParent<Animator>();
            using (new EditorGUI.DisabledScope(animator == null || !animator.isHuman || EditorUtility.IsPersistent(holder)))
            {
                if (GUILayout.Button(new GUIContent(FitButtonLabel, FitButtonTooltip)))
                {
                    Undo.RecordObject(holder.transform, FitUndoName);
                    holder.FitToHumanoid(animator);
                }
            }

            if (GUILayout.Button(new GUIContent(PreviewButtonLabel, PreviewButtonTooltip)))
            {
                FishHoldPreviewWindow.Open();
            }
        }
    }
}
