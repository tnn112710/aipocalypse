using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>Adds a "Fit To Humanoid Hand" button and the axis convention to <see cref="HandSocket"/>.</summary>
    [CustomEditor(typeof(HandSocket))]
    [CanEditMultipleObjects]
    public class HandSocketEditor : UnityEditor.Editor
    {
        private const string ConventionMessage =
            "Place the socket at the center of the closed fist.\n" +
            "Blue (Z): along the held object, out of the thumb/index side.\n" +
            "Green (Y): out of the back of the hand.\n" +
            "Moving this socket changes how this character holds every item.";
        private const string FitButtonLabel = "Fit To Humanoid Hand";
        private const string FitButtonTooltip = "Moves the socket to the palm, computed from the humanoid hand and finger bones.";

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(ConventionMessage, MessageType.Info);
            DrawDefaultInspector();

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(target)))
            {
                if (GUILayout.Button(new GUIContent(FitButtonLabel, FitButtonTooltip)))
                {
                    foreach (Object selected in targets)
                    {
                        var socket = (HandSocket)selected;
                        Undo.RecordObject(socket.transform, FitButtonLabel);
                        socket.FitToHumanoid(socket.GetComponentInParent<Animator>());
                    }
                }
            }
        }
    }
}
