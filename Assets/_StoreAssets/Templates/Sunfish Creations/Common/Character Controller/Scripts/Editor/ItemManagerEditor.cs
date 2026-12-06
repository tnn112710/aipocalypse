using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>Adds hand socket setup to <see cref="ItemManager"/>.</summary>
    [CustomEditor(typeof(ItemManager))]
    public class ItemManagerEditor : UnityEditor.Editor
    {
        private const string LogPrefix = "[Item Grip Setup]";
        private const string SocketsButtonLabel = "Create / Refit Hand Sockets";
        private const string SocketsButtonTooltip = "Makes both holders fitted Hand Sockets on the humanoid palms. Existing sockets are refitted; plain holders are replaced (the old objects are kept).";
        private const string ReplaceDialogTitle = "Replace holders with Hand Sockets";
        private const string ReplaceDialogMessage = "These holders are not Hand Sockets: {0}.\n\nItems are placed by aligning their Grip Points to the new sockets, so they may sit differently than on the old holders.\n\nReplace them?";
        private const string ReplaceLabel = "Replace";
        private const string CancelLabel = "Cancel";

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var itemManager = (ItemManager)target;
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(itemManager)))
            {
                if (GUILayout.Button(new GUIContent(SocketsButtonLabel, SocketsButtonTooltip)))
                {
                    CreateOrRefitSockets(itemManager);
                }
            }
        }

        private static void CreateOrRefitSockets(ItemManager itemManager)
        {
            string plainHolders = string.Join(", ", new[] { itemManager.ItemHolder, itemManager.ItemHolderLeft }
                .Where(holder => holder != null && holder.GetComponent<HandSocket>() == null)
                .Select(holder => holder.name));
            if (plainHolders.Length > 0
                && !EditorUtility.DisplayDialog(ReplaceDialogTitle, string.Format(ReplaceDialogMessage, plainHolders), ReplaceLabel, CancelLabel))
            {
                return;
            }

            foreach (EquipHand hand in new[] { EquipHand.Right, EquipHand.Left })
            {
                HandSocket socket = GripEditorUtility.CreateOrRefitSocket(itemManager, hand);
                if (socket == null)
                {
                    Debug.LogWarning($"{LogPrefix} '{itemManager.name}': no humanoid {hand} hand found; the holder was left as it is.", itemManager);
                }
            }
        }
    }
}
