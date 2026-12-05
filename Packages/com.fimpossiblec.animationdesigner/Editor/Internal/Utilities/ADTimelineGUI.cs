using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ADTimelineGUI
    {
        private static System.Type clipboardKeyType;
        private static object clipboardKey;

        const string ResumePlaybackPreference = "FIMSpace.AnimationDesigner.ResumePlaybackAfterScrubbing";
        internal static bool ResumePlaybackAfterScrubbing => EditorPrefs.GetBool(ResumePlaybackPreference, false);

        internal static void AddScrubPlaybackMenuItem(GenericMenu menu)
        {
            bool resume = ResumePlaybackAfterScrubbing;
            menu.AddItem(new GUIContent("Resume playback after scrubbing"), resume, () => EditorPrefs.SetBool(ResumePlaybackPreference, !resume));
        }

        /// <summary> Map the full clip to a track with the visible percentage range between the two ruler margins </summary>
        internal static Rect ModuleTrackRect(Rect background, Vector2 range)
        {
            float width = Mathf.Max(1f, background.width - 24f) * 100f / (range.y - range.x);

            return new Rect(background.x + 12f - width * range.x / 100f, background.y, width, background.height);
        }

        static GUIContent resetTimelineZoom;

        /// <summary> Zoom around the pointer and pan the visible percentage range without moving playback </summary>
        internal static void NavigateTimeRange(Rect viewport, Rect track, ref Vector2 range, int lastFrame, EditorWindow host)
        {
            Event e = Event.current;
            int panControl = GUIUtility.GetControlID(FocusType.Passive, viewport);
            float span = range.y - range.x;
            bool canNavigate = GUI.enabled && track.width > 0f && viewport.Contains(e.mousePosition) && GUIUtility.hotControl == 0;

            if (canNavigate && e.type == EventType.MouseDown && e.button == 2 && span < 100f)
            {
                GUIUtility.hotControl = panControl;
                e.Use();
            }
            else if (GUIUtility.hotControl == panControl && e.type == EventType.MouseDrag && e.button == 2)
            {
                float start = Mathf.Clamp(range.x - e.delta.x * span / Mathf.Max(1f, track.width), 0f, 100f - span);
                range = new Vector2(start, start + span);

                e.Use();
                host.Repaint();
            }
            else if (GUIUtility.hotControl == panControl && e.rawType == EventType.MouseUp && e.button == 2)
            {
                GUIUtility.hotControl = 0;
                e.Use();
            }
            else if (canNavigate && e.type == EventType.ScrollWheel && e.delta.y != 0f)
            {
                float pointer = (e.mousePosition.x - track.x) / track.width;
                float minSpan = Mathf.Max(0.1f, 100f / Mathf.Max(1, lastFrame));
                float newSpan = Mathf.Clamp(span * Mathf.Pow(1.1f, e.delta.y), minSpan, 100f);

                float start = Mathf.Clamp(range.x + (span - newSpan) * pointer, 0f, 100f - newSpan);
                range = Mathf.Approximately(newSpan, 100f) ? new Vector2(0f, 100f) : new Vector2(start, start + newSpan);

                e.Use();
                host.Repaint();
            }
        }

        internal static void DrawTimeRangeReset(Rect reset, ref Vector2 range, EditorWindow host)
        {
            if (range.x == 0f && range.y == 100f) return;

            if (resetTimelineZoom == null) resetTimelineZoom = new GUIContent(Resources.Load<Texture2D>("ADPackage/AD_ZoomReset"), "Show full timeline");

            bool previousChanged = GUI.changed;
            bool resetClicked = GUI.Button(reset, resetTimelineZoom, EditorStyles.label);
            GUI.changed = previousChanged;

            if (resetClicked)
            {
                range = new Vector2(0f, 100f);
                host.Repaint();
            }
        }

        internal static Rect KeyMarkerRect(float x, float top, float size = 16f) => new Rect(x - size * 0.5f, top, size, size);

        /// <summary> Pick the closest visible marker under the pointer when icons overlap </summary>
        internal static bool HitKeyMarker(Rect marker, Vector2 pointer, ref float nearestDistance)
        {
            if (!marker.Contains(pointer)) return false;

            float distance = Mathf.Abs(pointer.x - marker.center.x);

            if (distance > nearestDistance) return false;

            nearestDistance = distance;

            return true;
        }

        internal static bool UseDeleteKey(int control)
        {
            Event evt = Event.current;

            if (!GUI.enabled || GUIUtility.keyboardControl != control) return false;
            if (EditorGUIUtility.editingTextField || GUIUtility.hotControl != 0) return false;
            if (evt.type != EventType.KeyDown || evt.keyCode != KeyCode.Delete) return false;
            if (evt.alt || evt.shift || evt.control || evt.command) return false;

            evt.Use();

            return true;
        }

        /// <summary> Handle key creation and a type-safe module key clipboard before normal timeline dragging </summary>
        internal static bool HandleKeyActions(Rect area, int frame, int hitFrame, ADClipSettings_CustomModules.CustomModuleSet set, System.Type keyType, System.Func<object> copy, System.Action<int> add, System.Action<int, object> paste, System.Action unselect, System.Action remove)
        {
            Event e = Event.current;

            if (!GUI.enabled) return false;
            if (!area.Contains(e.mousePosition) && hitFrame < 0) return false;

            if (e.type == EventType.MouseDown && e.button == 0 && e.clickCount == 2)
            {
                if (hitFrame >= 0) return false;

                GUIUtility.hotControl = 0;
                e.Use();
                add(frame);

                return true;
            }

            if (e.type != EventType.MouseDown || e.button != 1) return false;

            GUIUtility.hotControl = 0;
            e.Use();

            bool clickedKey = hitFrame >= 0;
            GenericMenu menu = new GenericMenu();

            if (!clickedKey) menu.AddItem(new GUIContent("Add Key"), false, () => add(frame));
            else menu.AddItem(new GUIContent("Copy Keyframe"), false, () =>
            {
                clipboardKey = copy();
                clipboardKeyType = keyType;
            });

            string pasteLabel = clickedKey ? "Paste Keyframe Values" : "Paste Keyframe";
            int destination = clickedKey ? hitFrame : frame;
            object snapshot = clipboardKey;

            if (snapshot != null && clipboardKeyType == keyType) menu.AddItem(new GUIContent(pasteLabel), false, () => paste(destination, snapshot));
            else menu.AddDisabledItem(new GUIContent(pasteLabel));

            if (clickedKey)
            {
                if (remove != null) menu.AddItem(new GUIContent("Remove Keyframe"), false, () => remove());
                else menu.AddDisabledItem(new GUIContent("Remove Keyframe"));

                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Unselect keyframe"), false, () => unselect());
            }

            menu.AddSeparator("");
            ADModuleKeyframeWindow.AddMenuItem(menu, set);
            menu.ShowAsContext();

            return true;
        }

        internal sealed class CurveKeyCopy
        {
            internal Keyframe[] Keys = new Keyframe[4];
            internal AnimationCurve Transition;
            internal bool[] Broken = new bool[4];
            internal AnimationUtility.TangentMode[] Left = new AnimationUtility.TangentMode[4];
            internal AnimationUtility.TangentMode[] Right = new AnimationUtility.TangentMode[4];
        }

        internal struct KeyframeDrag
        {
            const float StartThreshold = 5f;

            readonly float pressedMouseX;
            readonly float pressedKeyProgress;
            bool started;

            internal bool HasKey { get; }

            internal KeyframeDrag(float mouseX, float keyProgress)
            {
                pressedMouseX = mouseX;
                pressedKeyProgress = keyProgress;
                started = false;
                HasKey = true;
            }

            internal KeyframeDrag(float mouseX, int frame, int lastFrame) : this(mouseX, frame / (float)Mathf.Max(1, lastFrame)) { }

            /// <summary> Scrub immediately or move a pressed key after the horizontal drag threshold </summary>
            internal bool TryGetFrame(Rect rect, float mouseX, int lastFrame, out int frame)
            {
                if (!HasKey)
                {
                    frame = MouseFrame(rect, mouseX, lastFrame);
                    return true;
                }

                frame = 0;
                float deltaX = mouseX - pressedMouseX;

                if (!started && Mathf.Abs(deltaX) < StartThreshold) return false;
                if (rect.width <= 0f) return false;

                started = true;
                float progress = pressedKeyProgress + deltaX / rect.width;
                frame = Mathf.RoundToInt(Mathf.Clamp01(progress) * lastFrame);

                return true;
            }
        }

        internal static int MouseFrame(Rect rect, float mouseX, int lastFrame) => Mathf.RoundToInt(Mathf.InverseLerp(rect.x, rect.xMax, mouseX) * lastFrame);

        /// <summary> Align playback to the keyframe grid and move by one frame in either preview mode </summary>
        internal static float StepFrameProgress(float progress, int direction, int lastFrame, float normalizedInterval)
        {
            if (normalizedInterval <= 0f) return progress;

            int frame = Mathf.RoundToInt(progress / normalizedInterval);
            frame = Mathf.Clamp(frame + direction, 0, lastFrame);

            return Mathf.Clamp01(frame * normalizedInterval);
        }

        static GUIStyle timelineRulerStyle;
        static GUIStyle timelineEventStyle;
        static GUIStyle timelineLabelStyle;
        static GUISkin timelineSkin;
        static bool timelineProSkin;

        static void PrepareStyles()
        {
            if (timelineRulerStyle != null && timelineSkin == GUI.skin && timelineProSkin == EditorGUIUtility.isProSkin) return;

            timelineSkin = GUI.skin;
            timelineProSkin = EditorGUIUtility.isProSkin;
            timelineRulerStyle = GUI.skin.FindStyle("TimeRulerBackground") ?? EditorStyles.toolbar;
            timelineEventStyle = GUI.skin.FindStyle("AnimationEventBackground") ?? EditorStyles.helpBox;
            timelineLabelStyle = GUI.skin.FindStyle("CurveEditorLabelTickmarks") ?? EditorStyles.miniLabel;
        }

        internal static void DrawEventBackground(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;

            PrepareStyles();
            timelineEventStyle.Draw(rect, false, false, false, false);
        }

        /// <summary> Draw the shared time ruler within its supplied layout rectangle </summary>
        internal static void DrawRuler(Rect background, Rect ticks, int lastFrame, float interval, int firstFrame = 0)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (background.width <= 0f || background.height <= 0f) return;

            PrepareStyles();
            timelineRulerStyle.Draw(background, false, false, false, false);

            int frameSpan = lastFrame - firstFrame;
            int stride = TickStride(frameSpan, ticks.width);
            int minorStride = Mathf.Max(1, stride / 5);
            int firstVisible = firstFrame + Mathf.FloorToInt(Mathf.InverseLerp(ticks.xMin, ticks.xMax, background.xMin) * frameSpan);
            int lastVisible = firstFrame + Mathf.CeilToInt(Mathf.InverseLerp(ticks.xMin, ticks.xMax, background.xMax) * frameSpan);
            int firstTick = firstVisible + (minorStride - firstVisible % minorStride) % minorStride;
            float baseline = Mathf.Min(20f, background.height - 2f);
            Color tickColor = EditorGUIUtility.isProSkin ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.35f, 0.35f, 0.35f);

            for (int frame = firstTick; frame <= lastVisible; frame += minorStride)
            {
                bool major = frame % stride == 0;
                float x = Mathf.Round(FrameX(ticks, frame - firstFrame, frameSpan));

                if (x < Mathf.Round(background.xMin) || x > Mathf.Round(background.xMax)) continue;

                x = Mathf.Clamp(x, background.xMin, background.xMax - 1f);
                float height = Mathf.Min(major ? 15f : 5f, baseline);
                EditorGUI.DrawRect(new Rect(x, background.y + baseline - height, 1f, height), tickColor);

                if (!major) continue;

                float time = frame * interval;
                int seconds = Mathf.FloorToInt(time + 0.00001f);
                int remainder = interval > 0f ? Mathf.RoundToInt((time - seconds) / interval) : 0;
                GUIContent label = new GUIContent(seconds + ":" + remainder.ToString("00"));
                float width = timelineLabelStyle.CalcSize(label).x;

                if (x + width + 3f > background.xMax) continue;

                GUI.Label(new Rect(x + 3f, background.y, width, Mathf.Min(18f, background.height)), label, timelineLabelStyle);
            }
        }

        static int TickStride(int lastFrame, float width)
        {
            float target = lastFrame / Mathf.Max(1f, width / 55f);
            int scale = 1;

            while (target > scale * 5f) scale *= 10;

            if (target <= scale) return scale;
            if (target <= scale * 2f) return scale * 2;

            return scale * 5;
        }

        internal static float FrameX(Rect rect, int frame, int lastFrame) => Mathf.Lerp(rect.x, rect.xMax, frame / (float)Mathf.Max(1, lastFrame));

        /// <summary> Share keyboard frame stepping between continuous playback and the keyframe ruler </summary>
        internal static float PlaybackRuler(AnimationDesignerWindow window, Rect rect, float progress, int lastFrame, float interval, float normalizedInterval, bool keyframeMode = true, float viewStart = 0f, float viewEnd = 1f)
        {
            int firstVisibleFrame = 0;
            int lastVisibleFrame = lastFrame;

            if (keyframeMode && normalizedInterval > 0f)
            {
                firstVisibleFrame = Mathf.Clamp(Mathf.RoundToInt(viewStart / normalizedInterval), 0, lastFrame);
                lastVisibleFrame = Mathf.Clamp(Mathf.RoundToInt(viewEnd / normalizedInterval), firstVisibleFrame, lastFrame);
            }

            int id = GUIUtility.GetControlID(FocusType.Keyboard, rect);
            Event e = Event.current;
            EventType type = e.GetTypeForControl(id);
            bool scrub = false;

            if (GUI.enabled && type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                AnimationDesignerWindow.CaptureTimelineControl(id, window, true);
                GUIUtility.keyboardControl = id;
                scrub = true;
            }
            else if (type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                scrub = GUI.enabled;
            }
            else if (type == EventType.MouseUp && e.button == 0 && GUIUtility.hotControl == id)
            {
                AnimationDesignerWindow.ReleaseTimelineControl(id, window);
                e.Use();
            }

            if (scrub)
            {
                float localProgress = Mathf.InverseLerp(rect.x, rect.xMax, e.mousePosition.x);

                if (keyframeMode)
                {
                    int frame = Mathf.RoundToInt(Mathf.Lerp(firstVisibleFrame, lastVisibleFrame, localProgress));
                    progress = Mathf.Clamp01(frame * normalizedInterval);
                }
                else
                {
                    progress = Mathf.Lerp(viewStart, viewEnd, localProgress);
                }

                GUI.changed = true;
                e.Use();
            }

            if (GUI.enabled && type == EventType.KeyDown && GUIUtility.keyboardControl == id && (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.RightArrow))
            {
                progress = StepFrameProgress(progress, e.keyCode == KeyCode.RightArrow ? 1 : -1, lastFrame, normalizedInterval);
                GUI.changed = true;
                e.Use();
            }

            if (!keyframeMode)
            {
                GUIStyle thumb = progress >= viewStart && progress <= viewEnd ? GUI.skin.horizontalSliderThumb : GUIStyle.none;

                return GUI.HorizontalSlider(rect, progress, viewStart, viewEnd, GUI.skin.horizontalSlider, thumb);
            }

            DrawRuler(rect, rect, lastVisibleFrame, interval, firstVisibleFrame);

            if (e.type == EventType.Repaint)
            {
                int frame = normalizedInterval > 0f ? Mathf.RoundToInt(progress / normalizedInterval) : 0;
                if (frame >= firstVisibleFrame && frame <= lastVisibleFrame)
                {
                    float x = FrameX(rect, frame - firstVisibleFrame, lastVisibleFrame - firstVisibleFrame);
                    x = Mathf.Clamp(Mathf.Round(x), rect.xMin, rect.xMax - 1f);

                    EditorGUI.DrawRect(new Rect(x, rect.y, 1f, rect.height), new Color(1f, 0.25f, 0.25f, 0.8f));
                }
            }

            return progress;
        }
    }

}
