using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>Warns when the character's head meshes cannot be read and offers a one-click fix.</summary>
    [CustomEditor(typeof(FirstPersonHeadHider))]
    public class FirstPersonHeadHiderEditor : UnityEditor.Editor
    {
        private const string AnimatorPropertyName = "characterAnimator";
        private const string ReadWriteWarningFormat = "Read/Write is disabled on {0}, so the head cannot be hidden in first person.";
        private const string NoHeadMeshesMessage = "No skinned mesh of this character uses the head bone, so there is no head to hide.";
        private const string EnableButtonLabel = "Enable Read/Write";
        private const string EnableButtonTooltip = "Turns on Read/Write in the import settings of the models listed above and reimports them.";

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Animator animator = ResolveAnimator();
            if (animator == null || FirstPersonHeadHider.FindHeadBone(animator) == null)
            {
                return;
            }

            if (FirstPersonHeadHider.FindHeadRenderers(animator).Count == 0)
            {
                EditorGUILayout.HelpBox(NoHeadMeshesMessage, MessageType.Info);
                return;
            }

            List<string> modelPaths = HeadMeshImportUtility.FindModelsNeedingReadWrite(animator);
            if (modelPaths.Count == 0)
            {
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(string.Format(ReadWriteWarningFormat, string.Join(", ", modelPaths)), MessageType.Warning);
            if (GUILayout.Button(new GUIContent(EnableButtonLabel, EnableButtonTooltip)))
            {
                HeadMeshImportUtility.EnableReadWrite(animator);
            }
        }

        // Same lookup as the component: the assigned Animator, or the first one on the character.
        private Animator ResolveAnimator()
        {
            var assigned = serializedObject.FindProperty(AnimatorPropertyName).objectReferenceValue as Animator;
            if (assigned != null)
            {
                return assigned;
            }

            var hider = (FirstPersonHeadHider)target;
            return hider.transform.root.GetComponentInChildren<Animator>(true);
        }
    }
}
