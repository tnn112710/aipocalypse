using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    [InitializeOnLoad]
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADClipImporterUtilities
    {
        private const string MenuLabel = "Go to clip's importer settings";
        private static readonly MethodInfo EditWithImporter = typeof(Editor).Assembly.GetType("UnityEditor.AnimationClipEditor")?.GetMethod("EditWithImporter", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new System.Type[] { typeof(AnimationClip) }, null);

        static ADClipImporterUtilities()
        {
            EditorApplication.contextualPropertyMenu += AddPropertyMenuItem;
        }

        private static void AddPropertyMenuItem(GenericMenu menu, SerializedProperty property)
        {
            if (property == null) return;
            if (property.propertyType != SerializedPropertyType.ObjectReference) return;
            if (property.hasMultipleDifferentValues) return;

            AnimationClip clip = property.objectReferenceValue as AnimationClip;

            if (HasImporterSettings(clip)) menu.AddItem(new GUIContent(MenuLabel), false, () => GoToClipImporterSettings(clip));
        }

        public static bool HasImporterSettings(AnimationClip clip)
        {
            if (clip == null || EditWithImporter == null) return false;
            if (!AssetDatabase.IsSubAsset(clip)) return false;

            return AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) is ModelImporter;
        }

        /// <summary> Open the parent model's Animation import settings with this clip selected </summary>
        public static void GoToClipImporterSettings(AnimationClip clip)
        {
            if (!HasImporterSettings(clip)) return;

            var model = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GetAssetPath(clip));

            // Unity consumes the requested clip index when it creates the model inspector
            if (Selection.activeObject == model)
            {
                Selection.activeObject = clip;
                ActiveEditorTracker.sharedTracker.ForceRebuild();
            }

            EditWithImporter.Invoke(null, new object[] { clip });
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow")).Focus();
        }

        public static AnimationClip ClipField(GUIContent label, AnimationClip clip, bool allowSceneObjects, params GUILayoutOption[] options)
        {
            Rect rect = EditorGUILayout.GetControlRect(label != GUIContent.none, EditorGUIUtility.singleLineHeight, EditorStyles.objectField, options);

#if UNITY_2021_2_OR_NEWER
            if (Event.current.type == EventType.ContextClick && rect.Contains(Event.current.mousePosition) && HasImporterSettings(clip))
            {
                GenericMenu menu = new GenericMenu();
                menu.AddItem(new GUIContent("Properties..."), false, () => EditorUtility.OpenPropertyEditor(clip));
                menu.AddItem(new GUIContent(MenuLabel), false, () => GoToClipImporterSettings(clip));
                menu.DropDown(rect);

                Event.current.Use();
            }
#endif

            return (AnimationClip)EditorGUI.ObjectField(rect, label, clip, typeof(AnimationClip), allowSceneObjects);
        }
    }

}
