using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>
    /// Adds grip tools to <see cref="Item"/> (and subclasses): the grip status and a button that opens the Item Grip Preview.
    /// </summary>
    [CustomEditor(typeof(Item), true)]
    [CanEditMultipleObjects]
    public class ItemEditor : UnityEditor.Editor
    {
        private const string GripMessage = "Placed by its Grip Points: works on every character with Hand Sockets. Use one grip for both hands, or one per hand when each hand holds it differently.";
        private const string NoGripMessage = "No Grip Point: the item is held at the hand socket origin. Use Edit Grip In Hand to create a Grip Point.";
        private const string EditGripButtonLabel = "Edit Grip In Hand";
        private const string EditGripButtonTooltip = "Opens the Item Grip Preview to place this item in a character's hand in Edit Mode and save its Grip Point.";

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var item = (Item)target;
            EditorGUILayout.Space();
            bool hasGrip = item.HasGripPoint;
            EditorGUILayout.HelpBox(hasGrip ? GripMessage : NoGripMessage, hasGrip ? MessageType.Info : MessageType.Warning);
            if (GUILayout.Button(new GUIContent(EditGripButtonLabel, EditGripButtonTooltip)))
            {
                ItemGripPreviewWindow.Open(item);
            }
        }
    }
}
