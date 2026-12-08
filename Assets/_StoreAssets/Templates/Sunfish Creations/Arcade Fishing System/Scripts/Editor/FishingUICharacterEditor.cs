using UnityEditor;

namespace SunfishCreations.Fishing
{
    /// <summary>Fishing UI Character inspector. Shows the Character field only while Character Exclusive is on.</summary>
    [CustomEditor(typeof(FishingUICharacter)), CanEditMultipleObjects]
    public class FishingUICharacterEditor : Editor
    {
        private const string CharacterExclusivePropertyName = "characterExclusive";
        private const string CharacterPropertyName = "character";
        private const string FirstFisherHint = "The fishing UI under this object follows the first fisher in the scene.";
        private const string MissingCharacterHint = "Drag the character this UI follows. Until then it follows the first fisher in the scene.";

        private SerializedProperty characterExclusive;
        private SerializedProperty character;

        private void OnEnable()
        {
            characterExclusive = serializedObject.FindProperty(CharacterExclusivePropertyName);
            character = serializedObject.FindProperty(CharacterPropertyName);
        }

        /// <summary>Draws the toggle and, when it is on, the Character field.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(characterExclusive);
            if (characterExclusive.boolValue || characterExclusive.hasMultipleDifferentValues)
            {
                EditorGUILayout.PropertyField(character);
                if (!character.hasMultipleDifferentValues && character.objectReferenceValue == null)
                {
                    EditorGUILayout.HelpBox(MissingCharacterHint, MessageType.Warning);
                }
            }
            else
            {
                EditorGUILayout.HelpBox(FirstFisherHint, MessageType.Info);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
