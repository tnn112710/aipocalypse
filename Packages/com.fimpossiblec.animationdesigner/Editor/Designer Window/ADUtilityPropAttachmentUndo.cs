using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Restores an attachment's place in the rig when Undo recreates the original scene object </summary>
    internal sealed class ADUtilityPropAttachmentUndo : ScriptableObject
    {
        [SerializeField] private Transform Attachment;
        [SerializeField] private Transform Bone;
        [SerializeField] private int SiblingIndex;
        [SerializeField] private Transform NextSibling;

        internal static void DestroyAttachment(Transform attachment)
        {
            var placement = CreateInstance<ADUtilityPropAttachmentUndo>();
            placement.hideFlags = HideFlags.HideAndDontSave;
            placement.Attachment = attachment;
            placement.Bone = attachment.parent;
            placement.SiblingIndex = attachment.GetSiblingIndex();

            for (int i = placement.SiblingIndex + 1; i < placement.Bone.childCount; i++)
            {
                Transform sibling = placement.Bone.GetChild(i);

                if ((sibling.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0) continue;

                placement.NextSibling = sibling;
                break;
            }

            // Undo restores this placement after it has recreated the attachment
            Undo.DestroyObjectImmediate(placement);

            // Deleting a scene root keeps the bone's changing preview children out of the Undo record
            attachment.SetParent(null, false);
            Undo.DestroyObjectImmediate(attachment.gameObject);
        }

        private void OnEnable() => Undo.undoRedoPerformed += RestoreAttachment;
        private void OnDisable() => Undo.undoRedoPerformed -= RestoreAttachment;

        private void RestoreAttachment()
        {
            if (Attachment && Bone && !Attachment.parent)
            {
                Attachment.SetParent(Bone, false);
                // Preview siblings may have disappeared since the placement was recorded
                int index = NextSibling && NextSibling.parent == Bone ? NextSibling.GetSiblingIndex() : SiblingIndex;
                Attachment.SetSiblingIndex(index);
            }

            DestroyImmediate(this);
        }
    }

}
