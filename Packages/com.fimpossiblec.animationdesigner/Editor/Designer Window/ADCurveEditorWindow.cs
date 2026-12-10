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

        enum EAutoCloseMode { WhenCurveHidden, None, OnUnfocused }

        const string AutoClosePref = "FimpossibleC.AnimationDesigner.CurveWindow.AutoCloseMode";
        static EAutoCloseMode AutoCloseMode => (EAutoCloseMode)EditorPrefs.GetInt(AutoClosePref, (int)EAutoCloseMode.WhenCurveHidden);

        AnimationDesignerWindow.ECategory visibleCategory;
        bool closeOnBookmarkChange;

        object fieldOwner;
        int fieldFrame;

        AnimationCurve source;
        AnimationCurve curve;
        Action<AnimationCurve> apply;
        AnimationUtility.TangentMode? interpolation;

        enum ERangeEndpoint { None, Minimum, Maximum }

        ERangeEndpoint editingEndpoint;
        string endpointText;

        AnimationDesignerSave.CurveSlot rangeSlot;
        string curvePath;
        Func<AnimationCurve> readCurve;
        int dragUndoGroup = -1;
        Rect bounds;
        Rect view;

        float drawnProgress = float.NaN;
        double nextPlaybackRepaint;
        bool draggingOffset;

        bool playback;
        bool keyboardPlayback;
        bool scrubbing;
        bool standard;
        bool dockable;
        bool openStandard;
        bool unboundedY;

        readonly ADInlineCurveEditor.State graphState = new ADInlineCurveEditor.State();

        internal static void Open(AnimationDesignerWindow owner, AnimationCurve source, Rect range, Action<AnimationCurve> apply, bool enablePlayback = true, AnimationUtility.TangentMode? interpolation = null, int keyIndex = -1, bool unboundedY = false, bool standard = false, object fieldOwner = null, int fieldFrame = -1, bool dockable = false, string curveName = null, Func<AnimationCurve> readCurve = null)
        {
            if (source == null || apply == null) return;

            string title = standard ? "Unity Curve" : curveName?.Trim().TrimEnd(':').TrimEnd();

            string displayTitle = string.IsNullOrEmpty(title) ? "Curve" : title;
            Rect previousPosition = default;
            ADCurveEditorWindow utility = null;
            ADCurveEditorWindow matching = null;

            foreach (var existing in Resources.FindObjectsOfTypeAll<ADCurveEditorWindow>())
            {
                if (existing.owner != owner || existing.standard != standard || existing.SessionChanged || existing.apply == null) continue;

                bool sameField = fieldOwner != null && ReferenceEquals(existing.fieldOwner, fieldOwner) && existing.fieldFrame == fieldFrame;

                if (!sameField && !ReferenceEquals(existing.source, source))
                {
                    if (standard || dockable || existing.dockable) continue;
                    if (existing.titleContent.text != displayTitle) continue;

                    previousPosition = existing.position;
                    existing.Close();

                    continue;
                }

                if (dockable && !existing.dockable)
                {
                    utility = existing;
                    break;
                }

                matching = existing;
            }

            if (matching)
            {
                if (keyIndex >= 0) matching.graphState.Selected = keyIndex;

                matching.apply = apply;
                matching.readCurve = readCurve;
                matching.interpolation = interpolation;
                matching.openStandard = standard;
                if (!string.IsNullOrEmpty(title) && matching.titleContent.text != title) matching.titleContent = new GUIContent(title, ADGUIResources.Tex_Curve);

                matching.Focus();
                matching.Repaint();

                return;
            }

            var window = CreateInstance<ADCurveEditorWindow>();
            window.dockable = dockable;
            window.fieldOwner = fieldOwner;
            window.fieldFrame = fieldFrame;
            window.owner = owner;
            if (owner && !standard && !dockable)
            {
                window.visibleCategory = owner.Category;
                owner.CurveFieldDrawn += window.OnCurveFieldDrawn;
                owner.BookmarkRepainted += window.OnBookmarkRepainted;
            }

            window.clip = owner ? owner.TargetClip : null;
            window.save = owner ? owner.S : null;
            window.readCurve = readCurve;
            if (window.save && !standard && readCurve == null)
                window.rangeSlot = window.save.FindCurveSlot(source, out window.curvePath);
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

        internal static void AddDockableOption(GenericMenu menu, AnimationDesignerWindow owner, AnimationCurve source, Rect range, Action<AnimationCurve> apply, bool enablePlayback = true, AnimationUtility.TangentMode? interpolation = null, bool unboundedY = false, object fieldOwner = null, int fieldFrame = -1, string curveName = null, Func<AnimationCurve> readCurve = null)
        {
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Open Dockable AD Curve Window"), false, () => Open(owner, source, range, apply, enablePlayback, interpolation, unboundedY: unboundedY, fieldOwner: fieldOwner, fieldFrame: fieldFrame, dockable: true, curveName: curveName, readCurve: readCurve));
        }

        internal static ADClipSettings_CustomModules.CustomModuleSet ResolveCurveModule(AnimationDesignerWindow window, ADClipSettings_CustomModules.CustomModuleSet previous)
        {
            var setups = window.S.CustomModuleSetupsForClips;
            int index = AnimationDesignerSave.FindSetupIndexForClip(setups, window.TargetClip, window.SelectedSetupHash);

            if (index < 0) return null;

            var modules = setups[index].CustomModules;
            if (modules.Contains(previous)) return previous;
            if (previous.Index < 0 || previous.Index >= modules.Count) return null;

            var current = modules[previous.Index];

            return current.ModuleReference == previous.ModuleReference ? current : null;
        }

        void OnEnable() => Undo.undoRedoPerformed += RefreshAfterUndo;

        void EndCurveDrag()
        {
            if (dragUndoGroup < 0) return;

            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(dragUndoGroup);
            dragUndoGroup = -1;
        }

        void RefreshAfterUndo()
        {
            if (standard || SessionChanged || apply == null)
            {
                Close();
                return;
            }

            dragUndoGroup = -1;
            dragMode = DragMode.None;
            originalKeys = null;
            graphState.OriginalKeys = null;
            graphState.TangentSide = 0;

            if (curvePath != null && save) rangeSlot = save.RestoreCurveSlot(curvePath);

            AnimationCurve restored = readCurve != null ? readCurve() : rangeSlot?.Curve;
            if (restored == null && (curvePath != null || readCurve != null))
            {
                Close();
                return;
            }

            AnimationCurve previous = curve;
            source = restored ?? source;
            curve = AnimationDesignerWindow.CopyCurve(source);
            graphState.Curve = curve;

            int RestoredIndex(int index)
            {
                if (index < 0 || index >= previous.length) return -1;
                if (previous.length == curve.length) return index;

                float time = previous[index].time;
                for (int i = 0; i < curve.length; i++) if (curve[i].time == time) return i;

                return -1;
            }

            previousSelection.Clear();
            previousSelection.UnionWith(selection);
            selection.Clear();

            foreach (int index in previousSelection)
            {
                int restoredIndex = RestoredIndex(index);
                if (restoredIndex >= 0) selection.Add(restoredIndex);
            }

            graphState.Selected = RestoredIndex(graphState.Selected);
            if (graphState.Selected >= 0) selection.Add(graphState.Selected);
            SelectPrimary();

            selectionAnchor = RestoredIndex(selectionAnchor);
            if (selectionAnchor < 0) selectionAnchor = graphState.Selected;

            Repaint();
            if (owner) owner.Repaint();
        }

        void ApplyCurveEdit()
        {
            if (!save || standard)
            {
                apply(curve);
                return;
            }

            bool dragging = Event.current != null && Event.current.rawType == EventType.MouseDrag;
            if (dragUndoGroup < 0)
            {
                if (dragging) dragUndoGroup = Undo.GetCurrentGroup();
                Undo.RegisterCompleteObjectUndo(save, "Edit Animation Curve");
            }

            AnimationCurve stored = rangeSlot?.Curve;
            if (stored == null)
            {
                apply(curve);
                return;
            }

            stored.keys = curve.keys;
            stored.preWrapMode = curve.preWrapMode;
            stored.postWrapMode = curve.postWrapMode;
            EditorUtility.SetDirty(save);

            if (fieldOwner != null && owner) owner.ScrubKeyframe(owner.CurrentKeyframeIndex);
            if (owner) owner.Repaint();
        }

        void OnDisable()
        {
            EndCurveDrag();
            Undo.undoRedoPerformed -= RefreshAfterUndo;
            EditorApplication.delayCall -= ClearSelectionAfterFocusChange;
            if (scrubbing) SetScrubbing(false);

            if (owner)
            {
                owner.CurveFieldDrawn -= OnCurveFieldDrawn;
                owner.BookmarkRepainted -= OnBookmarkRepainted;
            }
        }

        void OnLostFocus()
        {
            EndCurveDrag();
            keyboardPlayback = false;
            draggingOffset = false;
            if (scrubbing) SetScrubbing(false);
            EditorApplication.delayCall -= ClearSelectionAfterFocusChange;
            if (this) EditorApplication.delayCall += ClearSelectionAfterFocusChange;
        }

        void ClearSelectionAfterFocusChange()
        {
            if (!this || focusedWindow == this) return;

            if (!standard && AutoCloseMode == EAutoCloseMode.OnUnfocused)
            {
                Close();
                return;
            }

            if (!focusedWindow) return;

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

        void OnCurveFieldDrawn(AnimationCurve drawn)
        {
            if (ReferenceEquals(source, drawn)) visibleCategory = owner.Category;
        }

        void OnBookmarkRepainted()
        {
            closeOnBookmarkChange = visibleCategory != owner.Category;
            if (!closeOnBookmarkChange || AutoCloseMode != EAutoCloseMode.WhenCurveHidden) visibleCategory = owner.Category;
        }

        void OnInspectorUpdate()
        {
            if (apply == null || (playback && !owner) || SessionChanged || (closeOnBookmarkChange && AutoCloseMode == EAutoCloseMode.WhenCurveHidden)) Close();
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

        ADInlineCurveEditor.EDragAxis moveAxis;
        Vector2 lastMoveDelta;
        Vector2 moveSnapAnchor;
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
            ApplyCurveEdit();
        }

        void HandleSelection(Rect graph, Rect plot, float snap, int hit)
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

            if (evt.type == EventType.MouseDown && evt.button == 0 && (hit >= 0 || (!evt.alt && graph.Contains(evt.mousePosition))))
            {
                scaleSide = SelectionHandles(plot, evt.mousePosition, false);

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

                    if (!evt.shift || evt.control || evt.command)
                    {
                        GUI.FocusControl(null);
                        GUIUtility.keyboardControl = id;
                        evt.Use();
                        return;
                    }
                }

                if (hit >= 0 && !evt.shift) selectionAnchor = hit;

                bool group = selection.Count > 1 && (selection.Contains(hit) || (hit < 0 && SelectionBounds().Contains(new Vector2(view.x + (evt.mousePosition.x - plot.x) * view.width / plot.width, view.yMax - (evt.mousePosition.y - plot.y) * view.height / plot.height))));
                
                if (hit >= 0 && evt.shift) dragMode = DragMode.Move;
                else if (scaleSide != Vector2.zero) dragMode = DragMode.Scale;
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
                moveAxis = ADInlineCurveEditor.EDragAxis.Free;
                lastMoveDelta = Vector2.zero;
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
                    moveSnapAnchor = hit >= 0 ? new Vector2(originalKeys[hit].time, originalKeys[hit].value) : originalBounds.min;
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
                    if (dragMode == DragMode.Move) moveAxis = ADInlineCurveEditor.GetDragAxis(moveAxis, delta, evt.shift);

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
                        ApplyCurveEdit();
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

            if (Event.current.alt && dragMode == DragMode.Move) delta = ADInlineCurveEditor.SnapKeyToGrid(moveSnapAnchor + delta) - moveSnapAnchor;
            else if (snap > 0f) delta.x = Mathf.Round(delta.x / snap) * snap;

            if (moveAxis == ADInlineCurveEditor.EDragAxis.Horizontal) delta.y = lastMoveDelta.y;
            if (moveAxis == ADInlineCurveEditor.EDragAxis.Vertical) delta.x = lastMoveDelta.x;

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
            lastMoveDelta = delta;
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
            ApplyCurveEdit();
        }

        static void AddAutoCloseOption(GenericMenu menu, string label, EAutoCloseMode mode)
        {
            menu.AddItem(new GUIContent("Auto-Close/" + label), AutoCloseMode == mode, () => EditorPrefs.SetInt(AutoClosePref, (int)mode));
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
                ApplyCurveEdit();
                Repaint();
            });

            menu.ShowAsContext();
        }

        void SetTimeOffset(string path, float seconds, bool? looped, float start, float end)
        {
            if (!this || !owner || !save || SessionChanged) return;

            Undo.RecordObject(save, "Offset Curve Time");

            if (looped.HasValue) save.SetCurveTimeOffset(path, seconds, looped.Value, start, end);
            else save.ForgetCurveTimeOffset(source);

            save._SetDirty();
            Repaint();
        }

        void AddTimeOffsetMenu(GenericMenu menu)
        {
            if (!owner || !save || fieldOwner != null) return;

            string path = save.FindCurveTimePath(source);

            if (path == null) return;

            ADCurveTime.Offset offset = save.GetCurveTimeOffset(path);
            float seconds = offset == null ? 0f : offset.Seconds;
            float start = offset == null ? bounds.xMin : offset.Start;
            float end = offset == null ? bounds.xMax : offset.End;

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Curve Time Offset/Off"), offset == null, () => SetTimeOffset(path, 0f, null, start, end));
            menu.AddItem(new GUIContent("Curve Time Offset/Offset"), offset != null && !offset.Looped, () => SetTimeOffset(path, seconds, false, start, end));
            menu.AddItem(new GUIContent("Curve Time Offset/Looped Offset"), offset != null && offset.Looped, () => SetTimeOffset(path, seconds, true, start, end));
        }

        void DrawRangeEndpoint(Rect plot, bool upper)
        {
            float value = upper ? view.yMax : view.yMin;
            Rect label = new Rect(plot.xMin - 38f, (upper ? plot.yMin : plot.yMax) - 8f, 36f, 16f);
            Rect activation = label;
            activation.xMin += 8f;
            activation.xMax -= 8f;
            ERangeEndpoint endpoint = upper ? ERangeEndpoint.Maximum : ERangeEndpoint.Minimum;
            Event evt = Event.current;

            bool editable = upper ? value > 0f && Mathf.Approximately(value, bounds.yMax) : Mathf.Approximately(value, bounds.yMin) && ADInlineCurveEditor.SupportsNegativeRange(source, bounds);
            if (editingEndpoint != endpoint)
            {
                if (!editable || evt.type != EventType.MouseDown || evt.button != 0 || !activation.Contains(evt.mousePosition))
                {
                    GUI.Label(label, value.ToString("G5", System.Globalization.CultureInfo.InvariantCulture), EditorStyles.centeredGreyMiniLabel);
                    return;
                }

                editingEndpoint = endpoint;
                endpointText = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                evt.Use();
            }

            label.xMax = activation.xMax;

            bool enter = evt.type == EventType.KeyDown && (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter);
            bool escape = evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape;
            bool clickedOutside = evt.rawType == EventType.MouseDown && !label.Contains(evt.mousePosition);

            if (enter || escape || clickedOutside)
            {
                if (!escape && float.TryParse(endpointText.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float edited)) SetRangeEndpoint(upper, edited);

                editingEndpoint = ERangeEndpoint.None;
                GUI.FocusControl(null);
                if (enter || escape) evt.Use();

                Repaint();
                return;
            }

            GUI.SetNextControlName("ADCurveRangeEndpoint");
            endpointText = EditorGUI.TextField(label, endpointText);
            if (GUI.GetNameOfFocusedControl() != "ADCurveRangeEndpoint") EditorGUI.FocusTextInControl("ADCurveRangeEndpoint");
        }

        void SetRangeEndpoint(bool upper, float edited)
        {
            if (float.IsNaN(edited) || float.IsInfinity(edited)) return;

            bool negative = ADInlineCurveEditor.SupportsNegativeRange(source, bounds);
            float min = upper ? bounds.yMin : edited;
            float max = upper ? edited : bounds.yMax;

            if (max <= min || float.IsInfinity(max - min)) return;
            if (upper && edited <= 0f) return;
            if (!upper && (!negative || edited > 0f)) return;

            if (upper)
            {
                bounds.yMax = edited;
                view.yMax = edited;
            }
            else
            {
                bounds.yMin = edited;
                view.yMin = edited;
            }

            if (view.height <= 0f)
            {
                view.yMin = min;
                view.yMax = max;
            }

            AnimationCurve target = rangeSlot?.Curve ?? source;
            ADInlineCurveEditor.SetCurveRange(target, min, max, negative, save);
            ADInlineCurveEditor.CopyCurveRange(target, source);
            ADInlineCurveEditor.CopyCurveRange(target, curve);

            if (owner) owner.Repaint();
        }

        bool DrawTangentButton(string label, string modeName, GUIStyle style, AnimationUtility.TangentMode mode, bool selected)
        {
            var content = new GUIContent(label, modeName + ": Click to apply to selected keys. Right-click to apply to all keys and set the default for new keys.");
            Rect rect = GUILayoutUtility.GetRect(content, style, GUILayout.Width(21f));
            Event evt = Event.current;

            if (GUI.enabled && rect.Contains(evt.mousePosition) && evt.type == EventType.MouseDown && evt.button == 1)
            {
                AnimationCurve target = rangeSlot?.Curve ?? source;
                bool negative = ADInlineCurveEditor.SupportsNegativeRange(target, bounds);
                ADInlineCurveEditor.SetCurveRange(target, bounds.yMin, bounds.yMax, negative, save, mode);
                ADInlineCurveEditor.CopyCurveRange(target, source);
                ADInlineCurveEditor.CopyCurveRange(target, curve);

                bool broken = mode == AnimationUtility.TangentMode.Linear || mode == AnimationUtility.TangentMode.Free;
                for (int i = 0; i < curve.length; i++) ADInlineCurveEditor.SetTangentMode(curve, i, mode, WeightedMode.Both, broken);

                ApplyCurveEdit();
                evt.Use();
                Repaint();
            }

            Color previousBackground = GUI.backgroundColor;
            if (ADInlineCurveEditor.GetDefaultTangent(curve) == mode) GUI.backgroundColor = previousBackground * new Color(0.76f, 1f, 0.76f);

            bool clicked = GUI.Button(rect, content, style);
            GUI.backgroundColor = previousBackground;

            return clicked && selected;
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
                    ApplyCurveEdit();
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
            if (evt.rawType == EventType.MouseUp || evt.rawType == EventType.MouseDown) EndCurveDrag();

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
                if (graphState.Selected >= 0) ApplyCurveEdit();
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
            GUI.enabled = previouslyEnabled;
            bool auto = DrawTangentButton("A", "Auto", EditorStyles.miniButtonLeft, AnimationUtility.TangentMode.Auto, selected);
            bool linear = DrawTangentButton("L", "Linear", EditorStyles.miniButtonMid, AnimationUtility.TangentMode.Linear, selected);
            bool free = DrawTangentButton("F", "Free", EditorStyles.miniButtonMid, AnimationUtility.TangentMode.Free, selected);
            bool clamped = DrawTangentButton("C", "Clamped Auto", EditorStyles.miniButtonRight, AnimationUtility.TangentMode.ClampedAuto, selected);
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = previousWidth;
            GUI.enabled = previouslyEnabled;

            if (owner && save && fieldOwner == null)
            {
                ADCurveTime.Offset offset = ADCurveTime.Get(source);

                if (!ReferenceEquals(ADCurveTime.Get(curve), offset)) ADCurveTime.Bind(curve, offset);

                if (offset != null && !string.IsNullOrEmpty(offset.Path))
                {
                    float duration = offset.End - offset.Start;

                    GUILayout.Space(3);
                    EditorGUI.BeginChangeCheck();
                    float seconds = ADFields.Slider("Curve Time Offset", offset.Seconds, -duration, duration);

                    if (EditorGUI.EndChangeCheck())
                    {
                        if (!draggingOffset) Undo.RegisterCompleteObjectUndo(save, "Offset Curve Time");

                        draggingOffset = GUIUtility.hotControl != 0;
                        offset.Seconds = seconds;
                        EditorUtility.SetDirty(save);

                        Repaint();
                    }

                    if (GUIUtility.hotControl == 0) draggingOffset = false;
                }
            }

            if (selected && editedKey)
            {
                key.time = ADInlineCurveEditor.ConstrainTime(curve, index, time, bounds);
                key.value = unboundedY ? value : Mathf.Clamp(value, bounds.yMin, bounds.yMax);
                graphState.Selected = curve.MoveKey(index, key);
                ADInlineCurveEditor.RefreshTangents(curve);
                ApplyCurveEdit();
            }

            if (selected && (auto || linear || free || clamped))
            {
                var mode = AnimationUtility.TangentMode.Free;
                if (auto) mode = AnimationUtility.TangentMode.Auto;
                else if (linear) mode = AnimationUtility.TangentMode.Linear;
                else if (clamped) mode = AnimationUtility.TangentMode.ClampedAuto;

                if (selection.Count > 1)
                {
                    foreach (int i in selection) ADInlineCurveEditor.SetTangentMode(curve, i, mode, WeightedMode.Both, linear || free);
                }
                else
                {
                    ADInlineCurveEditor.SetTangentMode(curve, index, mode, WeightedMode.Both, linear || free);
                }
                ApplyCurveEdit();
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
            bool minimumFirst = editingEndpoint == ERangeEndpoint.Minimum;
            DrawRangeEndpoint(plot, !minimumFirst);
            DrawRangeEndpoint(plot, minimumFirst);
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
                        if (!this)
                        {
                            apply(edited);
                            return;
                        }

                        if (SessionChanged) return;

                        curve.keys = edited.keys;
                        curve.preWrapMode = edited.preWrapMode;
                        curve.postWrapMode = edited.postWrapMode;
                        ApplyCurveEdit();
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
                        ApplyCurveEdit();
                        Repaint();
                    }, selection);
                }

                AddTimeOffsetMenu(menu);
                menu.AddSeparator("");
                AddAutoCloseOption(menu, "No Auto-Close AD Window", EAutoCloseMode.None);
                AddAutoCloseOption(menu, "Auto-Close When Curve Is Hidden", EAutoCloseMode.WhenCurveHidden);
                AddAutoCloseOption(menu, "Auto-Close on Unfocused", EAutoCloseMode.OnUnfocused);

                menu.ShowAsContext();
                evt.Use();
            }

            ADInlineCurveEditor.DrawScale(plot, view, true, false);
            ADInlineCurveEditor.DrawScale(plot, view, false, false, endpointLabels: true);

            float snap = playback && owner ? owner.GetNormalizedCurveSnap() : 0f;
            float interval = snap > 0f ? 1f / snap : 0f;
            int hitKey = evt.type == EventType.MouseDown && evt.button == 0 ? ADInlineCurveEditor.FindKey(curve, plot, view, evt.mousePosition) : -1;

            if (evt.type == EventType.MouseDown && evt.button == 0 && hitKey < 0 && !graph.Contains(evt.mousePosition) && GUIUtility.hotControl == 0 && !EditorGUIUtility.editingTextField) ClearSelection();

            HandleSelection(graph, plot, interval, hitKey);
            int previousCount = curve.length;

            if (ADInlineCurveEditor.Draw(graph, curve, view, progress, interval, onScrub: playback && owner ? (Action<float>)owner.PreviewAnimationProgress : null, newKeyInterpolation: interpolation, onScrubStateChanged: SetScrubbing, playbackOwner: playback ? owner : null, popup: true, snapOrigin: bounds.xMin, playbackSource: source, windowState: graphState))
            {
                if (curve.length != previousCount) selection.Clear();
                ApplyCurveEdit();
            }

            if (selection.Count <= 1 && dragMode == DragMode.None)
            {
                selection.Clear();
                if (graphState.Selected >= 0) selection.Add(graphState.Selected);
            }

            if (evt.rawType == EventType.KeyDown && evt.keyCode == KeyCode.Escape) EndCurveDrag();

            DrawSelection(graph, plot);

            if (playback && plot.width >= 170f && plot.height >= 40f)
            {
                Rect hint = new Rect(plot.x, plot.y + 2f, plot.width, 16f);
                GUI.Label(hint, new GUIContent("Alt + drag background to scrub", "Alt-drag a key to snap time and value in steps of 0.025. After scrubbing, use Space to play or pause and the arrow keys to step one frame."), EditorStyles.centeredGreyMiniLabel);
            }
        }
    }
}
