using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public class ADExtendedPlaybackWindow : ADExtendedTimelineWindow
    {
        const float ContentHeight = 38f;

        (bool available, float time, float length, float interval, bool keyframeMode) lastDisplay;

        internal static void HandleContextMenu(Rect rect)
        {
            Event evt = Event.current;

            if (!GUI.enabled) return;
            if (!rect.Contains(evt.mousePosition)) return;

            bool contextButton = evt.button == 1 || (Application.platform == RuntimePlatform.OSXEditor && evt.button == 0 && evt.control);

            if (evt.type == EventType.MouseDown && contextButton)
            {
                evt.Use();
                return;
            }

            if (evt.type != EventType.ContextClick) return;

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Show extended playback timer"), false, Open);
            ADTimelineGUI.AddScrubPlaybackMenuItem(menu);
            menu.ShowAsContext();
            evt.Use();
        }

        static void Open()
        {
            var windows = Resources.FindObjectsOfTypeAll<ADExtendedPlaybackWindow>();

            if (windows.Length > 0)
            {
                windows[0].Focus();
                return;
            }

            var window = CreateInstance<ADExtendedPlaybackWindow>();
            window.ShowAlongEditor(AnimationDesignerWindow.Get);
        }

        void OnEnable()
        {
            titleContent = new GUIContent("AD Playback");
            minSize = new Vector2(140f, ContentHeight);

            ValidateRange();
        }

        void Update()
        {
            var owner = AnimationDesignerWindow.Get;
            var display = owner ? owner.ExtendedPlaybackDisplay : default;

            if (lastDisplay.Equals(display)) return;

            lastDisplay = display;
            Repaint();
        }

        void OnGUI()
        {
            var owner = AnimationDesignerWindow.Get;
            var display = owner ? owner.ExtendedPlaybackDisplay : default;
            Rect content = new Rect(4f, Mathf.Max(0f, (position.height - ContentHeight) * 0.5f), position.width - 8f, Mathf.Min(position.height, ContentHeight));

            if (!display.available)
            {
                GUI.Label(content, "Select a clip in Animation Designer.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            owner.HandlePlaybackShortcuts(this);

            string maxLabel = display.keyframeMode ? "Frame " + owner.LastKeyframeIndex : display.length.ToString("0.00") + " s";
            float labelWidth = EditorStyles.miniLabel.CalcSize(new GUIContent(maxLabel)).x + 6f;
            bool compact = content.width < 260f;
            float zoomWidth = compact ? 38f : 98f;
            float trackWidth = Mathf.Max(1f, content.width - Mathf.Max(labelWidth, zoomWidth) - 4f);
            float rangeHeight = Mathf.Min(16f, content.height * 0.45f);
            Rect ruler = new Rect(content.x, content.y, trackWidth, Mathf.Max(1f, content.height - rangeHeight - 2f));
            Rect range = new Rect(content.x, content.yMax - rangeHeight, trackWidth, rangeHeight);

            owner.DrawPlaybackTimeRuler(ruler, display.keyframeMode, VisibleRange.x / 100f, VisibleRange.y / 100f);

            string label = display.keyframeMode ? "Frame " + owner.CurrentKeyframeIndex : display.time.ToString("0.00") + " s";
            GUI.Label(new Rect(ruler.xMax + 4f, ruler.y, labelWidth, ruler.height), label, EditorStyles.miniLabel);

            Rect zoom = new Rect(range.xMax + 4f, range.y, zoomWidth, range.height);
            DrawZoomControls(range, zoom, compact);
        }
    }

    public abstract class ADExtendedTimelineWindow : EditorWindow
    {
        [SerializeField] protected Vector2 VisibleRange = new Vector2(0f, 100f);

        protected void ValidateRange()
        {
            if (!(VisibleRange.x >= 0f && VisibleRange.y <= 100f && VisibleRange.x < VisibleRange.y)) VisibleRange = new Vector2(0f, 100f);
        }

        protected void ShowAlongEditor(AnimationDesignerWindow owner)
        {
#if UNITY_2021_1_OR_NEWER
            Rect bounds = EditorGUIUtility.GetMainWindowPosition();
#else
            Rect bounds = owner.position;
#endif
            Show();
            position = new Rect(bounds.x + 4f, bounds.yMax - minSize.y - 26f, Mathf.Max(minSize.x, bounds.width - 8f), minSize.y);
            Focus();
        }

        protected void DrawZoomControls(Rect range, Rect zoom, bool compact)
        {
            float start = VisibleRange.x;
            float end = VisibleRange.y;

            EditorGUI.BeginChangeCheck();
            EditorGUI.MinMaxSlider(range, ref start, ref end, 0f, 100f);
            if (EditorGUI.EndChangeCheck()) SetVisibleRange(start, end);

            string zoomLabel = compact ? "Zoom" : $"Zoom {VisibleRange.x:0.#}–{VisibleRange.y:0.#}%";
            if (GUI.Button(zoom, new GUIContent(zoomLabel, "Set the visible range of the playback timeline"), EditorStyles.miniButton)) PopupWindow.Show(zoom, new ZoomPopup(this));
        }

        void SetVisibleRange(float start, float end)
        {
            if (float.IsNaN(start) || float.IsNaN(end)) return;

            const float minSpan = 0.1f;
            end = Mathf.Clamp(end, minSpan, 100f);
            start = Mathf.Clamp(start, 0f, 100f - minSpan);

            if (end - start < minSpan)
            {
                if (start != VisibleRange.x) start = end - minSpan;
                else end = start + minSpan;
            }

            VisibleRange = new Vector2(start, end);
            Repaint();
        }

        class ZoomPopup : PopupWindowContent
        {
            readonly ADExtendedTimelineWindow owner;

            public ZoomPopup(ADExtendedTimelineWindow owner)
            {
                this.owner = owner;
            }

            public override Vector2 GetWindowSize() => new Vector2(260f, 48f);

            public override void OnGUI(Rect rect)
            {
                if (!owner) return;

                float start = owner.VisibleRange.x;
                float end = owner.VisibleRange.y;

                EditorGUI.BeginChangeCheck();
                EditorGUILayout.BeginHorizontal();
                float previousLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 52f;
                start = EditorGUILayout.DelayedFloatField("From (%)", start);
                end = EditorGUILayout.DelayedFloatField("To (%)", end);
                EditorGUIUtility.labelWidth = previousLabelWidth;
                EditorGUILayout.EndHorizontal();

                bool changed = EditorGUI.EndChangeCheck();

                if (GUILayout.Button("Show full clip", EditorStyles.miniButton))
                {
                    start = 0f;
                    end = 100f;
                    changed = true;
                }

                if (changed) owner.SetVisibleRange(start, end);
            }
        }
    }

    public partial class AnimationDesignerWindow
    {
        internal (bool available, float time, float length, float interval, bool keyframeMode) ExtendedPlaybackDisplay
        {
            get
            {
                bool available = TargetClip && _latestClip == TargetClip && !showDesignedClips && !IsPreviewSamplingPaused && !isBaking && !_serializationChanges && !_switchingReferences && IsReady;

                return (available, animationElapsed, _play_mod_Length, KeyframeInterval, KeyframeMode);
            }
        }
    }

}
