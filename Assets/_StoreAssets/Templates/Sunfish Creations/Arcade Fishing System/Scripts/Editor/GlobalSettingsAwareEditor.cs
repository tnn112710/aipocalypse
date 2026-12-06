using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Inspector that hides fields whose <see cref="GlobalSettingsConditionAttribute"/> does not match the current
    /// <see cref="ArcadeFishingGlobalSettings"/>, and shows a banner when the whole component is unused by them.
    /// Fields keep their own drawers and headers; a hidden field also hides the header placed on it.
    /// </summary>
    [CanEditMultipleObjects]
    public abstract class GlobalSettingsAwareEditor : Editor
    {
        private const string ScriptPropertyPath = "m_Script";
        private const string OpenSettingsLabel = "Open Global Settings";
        private const string ConditionSeparator = ", ";
        private const BindingFlags FieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // Reflection results never change without a recompile, which always reloads the editor domain.
        private static readonly Dictionary<(Type, string), IGlobalSettingsCondition[]> FieldConditionCache = new Dictionary<(Type, string), IGlobalSettingsCondition[]>();
        private static readonly Dictionary<Type, IGlobalSettingsCondition[]> TypeConditionCache = new Dictionary<Type, IGlobalSettingsCondition[]>();
        private static readonly Dictionary<(Type, string), string> LabelOverrideCache = new Dictionary<(Type, string), string>();

        /// <summary>Draws the banner, the visible fields and the optional extra content.</summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawInactiveComponentBanner();
            DrawBeforeFields();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iterator.propertyPath == ScriptPropertyPath)
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.PropertyField(iterator);
                    }

                    continue;
                }

                if (IsFieldVisible(iterator.name))
                {
                    string labelOverride = GetLabelOverride(target.GetType(), iterator.name);
                    if (labelOverride == null)
                    {
                        EditorGUILayout.PropertyField(iterator, true);
                    }
                    else
                    {
                        EditorGUILayout.PropertyField(iterator, new GUIContent(labelOverride, iterator.tooltip), true);
                    }
                }
            }

            DrawAfterFields();

            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>Extra content drawn above the fields. Empty by default.</summary>
        protected virtual void DrawBeforeFields()
        {
        }

        /// <summary>Extra content drawn below the fields. Empty by default.</summary>
        protected virtual void DrawAfterFields()
        {
        }

        /// <summary>Draws a help box with a button that opens the Global Settings window.</summary>
        /// <param name="message">Text of the help box.</param>
        /// <param name="messageType">Icon of the help box.</param>
        protected static void DrawSettingsHelpBox(string message, MessageType messageType)
        {
            EditorGUILayout.HelpBox(message, messageType);
            if (GUILayout.Button(OpenSettingsLabel))
            {
                ArcadeFishingGlobalSettingsWindow.ShowWindow();
            }

            EditorGUILayout.Space();
        }

        private void DrawInactiveComponentBanner()
        {
            IGlobalSettingsCondition[] unmetConditions = GetTypeConditions(target.GetType()).Where(condition => !condition.IsMet()).ToArray();
            if (unmetConditions.Length == 0)
            {
                return;
            }

            string needs = string.Join(ConditionSeparator, unmetConditions.Select(condition => condition.Describe()));
            DrawSettingsHelpBox($"This component is not used with the current Global Settings. It needs {needs}.", MessageType.Info);
        }

        private bool IsFieldVisible(string fieldName)
        {
            IGlobalSettingsCondition[] conditions = GetFieldConditions(target.GetType(), fieldName);
            foreach (IGlobalSettingsCondition condition in conditions)
            {
                if (!condition.IsMet())
                {
                    return false;
                }
            }

            return true;
        }

        // Returns the InspectorLabel text of the field, or null when the field keeps its default label.
        private static string GetLabelOverride(Type type, string fieldName)
        {
            (Type, string) key = (type, fieldName);
            if (!LabelOverrideCache.TryGetValue(key, out string label))
            {
                FieldInfo field = FindField(type, fieldName);
                InspectorLabelAttribute attribute = field?.GetCustomAttribute<InspectorLabelAttribute>(true);
                label = attribute?.Label;
                LabelOverrideCache[key] = label;
            }

            return label;
        }

        private static IGlobalSettingsCondition[] GetTypeConditions(Type type)
        {
            if (!TypeConditionCache.TryGetValue(type, out IGlobalSettingsCondition[] conditions))
            {
                conditions = type.GetCustomAttributes(typeof(GlobalSettingsConditionAttribute), true).Cast<IGlobalSettingsCondition>().ToArray();
                TypeConditionCache[type] = conditions;
            }

            return conditions;
        }

        private static IGlobalSettingsCondition[] GetFieldConditions(Type type, string fieldName)
        {
            (Type, string) key = (type, fieldName);
            if (!FieldConditionCache.TryGetValue(key, out IGlobalSettingsCondition[] conditions))
            {
                FieldInfo field = FindField(type, fieldName);
                conditions = field == null
                    ? Array.Empty<IGlobalSettingsCondition>()
                    : field.GetCustomAttributes(typeof(GlobalSettingsConditionAttribute), true).Cast<IGlobalSettingsCondition>().ToArray();
                FieldConditionCache[key] = conditions;
            }

            return conditions;
        }

        // Private fields of base classes are only found by walking the hierarchy.
        private static FieldInfo FindField(Type type, string fieldName)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName, FieldFlags);
                if (field != null)
                {
                    return field;
                }
            }

            return null;
        }
    }
}
