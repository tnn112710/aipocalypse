using FimpossibleC.AnimationDesignerInternal;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ADInlineCurveEditor
    {
        [System.Serializable]
        internal sealed class CurveRange
        {
            public string Path;
            public bool SupportsNegative;
            public float Minimum;
            public float Maximum;
            public bool HasDefaultTangent;
            public AnimationUtility.TangentMode DefaultTangent;
        }

        static readonly ConditionalWeakTable<AnimationCurve, CurveRange> curveRanges = new ConditionalWeakTable<AnimationCurve, CurveRange>();

        internal static Rect GetCurveRange(AnimationCurve curve, Rect range)
        {
            if (curve == null) return range;
            if (!curveRanges.TryGetValue(curve, out CurveRange custom)) return range;

            if (range.yMin < 0f) custom.SupportsNegative = true;

            return Rect.MinMaxRect(range.xMin, custom.Minimum, range.xMax, custom.Maximum);
        }

        internal static bool SupportsNegativeRange(AnimationCurve curve, Rect range) => range.yMin < 0f || (curveRanges.TryGetValue(curve, out CurveRange custom) && custom.SupportsNegative);

        internal static AnimationUtility.TangentMode? GetDefaultTangent(AnimationCurve curve)
        {
            if (curveRanges.TryGetValue(curve, out CurveRange range) && range.HasDefaultTangent) return range.DefaultTangent;

            return null;
        }

        internal static void SetCurveRange(AnimationCurve curve, float minimum, float maximum, bool supportsNegative, AnimationDesignerSave save = null, AnimationUtility.TangentMode? defaultTangent = null)
        {
            var range = new CurveRange { Minimum = minimum, Maximum = maximum, SupportsNegative = supportsNegative || minimum < 0f };

            defaultTangent = defaultTangent ?? GetDefaultTangent(curve);
            range.HasDefaultTangent = defaultTangent.HasValue;
            range.DefaultTangent = defaultTangent.GetValueOrDefault();

            if (save) save.StoreCurveRange(curve, range);
            BindCurveRange(curve, range);
        }

        internal static void BindCurveRange(AnimationCurve curve, CurveRange range)
        {
            if (curve == null) return;
            if (curveRanges.TryGetValue(curve, out CurveRange current) && ReferenceEquals(current, range)) return;

            curveRanges.Remove(curve);
            if (range != null) curveRanges.Add(curve, range);
        }

        internal static void CopyCurveRange(AnimationCurve source, AnimationCurve target)
        {
            if (source == null || target == null) return;
            if (ReferenceEquals(source, target)) return;

            curveRanges.Remove(target);

            if (curveRanges.TryGetValue(source, out CurveRange custom)) curveRanges.Add(target, custom);
        }

        internal static void AddRangeMenu(GenericMenu menu, AnimationCurve curve, Rect range)
        {
            range = GetCurveRange(curve, range);
            AddRangeOption(menu, curve, range, "Default (0 to 1)", 0f, 1f);
            AddRangeOption(menu, curve, range, "0 to 2 range", 0f, 2f);
            AddRangeOption(menu, curve, range, "1 to -1 range", -1f, 1f);
            AddRangeOption(menu, curve, range, "2 to -2 range", -2f, 2f);
        }

        static void AddRangeOption(GenericMenu menu, AnimationCurve curve, Rect range, string label, float minimum, float maximum)
        {
            var owner = AnimationDesignerWindow.DrawingWindow;
            var save = owner ? owner.S : null;

            menu.AddItem(new GUIContent("Change Ranges/" + label), range.yMin == minimum && range.yMax == maximum, () =>
            {
                SetCurveRange(curve, minimum, maximum, SupportsNegativeRange(curve, range), save);

                if (owner) owner.Repaint();
            });
        }

        internal enum EViewMode { Inline, Default }

        internal class FieldState
        {
            public EViewMode ViewMode;
            public AnimationCurve PendingCurve;
            public AnimationCurve PendingTarget;
            public bool OpenEditor;
            public int OpenKey = -1;
            public AnimationUtility.TangentMode? DefaultKeyInterpolation;
            public AnimationUtility.TangentMode? NewKeyInterpolation;
            public AnimationCurve InterpolationTarget;
            public EditorWindow Owner;

            public void RefreshInterpolation(AnimationCurve curve)
            {
                if (ReferenceEquals(InterpolationTarget, curve)) return;

                InterpolationTarget = curve;
                NewKeyInterpolation = GetUniformInterpolation(curve);
                if (!NewKeyInterpolation.HasValue || NewKeyInterpolation == AnimationUtility.TangentMode.Free) NewKeyInterpolation = DefaultKeyInterpolation ?? AnimationUtility.TangentMode.Auto;
            }

            public void SwitchView()
            {
                ViewMode = ViewMode == EViewMode.Inline ? EViewMode.Default : EViewMode.Inline;

                if (Owner) Owner.Repaint();
            }

            public void QueueCurve(AnimationCurve target, AnimationCurve edited)
            {
                PendingTarget = target;
                PendingCurve = AnimationDesignerWindow.CopyCurve(edited);

                if (Owner) Owner.Repaint();
            }
        }

        /// <summary> Draw a curve with interchangeable inline and Unity CurveField views </summary>
        internal static bool DrawField(ref AnimationCurve curve, FieldState state, GUIContent label, Rect range, float progress, float snapInterval = 0f, bool linear = false, Object undoTarget = null, EditorWindow owner = null, System.Action<float> onScrub = null, float height = 100f, float labelWidth = 70f, System.Action<Rect> drawHeader = null, int compactWidth = 0, Color? curveColor = null, bool unboundedY = false, string curveName = null)
        {
            if (curve == null) curve = new AnimationCurve();

            state.Owner = owner;
            curveName = curveName ?? label.text;

            bool changed = ApplyPendingCurve(curve, state, undoTarget);

            state.RefreshInterpolation(curve);
            range = GetCurveRange(curve, range);

            if (owner is AnimationDesignerWindow curveOwner)
            {
                curveOwner.NotifyCurveFieldDrawn(curve);
                progress = curveOwner.GetCurvePlaybackProgress(curve);
            }

            if (state.ViewMode == EViewMode.Default)
            {
                if (undoTarget && Event.current.type != EventType.Layout && Event.current.type != EventType.Repaint && Event.current.type != EventType.Used)
                {
                    if (!(owner is AnimationDesignerWindow undoOwner) || undoOwner.CanStartUndoCheck()) Undo.RecordObject(undoTarget, "Edit Animation Curve");
                }

                EditorGUI.BeginChangeCheck();
                float previousLabelWidth = EditorGUIUtility.labelWidth;

                EditorGUIUtility.labelWidth = labelWidth;

                Color color = curveColor ?? Color.cyan;
                AnimationDesignerWindow.DrawCurve(ref curve, label.text, enablePlayback: true, curveName: curveName, width: compactWidth, startTime: range.xMin, startValue: range.yMin, endTime: range.xMax, endValue: range.yMax, r: color.r, g: color.g, b: color.b, a: color.a, tooltip: label.tooltip, unboundedY: unboundedY, switchCurveView: state.SwitchView, newKeyInterpolation: state.NewKeyInterpolation ?? (linear ? AnimationUtility.TangentMode.Linear : (AnimationUtility.TangentMode?)null));
                
                EditorGUIUtility.labelWidth = previousLabelWidth;
                
                changed |= EditorGUI.EndChangeCheck();
            }
            else
            {
                Rect rect = EditorGUILayout.GetControlRect(false, height);
                Rect labelRect = new Rect(rect.x + 3f, rect.y + 1f, Mathf.Max(1f, rect.width - 107f), 18f);
                Rect switchRect = new Rect(rect.xMax - 19f, rect.y + 1f, 16f, 18f);
                Rect infoRect = new Rect(switchRect.x - 21f, switchRect.y, 16f, 18f);
                Rect openRect = new Rect(infoRect.x - 21f, infoRect.y, 16f, 18f);
                Rect moreRect = new Rect(openRect.x - 21f, openRect.y, 16f, 18f);
                Rect addKeyRect = new Rect(moreRect.x - 21f, moreRect.y, 16f, 18f);

                const float plotTop = 20f + 5f;
                Rect plot = new Rect(rect.x + 7f, rect.y + plotTop, Mathf.Max(1f, rect.width - 14f), Mathf.Max(1f, rect.height - plotTop - 7f));
                Event e = Event.current;
               
                bool previousChanged = GUI.changed;
                bool previousEnabled = GUI.enabled;

                float keyTime = Mathf.Clamp(progress, range.xMin, range.xMax);
                bool canAddKey = !float.IsNaN(progress) && !float.IsInfinity(progress) && CanAddKey(curve, keyTime, range.width);
                GUIContent addKeyContent = new GUIContent(EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add keyframe at current playback time");

                GUI.enabled = previousEnabled && canAddKey;
                bool addKeyClicked = GUI.Button(addKeyRect, addKeyContent, EditorStyles.label);
                GUI.enabled = previousEnabled;

                bool moreClicked = GUI.Button(moreRect, ADGUIResources.GUIC_More, EditorStyles.label);
                bool openClicked = GUI.Button(openRect, new GUIContent(ADGUIResources.Tex_Curve, "Open Animation Designer curve editor"), EditorStyles.label);
                GUI.enabled = previousEnabled;

                bool infoClicked = GUI.Button(infoRect, ADGUIResources.GUIC_Info, EditorStyles.label);
                bool switchClicked = GUI.Button(switchRect, new GUIContent(ADGUIResources.Tex_AB, "Switch to default curve view"), EditorStyles.label);
                GUI.changed = previousChanged;

                if (addKeyClicked)
                {
                    if (undoTarget) Undo.RegisterCompleteObjectUndo(undoTarget, "Add Animation Curve Key");

                    changed |= AddPlaybackKey(curve, keyTime, state.NewKeyInterpolation ?? (linear ? AnimationUtility.TangentMode.Linear : (AnimationUtility.TangentMode?)null)) >= 0;
                }

                if (openClicked)
                {
                    state.OpenEditor = true;

                    if (state.Owner) state.Owner.Repaint();
                }

                if (infoClicked)
                {
                    EditorUtility.DisplayDialog("Curve Editor Shortcuts",
                        "INLINE CURVE EDITOR\n\n" +
                        "Drag a key: change its time and value.\n" +
                        "Alt + drag a key: move only along X (keep its value).\n" +
                        "Ctrl + drag a key: move only along Y (keep its time).\n" +
                        "Alt + Ctrl: lock both axes.\n" +
                        "Shift + drag a key: snap its value to steps of 0.1.\n" +
                        "Drag empty graph space: scrub animation playback.\n" +
                        "Left / Right arrow after scrubbing: step playback by one frame.\n" +
                        "Double-click empty graph space: add a key.\n" +
                        "Add Keyframe button: add a key at the current playback time.\n" +
                        "Escape while dragging: cancel the key move.\n" +
                        "Delete / Backspace: remove the selected key (at least two keys must remain).\n" +
                        "Right-click: open key or curve options.\n\n" +
                        "DEFAULT CURVE FIELD\n\n" +
                        "Alt + left mouse drag: scrub playback.\nCtrl + click: add a key at playback time on mouse release. Ctrl + drag (3 px): grab a key near the initial cursor time or add one there, then move it in X/Y. Escape cancels.\nCtrl + right click near a key: delete it (at least two keys remain).\n\n" +
                        "ANIMATION DESIGNER CURVE WINDOW\n\n" +
                        "Alt + left mouse drag inside the graph: scrub Animation Designer playback. Start the gesture with Alt held. After releasing the mouse, use Left / Right arrow to step playback by one frame, or Space to play / pause Animation Designer. Click elsewhere or press Tab / Escape to leave playback keyboard control. Available in curve windows opened from Animation Designer.", "OK");
                }

                if (switchClicked) state.SwitchView();
                if (moreClicked) ShowCurveOptionsMenu(curve, state);

                if (GUI.enabled && rect.Contains(e.mousePosition) && Application.platform == RuntimePlatform.OSXEditor && e.type == EventType.MouseDown && e.button == 0 && e.control) e.Use();

                if (GUI.enabled && e.type == EventType.ContextClick && rect.Contains(e.mousePosition))
                {
                    int keyIndex = FindKey(curve, plot, range, e.mousePosition);

                    if (keyIndex >= 0)
                    {
                        GenericMenu menu = CreateKeyMenu(curve, state, keyIndex);
                        AnimationCurve target = curve;
                        void Apply(AnimationCurve edited) => state.QueueCurve(target, edited);
                        ADCurveEditorWindow.AddStandardEditor(menu, owner as AnimationDesignerWindow, target, range, Apply);
                        ADCurveEditorWindow.AddDockableOption(menu, owner as AnimationDesignerWindow, target, range, Apply, interpolation: state.NewKeyInterpolation, unboundedY: unboundedY, curveName: curveName);
                        menu.ShowAsContext();
                    }
                    else ShowContextMenu(curve, state, range, progress, linear, unboundedY, curveName);

                    e.Use();
                }

                changed |= Draw(rect, curve, range, progress, snapInterval, linear, undoTarget, plotTop, onScrub, state.NewKeyInterpolation, owner is AnimationDesignerWindow designer ? (System.Action<bool>)designer.SetPreviewScrubbing : null, curveColor, owner as AnimationDesignerWindow);

                // Draw the header after the graph, with button input already handled before key hit testing
                if (drawHeader != null) 
                    drawHeader(labelRect);
                else 
                    GUI.Label(labelRect, label, EditorStyles.label);

                GUI.enabled = previousEnabled && canAddKey;
                GUI.Label(addKeyRect, addKeyContent, EditorStyles.label);
                GUI.enabled = previousEnabled;
                GUI.Label(moreRect, ADGUIResources.GUIC_More, EditorStyles.label);
                GUI.Label(openRect, new GUIContent(ADGUIResources.Tex_Curve), EditorStyles.label);
                GUI.enabled = previousEnabled;
                GUI.Label(infoRect, ADGUIResources.GUIC_Info, EditorStyles.label);
                GUI.Label(switchRect, new GUIContent(ADGUIResources.Tex_AB), EditorStyles.label);
            }

            if (state.OpenEditor && Event.current.type == EventType.Repaint)
            {
                state.OpenEditor = false;

                AnimationCurve target = curve;
                int keyIndex = state.OpenKey;
                state.OpenKey = -1;

                ADCurveEditorWindow.Open(owner as AnimationDesignerWindow, target, range, edited =>
                {
                    SetAddedKeyInterpolation(state.PendingCurve ?? target, edited, state.NewKeyInterpolation);

                    state.QueueCurve(target, edited);
                }, interpolation: state.NewKeyInterpolation, keyIndex: keyIndex, unboundedY: unboundedY, curveName: curveName);
            }

            if (changed) GUI.changed = true;

            return changed;
        }

        /// <summary> Draw a float and its curve, moving the float into the header in inline view </summary>
        internal static bool DrawFloatField(ref float value, ref AnimationCurve curve, FieldState state, GUIContent label, Rect range, float progress, Object undoTarget, AnimationDesignerWindow owner, bool percentage = false, float sliderMin = float.NaN, float sliderMax = 1f, int curveWidth = 50)
        {
            state.Owner = owner;
            bool changed = ApplyPendingCurve(curve, state, undoTarget);

            state.RefreshInterpolation(curve);
            range = GetCurveRange(curve, range);

            EditorGUI.BeginChangeCheck();
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            if (percentage) EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(label).x + 3f;

            if (state.ViewMode == EViewMode.Default)
            {
                EditorGUILayout.BeginHorizontal();

                if (percentage) 
                    AnimationDesignerWindow.GUIDrawFloatPercentage(ref value, label);
                else if (!float.IsNaN(sliderMin)) 
                    value = ADFields.Slider(label, value, sliderMin, sliderMax);
                else 
                    value = ADFields.FloatField(label, value);
                
                EditorGUIUtility.labelWidth = 0f;

                AnimationDesignerWindow.DrawCurve(ref curve, "", true, curveWidth, range.xMin, range.yMin, range.xMax, range.yMax, switchCurveView: state.SwitchView, newKeyInterpolation: state.NewKeyInterpolation, curveName: label.text);
                
                EditorGUILayout.EndHorizontal();
            }
            else
            {
                float headerValue = value;
                float snap = owner && owner.KeyframeMode ? owner.NormalizedKeyframeInterval : 0f;

                changed |= DrawField(ref curve, state, label, range, progress, snap, undoTarget: undoTarget, owner: owner, onScrub: owner ? (System.Action<float>)owner.PreviewAnimationProgress : null, drawHeader: rect =>
                {
                    if (percentage)
                    {
                        Rect percentRect = new Rect(rect.xMax - 14f, rect.y, 14f, rect.height);
                        Rect valueRect = new Rect(percentRect.x - 32f, rect.y, 30f, rect.height);
                        Rect labelRect = new Rect(rect.x, rect.y, Mathf.Clamp(valueRect.x - rect.x - 20f, 0f, EditorGUIUtility.labelWidth), rect.height);
                        Rect sliderRect = new Rect(labelRect.xMax, rect.y, Mathf.Max(0f, valueRect.x - 4f - labelRect.xMax), rect.height);

                        GUI.Label(labelRect, label);

                        headerValue = ADFields.PercentContext(labelRect, headerValue);
                        headerValue = GUI.HorizontalSlider(sliderRect, headerValue, 0f, 1f);

                        float displayed = Mathf.Round(headerValue * 100f);
                        float edited = ADFields.FloatField(valueRect, displayed);

                        if (edited != displayed) headerValue = edited / 100f;

                        GUI.Label(percentRect, "%");
                    }
                    else if (!float.IsNaN(sliderMin)) 
                        headerValue = ADFields.Slider(rect, label, headerValue, sliderMin, sliderMax);
                    else
                    {
                        rect.width = Mathf.Min(rect.width, EditorGUIUtility.labelWidth + EditorGUIUtility.fieldWidth);
                        headerValue = ADFields.FloatField(rect, label, headerValue);
                    }
                });

                value = headerValue;
            }

            EditorGUIUtility.labelWidth = previousLabelWidth;
            changed |= EditorGUI.EndChangeCheck();

            return changed;
        }

        internal static bool ApplyPendingCurve(AnimationCurve curve, FieldState state, Object undoTarget)
        {
            if (state.PendingCurve == null) return false;

            AnimationCurve pending = state.PendingCurve;
            bool matches = ReferenceEquals(curve, state.PendingTarget);
            state.PendingCurve = null;
            state.PendingTarget = null;

            if (!matches) return false;
            if (undoTarget) Undo.RegisterCompleteObjectUndo(undoTarget, "Edit Animation Curve");

            curve.keys = pending.keys;
            curve.preWrapMode = pending.preWrapMode;
            curve.postWrapMode = pending.postWrapMode;

            return true;
        }

        internal static GenericMenu CreateKeyMenu(AnimationCurve curve, FieldState state, int index)
        {
            GenericMenu menu = new GenericMenu();
            AnimationCurve copy = AnimationDesignerWindow.CopyCurve(curve);

            AddRemoveKey(menu, copy, new int[] { index }, () => state.QueueCurve(curve, copy));

            menu.AddItem(new GUIContent("Edit Key..."), false, () =>
            {
                state.OpenKey = index;
                state.OpenEditor = true;

                if (state.Owner) state.Owner.Repaint();
            });

            AddTangentMenu(menu, copy, index, () => state.QueueCurve(curve, copy));

            return menu;
        }

        internal static void AddRemoveKey(GenericMenu menu, AnimationCurve curve, int[] indices, System.Action changed)
        {
            GUIContent label = new GUIContent("Remove Key");
            if (curve.length - indices.Length < 2)
            {
                menu.AddDisabledItem(label);
                return;
            }

            menu.AddItem(label, false, () => RemoveKeys(curve, indices, changed));
        }

        internal static void RemoveKeys(AnimationCurve curve, int[] indices, System.Action changed)
        {
            if (indices.Length == 0 || curve.length - indices.Length < 2) return;

            System.Array.Sort(indices);
            for (int i = indices.Length - 1; i >= 0; i--) curve.RemoveKey(indices[i]);

            RefreshTangents(curve);
            changed();
        }

        internal static void AddTangentMenu(GenericMenu menu, AnimationCurve curve, int index, System.Action changed, System.Collections.Generic.ICollection<int> selection = null)
        {
            var indices = selection == null ? new int[] { index } : new int[selection.Count];

            if (selection != null) selection.CopyTo(indices, 0);

            menu.AddSeparator("");
            AddLinked("Clamped Auto", AnimationUtility.TangentMode.ClampedAuto);
            AddLinked("Auto", AnimationUtility.TangentMode.Auto);
            AddLinked("Free Smooth", AnimationUtility.TangentMode.Free);
            AddLinked("Flat", AnimationUtility.TangentMode.Free, true);
            Add("Broken", i => AnimationUtility.GetKeyBroken(curve, i), i =>
            {
                SetTangentMode(curve, i, AnimationUtility.TangentMode.Free, WeightedMode.None, true);
            });

            menu.AddSeparator("");
            AddSide("Left Tangent/", WeightedMode.In);
            AddSide("Right Tangent/", WeightedMode.Out);
            AddSide("Both Tangents/", WeightedMode.Both);

            void Add(string label, System.Predicate<int> active, System.Action<int> change)
            {
                menu.AddItem(new GUIContent(label), System.Array.TrueForAll(indices, active), () =>
                {
                    foreach (int i in indices) change(i);
                    changed();
                });
            }

            void AddLinked(string label, AnimationUtility.TangentMode mode, bool flat = false)
            {
                Add(label, i => !AnimationUtility.GetKeyBroken(curve, i) && AnimationUtility.GetKeyLeftTangentMode(curve, i) == mode && AnimationUtility.GetKeyRightTangentMode(curve, i) == mode && (!flat || (curve[i].inTangent == 0f && curve[i].outTangent == 0f)),
                    i => SetTangentMode(curve, i, mode, WeightedMode.Both, false, flat));
            }

            void AddSide(string path, WeightedMode sides)
            {
                bool incoming = (sides & WeightedMode.In) != 0;
                bool outgoing = (sides & WeightedMode.Out) != 0;
                AddMode(AnimationUtility.TangentMode.Free);
                AddMode(AnimationUtility.TangentMode.Linear);
                AddMode(AnimationUtility.TangentMode.Constant);

                bool weighted = System.Array.TrueForAll(indices, i => (curve[i].weightedMode & sides) == sides);
                Add(path + "Weighted", i => (curve[i].weightedMode & sides) == sides, i =>
                {
                    var left = AnimationUtility.GetKeyLeftTangentMode(curve, i);
                    var right = AnimationUtility.GetKeyRightTangentMode(curve, i);
                    if (!weighted && incoming && (left == AnimationUtility.TangentMode.Linear || left == AnimationUtility.TangentMode.Constant)) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Free);
                    if (!weighted && outgoing && (right == AnimationUtility.TangentMode.Linear || right == AnimationUtility.TangentMode.Constant)) AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Free);

                    Keyframe key = curve[i];
                    if (incoming && (key.weightedMode & WeightedMode.In) == 0) key.inWeight = 1f / 3f;
                    if (outgoing && (key.weightedMode & WeightedMode.Out) == 0) key.outWeight = 1f / 3f;
                    key.weightedMode = weighted ? key.weightedMode & ~sides : key.weightedMode | sides;

                    curve.MoveKey(i, key);
                });

                void AddMode(AnimationUtility.TangentMode mode)
                {
                    Add(path + mode, i => AnimationUtility.GetKeyBroken(curve, i) && (!incoming || AnimationUtility.GetKeyLeftTangentMode(curve, i) == mode) && (!outgoing || AnimationUtility.GetKeyRightTangentMode(curve, i) == mode),
                        i => SetTangentMode(curve, i, mode, sides, true));
                }
            }
        }

        internal static void SetTangentMode(AnimationCurve curve, int index, AnimationUtility.TangentMode mode, WeightedMode sides, bool broken, bool flatten = false)
        {
            Keyframe original = curve[index];

            AnimationUtility.SetKeyBroken(curve, index, broken);
            SetSide(true, WeightedMode.In);
            SetSide(false, WeightedMode.Out);

            Keyframe key = curve[index];

            if (mode == AnimationUtility.TangentMode.ClampedAuto || (broken && mode != AnimationUtility.TangentMode.Free)) key.weightedMode &= ~sides;

            if (!broken && mode == AnimationUtility.TangentMode.Free)
            {
                float slope = flatten ? 0f : (original.inTangent + original.outTangent) * 0.5f;
                if (float.IsNaN(slope) || float.IsInfinity(slope)) slope = 0f;

                key.inTangent = key.outTangent = slope;
            }

            curve.MoveKey(index, key);

            AnimationUtility.SetKeyBroken(curve, index, broken);

            void SetSide(bool left, WeightedMode side)
            {
                var current = left ? AnimationUtility.GetKeyLeftTangentMode(curve, index) : AnimationUtility.GetKeyRightTangentMode(curve, index);
                var target = mode;

                if ((sides & side) == 0)
                {
                    if (!broken || (current != AnimationUtility.TangentMode.Auto && current != AnimationUtility.TangentMode.ClampedAuto)) return;

                    target = AnimationUtility.TangentMode.Free;
                }

                if (left) 
                    AnimationUtility.SetKeyLeftTangentMode(curve, index, target);
                else 
                    AnimationUtility.SetKeyRightTangentMode(curve, index, target);
            }
        }

        static void ShowCurveOptionsMenu(AnimationCurve curve, FieldState state)
        {
            GenericMenu menu = new GenericMenu();

            AddInterpolationOption(menu, curve, state, "Linear", AnimationUtility.TangentMode.Linear);
            AddInterpolationOption(menu, curve, state, "Smooth", AnimationUtility.TangentMode.Auto);
            AddInterpolationOption(menu, curve, state, "Step", AnimationUtility.TangentMode.Constant);
            AddInterpolationOption(menu, curve, state, "Clamped Auto", AnimationUtility.TangentMode.ClampedAuto);

            menu.AddSeparator("");
            AddWrapOptions(menu, curve, true, true, edited => state.QueueCurve(curve, edited));
            menu.ShowAsContext();
        }

        internal static void AddWrapOptions(GenericMenu menu, AnimationCurve curve, bool before, bool after, System.Action<AnimationCurve> apply)
        {
            Add("Clamp", WrapMode.ClampForever);
            Add("Loop", WrapMode.Loop);
            Add("Ping Pong", WrapMode.PingPong);

            void Add(string label, WrapMode mode)
            {
                bool active = (!before || Matches(curve.preWrapMode)) && (!after || Matches(curve.postWrapMode));

                menu.AddItem(new GUIContent(label), active, () =>
                {
                    AnimationCurve edited = AnimationDesignerWindow.CopyCurve(curve);
                    if (before) edited.preWrapMode = mode;
                    if (after) edited.postWrapMode = mode;
                    apply(edited);
                });

                bool Matches(WrapMode value) => value == mode || (mode == WrapMode.ClampForever && (value == WrapMode.Default || value == WrapMode.Once));
            }
        }

        static void ShowContextMenu(AnimationCurve curve, FieldState state, Rect range, float progress, bool linear, bool unboundedY, string curveName)
        {
            GenericMenu menu = new GenericMenu();
            
            void Apply(AnimationCurve edited)
            {
                if (linear) SetLinear(edited);
                state.QueueCurve(curve, edited);
            }

            AnimationDesignerWindow.AddCurveMenuItems(menu, curve, range, progress, false, Apply, newKeyInterpolation: state.NewKeyInterpolation);

            menu.AddSeparator("");

            menu.AddItem(new GUIContent("Switch to default curve view"), false, state.SwitchView);

            menu.AddItem(new GUIContent("Open Animation Designer curve editor"), false, () =>
            {
                state.OpenEditor = true;
                if (state.Owner) state.Owner.Repaint();
            });

            ADCurveEditorWindow.AddDockableOption(menu, state.Owner as AnimationDesignerWindow, curve, range, Apply, interpolation: state.NewKeyInterpolation, unboundedY: unboundedY, curveName: curveName);

            menu.ShowAsContext();
        }

        /// <summary> Recover the default for new keys from tangent modes already serialized with the curve </summary>
        internal static AnimationUtility.TangentMode? GetUniformInterpolation(AnimationCurve curve)
        {
            if (curve == null) return null;
            if (curve.length == 0) return null;

            AnimationUtility.TangentMode mode = AnimationUtility.GetKeyLeftTangentMode(curve, 0);

            for (int i = 0; i < curve.length; i++)
            {
                if (AnimationUtility.GetKeyLeftTangentMode(curve, i) != mode) return null;
                if (AnimationUtility.GetKeyRightTangentMode(curve, i) != mode) return null;
            }

            return mode;
        }

        static void AddInterpolationOption(GenericMenu menu, AnimationCurve curve, FieldState state, string label, AnimationUtility.TangentMode mode)
        {
            menu.AddItem(new GUIContent("Set all keys interpolation - " + label), state.NewKeyInterpolation == mode, () =>
            {
                AnimationCurve copy = AnimationDesignerWindow.CopyCurve(curve);

                for (int i = 0; i < copy.length; i++) SetKeyInterpolation(copy, i, mode);

                state.NewKeyInterpolation = mode;
                state.QueueCurve(curve, copy);
            });
        }

        internal static void SetAddedKeyInterpolation(AnimationCurve previous, AnimationCurve edited, AnimationUtility.TangentMode? mode)
        {
            mode = GetDefaultTangent(previous) ?? mode;
            if (!mode.HasValue) return;

            if (edited.length <= previous.length) return;

            int original = 0;

            for (int i = 0; i < edited.length; i++)
            {
                float time = edited[i].time;

                while (original < previous.length && previous[original].time < time) original++;
                if (original < previous.length && previous[original].time == time) continue;

                SetKeyInterpolation(edited, i, mode.Value);
            }
        }

        internal static void RefreshTangents(AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
            {
                bool broken = AnimationUtility.GetKeyBroken(curve, i);
                var left = AnimationUtility.GetKeyLeftTangentMode(curve, i);
                var right = AnimationUtility.GetKeyRightTangentMode(curve, i);

                if (left != AnimationUtility.TangentMode.Free) AnimationUtility.SetKeyLeftTangentMode(curve, i, left);
                if (right != AnimationUtility.TangentMode.Free) AnimationUtility.SetKeyRightTangentMode(curve, i, right);
                AnimationUtility.SetKeyBroken(curve, i, broken);
            }
        }

        /// <summary> Apply the selected interpolation without retaining weighted handles from the previous mode </summary>
        internal static void SetKeyInterpolation(AnimationCurve curve, int index, AnimationUtility.TangentMode mode)
        {
            Keyframe key = curve[index];
            key.weightedMode = WeightedMode.None;
            curve.MoveKey(index, key);

            AnimationUtility.SetKeyBroken(curve, index, mode == AnimationUtility.TangentMode.Linear || mode == AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyLeftTangentMode(curve, index, mode);
            AnimationUtility.SetKeyRightTangentMode(curve, index, mode);
            AnimationUtility.SetKeyBroken(curve, index, mode == AnimationUtility.TangentMode.Linear || mode == AnimationUtility.TangentMode.Constant);
        }

        internal static AnimationCurve TransformCurve(AnimationCurve curve, Rect range, bool reverseTime, bool linear)
        {
            AnimationCurve copy = AnimationDesignerWindow.CopyCurve(curve);

            Keyframe[] keys = copy.keys;

            for (int i = 0; i < keys.Length; i++)
            {
                Keyframe key = keys[i];

                if (reverseTime)
                {
                    float inTangent = key.inTangent;
                    float inWeight = key.inWeight;
                    WeightedMode weightedMode = key.weightedMode;
                    key.time = range.xMin + range.xMax - key.time;
                    key.inTangent = -key.outTangent;
                    key.outTangent = -inTangent;
                    key.inWeight = key.outWeight;
                    key.outWeight = inWeight;
                    key.weightedMode = (weightedMode & WeightedMode.In) != 0 ? WeightedMode.Out : WeightedMode.None;
                    if ((weightedMode & WeightedMode.Out) != 0) key.weightedMode |= WeightedMode.In;
                }
                else
                {
                    key.value = range.yMin + range.yMax - key.value;
                    key.inTangent = -key.inTangent;
                    key.outTangent = -key.outTangent;
                }

                keys[i] = key;
            }

            copy.keys = keys;

            if (linear) SetLinear(copy);

            return copy;
        }

        internal static Vector2 SnapKeyToGrid(Vector2 point) => new Vector2(Mathf.Round(point.x * 40f) / 40f, Mathf.Round(point.y * 40f) / 40f);

        internal enum EDragAxis { Free, Horizontal, Vertical }

        internal static EDragAxis GetDragAxis(EDragAxis axis, Vector2 motion, bool shift)
        {
            if (!shift) return EDragAxis.Free;
            if (axis != EDragAxis.Free || motion == Vector2.zero) return axis;

            return Mathf.Abs(motion.x) >= Mathf.Abs(motion.y) ? EDragAxis.Horizontal : EDragAxis.Vertical;
        }

        public class State
        {
            public AnimationCurve Curve;
            public int Selected = -1;
            public Keyframe[] OriginalKeys;
            public Vector2 DragOffset;
            internal Vector2 DragStart;
            internal EDragAxis DragAxis;
            public bool CompactDragStarted;
            public bool Scrubbing;
            public System.Action<bool> ScrubStateChanged;
            public int UndoGroup = -1;
            public int TangentSide;
            public Vector3[] Line;
        }

        /// <summary> Edit a curve in place and report changes to its owner </summary>
        internal static Rect GetPlot(Rect rect, float topPadding) => new Rect(rect.x + 7f, rect.y + topPadding, Mathf.Max(1f, rect.width - 14f), Mathf.Max(1f, rect.height - topPadding - 7f));

        internal static bool Draw(Rect rect, AnimationCurve curve, Rect range, float progress, float snapInterval = 0f, bool linear = false, Object undoTarget = null, float topPadding = 7f, System.Action<float> onScrub = null, AnimationUtility.TangentMode? newKeyInterpolation = null, System.Action<bool> onScrubStateChanged = null, Color? curveColor = null, AnimationDesignerWindow playbackOwner = null, bool popup = false, float snapOrigin = 0f, AnimationCurve playbackSource = null, State windowState = null)
        {
            if (curve == null) return false;
            if (range.width <= 0f || range.height <= 0f) return false;

            int id = GUIUtility.GetControlID(FocusType.Keyboard, rect);
            State state = windowState ?? (State)GUIUtility.GetStateObject(typeof(State), id);
            Event e = Event.current;
            Rect plot = GetPlot(rect, topPadding);

            if (!ReferenceEquals(state.Curve, curve))
            {
                FinishDrag(state);
                state.Curve = curve;
                state.Selected = -1;

                if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
            }

            if ((state.OriginalKeys != null || state.Scrubbing) && GUIUtility.hotControl != id) FinishDrag(state);

            if (state.Selected >= curve.length) state.Selected = -1;

            bool changed = false;

            EventType type = e.GetTypeForControl(id);

            if (GUI.enabled && type == EventType.MouseDown && e.button == 0)
            {
                int keyIndex = FindKey(curve, plot, range, e.mousePosition);
                bool scrub = popup && e.alt && keyIndex < 0 && onScrub != null;
                bool inside = rect.Contains(e.mousePosition) && e.mousePosition.y >= plot.yMin - 3f;

                if (!inside && (!popup || keyIndex < 0)) return false;

                bool onMarker = popup && keyIndex >= 0 && KeyMarkerRect(KeyPosition(curve[keyIndex], plot, range)).Contains(e.mousePosition);

                if (popup && !onMarker && !e.alt && state.Selected >= 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (!TryGetHandle(curve, state.Selected, side, plot, range, out Vector2 handle)) continue;
                        if ((VisibleHandle(handle, plot) - e.mousePosition).sqrMagnitude > 36f) continue;

                        state.TangentSide = side;
                        state.OriginalKeys = curve.keys;
                        state.DragOffset = handle - e.mousePosition;
                        GUIUtility.hotControl = GUIUtility.keyboardControl = id;
                        e.Use();

                        return false;
                    }
                }

                if (keyIndex < 0 && e.mousePosition.y < plot.yMin) return false;

                GUI.FocusControl(null);
                EditorGUIUtility.editingTextField = false;
                GUIUtility.keyboardControl = id;
                state.Selected = keyIndex;

                if (!scrub && state.Selected < 0 && e.clickCount == 2)
                {
                    Vector2 value = MouseValue(plot, range, e.mousePosition, snapInterval, popup ? snapOrigin : range.xMin);

                    if (CanAddKey(curve, value.x, range.width))
                    {
                        RecordUndo(state, undoTarget);
                        state.Selected = AddKey(curve, value.x, value.y, newKeyInterpolation ?? (linear ? AnimationUtility.TangentMode.Linear : (AnimationUtility.TangentMode?)null));
                        changed = state.Selected >= 0;

                        FinishDrag(state);
                    }
                }
                else if (state.Selected >= 0)
                {
                    state.OriginalKeys = curve.keys;
                    state.DragStart = e.mousePosition;
                    state.DragAxis = EDragAxis.Free;
                    state.DragOffset = KeyPosition(curve[state.Selected], plot, range) - e.mousePosition;
                    GUIUtility.hotControl = id;
                }
                else if (onScrub != null && (!popup || scrub))
                {
                    state.Scrubbing = true;
                    state.ScrubStateChanged = onScrubStateChanged;
                    state.ScrubStateChanged?.Invoke(true);

                    GUIUtility.hotControl = id;
                    float scrubTime = MouseValue(plot, range, e.mousePosition, snapInterval, popup ? snapOrigin : range.xMin).x;

                    if (playbackOwner) 
                        playbackOwner.PreviewCurvePlaybackProgress(playbackSource ?? curve, scrubTime);
                    else 
                        onScrub(scrubTime);
                }

                e.Use();
            }
            else if (GUI.enabled && type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                if (state.Scrubbing)
                {
                    float scrubTime = MouseValue(plot, range, e.mousePosition, snapInterval, popup ? snapOrigin : range.xMin).x;

                    if (playbackOwner) 
                        playbackOwner.PreviewCurvePlaybackProgress(playbackSource ?? curve, scrubTime);
                    else 
                        onScrub?.Invoke(scrubTime);
                }
                else if (state.TangentSide != 0)
                {
                    Vector2 pointer = e.mousePosition + state.DragOffset;
                    Vector2 value = new Vector2(range.xMin + (pointer.x - plot.xMin) * range.width / plot.width, range.yMin + (plot.yMax - pointer.y) * range.height / plot.height);

                    MoveHandle(curve, state.Selected, state.TangentSide, value);
                    changed = true;
                }
                else if (state.Selected >= 0)
                {
                    bool gridSnap = popup && e.alt;
                    Vector2 value = MouseValue(plot, range, e.mousePosition + state.DragOffset, gridSnap ? 0f : snapInterval, popup ? snapOrigin : range.xMin);

                    if (gridSnap)
                    {
                        value = SnapKeyToGrid(value);
                        value.y = Mathf.Clamp(value.y, range.yMin, range.yMax);
                    }

                    if (popup) state.DragAxis = GetDragAxis(state.DragAxis, e.mousePosition - state.DragStart, e.shift);
                    else if (e.shift) value.y = Mathf.Clamp(Mathf.Round(value.y / 0.1f) * 0.1f, range.yMin, range.yMax);

                    Keyframe key = curve[state.Selected];
                    float time = e.control || state.DragAxis == EDragAxis.Vertical ? key.time : ConstrainTime(curve, state.Selected, value.x, range);

                    if ((!popup && e.alt) || state.DragAxis == EDragAxis.Horizontal) value.y = key.value;

                    if (key.time != time || key.value != value.y)
                    {
                        RecordUndo(state, undoTarget);
                        key.time = time;
                        key.value = value.y;
                        state.Selected = curve.MoveKey(state.Selected, key);

                        RefreshTangents(curve);

                        changed = true;
                    }
                }

                e.Use();
            }
            else if (type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                FinishDrag(state);
                GUIUtility.hotControl = 0;
                e.Use();
            }
            else if (type == EventType.KeyDown && GUIUtility.keyboardControl == id)
            {
                if (e.keyCode == KeyCode.Escape && GUIUtility.hotControl == id)
                {
                    if (state.OriginalKeys != null)
                    {
                        curve.keys = state.OriginalKeys;
                        changed = true;
                    }

                    FinishDrag(state);
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                else if (!popup && GUI.enabled && GUIUtility.hotControl != id && (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace) && state.Selected >= 0 && curve.length > 2)
                {
                    RecordUndo(state, undoTarget);
                    curve.RemoveKey(state.Selected);
                    state.Selected = -1;

                    RefreshTangents(curve);

                    FinishDrag(state);
                    changed = true;
                    e.Use();
                }
            }

            if (changed) GUI.changed = true;
            if (e.type == EventType.Repaint) DrawGraph(rect, plot, curve, range, progress, state, curveColor, popup);

            return changed;
        }

        /// <summary> Reveal compact CurveField keys while hovering with the editing modifier held </summary>
        internal static void DrawCompactKeyHints(AnimationCurve curve, Rect rect, Rect range, Color color)
        {
            Event evt = Event.current;

            if (evt.type != EventType.Repaint) return;
            if (!GUI.enabled) return;
            if (!evt.control && !evt.command) return;
            if (!rect.Contains(evt.mousePosition)) return;
            if (curve == null) return;
            if (range.width <= 0f || range.height <= 0f) return;
            if (rect.width < 6f || rect.height < 6f) return;

            Rect plot = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            Color previousColor = Handles.color;
            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.identity;
            color = Color.Lerp(color, Color.white, 0.4f);
            color.a = 0.85f;

            for (int i = 0; i < curve.length; i++)
            {
                Keyframe key = curve[i];

                if (key.time < range.xMin || key.time > range.xMax) continue;
                if (key.value < range.yMin || key.value > range.yMax) continue;

                Vector2 position = KeyPosition(key, plot, range);
                Handles.color = new Color(0f, 0f, 0f, 0.55f);
                Handles.DrawSolidDisc(position, Vector3.forward, 3f);
                Handles.color = color;
                Handles.DrawSolidDisc(position, Vector3.forward, 2f);
            }

            Handles.color = previousColor;
            Handles.matrix = previousMatrix;
        }

        /// <summary> Distinguish a playback-time click from a cursor-time drag before changing the curve </summary>
        internal static void DrawCompactKeyDrag(AnimationCurve curve, Rect rect, Rect range, float progress, AnimationUtility.TangentMode? interpolation, Object undoTarget)
        {
            int id = GUIUtility.GetControlID(FocusType.Keyboard, rect);
            State state = (State)GUIUtility.GetStateObject(typeof(State), id);
            Event evt = Event.current;

            if (state.OriginalKeys != null && (GUIUtility.hotControl != id || !ReferenceEquals(state.Curve, curve)))
            {
                FinishDrag(state);
                if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0;
            }

            if (curve == null) return;
            if (rect.width <= 4f || rect.height <= 4f) return;
            if (range.width <= 0f || range.height <= 0f) return;

            Rect plot = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);

            if (GUI.enabled && (evt.control || evt.command) && !evt.alt && rect.Contains(evt.mousePosition))
            {
                if (evt.type == EventType.MouseDown && evt.button == 1 && GUIUtility.hotControl == 0)
                {
                    int nearest = -1;
                    float distance = 36f;

                    for (int i = 0; i < curve.length; i++)
                    {
                        Keyframe key = curve[i];

                        if (key.time < range.xMin || key.time > range.xMax) continue;
                        if (key.value < range.yMin || key.value > range.yMax) continue;

                        float delta = (KeyPosition(key, plot, range) - evt.mousePosition).sqrMagnitude;
                        if (delta > distance) continue;

                        distance = delta;
                        nearest = i;
                    }

                    if (nearest >= 0 && curve.length > 2)
                    {
                        if (undoTarget) Undo.RegisterCompleteObjectUndo(undoTarget, "Delete Animation Curve Key");

                        curve.RemoveKey(nearest);
                        RefreshTangents(curve);
                        state.Selected = -1;
                        GUI.changed = true;
                    }

                    evt.Use();
                }
                else if (evt.type == EventType.ContextClick || (evt.type == EventType.MouseUp && evt.button == 1))
                {
                    evt.Use();
                }
            }

            if (GUI.enabled && evt.type == EventType.MouseDown && evt.button == 0 && (evt.control || evt.command) && !evt.alt && rect.Contains(evt.mousePosition))
            {
                state.Curve = curve;
                state.OriginalKeys = curve.keys;
                state.Selected = -1;
                state.CompactDragStarted = false;
                state.DragOffset = evt.mousePosition;

                GUI.FocusControl(null);
                EditorGUIUtility.editingTextField = false;
                GUIUtility.keyboardControl = id;
                GUIUtility.hotControl = id;
                evt.Use();
            }

            if (GUIUtility.hotControl != id) return;

            bool released = evt.type == EventType.MouseUp && evt.button == 0;

            if (GUI.enabled && (evt.type == EventType.MouseDrag || released))
            {
                Vector2 delta = evt.mousePosition - state.DragOffset;

                if (!state.CompactDragStarted && delta.sqrMagnitude >= 9f)
                {
                    float time = MouseValue(plot, range, state.DragOffset, 0f).x;
                    SelectOrAddCompactKey(curve, state, time, range.width * 4f / plot.width, interpolation, undoTarget);
                    state.CompactDragStarted = true;
                }

                if (state.CompactDragStarted && state.Selected >= 0 && state.Selected < curve.length)
                {
                    state.DragOffset = evt.mousePosition;
                    Keyframe key = curve[state.Selected];
                    float time = ConstrainTime(curve, state.Selected, key.time + delta.x / plot.width * range.width, range);
                    float value = Mathf.Clamp(key.value - delta.y / plot.height * range.height, range.yMin, range.yMax);

                    if (key.time != time || key.value != value)
                    {
                        RecordUndo(state, undoTarget);
                        key.time = time;
                        key.value = value;
                        state.Selected = curve.MoveKey(state.Selected, key);
                        RefreshTangents(curve);
                        GUI.changed = true;
                    }
                }
                else if (released && !state.CompactDragStarted && rect.Contains(evt.mousePosition))
                {
                    float time = Mathf.Clamp(progress, range.xMin, range.xMax);
                    SelectOrAddCompactKey(curve, state, time, range.width * 4f / plot.width, interpolation, undoTarget);
                }

                if (!released) evt.Use();
            }

            if (released || (evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape))
            {
                if (!released && state.OriginalKeys != null && state.CompactDragStarted)
                {
                    curve.keys = state.OriginalKeys;
                    GUI.changed = true;
                }

                FinishDrag(state);
                GUIUtility.hotControl = 0;
                evt.Use();
            }
        }

        static void SelectOrAddCompactKey(AnimationCurve curve, State state, float time, float tolerance, AnimationUtility.TangentMode? interpolation, Object undoTarget)
        {
            float distance = Mathf.Max(0.0001f, tolerance);
            state.Selected = -1;

            for (int i = 0; i < curve.length; i++)
            {
                float delta = Mathf.Abs(curve[i].time - time);
                if (delta > distance) continue;

                distance = delta;
                state.Selected = i;
            }

            if (state.Selected >= 0) return;

            RecordUndo(state, undoTarget);
            state.Selected = AddPlaybackKey(curve, time, interpolation);
            if (state.Selected < 0) return;

            GUI.changed = true;
        }

        static void RecordUndo(State state, Object target)
        {
            if (!target) return;
            if (state.UndoGroup >= 0) return;

            state.UndoGroup = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(target, "Edit Animation Curve");
        }

        static void FinishDrag(State state)
        {
            if (state.UndoGroup >= 0)
            {
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(state.UndoGroup);
            }

            state.UndoGroup = -1;
            state.OriginalKeys = null;
            state.TangentSide = 0;
            if (state.Scrubbing) state.ScrubStateChanged?.Invoke(false);

            state.ScrubStateChanged = null;
            state.Scrubbing = false;
        }

        static Vector2 KeyPosition(Keyframe key, Rect plot, Rect range)
        {
            return new Vector2(plot.xMin + (key.time - range.xMin) * plot.width / range.width, plot.yMax - (key.value - range.yMin) * plot.height / range.height);
        }

        static Vector2 MouseValue(Rect plot, Rect range, Vector2 mouse, float snapInterval, float snapOrigin = 0f)
        {
            float time = Mathf.Lerp(range.xMin, range.xMax, Mathf.InverseLerp(plot.xMin, plot.xMax, mouse.x));
            float value = Mathf.Lerp(range.yMax, range.yMin, Mathf.InverseLerp(plot.yMin, plot.yMax, mouse.y));

            if (snapInterval > 0f) time = snapOrigin + Mathf.Round((time - snapOrigin) / snapInterval) * snapInterval;

            return new Vector2(Mathf.Clamp(time, range.xMin, range.xMax), value);
        }

        /// <summary> Keep a dragged key inside the visible range and between its neighbours </summary>
        internal static float ConstrainTime(AnimationCurve curve, int index, float time, Rect range)
        {
            float gap = Mathf.Max(0.0001f, range.width * 0.0001f);
            float minimum = range.xMin;
            float maximum = range.xMax;

            if (index > 0) minimum = Mathf.Max(minimum, curve[index - 1].time + gap);
            if (index < curve.length - 1) maximum = Mathf.Min(maximum, curve[index + 1].time - gap);
            if (minimum > maximum) return curve[index].time;

            return Mathf.Clamp(time, minimum, maximum);
        }

        internal static int AddPlaybackKey(AnimationCurve curve, float time, AnimationUtility.TangentMode? mode) => AddKey(curve, time, curve.Evaluate(time), mode);

        static int AddKey(AnimationCurve curve, float time, float value, AnimationUtility.TangentMode? mode)
        {
            mode = GetDefaultTangent(curve) ?? mode;

            if (!mode.HasValue)
            {
                mode = GetUniformInterpolation(curve);
                if (!mode.HasValue || mode == AnimationUtility.TangentMode.Free) mode = AnimationUtility.TangentMode.Auto;
            }

            int index = curve.AddKey(new Keyframe(time, value));
            if (index >= 0) SetKeyInterpolation(curve, index, mode.Value);

            return index;
        }

        internal static bool CanAddKey(AnimationCurve curve, float time, float duration)
        {
            float gap = Mathf.Max(0.0001f, duration * 0.0001f);

            for (int i = 0; i < curve.length; i++)
            {
                if (Mathf.Abs(curve[i].time - time) <= gap) return false;
            }

            return true;
        }

        internal static void SetLinear(AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
            {
                Keyframe key = curve[i];
                key.weightedMode = WeightedMode.None;
                curve.MoveKey(i, key);
                AnimationUtility.SetKeyBroken(curve, i, true);
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
        }

        static Rect KeyMarkerRect(Vector2 position) => new Rect(position.x - 3f, position.y - 3f, 6f, 6f);

        static bool KeyVisible(Keyframe key, Rect range) => key.time >= range.xMin && key.time <= range.xMax && key.value >= range.yMin && key.value <= range.yMax;

        internal static int FindKey(AnimationCurve curve, Rect plot, Rect range, Vector2 mouse)
        {
            int nearest = -1;
            float distance = 64f;

            for (int i = 0; i < curve.length; i++)
            {
                if (!KeyVisible(curve[i], range)) continue;

                float current = (KeyPosition(curve[i], plot, range) - mouse).sqrMagnitude;

                if (current > distance) continue;

                nearest = i;
                distance = current;
            }

            return nearest;
        }

        static bool TryGetHandle(AnimationCurve curve, int index, int side, Rect plot, Rect range, out Vector2 point)
        {
            point = default;
            int neighbour = index + side;

            if (neighbour < 0 || neighbour >= curve.length) return false;

            Keyframe key = curve[index];
            bool left = side < 0;
            float tangent = left ? key.inTangent : key.outTangent;

            if (float.IsInfinity(tangent)) return false;

            WeightedMode mode = left ? WeightedMode.In : WeightedMode.Out;
            float weight = (key.weightedMode & mode) == 0 ? 1f / 3f : (left ? key.inWeight : key.outWeight);
            float dx = (curve[neighbour].time - key.time) * weight;
            point = KeyPosition(new Keyframe(key.time + dx, key.value + dx * tangent), plot, range);

            return true;
        }

        static Vector2 VisibleHandle(Vector2 point, Rect plot) => new Vector2(Mathf.Clamp(point.x, plot.xMin, plot.xMax), Mathf.Clamp(point.y, plot.yMin, plot.yMax));

        internal static bool HitsTangent(AnimationCurve curve, int index, Rect plot, Rect range, Vector2 mouse)
        {
            if (index < 0 || index >= curve.length) return false;

            for (int side = -1; side <= 1; side += 2)
            {
                if (TryGetHandle(curve, index, side, plot, range, out Vector2 point) && (VisibleHandle(point, plot) - mouse).sqrMagnitude <= 36f) return true;
            }

            return false;
        }

        static void MoveHandle(AnimationCurve curve, int index, int side, Vector2 value)
        {
            bool left = side < 0;
            bool linked = !AnimationUtility.GetKeyBroken(curve, index);
            Keyframe key = curve[index];
            float span = curve[index + side].time - key.time;
            if (span == 0f) return;

            float weight = Mathf.Clamp((value.x - key.time) / span, 0.0001f, 1f);
            float slope = (value.y - key.value) / (span * weight);

            if (left || linked) AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Free);
            if (!left || linked) AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Free);

            key = curve[index];
            if (left || linked) key.inTangent = slope;
            if (!left || linked) key.outTangent = slope;
            key.weightedMode |= left ? WeightedMode.In : WeightedMode.Out;
            if (left) key.inWeight = weight;
            else key.outWeight = weight;
            curve.MoveKey(index, key);
            AnimationUtility.SetKeyBroken(curve, index, !linked);
        }

        /// <summary> Draw matching grid lines and ruler labels at multiples of 1, 2 or 5 </summary>
        internal static void DrawScale(Rect plot, Rect range, bool horizontal, bool grid, bool endpointLabels = false)
        {
            if (Event.current.type != EventType.Repaint) return;

            float pixels = horizontal ? plot.width : plot.height;
            float span = horizontal ? range.width : range.height;
            float minimum = horizontal ? range.xMin : range.yMin;
            float desired = span * (horizontal ? 62f : 34f) / Mathf.Max(1f, pixels);
            if (!(desired > 0f)) return;

            float power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(desired)));
            float fraction = desired / power;
            float step = power * (fraction <= 1f ? 1f : fraction <= 2f ? 2f : fraction <= 5f ? 5f : 10f);
            double first = System.Math.Ceiling((double)minimum / step);
            int count = Mathf.CeilToInt(span / step) + 1;

            for (int i = 0; i < count; i++)
            {
                float value = (float)((first + i) * step);
                float t = (value - minimum) / span;

                if (t < 0f || t > 1f) continue;

                float x = Mathf.Lerp(plot.xMin, plot.xMax, t);
                float y = Mathf.Lerp(plot.yMax, plot.yMin, t);
                if (grid)
                {
                    Rect line = horizontal ? new Rect(x, plot.y, 1f, plot.height) : new Rect(plot.x, y, plot.width, 1f);
                    EditorGUI.DrawRect(line, new Color(0.5f, 0.5f, 0.5f, 0.35f));
                }
                else
                {
                    if (endpointLabels && (y - plot.yMin < 15f || plot.yMax - y < 15f)) continue;

                    Rect label = horizontal ? new Rect(x - 25f, plot.yMax + 9f, 50f, 16f) : new Rect(plot.xMin - 38f, y - 8f, 36f, 16f);
                    GUI.Label(label, value.ToString("G5", System.Globalization.CultureInfo.InvariantCulture), EditorStyles.centeredGreyMiniLabel);
                }
            }
        }

        static void DrawGraph(Rect rect, Rect plot, AnimationCurve curve, Rect range, float progress, State state, Color? curveColor, bool popup)
        {
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.12f, 0.85f));

            Rect clip = popup ? rect : plot;
            GUI.BeginClip(clip);
            plot.position -= clip.position;

            if (popup)
            {
                DrawScale(plot, range, true, true);
                DrawScale(plot, range, false, true);
            }
            else
            {
                for (int i = 0; i <= 4; i++)
                {
                    float fraction = i / 4f;
                    Color grid = new Color(1f, 1f, 1f, 0.1f);
                    EditorGUI.DrawRect(new Rect(Mathf.Lerp(plot.xMin, plot.xMax, fraction), plot.y, 1f, plot.height), grid);
                    EditorGUI.DrawRect(new Rect(plot.x, Mathf.Lerp(plot.yMin, plot.yMax, fraction), plot.width, 1f), grid);
                }
            }

            Color previousColor = Handles.color;
            Handles.color = GUI.enabled ? (curveColor ?? Color.cyan) : Color.gray;

            for (int i = 1; i < curve.length; i++)
            {
                Keyframe left = curve[i - 1];
                Keyframe right = curve[i];

                if (right.time < range.xMin || left.time > range.xMax) continue;

                Vector2 start = KeyPosition(left, plot, range);
                Vector2 end = KeyPosition(right, plot, range);
                if (TryGetHandle(curve, i - 1, 1, plot, range, out Vector2 outgoing) && TryGetHandle(curve, i, -1, plot, range, out Vector2 incoming))
                {
                    Handles.DrawBezier(start, end, outgoing, incoming, Handles.color, null, 2f);
                }
                else
                {
                    Vector2 corner = new Vector2(end.x, start.y);
                    Handles.DrawLine(start, corner);
                    Handles.DrawLine(corner, end);
                }
            }

            // Evaluate the wrapped portions outside the first and last key
            if (curve.length > 0)
            {
                DrawWrapped(range.xMin, Mathf.Min(range.xMax, curve[0].time));
                DrawWrapped(Mathf.Max(range.xMin, curve[curve.length - 1].time), range.xMax);
            }

            void DrawWrapped(float from, float to)
            {
                if (to <= from) return;

                int count = Mathf.Clamp(Mathf.CeilToInt((to - from) * plot.width / range.width) + 1, 2, 1024);
                if (state.Line == null || state.Line.Length < count) state.Line = new Vector3[count];

                for (int i = 0; i < count; i++)
                {
                    float time = Mathf.Lerp(from, to, i / (float)(count - 1));
                    state.Line[i] = KeyPosition(new Keyframe(time, curve.Evaluate(time)), plot, range);
                }

                Handles.DrawAAPolyLine(2f, count, state.Line);
            }

            if (popup && state.Selected >= 0 && state.Selected < curve.length)
            {
                Handles.color = new Color(1f, 0.75f, 0.2f);
                Vector2 key = KeyPosition(curve[state.Selected], plot, range);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!TryGetHandle(curve, state.Selected, side, plot, range, out Vector2 point)) continue;

                    point = VisibleHandle(point, plot);
                    Handles.DrawLine(key, point);
                    EditorGUI.DrawRect(new Rect(point.x - 3f, point.y - 3f, 6f, 6f), Handles.color);
                }
            }

            Handles.color = previousColor;

            ADCurveTimeWindow.DrawEvaluationTime(plot, curve, progress, range.xMin, range.xMax);

            ADCurveTimeWindow.DrawPlaybackTime(plot, progress, range.xMin, range.xMax);

            for (int i = 0; i < curve.length; i++)
            {
                if (!KeyVisible(curve[i], range)) continue;

                Vector2 position = KeyPosition(curve[i], plot, range);
                Color color = i == state.Selected ? new Color(1f, 0.75f, 0.2f) : Color.cyan;
                EditorGUI.DrawRect(KeyMarkerRect(position), GUI.enabled ? color : Color.gray);
            }

            if (!popup && state.Selected >= 0 && state.Selected < curve.length)
            {
                Keyframe key = curve[state.Selected];
                GUI.Label(new Rect(plot.x + 3f, plot.y + 1f, plot.width - 6f, 18f), "t: " + key.time.ToString("0.###") + "   value: " + key.value.ToString("0.###"), EditorStyles.miniLabel);
            }

            GUI.EndClip();
        }
    }

}
