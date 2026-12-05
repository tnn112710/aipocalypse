using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADFields
    {
        const string PasteCommand = "AnimationDesigner.PasteFieldValue";
        static readonly GUIContent fieldLabel = new GUIContent();
        static int pasteControl;
        static int pasteDimensions;
        static Vector4 pasteValue;

        static GUIContent Label(string text)
        {
            fieldLabel.text = text;

            return fieldLabel;
        }

        public static float FloatField(string label, float value, params GUILayoutOption[] options) => FloatField(Label(label), value, options);
        public static float FloatField(float value, params GUILayoutOption[] options) => FloatField(EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight, EditorStyles.numberField, options), value);
        public static float FloatField(GUIContent label, float value, params GUILayoutOption[] options) => FloatField(EditorGUILayout.GetControlRect(true, EditorGUIUtility.singleLineHeight, EditorStyles.numberField, options), label, value);
        public static float FloatField(Rect rect, string label, float value) => FloatField(rect, Label(label), value);
        public static float FloatField(Rect rect, GUIContent label, float value) => EditorGUI.FloatField(rect, label, FloatContext(rect, value));
        public static float FloatField(Rect rect, float value) => EditorGUI.FloatField(rect, FloatContext(rect, value));

        public static float Slider(string label, float value, float min, float max, params GUILayoutOption[] options) => Slider(Label(label), value, min, max, options);
        public static float Slider(float value, float min, float max, params GUILayoutOption[] options) => Slider(SliderRect(false, options), GUIContent.none, value, min, max);
        public static float Slider(GUIContent label, float value, float min, float max, params GUILayoutOption[] options) => Slider(SliderRect(true, options), label, value, min, max);
        public static float Slider(Rect rect, string label, float value, float min, float max) => Slider(rect, Label(label), value, min, max);
        public static float Slider(Rect rect, GUIContent label, float value, float min, float max) => EditorGUI.Slider(rect, label, SliderContext(rect, value, min, max), min, max);

        /// <summary> Reserve the native IMGUI slider width before it processes mouse input </summary>
        static Rect SliderRect(bool hasLabel, GUILayoutOption[] options)
        {
            const float spacing = 5f;
            const float sliderWidth = 100f;
            float labeledWidth = EditorGUIUtility.labelWidth + spacing + EditorGUIUtility.fieldWidth;
            float minimum = hasLabel ? labeledWidth : EditorGUIUtility.fieldWidth;
            float height = EditorGUIUtility.singleLineHeight;

            return GUILayoutUtility.GetRect(minimum, labeledWidth + spacing + sliderWidth, height, height, GUI.skin.horizontalSlider, options);
        }

        static float SliderContext(Rect rect, float value, float min, float max)
        {
            float edited = FloatContext(rect, value);
            if (edited.Equals(value)) return value;

            return Mathf.Clamp(edited, Mathf.Min(min, max), Mathf.Max(min, max));
        }

        public static Vector2 Vector2Field(string label, Vector2 value, params GUILayoutOption[] options) => Vector2Field(Label(label), value, options);
        public static Vector3 Vector3Field(string label, Vector3 value, params GUILayoutOption[] options) => Vector3Field(Label(label), value, options);
        public static Vector4 Vector4Field(string label, Vector4 value, params GUILayoutOption[] options) => Vector4Field(Label(label), value, options);

        public static Vector2 Vector2Field(GUIContent label, Vector2 value, params GUILayoutOption[] options)
        {
            Rect rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(SerializedPropertyType.Vector2, label), EditorStyles.numberField, options);

            return EditorGUI.Vector2Field(rect, label, ValueContext(rect, value, 2));
        }

        public static Vector3 Vector3Field(GUIContent label, Vector3 value, params GUILayoutOption[] options)
        {
            Rect rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(SerializedPropertyType.Vector3, label), EditorStyles.numberField, options);

            return EditorGUI.Vector3Field(rect, label, ValueContext(rect, value, 3));
        }

        public static Vector4 Vector4Field(GUIContent label, Vector4 value, params GUILayoutOption[] options)
        {
            Rect rect = EditorGUILayout.GetControlRect(true, EditorGUI.GetPropertyHeight(SerializedPropertyType.Vector4, label), EditorStyles.numberField, options);

            return EditorGUI.Vector4Field(rect, label, ValueContext(rect, value, 4));
        }

        internal static float FloatContext(Rect rect, float value) => ValueContext(rect, new Vector4(value, 0f, 0f, 0f), 1).x;

        internal static float PercentContext(Rect rect, float value)
        {
            float percent = value * 100f;
            float edited = FloatContext(rect, percent);
            if (edited.Equals(percent)) return value;

            return edited / 100f;
        }

        internal static Vector4 ValueContext(Rect rect, Vector4 value, int dimensions)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event evt = Event.current;

            if (evt.type == EventType.ExecuteCommand && evt.commandName == PasteCommand && pasteControl == id && pasteDimensions == dimensions && GUI.enabled)
            {
                EditorGUI.FocusTextInControl("");
                GUI.changed = true;
                evt.Use();

                return pasteValue;
            }

            if (evt.type != EventType.ContextClick && !(evt.type == EventType.MouseDown && evt.button == 1)) return value;
            if (!rect.Contains(evt.mousePosition)) return value;

            EditorWindow owner = EditorWindow.mouseOverWindow ? EditorWindow.mouseOverWindow : EditorWindow.focusedWindow;
            GenericMenu menu = BuildValueMenu(owner, id, value, dimensions, GUI.enabled);
            evt.Use();
            menu.ShowAsContext();

            return value;
        }

        static GenericMenu BuildValueMenu(EditorWindow owner, int id, Vector4 value, int dimensions, bool editable)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy Value"), false, () => EditorGUIUtility.systemCopyBuffer = FormatValue(value, dimensions));

            if (editable && owner && TryReadValue(EditorGUIUtility.systemCopyBuffer, dimensions, out Vector4 copied))
            {
                var designer = owner as AnimationDesignerWindow;
                AnimationDesignerSave save = designer ? designer.S : null;
                AnimationClip clip = designer ? designer.TargetClip : null;
                int variant = designer ? designer.SelectedSetupHash : 0;
                var category = designer ? designer.Category : AnimationDesignerWindow.ECategory.Setup;

                menu.AddItem(new GUIContent("Paste Value"), false, () =>
                {
                    if (designer && (designer.S != save || designer.TargetClip != clip || designer.SelectedSetupHash != variant || designer.Category != category)) return;

                    SendPaste(owner, id, copied, dimensions);
                });
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Paste Value"));
            }

            return menu;
        }

        /// <summary> Deliver the value during the originating window's normal edit and Undo checks </summary>
        static void SendPaste(EditorWindow owner, int id, Vector4 copied, int dimensions)
        {
            if (!owner) return;

            pasteControl = id;
            pasteDimensions = dimensions;
            pasteValue = copied;

            try
            {
                owner.SendEvent(EditorGUIUtility.CommandEvent(PasteCommand));
            }
            finally
            {
                pasteControl = 0;
                pasteDimensions = 0;
            }

            owner.Repaint();
        }

        static string FormatValue(Vector4 value, int dimensions)
        {
            if (dimensions == 1) return value.x.ToString("G9", CultureInfo.InvariantCulture);

            var components = new string[dimensions];
            for (int i = 0; i < dimensions; i++) components[i] = value[i].ToString("G9", CultureInfo.InvariantCulture);

            return "Vector" + dimensions + "(" + string.Join(",", components) + ")";
        }

        static bool TryReadValue(string text, int dimensions, out Vector4 value)
        {
            value = Vector4.zero;
            if (string.IsNullOrWhiteSpace(text)) return false;

            text = text.Trim();
            if (dimensions == 1) return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value.x) || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value.x);

            string prefix = "Vector" + dimensions + "(";
            if (!text.StartsWith(prefix, StringComparison.Ordinal) || !text.EndsWith(")", StringComparison.Ordinal)) return false;

            string[] components = text.Substring(prefix.Length, text.Length - prefix.Length - 1).Split(',');
            if (components.Length != dimensions) return false;

            for (int i = 0; i < dimensions; i++)
            {
                if (!float.TryParse(components[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float component)) return false;

                value[i] = component;
            }

            return true;
        }
    }

}
