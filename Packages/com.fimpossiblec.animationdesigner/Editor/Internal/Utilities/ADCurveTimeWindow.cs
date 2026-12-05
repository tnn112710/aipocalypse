using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    internal class ADCurveTimeWindow : EditorWindow
    {
        [SerializeField] AnimationDesignerSave save;
        [SerializeField] AnimationDesignerWindow owner;
        [SerializeField] string curvePath;
        [SerializeField] float start;
        [SerializeField] float end = 1f;
        internal static readonly GUIContent PlaybackTimeTooltip = new GUIContent("", "Current animation playback time.");
        internal static readonly GUIContent EvaluationTimeTooltip = new GUIContent("", "Curve evaluation time: current animation playback time plus the curve time offset (wrapped when Looped is enabled).");

        int undoGroup = -1;
        ADCurveTime.Offset editingOffset;

        internal static void AddMenu(GenericMenu menu, AnimationCurve curve, float start, float end)
        {
            AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;

            if (!owner || !owner.S) return;

            string path = owner.S.FindCurveTimePath(curve);

            if (path == null) return;

            ADCurveTime.Offset value = ADCurveTime.Get(curve);
            menu.AddItem(new GUIContent("Offset Curve Time..."), value != null && !value.Looped && value.Seconds != 0f, () => Open(owner, path, start, end, false));
            menu.AddItem(new GUIContent("Offset Curve Time (Looped)..."), value != null && value.Looped && value.Seconds != 0f, () => Open(owner, path, start, end, true));
            menu.AddSeparator("");
        }

        static void Open(AnimationDesignerWindow owner, string path, float start, float end, bool looped)
        {
            var window = GetWindow<ADCurveTimeWindow>(true, "Offset Curve Time", true);
            window.save = owner.S;
            window.owner = owner;
            window.curvePath = path;
            window.start = start;
            window.end = end;
            window.minSize = new Vector2(340f, 74f);
            window.maxSize = new Vector2(600f, 74f);
            ADCurveTime.Offset value = window.save.GetCurveTimeOffset(path);
            window.editingOffset = value;
            window.SetOffset(value == null ? 0f : value.Seconds, looped);
            window.ShowUtility();
        }

        void OnEnable() { Undo.undoRedoPerformed += RefreshAfterUndo; }
        void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshAfterUndo;
            FinishUndo();
        }

        void FinishUndo()
        {
            if (undoGroup < 0) return;

            Undo.CollapseUndoOperations(undoGroup);
            undoGroup = -1;
        }

        void RefreshAfterUndo()
        {
            if (!save) return;

            editingOffset = null;
            save.OnAfterDeserialize();
            save.EnsureCurveTimeOffsets();
            RefreshPreview();
            Repaint();
        }

        void SetOffset(float offset, bool looped)
        {
            if (!save) return;
            if (float.IsNaN(offset) || float.IsInfinity(offset)) return;

            ADCurveTime.Offset previous = save.GetCurveTimeOffset(curvePath);

            if (previous == null && offset == 0f && !looped) return;
            if (previous != null && previous.Seconds == offset && previous.Looped == looped && previous.Start == start && previous.End == end) return;

            if (undoGroup < 0)
            {
                Undo.IncrementCurrentGroup();
                undoGroup = Undo.GetCurrentGroup();
            }

            Undo.RegisterCompleteObjectUndo(save, "Offset Curve Time");
            save.SetCurveTimeOffset(curvePath, offset, looped, start, end);
            editingOffset = save.GetCurveTimeOffset(curvePath);
            save._SetDirty();
            RefreshPreview();
        }

        void RefreshPreview()
        {
            if (owner && owner.S == save)
            {
                owner.SampleCurrentAnimation();
                owner.Repaint();
            }

            SceneView.RepaintAll();
        }

        void OnGUI()
        {
            if (!save) { Close(); return; }

            save.EnsureCurveTimeOffsets();

            if (editingOffset != null)
            {
                if (string.IsNullOrEmpty(editingOffset.Path)) { Close(); return; }

                curvePath = editingOffset.Path;
            }

            ADCurveTime.Offset entry = save.GetCurveTimeOffset(curvePath);
            float offset = entry == null ? 0f : entry.Seconds;
            bool looped = entry != null && entry.Looped;

            GUILayout.Space(6f);
            EditorGUI.BeginChangeCheck();
            offset = ADFields.Slider("Time Offset", offset, -(end - start), end - start);
            looped = EditorGUILayout.Toggle("Looped", looped);

            if (EditorGUI.EndChangeCheck()) SetOffset(offset, looped);
            if (Event.current.rawType == EventType.MouseUp || Event.current.rawType == EventType.KeyUp) FinishUndo();

            GUILayout.Space(4f);

            EditorGUILayout.BeginHorizontal();
            bool resetClicked = GUILayout.Button("Reset");
            bool closeClicked = GUILayout.Button("Close");
            float contentHeight = GUILayoutUtility.GetLastRect().yMax + 2f;
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(2f);

            if (Event.current.type == EventType.Repaint && minSize.y != contentHeight)
            {
                minSize = new Vector2(340f, contentHeight);
                maxSize = new Vector2(600f, contentHeight);
            }

            if (resetClicked) SetOffset(0f, looped);
            if (resetClicked || closeClicked) Close();
        }

        /// <summary> Draw playback time inside the curve plot using its displayed time range </summary>
        internal static void DrawPlaybackTime(Rect rect, float progress, float start, float end)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (rect.width < 1f || rect.height <= 0f) return;
            if (end <= start) return;
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;
            if (progress < start || progress > end) return;

            float x = Mathf.Lerp(rect.xMin, rect.xMax - 1f, (progress - start) / (end - start));
            EditorGUI.DrawRect(new Rect(x, rect.y, 1f, rect.height), new Color(1f, 0.4f, 0.35f, 0.9f));

            GUI.Label(new Rect(Mathf.Clamp(x - 1f, rect.xMin, Mathf.Max(rect.xMin, rect.xMax - 3f)), rect.y, Mathf.Min(3f, rect.width), rect.height), PlaybackTimeTooltip, GUIStyle.none);
        }

        internal static void DrawEvaluationTime(Rect rect, AnimationCurve curve, float progress, float start, float end)
        {
            ADCurveTime.Offset entry = ADCurveTime.Get(curve);

            if (entry == null) return;
            if (entry.Seconds == 0f) return;
            if (end <= start) return;

            float time = entry.Map(progress);

            if (time < start || time > end) return;

            float x = Mathf.Lerp(rect.xMin, rect.xMax - 1f, (time - start) / (end - start));
            EditorGUI.DrawRect(new Rect(x, rect.y, 1f, rect.height), new Color(0.35f, 0.7f, 1f, 0.3f));
            GUI.Label(new Rect(x - 1f, rect.y, 3f, rect.height), EvaluationTimeTooltip, GUIStyle.none);
        }
    }

}
