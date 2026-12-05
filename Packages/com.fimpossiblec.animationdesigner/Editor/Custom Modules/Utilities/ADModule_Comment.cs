using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_Comment : ADCustomModuleBase
    {
        internal enum ECommentDisplay { None, SetupBookmarkUpper, SetupBookmarkMiddle, SetupBookmarkLower, AlwaysBelowBookmarks }

        public override string ModuleTitleName => "Utilities/Comment";
        public override bool SupportBlending => false;
        public override bool GUIFoldable => false;

        [System.NonSerialized] private GUIStyle setupHeaderStyle;
        [System.NonSerialized] private GUIStyle setupCommentStyle;
        [System.NonSerialized] private GUIStyle commentAreaStyle;

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, ADClipSettings_CustomModules.CustomModuleSet set)
        {
            var comment = GetVariable("Comment", set, "");
            if (commentAreaStyle == null) commentAreaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true, richText = false };

            string value = comment.GetStringValue();
            Rect area = GUILayoutUtility.GetRect(new GUIContent(value), commentAreaStyle, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.MinHeight(56f));

            EditorGUI.BeginChangeCheck();
            string text = EditorGUI.TextArea(area, value, commentAreaStyle);
            if (EditorGUI.EndChangeCheck()) comment.SetValue(text);

            ECommentDisplay display = GetCommentDisplay(set);
            ECommentDisplay selectedDisplay = (ECommentDisplay)EditorGUILayout.EnumPopup("Comment Display", display);
            if (selectedDisplay != display) GetVariable("Comment Display", set, (int)display).SetValue((int)selectedDisplay);

            var color = GetVariable("Text Color", set, (Vector4)EditorStyles.boldLabel.normal.textColor);
            EditorGUI.BeginChangeCheck();
            Color selected = EditorGUILayout.ColorField("Text Color:", color.GetVector4Value());
            if (EditorGUI.EndChangeCheck()) color.SetValue((Vector4)selected);
        }

        private ECommentDisplay GetCommentDisplay(ADClipSettings_CustomModules.CustomModuleSet set)
        {
            var display = GetVariable("Comment Display", set);
            if (display == null) return ECommentDisplay.SetupBookmarkLower;

            return (ECommentDisplay)display.GetIntValue();
        }

        internal bool DrawSetupComment(AnimationDesignerSave save, ADClipSettings_CustomModules.CustomModuleSet set, ECommentDisplay position, float spaceBefore)
        {
            if (GetCommentDisplay(set) != position) return false;

            string text = GetVariable("Comment", set)?.GetStringValue();
            if (string.IsNullOrWhiteSpace(text)) return false;

            if (setupHeaderStyle == null)
            {
                setupHeaderStyle = new GUIStyle(EditorStyles.boldLabel) { richText = false };
                setupHeaderStyle.normal.textColor = Color.white;
                setupHeaderStyle.hover.textColor = Color.white;
            }

            var state = GetVariable("Setup Comment Expanded", set);
            bool expanded = state?.GetBoolValue() ?? true;

            if (spaceBefore > 0f) GUILayout.Space(spaceBefore);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            Rect header = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
            bool open = EditorGUI.Foldout(header, expanded, GUIContent.none, true);

            Rect titleRect = EditorGUI.IndentedRect(header);
            titleRect.xMin += EditorGUIUtility.singleLineHeight;
            Rect iconRect = new Rect(titleRect.x, titleRect.center.y - 8f, 16f, 16f);
            GUI.DrawTexture(iconRect, ADGUIResources.FindIcon("ADPackage/AD_Question"), ScaleMode.ScaleToFit);

            titleRect.xMin = iconRect.xMax + 3f;
            GUI.Label(titleRect, open ? set.GetName : "Click to see comment for this animation", setupHeaderStyle);

            if (open != expanded)
            {
                GetVariable("Setup Comment Expanded", set, true).SetValue(open);
                save._SetDirty();
            }

            if (open)
            {
                if (setupCommentStyle == null) setupCommentStyle = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true, richText = false };
                var color = GetVariable("Text Color", set);
                setupCommentStyle.normal.textColor = color == null ? EditorStyles.boldLabel.normal.textColor : (Color)color.GetVector4Value();
                setupCommentStyle.hover.textColor = setupCommentStyle.normal.textColor;

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(5f);
                GUILayout.Label(text, setupCommentStyle, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();

            return true;
        }
    }
}
