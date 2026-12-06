using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Common.Editor
{
    /// <summary>Draws fields marked with <see cref="MinMaxRangeAttribute"/> as a Min / Max pair, with an optional slider.</summary>
    [CustomPropertyDrawer(typeof(MinMaxRangeAttribute))]
    public class MinMaxRangeDrawer : PropertyDrawer
    {
        private const float Spacing = 4f;
        private const float SliderValueFieldWidth = 50f;
        private const float FieldLabelWidth = 28f;
        private const string MinLabel = "Min";
        private const string MaxLabel = "Max";
        private const string UnsupportedTypeMessage = "Min Max Range only supports Vector2 and Vector2Int.";

        /// <inheritdoc />
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            bool isInteger = property.propertyType == SerializedPropertyType.Vector2Int;
            if (!isInteger && property.propertyType != SerializedPropertyType.Vector2)
            {
                EditorGUI.LabelField(position, label.text, UnsupportedTypeMessage);
                return;
            }

            var range = (MinMaxRangeAttribute)attribute;
            EditorGUI.BeginProperty(position, label, property);
            Rect contentRect = EditorGUI.PrefixLabel(position, label);

            // Child controls must not indent again inside the already indented content rect.
            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            Vector2 value = isInteger ? (Vector2)property.vector2IntValue : property.vector2Value;
            float min = value.x;
            float max = value.y;

            EditorGUI.BeginChangeCheck();
            if (range.HasLimits)
            {
                DrawWithSlider(contentRect, range, isInteger, ref min, ref max);
            }
            else
            {
                DrawFieldsOnly(contentRect, isInteger, ref min, ref max);
            }

            if (EditorGUI.EndChangeCheck())
            {
                ApplyValue(property, range, isInteger, min, max);
            }

            EditorGUI.indentLevel = previousIndent;
            EditorGUI.EndProperty();
        }

        private static void DrawWithSlider(Rect rect, MinMaxRangeAttribute range, bool isInteger, ref float min, ref float max)
        {
            Rect minRect = new Rect(rect.x, rect.y, SliderValueFieldWidth, rect.height);
            Rect maxRect = new Rect(rect.xMax - SliderValueFieldWidth, rect.y, SliderValueFieldWidth, rect.height);
            Rect sliderRect = new Rect(minRect.xMax + Spacing, rect.y, maxRect.x - minRect.xMax - Spacing * 2f, rect.height);

            min = DrawValueField(minRect, isInteger, min);
            EditorGUI.MinMaxSlider(sliderRect, ref min, ref max, range.MinLimit, range.MaxLimit);
            max = DrawValueField(maxRect, isInteger, max);
        }

        private static void DrawFieldsOnly(Rect rect, bool isInteger, ref float min, ref float max)
        {
            float halfWidth = (rect.width - Spacing) * 0.5f;
            Rect minRect = new Rect(rect.x, rect.y, halfWidth, rect.height);
            Rect maxRect = new Rect(minRect.xMax + Spacing, rect.y, halfWidth, rect.height);

            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = FieldLabelWidth;
            min = DrawLabeledValueField(minRect, MinLabel, isInteger, min);
            max = DrawLabeledValueField(maxRect, MaxLabel, isInteger, max);
            EditorGUIUtility.labelWidth = previousLabelWidth;
        }

        private static float DrawValueField(Rect rect, bool isInteger, float value)
        {
            return isInteger ? EditorGUI.IntField(rect, Mathf.RoundToInt(value)) : EditorGUI.FloatField(rect, value);
        }

        private static float DrawLabeledValueField(Rect rect, string fieldLabel, bool isInteger, float value)
        {
            return isInteger
                ? EditorGUI.IntField(rect, fieldLabel, Mathf.RoundToInt(value))
                : EditorGUI.FloatField(rect, fieldLabel, value);
        }

        private static void ApplyValue(SerializedProperty property, MinMaxRangeAttribute range, bool isInteger, float min, float max)
        {
            if (range.HasLimits)
            {
                min = Mathf.Clamp(min, range.MinLimit, range.MaxLimit);
                max = Mathf.Clamp(max, range.MinLimit, range.MaxLimit);
            }

            // Editing one side past the other pushes the other side along.
            Vector2 previous = isInteger ? (Vector2)property.vector2IntValue : property.vector2Value;
            if (min > max)
            {
                if (!Mathf.Approximately(min, previous.x))
                {
                    max = min;
                }
                else
                {
                    min = max;
                }
            }

            if (isInteger)
            {
                property.vector2IntValue = new Vector2Int(Mathf.RoundToInt(min), Mathf.RoundToInt(max));
            }
            else
            {
                property.vector2Value = new Vector2(min, max);
            }
        }
    }
}
