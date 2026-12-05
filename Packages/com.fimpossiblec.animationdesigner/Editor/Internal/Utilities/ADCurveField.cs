using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Draw Animation Designer curves with built-in view switching, Undo and preview scrubbing </summary>
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADCurveField
    {
        private static readonly ConditionalWeakTable<object, Dictionary<string, ADInlineCurveEditor.FieldState>> states = new ConditionalWeakTable<object, Dictionary<string, ADInlineCurveEditor.FieldState>>();

        private static ADInlineCurveEditor.FieldState GetState(object context, string key)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("A stable curve field ID is required", nameof(key));

            Dictionary<string, ADInlineCurveEditor.FieldState> fields = states.GetOrCreateValue(context);
            ADInlineCurveEditor.FieldState state;

            if (!fields.TryGetValue(key, out state))
            {
                state = new ADInlineCurveEditor.FieldState { ViewMode = ADInlineCurveEditor.EViewMode.Default };
                fields.Add(key, state);
            }

            return state;
        }

        /// <summary> Query the selected view without maintaining editor state in the caller </summary>
        public static bool IsInline(object context, string key) => GetState(context, key).ViewMode == ADInlineCurveEditor.EViewMode.Inline;

        /// <summary> Draw a switchable curve; use a stable context and key to retain its view when the curve is replaced </summary>
        public static bool Draw(ref AnimationCurve curve, object context, string key, string label = "", Rect? range = null, float? progress = null, int compactWidth = 0, bool? inlinePass = null, float labelWidth = -1f, string tooltip = "", Color? color = null, bool unboundedY = false, bool refreshPreview = true)
        {
            ADInlineCurveEditor.FieldState state = GetState(context, key);
            bool inline = state.ViewMode == ADInlineCurveEditor.EViewMode.Inline;

            if (inlinePass.HasValue && inline != inlinePass.Value) return false;

            AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;
            UnityEngine.Object undoTarget = owner && owner.EnableUndo ? owner.S : null;
            float time = progress ?? (owner ? owner.LastAnimationProgress : 0f);
            float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;
            GUIContent content = new GUIContent(compactWidth > 0 && !inline ? "" : label, tooltip);

            if (labelWidth < 0f) labelWidth = string.IsNullOrEmpty(content.text) ? 0f : EditorStyles.label.CalcSize(content).x + 6f;

            bool changed = ADInlineCurveEditor.DrawField(ref curve, state, content, range ?? new Rect(0f, 0f, 1f, 1f), time, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (Action<float>)owner.PreviewAnimationProgress : null, labelWidth: compactWidth > 0 && !inline ? 0f : labelWidth, compactWidth: compactWidth, curveColor: color, unboundedY: unboundedY, curveName: string.IsNullOrWhiteSpace(label) ? key : label);

            if (!changed) return false;

            GUI.changed = true;

            if (owner && owner.S) owner.S._SetDirty();

            if (refreshPreview)
            {
                if (owner)
                {
                    owner.SampleCurrentAnimation();
                    owner.Repaint();
                }

                SceneView.RepaintAll();
            }

            return true;
        }
    }

}
