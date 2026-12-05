using FimpossibleC.AnimationDesignerInternal;
using System;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    internal sealed class ADCurveEditorWindow : EditorWindow
    {
        AnimationDesignerWindow owner;
        AnimationClip clip;
        AnimationDesignerSave save;

        object fieldOwner;
        int fieldFrame;

        AnimationCurve source;
        AnimationCurve curve;
        Action<AnimationCurve> apply;
        AnimationUtility.TangentMode? interpolation;

        Rect bounds;
        Rect view;

        float drawnProgress = float.NaN;
        double nextPlaybackRepaint;

        bool playback;
        bool keyboardPlayback;
        bool scrubbing;
        bool standard;
        bool dockable;
        bool openStandard;
        bool unboundedY;

        readonly ADInlineCurveEditor.State graphState = new ADInlineCurveEditor.State();

        internal static void Open(AnimationDesignerWindow owner, AnimationCurve source, Rect range, Action<AnimationCurve> apply, bool enablePlayback = true, AnimationUtility.TangentMode? interpolation = null, int keyIndex = -1, bool unboundedY = false, bool standard = false, object fieldOwner = null, int fieldFrame = -1, bool dockable = false, string curveName = null)
        {
            if (source == null || apply == null) return;

            string title = standard ? "Unity Curve" : curveName?.Trim().TrimEnd(':').TrimEnd();

            ADCurveEditorWindow utility = null;

            foreach (var existing in Resources.FindObjectsOfTypeAll<ADCurveEditorWindow>())
            {
                if (existing.owner != owner || existing.standard != standard || existing.SessionChanged || existing.apply == null) continue;

                bool sameField = fieldOwner != null && ReferenceEquals(existing.fieldOwner, fieldOwner) && existing.fieldFrame == fieldFrame;

                if (!sameField && !ReferenceEquals(existing.source, source)) continue;

                if (dockable && !existing.dockable)
                {
                    utility = existing;
                    break;
                }

                if (keyIndex >= 0) existing.graphState.Selected = keyIndex;

                existing.apply = apply;
                existing.interpolation = interpolation;
                existing.openStandard = standard;
                if (!string.IsNullOrEmpty(title) && existing.titleContent.text != title) existing.titleContent = new GUIContent(title, ADGUIResources.Tex_Curve);

                existing.Focus();
                existing.Repaint();

                return;
            }

            var window = CreateInstance<ADCurveEditorWindow>();
            window.dockable = dockable;
            window.fieldOwner = fieldOwner;
            window.fieldFrame = fieldFrame;
            window.owner = owner;
            window.clip = owner ? owner.TargetClip : null;
            window.save = owner ? owner.S : null;
            window.source = source;
            window.curve = AnimationDesignerWindow.CopyCurve(source);
            window.apply = apply;
            window.bounds = window.view = range;
            window.interpolation = interpolation;
            window.playback = enablePlayback && owner;
            window.unboundedY = unboundedY;
            window.standard = window.openStandard = standard;
            window.graphState.Curve = window.curve;
            window.graphState.Selected = keyIndex;

            if (string.IsNullOrEmpty(title)) title = utility ? utility.titleContent.text : "Curve";

            window.titleContent = new GUIContent(title, ADGUIResources.Tex_Curve);
            window.minSize = new Vector2(280f, 110f);

            Vector2 defaultSize = standard ? new Vector2(460f, 130f) : new Vector2(600f, 280f);
            window.position = new Rect(Vector2.zero, defaultSize);
            Rect previousPosition = default;

            if (utility)
            {
                previousPosition = utility.position;
                window.curve = utility.curve;
                window.view = utility.view;
                window.graphState.Curve = window.curve;
                window.graphState.Selected = utility.graphState.Selected;
                window.selection.UnionWith(utility.selection);
                window.selectionAnchor = utility.selectionAnchor;
                utility.Close();
            }

            if (dockable) 
                window.Show();
            else 
                window.ShowUtility();

            if (previousPosition.width > 0f) window.position = previousPosition;
        }

        internal static void AddStandardEditor(GenericMenu menu, AnimationDesignerWindow owner, AnimationCurve curve, Rect range, Action<AnimationCurve> apply)
        {
            menu.AddItem(new GUIContent("Open Standard Unity Curve Editor"), false, () => Open(owner, curve, range, apply, false, standard: true));
        }

        internal static void AddDockableOption(GenericMenu menu, AnimationDesignerWindow owner, AnimationCurve source, Rect range, Action<AnimationCurve> apply, bool enablePlayback = true, AnimationUtility.TangentMode? interpolation = null, bool unboundedY = false, object fieldOwner = null, int fieldFrame = -1, string curveName = null)
        {
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Open Dockable AD Curve Window"), false, () => Open(owner, source, range, apply, enablePlayback, interpolation, unboundedY: unboundedY, fieldOwner: fieldOwner, fieldFrame: fieldFrame, dockable: true, curveName: curveName));
        }

        void OnEnable() => Undo.undoRedoPerformed += Close;

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Close;
            OnLostFocus();
        }

        void OnLostFocus()
        {
            keyboardPlayback = false;
            if (scrubbing) SetScrubbing(false);
            if (this) EditorApplication.delayCall += ClearSelectionAfterFocusChange;
        }

        void ClearSelectionAfterFocusChange()
        {
            if (!this || !focusedWindow || focusedWindow == this) return;

            ClearSelection();
        }

        void ClearSelection()
        {
            selection.Clear();
            selectionAnchor = graphState.Selected = -1;
            Repaint();
        }

        void SetScrubbing(bool active)
        {
            scrubbing = active;
            if (active) keyboardPlayback = true;
            if (owner) owner.SetPreviewScrubbing(active);
        }

        bool SessionChanged => owner && (owner.TargetClip != clip || owner.S != save);

        void OnInspectorUpdate()
        {
            if (apply == null || (playback && !owner) || SessionChanged) Close();
        }

        void Update()
        {
            if (!playback || !owner) return;
            if (owner.GetCurvePlaybackProgress(source).Equals(drawnProgress)) return;

            double now = EditorApplication.timeSinceStartup;
            if (now < nextPlaybackRepaint) return;

            nextPlaybackRepaint = now + 1.0 / 60.0;
            Repaint();
        }

        enum DragMode { None, Select, Move, Scale }

        readonly System.Collections.Generic.HashSet<int> selection = new System.Collections.Generic.HashSet<int>();
        readonly System.Collections.Generic.HashSet<int> previousSelection = new System.Collections.Generic.HashSet<int>();

        int selectionAnchor = -1;
        DragMode dragMode;

        Vector2 dragStart;
        Vector2 dragPoint;
        Vector2 scaleSide;

        Rect originalBounds;
        Keyframe[] originalKeys;

        Rect SelectionBounds()
        {
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

            foreach (int i in selection)
            {
                Vector2 point = new Vector2(curve[i].time, curve[i].value);

                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static Rect PixelBounds(Vector2 a, Vector2 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

        Vector2 Pixel(Vector2 value, Rect plot) => new Vector2(plot.x + (value.x - view.x) * plot.width / view.width, plot.yMax - (value.y - view.y) * plot.height / view.height);

        static void Outline(Rect r, Color color)
        {
            EditorGUI.DrawRect(new Rect(r.x, r.y, r.width, 1f), color);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), color);
            EditorGUI.DrawRect(new Rect(r.x, r.y, 1f, r.height), color);
            EditorGUI.DrawRect(new Rect(r.xMax - 1f, r.y, 1f, r.height), color);
        }

        Vector2 SelectionHandles(Rect plot, Vector2 mouse, bool draw)
        {
            if (selection.Count < 2) return Vector2.zero;

            Rect data = SelectionBounds();
            Rect box = PixelBounds(Pixel(data.min, plot), Pixel(data.max, plot));
            box.xMin -= 5f;
            box.xMax += 5f;
            box.yMin -= 5f;
            box.yMax += 5f;

            Color color = new Color(1f, 0.75f, 0.2f);

            if (draw)
            {
                EditorGUI.DrawRect(box, new Color(color.r, color.g, color.b, 0.05f));
                Outline(box, new Color(color.r, color.g, color.b, 0.55f));
            }

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    if (x != 0 && data.width == 0f) continue;
                    if (y != 0 && data.height == 0f) continue;

                    Vector2 center = new Vector2(box.center.x + x * box.width * 0.5f, box.center.y - y * box.height * 0.5f);
                    Rect handle = new Rect(center.x - 3f, center.y - 3f, 6f, 6f);

                    if (draw) 
                        EditorGUI.DrawRect(handle, color);
                    else 
                        if (handle.Contains(mouse)) 
                            return new Vector2(x, y);
                }
            }

            return Vector2.zero;
        }

        void DrawSelection(Rect graph, Rect plot)
        {
            if (Event.current.type != EventType.Repaint) return;

            GUI.BeginClip(graph);
            plot.position -= graph.position;

            if (selection.Count > 1)
            {
                SelectionHandles(plot, Vector2.zero, true);

                foreach (int i in selection)
                {
                    Vector2 point = Pixel(new Vector2(curve[i].time, curve[i].value), plot);
                    EditorGUI.DrawRect(new Rect(point.x - 3f, point.y - 3f, 6f, 6f), new Color(1f, 0.75f, 0.2f));
                }
            }

            if (dragMode == DragMode.Select)
            {
                Rect box = PixelBounds(dragStart - graph.position, dragPoint - graph.position);
                EditorGUI.DrawRect(box, new Color(0.3f, 0.6f, 1f, 0.05f));
                Outline(box, new Color(0.4f, 0.7f, 1f, 0.55f));
            }

            GUI.EndClip();
        }

        void SelectPrimary()
        {
            if (selection.Contains(graphState.Selected)) return;

            graphState.Selected = -1;

            foreach (int index in selection)
            {
                graphState.Selected = index;
                break;
            }
        }

        void ApplyKeyRemoval()
        {
            ClearSelection();
            apply(curve);
        }

        void HandleSelection(Rect graph, Rect plot, float snap)
        {
            Event evt = Event.current;

            int id = GUIUtility.GetControlID(FocusType.Keyboard);
            selection.RemoveWhere(i => i >= curve.length);

            if (dragMode != DragMode.None && GUIUtility.hotControl != id) dragMode = DragMode.None;

            bool graphShortcut = focusedWindow == this && !EditorGUIUtility.editingTextField && GUIUtility.hotControl == 0 && evt.type == EventType.KeyDown;

            if (graphShortcut && (evt.keyCode == KeyCode.Delete || evt.keyCode == KeyCode.Backspace))
            {
                var indices = new int[selection.Count];
                selection.CopyTo(indices);
                ADInlineCurveEditor.RemoveKeys(curve, indices, ApplyKeyRemoval);
                evt.Use();

                return;
            }

            if (graphShortcut && evt.keyCode == KeyCode.A && (evt.control || evt.command))
            {
                for (int i = 0; i < curve.length; i++) selection.Add(i);

                SelectPrimary();
                GUIUtility.keyboardControl = id;
                keyboardPlayback = false;
                evt.Use();

                return;
            }

            if (evt.type == EventType.MouseDown && evt.button == 0 && !evt.alt && graph.Contains(evt.mousePosition))
            {
                scaleSide = SelectionHandles(plot, evt.mousePosition, false);

                int hit = ADInlineCurveEditor.FindKey(curve, plot, view, evt.mousePosition);

                bool additive = evt.shift || evt.control || evt.command;

                if (hit >= 0 && additive)
                {
                    if (evt.shift)
                    {
                        if (selectionAnchor < 0 || selectionAnchor >= curve.length) selectionAnchor = graphState.Selected >= 0 ? graphState.Selected : hit;
                        if (!evt.control && !evt.command) selection.Clear();
                        for (int i = Mathf.Min(hit, selectionAnchor); i <= Mathf.Max(hit, selectionAnchor); i++) selection.Add(i);
                        graphState.Selected = hit;
                    }
                    else
                    {
                        if (!selection.Remove(hit))
                        {
                            selection.Add(hit);
                            graphState.Selected = hit;
                        }

                        SelectPrimary();
                        selectionAnchor = graphState.Selected;
                    }

                    GUI.FocusControl(null);
                    GUIUtility.keyboardControl = id;
                    evt.Use();

                    return;
                }

                if (hit >= 0) selectionAnchor = hit;

                bool group = selection.Count > 1 && (selection.Contains(hit) || (hit < 0 && SelectionBounds().Contains(new Vector2(view.x + (evt.mousePosition.x - plot.x) * view.width / plot.width, view.yMax - (evt.mousePosition.y - plot.y) * view.height / plot.height))));
                
                if (scaleSide != Vector2.zero) dragMode = DragMode.Scale;
                else if (group) dragMode = DragMode.Move;
                else if (hit < 0 && evt.clickCount == 1 && !ADInlineCurveEditor.HitsTangent(curve, graphState.Selected, plot, view, evt.mousePosition)) dragMode = DragMode.Select;
                else
                {
                    selection.Clear();
                    if (hit >= 0) selection.Add(hit);
                    return;
                }

                GUI.FocusControl(null);
                EditorGUIUtility.editingTextField = false;
                GUIUtility.hotControl = GUIUtility.keyboardControl = id;

                dragStart = dragPoint = evt.mousePosition;
                previousSelection.Clear();
                previousSelection.UnionWith(selection);

                if (dragMode == DragMode.Select)
                {
                    if (!additive) selection.Clear();
                    SelectPrimary();
                }
                else
                {
                    originalBounds = SelectionBounds();
                    originalKeys = curve.keys;
                }

                evt.Use();
            }
            else if (GUIUtility.hotControl == id && evt.type == EventType.MouseDrag)
            {
                dragPoint = evt.mousePosition;

                if (dragMode == DragMode.Select)
                {
                    Rect box = PixelBounds(dragStart, dragPoint);
                    selection.Clear();
                    if (evt.shift || evt.control || evt.command) selection.UnionWith(previousSelection);
                    for (int i = 0; i < curve.length; i++)
                    {
                        if (box.Contains(Pixel(new Vector2(curve[i].time, curve[i].value), plot))) selection.Add(i);
                    }
                    SelectPrimary();
                    selectionAnchor = graphState.Selected;
                }
                else
                {
                    Vector2 delta = dragPoint - dragStart;
                    TransformSelection(new Vector2(delta.x * view.width / plot.width, -delta.y * view.height / plot.height), snap);
                }

                evt.Use();
            }
            else if (GUIUtility.hotControl == id && (evt.type == EventType.MouseUp || (evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape)))
            {
                if (evt.type == EventType.KeyDown)
                {
                    if (dragMode == DragMode.Select)
                    {
                        selection.Clear();
                        selection.UnionWith(previousSelection);
                        SelectPrimary();
                    }
                    else if (originalKeys != null)
                    {
                        curve.keys = originalKeys;
                        apply(curve);
                    }
                }

                dragMode = DragMode.None;
                originalKeys = null;
                GUIUtility.hotControl = 0;
                evt.Use();
            }
        }

        void TransformSelection(Vector2 delta, float snap)
        {
            if (originalKeys == null) return;

            Vector2 scale = Vector2.one;
            Vector2 pivot = new Vector2(scaleSide.x > 0f ? originalBounds.xMin : originalBounds.xMax, scaleSide.y > 0f ? originalBounds.yMin : originalBounds.yMax);

            if (snap > 0f) delta.x = Mathf.Round(delta.x / snap) * snap;

            if (dragMode == DragMode.Scale)
            {
                if (scaleSide.x != 0f) scale.x = Mathf.Max(0.0001f, 1f + scaleSide.x * delta.x / originalBounds.width);
                if (scaleSide.y != 0f) scale.y = 1f + scaleSide.y * delta.y / originalBounds.height;
                delta = Vector2.zero;
            }

            // Limit the whole gesture together so keys keep their ordering at unselected neighbours
            Vector2 fraction = Vector2.one;
            foreach (int i in selection)
            {
                Keyframe key = originalKeys[i];
                float dx = delta.x + (key.time - pivot.x) * (scale.x - 1f);
                float low = bounds.xMin;
                float high = bounds.xMax;
                if (i > 0 && !selection.Contains(i - 1)) low = originalKeys[i - 1].time + 0.00001f;
                if (i + 1 < originalKeys.Length && !selection.Contains(i + 1)) high = originalKeys[i + 1].time - 0.00001f;
                if (dx > 0f) fraction.x = Mathf.Min(fraction.x, (high - key.time) / dx);
                if (dx < 0f) fraction.x = Mathf.Min(fraction.x, (low - key.time) / dx);

                float dy = delta.y + (key.value - pivot.y) * (scale.y - 1f);
                if (!unboundedY && dy > 0f) fraction.y = Mathf.Min(fraction.y, (bounds.yMax - key.value) / dy);
                if (!unboundedY && dy < 0f) fraction.y = Mathf.Min(fraction.y, (bounds.yMin - key.value) / dy);
            }

            fraction = new Vector2(Mathf.Clamp01(fraction.x), Mathf.Clamp01(fraction.y));
            delta = Vector2.Scale(delta, fraction);
            scale = Vector2.one + Vector2.Scale(scale - Vector2.one, fraction);

            Keyframe[] result = (Keyframe[])originalKeys.Clone();

            foreach (int i in selection)
            {
                Keyframe key = result[i];
                key.time += delta.x + (key.time - pivot.x) * (scale.x - 1f);
                key.value += delta.y + (key.value - pivot.y) * (scale.y - 1f);

                if (!float.IsInfinity(key.inTangent)) key.inTangent *= scale.y / scale.x;
                if (!float.IsInfinity(key.outTangent)) key.outTangent *= scale.y / scale.x;
                result[i] = key;
            }

            curve.keys = result;
            ADInlineCurveEditor.RefreshTangents(curve);
            apply(curve);
        }

        void DrawWrapButton(Rect rect, bool before)
        {
            WrapMode mode = before ? curve.preWrapMode : curve.postWrapMode;

            string label = mode == WrapMode.Loop ? "Loop" : mode == WrapMode.PingPong ? "Ping Pong" : "Clamp";
            string tip = before ? "Curve behaviour before the first key" : "Curve behaviour after the last key";
            var content = new GUIContent(EditorGUIUtility.IconContent("AnimationWrapModeMenu").image, tip + ": " + label);

            if (!GUI.Button(rect, content, EditorStyles.label)) return;

            GenericMenu menu = new GenericMenu();

            ADInlineCurveEditor.AddWrapOptions(menu, curve, before, !before, edited =>
            {
                curve.preWrapMode = edited.preWrapMode;
                curve.postWrapMode = edited.postWrapMode;
                apply(curve);
                Repaint();
            });

            menu.ShowAsContext();
        }

        void OnGUI()
        {
            if (apply == null || SessionChanged) return;

            if (standard)
            {
                Rect field = EditorGUILayout.GetControlRect(false, 60f);
                EditorGUI.BeginChangeCheck();
                AnimationCurve edited = EditorGUI.CurveField(field, curve, Color.cyan, bounds);

                if (EditorGUI.EndChangeCheck())
                {
                    ADInlineCurveEditor.SetAddedKeyInterpolation(curve, edited, interpolation);
                    curve = edited;
                    apply(curve);
                }

                if (openStandard && Event.current.type == EventType.Repaint)
                {
                    openStandard = false;
                    EditorApplication.delayCall += () =>
                    {
                        if (this) SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = field.center, clickCount = 1 });
                    };
                }

                return;
            }

            Event evt = Event.current;
            if (evt.type == EventType.MouseDown || (evt.type == EventType.KeyDown && (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Tab))) keyboardPlayback = false;
            if (playback && keyboardPlayback && owner) owner.HandlePlaybackShortcuts(this);

            float progress = playback && owner ? owner.GetCurvePlaybackProgress(source) : float.NaN;
            if (evt.type == EventType.Repaint) drawnProgress = progress;

            float keyTime = Mathf.Clamp(progress, bounds.xMin, bounds.xMax);
            bool previouslyEnabled = GUI.enabled;

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = previouslyEnabled && playback && !float.IsNaN(keyTime) && ADInlineCurveEditor.CanAddKey(curve, keyTime, bounds.width);
            GUIContent addKey = new GUIContent(EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add keyframe at playback time");

            Vector2 previousIconSize = EditorGUIUtility.GetIconSize();

            EditorGUIUtility.SetIconSize(new Vector2(16f, 16f));

            bool add = GUILayout.Button(addKey, "AnimClipToolbarButton", GUILayout.Width(20f), GUILayout.Height(20f));
            EditorGUIUtility.SetIconSize(previousIconSize);
            GUI.enabled = previouslyEnabled;

            if (add)
            {
                selection.Clear();
                graphState.Selected = ADInlineCurveEditor.AddPlaybackKey(curve, keyTime, interpolation);
                if (graphState.Selected >= 0) apply(curve);
            }

            int index = graphState.Selected;
            bool selected = index >= 0 && index < curve.length;
            Keyframe key = selected ? curve[index] : default;
            float previousWidth = EditorGUIUtility.labelWidth;
            GUI.enabled = previouslyEnabled && selected;
            EditorGUIUtility.labelWidth = 40f;

            EditorGUI.BeginChangeCheck();
            float time = EditorGUILayout.FloatField("Time", key.time);
            GUILayout.Space(6f);
            float value = EditorGUILayout.FloatField("Value", key.value);
            bool editedKey = EditorGUI.EndChangeCheck();
            GUILayout.Space(4f);
            bool auto = GUILayout.Button(new GUIContent("A", "Switch selected keys to Auto tangent mode"), EditorStyles.miniButtonLeft, GUILayout.Width(21f));
            bool linear = GUILayout.Button(new GUIContent("L", "Set both tangents of the selected keys to Linear"), EditorStyles.miniButtonMid, GUILayout.Width(21f));
            bool free = GUILayout.Button(new GUIContent("F", "Set both tangents of the selected keys to Free"), EditorStyles.miniButtonRight, GUILayout.Width(21f));
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = previousWidth;
            GUI.enabled = previouslyEnabled;

            if (selected && editedKey)
            {
                key.time = ADInlineCurveEditor.ConstrainTime(curve, index, time, bounds);
                key.value = unboundedY ? value : Mathf.Clamp(value, bounds.yMin, bounds.yMax);
                graphState.Selected = curve.MoveKey(index, key);
                ADInlineCurveEditor.RefreshTangents(curve);
                apply(curve);
            }

            if (selected && (auto || linear || free))
            {
                var mode = auto ? AnimationUtility.TangentMode.Auto : linear ? AnimationUtility.TangentMode.Linear : AnimationUtility.TangentMode.Free;

                if (selection.Count > 1)
                {
                    foreach (int i in selection) ADInlineCurveEditor.SetTangentMode(curve, i, mode, WeightedMode.Both, !auto);
                }
                else
                {
                    ADInlineCurveEditor.SetTangentMode(curve, index, mode, WeightedMode.Both, !auto);
                }
                apply(curve);
            }

            GUILayout.Space(4f);
            Rect graph = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Rect extent = bounds;

            if (unboundedY)
            {
                extent.yMin = Mathf.Min(bounds.yMin, view.yMin);
                extent.yMax = Mathf.Max(bounds.yMax, view.yMax);
            }

            bool horizontal = view.width < extent.width;
            bool vertical = view.height < extent.height;
            if (horizontal) graph.height -= 16f;
            graph.xMax -= 18f;

            Rect xScrollbar = new Rect(graph.x + 32f, graph.yMax, Mathf.Max(1f, graph.width - 32f), 16f);
            Rect yScrollbar = new Rect(graph.xMax, graph.y, 16f, Mathf.Max(1f, graph.height - 20f));
            graph.xMin += 32f;
            graph.yMax -= 20f;

            if (horizontal) view.x = GUI.HorizontalScrollbar(xScrollbar, view.x, view.width, extent.xMin, extent.xMax);
            if (vertical) view.y = -GUI.VerticalScrollbar(yScrollbar, -view.yMax, view.height, -extent.yMax, -extent.yMin) - view.height;

            Rect plot = ADInlineCurveEditor.GetPlot(graph, 7f);
            DrawWrapButton(new Rect(graph.xMin - 22f, plot.yMax + 8f, 20f, 18f), true);
            DrawWrapButton(new Rect(graph.xMax, plot.yMax + 8f, 18f, 18f), false);

            int panControl = GUIUtility.GetControlID(FocusType.Passive);

            if (evt.type == EventType.MouseDown && evt.button == 2 && plot.Contains(evt.mousePosition))
            {
                GUIUtility.hotControl = panControl;
                evt.Use();
            }
            else if (GUIUtility.hotControl == panControl && evt.type == EventType.MouseDrag)
            {
                view.x = Mathf.Clamp(view.x - evt.delta.x * view.width / plot.width, bounds.xMin, bounds.xMax - view.width);
                view.y += evt.delta.y * view.height / plot.height;
                if (!unboundedY) view.y = Mathf.Clamp(view.y, bounds.yMin, bounds.yMax - view.height);

                evt.Use();
            }
            else if (GUIUtility.hotControl == panControl && evt.type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                evt.Use();
            }

            if (evt.type == EventType.ScrollWheel && GUIUtility.hotControl == 0 && plot.Contains(evt.mousePosition))
            {
                float oldScale = view.height / bounds.height;
                float scale = Mathf.Clamp(oldScale * Mathf.Pow(1.12f, evt.delta.y), 1f / 256f, unboundedY ? 8f : 1f);
                Vector2 anchor = new Vector2(Mathf.InverseLerp(plot.xMin, plot.xMax, evt.mousePosition.x), Mathf.InverseLerp(plot.yMax, plot.yMin, evt.mousePosition.y));
                Vector2 size = new Vector2(Mathf.Min(1f, scale) * bounds.width, scale * bounds.height);
                Vector2 origin = view.min + Vector2.Scale(view.size - size, anchor);
                origin.x = Mathf.Clamp(origin.x, bounds.xMin, bounds.xMax - size.x);
                if (!unboundedY) origin.y = Mathf.Clamp(origin.y, bounds.yMin, bounds.yMax - size.y);
                view = new Rect(origin, size);
                evt.Use();
            }

            if (evt.type == EventType.ContextClick && graph.Contains(evt.mousePosition))
            {
                GenericMenu menu = new GenericMenu();

                menu.AddItem(new GUIContent("Open Standard Unity Curve Editor"), false, () =>
                {
                    Open(owner, source, bounds, edited =>
                    {
                        if (!this || SessionChanged) return;

                        curve.keys = edited.keys;
                        curve.preWrapMode = edited.preWrapMode;
                        curve.postWrapMode = edited.postWrapMode;
                        apply(curve);
                        Repaint();
                    }, false, interpolation, standard: true, fieldOwner: fieldOwner, fieldFrame: fieldFrame);
                });

                int hit = ADInlineCurveEditor.FindKey(curve, plot, view, evt.mousePosition);

                if (hit >= 0 && !selection.Contains(hit))
                {
                    selection.Clear();
                    selection.Add(hit);
                    selectionAnchor = hit;
                }

                if (hit >= 0 || selection.Count > 1)
                {
                    if (hit >= 0) graphState.Selected = hit;
                    var indices = new int[selection.Count];
                    selection.CopyTo(indices);
                    ADInlineCurveEditor.AddRemoveKey(menu, curve, indices, ApplyKeyRemoval);

                    ADInlineCurveEditor.AddTangentMenu(menu, curve, hit, () =>
                    {
                        apply(curve);
                        Repaint();
                    }, selection);
                }

                menu.ShowAsContext();
                evt.Use();
            }

            ADInlineCurveEditor.DrawScale(plot, view, true, false);
            ADInlineCurveEditor.DrawScale(plot, view, false, false);

            float snap = playback && owner ? owner.GetNormalizedCurveSnap() : 0f;
            float interval = snap > 0f ? 1f / snap : 0f;
            if (evt.type == EventType.MouseDown && evt.button == 0 && !plot.Contains(evt.mousePosition) && GUIUtility.hotControl == 0 && !EditorGUIUtility.editingTextField) ClearSelection();

            HandleSelection(graph, plot, interval);
            int previousCount = curve.length;

            if (ADInlineCurveEditor.Draw(graph, curve, view, progress, interval, onScrub: playback && owner ? (Action<float>)owner.PreviewAnimationProgress : null, newKeyInterpolation: interpolation, onScrubStateChanged: SetScrubbing, playbackOwner: playback ? owner : null, popup: true, snapOrigin: bounds.xMin, playbackSource: source, windowState: graphState))
            {
                if (curve.length != previousCount) selection.Clear();
                apply(curve);
            }

            if (selection.Count <= 1 && dragMode == DragMode.None)
            {
                selection.Clear();
                if (graphState.Selected >= 0) selection.Add(graphState.Selected);
            }

            DrawSelection(graph, plot);

            if (playback && plot.width >= 170f && plot.height >= 40f)
            {
                Rect hint = new Rect(plot.x, plot.y + 2f, plot.width, 16f);
                GUI.Label(hint, new GUIContent("Alt + drag to scrub", "After scrubbing, use Space to play or pause and the arrow keys to step one frame."), EditorStyles.centeredGreyMiniLabel);
            }
        }
    }
}
