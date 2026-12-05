using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADInspectorGUI
    {

        public static readonly GUILayoutOption[] _button_w18h18 = new GUILayoutOption[] { GUILayout.Width(18), GUILayout.Height(18) };
        public static readonly GUILayoutOption[] _button_w20h18 = new GUILayoutOption[] { GUILayout.Width(20), GUILayout.Height(18) };

        public static readonly GUILayoutOption[] _button_w22h20 = new GUILayoutOption[] { GUILayout.Width(22), GUILayout.Height(20) };

        public static readonly GUILayoutOption[] _button_w20h16 = new GUILayoutOption[] { GUILayout.Width(20), GUILayout.Height(16) };

        public static bool IsRightMouseButton()
        {
            if (UnityEngine.Event.current == null) return false;

            if (UnityEngine.Event.current.type == UnityEngine.EventType.Used)
                if (UnityEngine.Event.current.button == 1 || UnityEngine.Event.current.control)
                    return true;

            return false;
        }

        /// <summary>
        /// GUILayout.EndVertical(); after foldout
        /// </summary>
        public static void FoldHeaderStart(ref bool foldout, string title, GUIStyle style = null, Texture icon = null, int height = 22)
        {
            FoldHeaderStart(ref foldout, new GUIContent(title), ADGUIResources.FoldStyle, style, icon, height);
        }

        public static void FoldHeaderStart(ref bool foldout, GUIContent title, GUIStyle textStyle, GUIStyle vertStyle, Texture icon = null, int height = 22)
        {
            if (vertStyle != null) GUILayout.BeginVertical(vertStyle);
            if (GUILayout.Button(new GUIContent("   " + ADGUIResources.GetFoldSimbol(foldout, 10, "►") + "  " + title.text, icon, title.tooltip), textStyle, GUILayout.Height(height))) foldout = !foldout;
        }

        public static void DrawUILineCommon(int padding = 6, int thickness = 1, float width = 0.975f)
        {
            DrawUILine(0.35f, 0.35f, thickness, padding, width);
        }

        public static void DrawUILine(float alpha, float brightness = 0.25f, int thickness = 2, int padding = 10, float width = 1f)
        {
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(padding + thickness));
            float w = rect.width; float off = rect.width - rect.width * width;
            rect.height = thickness; rect.y += padding / 2; rect.x -= 2; rect.x += off / 2f; rect.width += 2; rect.width *= width;
            EditorGUI.DrawRect(rect, new Color(brightness, brightness, brightness, alpha));
        }

        public static readonly Color Color_RemoveRed = new Color(1f, 0.6f, 0.6f, 1f);
        public static void RedGUIBackground()
        {
            GUI.backgroundColor = Color_RemoveRed;
        }

        public static void RestoreGUIBackground()
        {
            GUI.backgroundColor = Color.white;
        }
    }

}
