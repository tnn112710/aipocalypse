using System;
using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;

namespace FimpossibleC.AnimationDesigner
{
    public partial class ADModule_HipsStepBumps
    {
        const string LegacyStepTimes = "Hips Step Bumps Contact Times";
        const string StepKeys = "Hips Step Bumps Keyframes";

        const float RulerHeight = 26f;
        const float KeyRowOffset = 22f;
        const float KeyRowHeight = 24f;
        const float KeyMarkerSize = 16f;
        const float KeyMarkerPadding = (KeyRowHeight - KeyMarkerSize) * 0.5f;

        readonly Vector3[] bumpTriangle = new Vector3[3];
        readonly Vector3[] bumpQuadrilateral = new Vector3[4];
        readonly Vector3[] bumpPentagon = new Vector3[5];

        [Serializable]
        struct BumpKey
        {
            public float Progress;
            public float DepthMultiplier;
            public float DropMultiplier;
            public float RecoveryMultiplier;

            public BumpKey(float progress)
            {
                Progress = progress;
                DepthMultiplier = 1f;
                DropMultiplier = 1f;
                RecoveryMultiplier = 1f;
            }
        }

        [Serializable]
        class BumpTrack
        {
            public List<BumpKey> Keys = new List<BumpKey>();
        }

        [NonSerialized] BumpTrack cachedTrack;
        [NonSerialized] string cachedTrackJson;
        [NonSerialized] AnimationCurve cachedLegacyCurve;
        [NonSerialized] float cachedLegacyLength;

        [NonSerialized] AnimationClip selectedSource;
        [NonSerialized] float selectedProgress = -1f;
        [NonSerialized] bool showAnalysisControls;

        [NonSerialized] ADTimelineGUI.KeyframeDrag keyDrag;
        [NonSerialized] bool movedDuringDrag;

        BumpTrack GetTrack(CustomModuleSet set, AnimationClip analysisClip)
        {
            if (!analysisClip) return null;
            if (GetVariable(AnalyzedClip, set)?.GetUnityObjRef() != analysisClip) return null;

            string json = GetVariable(StepKeys, set)?.GetStringValue();

            if (!string.IsNullOrEmpty(json))
            {
                if (cachedTrack == null || cachedTrackJson != json)
                {
                    cachedTrack = JsonUtility.FromJson<BumpTrack>(json);
                    cachedTrackJson = json;
                    cachedLegacyCurve = null;
                }

                return cachedTrack;
            }

            AnimationCurve curve = GetVariable(LegacyStepTimes, set)?.GetCurve();

            if (curve == null || analysisClip.length <= 0f) return null;

            float length = analysisClip.length;

            if (cachedTrack == null || cachedLegacyCurve != curve || cachedLegacyLength != length)
            {
                // The original curve stored contacts in seconds of the analyzed clip
                cachedTrack = new BumpTrack();

                for (int i = 0; i < curve.length; i++)
                    cachedTrack.Keys.Add(new BumpKey(Mathf.Clamp01(curve[i].time / length)));

                cachedTrackJson = null;
                cachedLegacyCurve = curve;
                cachedLegacyLength = length;
            }

            return cachedTrack;
        }

        void StoreTrack(CustomModuleSet set, AnimationClip analysisClip, BumpTrack track)
        {
            string json = JsonUtility.ToJson(track);
            var data = GetVariable(StepKeys, set, "");
            var source = GetVariable(AnalyzedClip, set, analysisClip);
            var legacy = GetVariable(LegacyStepTimes, set);

            data.SetValue(json);
            data.HideFlag = true;
            source.SetValue(analysisClip);
            source.HideFlag = true;

            if (legacy != null) set.ModuleVariables.Remove(legacy);

            cachedTrack = track;
            cachedTrackJson = json;
            cachedLegacyCurve = null;
        }

        BumpTrack GetEditedTrack(CustomModuleSet set, AnimationClip analysisClip)
        {
            if (selectedSource != analysisClip)
            {
                selectedSource = analysisClip;
                selectedProgress = -1f;
            }

            return GetTrack(set, analysisClip);
        }

        void DrawStepKeyframes(AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_IK ik, CustomModuleSet set, bool canAnalyze, float progress)
        {
            AnimationClip clip = main.SettingsForClip;
            AnimationClip optionalClip = GetOptionalClip(set);
            AnimationClip analysisClip = optionalClip ? optionalClip : clip;

            AnimationDesignerWindow window = save.EditorOwner;
            float clipProgress = window ? window.MainSampleProgress : progress;
            int lastFrame = Mathf.Max(1, Mathf.RoundToInt(clip.length * clip.frameRate));
            BumpTrack track = GetEditedTrack(set, analysisClip);
            int selectedIndex = SelectedKeyIndex(track);

            EditorGUILayout.BeginHorizontal();

            string analysisTooltip = showAnalysisControls ? "Hide step analysis controls" : "Show step analysis controls";
            if (GUILayout.Button(new GUIContent(ADGUIResources.GetFoldSimbol(showAnalysisControls, true), analysisTooltip), EditorStyles.label, ADInspectorGUI._button_w20h16)) showAnalysisControls = !showAnalysisControls;

            GUILayout.Space(-4);
            GUILayout.Label("Step Keyframes:", EditorStyles.boldLabel, GUILayout.ExpandWidth(false));

            GUILayout.FlexibleSpace();

            var offset = GetVariable(TimeOffset, set, 0f);
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUIUtility.labelWidth = 20;
            offset.Float = ADFields.FloatField(new GUIContent(EditorGUIUtility.IconContent("Animation.FilterBySelection").image, "Shift the applied bumps relative to the keyframes. Positive values delay the effect."), offset.Float, GUILayout.Width(64f));
            EditorGUIUtility.labelWidth = previousLabelWidth;

            GUILayout.Space(2);
            bool add = GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add a step keyframe at the playhead."), "AnimClipToolbarButton", GUILayout.ExpandWidth(false));

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && selectedIndex >= 0;
            GUILayout.Space(4);
            bool remove = GUILayout.Button(new GUIContent(ADGUIResources.Tex_Remove, "Delete Keyframe"), "AnimClipToolbarButton", ADInspectorGUI._button_w22h20);
            GUI.enabled = previousEnabled;

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(2);

            if (add)
            {
                if (track == null) track = new BumpTrack();

                if (AddKeyAtFrame(track, FrameAt(clipProgress, lastFrame), lastFrame))
                    CommitKeyEdit(save, set, analysisClip, track, "Add Hips Step Keyframe");
            }

            if (remove)
            {
                track.Keys.RemoveAt(selectedIndex);
                selectedProgress = -1f;

                CommitKeyEdit(save, set, analysisClip, track, "Delete Hips Step Keyframe");
            }

            Rect background = GUILayoutUtility.GetRect(80f, KeyRowOffset + KeyRowHeight, GUILayout.ExpandWidth(true), GUILayout.Height(KeyRowOffset + KeyRowHeight));
            Rect ruler = ADTimelineGUI.ModuleTrackRect(background, new Vector2(0f, 100f));

            DrawStepTrack(save, main, set, analysisClip, track, clipProgress, lastFrame, background, ruler);

            if (showAnalysisControls)
            {
                GUILayout.Space(8f);
                DrawAnalysisControls(save, main, ik, set, optionalClip, canAnalyze);
            }

            DrawSelectedKey(save, main, set, analysisClip, track, lastFrame);
        }

        internal override void DrawKeyframeTrack(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect ruler)
        {
            var main = window.Anim_MainSet;
            AnimationClip clip = main.SettingsForClip;
            AnimationClip optionalClip = GetOptionalClip(set);
            AnimationClip analysisClip = optionalClip ? optionalClip : clip;

            BumpTrack track = GetEditedTrack(set, analysisClip);
            int lastFrame = Mathf.Max(1, Mathf.RoundToInt(clip.length * clip.frameRate));

            DrawStepTrack(save, main, set, analysisClip, track, window.MainSampleProgress, lastFrame, background, ruler);
        }

        void DrawStepTrack(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set, AnimationClip analysisClip, BumpTrack track, float clipProgress, int lastFrame, Rect background, Rect ruler)
        {
            AnimationClip clip = main.SettingsForClip;

            ADTimelineGUI.DrawRuler(new Rect(background.x, background.y, background.width, RulerHeight), ruler, lastFrame, clip.length / lastFrame);
            ADTimelineGUI.DrawEventBackground(new Rect(background.x, background.y + KeyRowOffset, background.width, KeyRowHeight));

            if (Event.current.type == EventType.Repaint)
            {
                Rect bumpArea = new Rect(ruler.x, ruler.y + KeyRowOffset + KeyMarkerPadding, ruler.width, KeyMarkerSize);
                DrawBumpEnvelopes(bumpArea, clip, set, track);
                DrawKeyMarkers(ruler, track, clipProgress);
            }

            HandleKeyTimeline(save, main, set, analysisClip, track, background, ruler, lastFrame);
        }

        void DrawBumpEnvelopes(Rect area, AnimationClip clip, CustomModuleSet set, BumpTrack track)
        {
            if (track == null || track.Keys.Count == 0) return;

            float depth = Mathf.Max(0f, GetVariable(Depth, set, DefaultDepth).Float);
            if (depth <= 0f || float.IsNaN(depth) || float.IsInfinity(depth)) return;

            float clipLength = clip.length;
            float offset = GetVariable(TimeOffset, set, 0f).Float / clipLength;
            if (float.IsNaN(offset) || float.IsInfinity(offset)) return;

            float drop = Mathf.Max(MinimumDuration, GetVariable(DropTime, set, DefaultDrop).Float) / clipLength;
            float recovery = Mathf.Max(MinimumDuration, GetVariable(RecoveryTime, set, DefaultRecovery).Float) / clipLength;
            bool looping = clip.isLooping;
            float maxMultiplier = DefaultDepth / depth;

            foreach (BumpKey key in track.Keys) maxMultiplier = Mathf.Max(maxMultiplier, key.DepthMultiplier);

            Color previousColor = Handles.color;
            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.BeginGUI();
            Handles.matrix = Matrix4x4.identity;

            Rect envArea = new Rect(area);
            envArea.yMin -= 4;
            envArea.yMax += 4;

            foreach (BumpKey key in track.Keys)
            {
                if (key.DepthMultiplier <= 0f) continue;

                float peak = key.Progress + offset;
                if (looping) peak = Mathf.Repeat(peak, 1f);

                float keyDrop = drop * key.DropMultiplier;
                float keyRecovery = recovery * key.RecoveryMultiplier;
                float height = envArea.height * (key.DepthMultiplier / maxMultiplier);
                Handles.color = key.Progress == selectedProgress ? new Color(0.3f, 0.55f, 1f, 0.75f) : new Color(0.2f, 0.3f, 1f, 0.55f);

                // When the phases overlap across a loop, meet the adjacent copy where both slopes have the same height
                float span = looping ? Mathf.Max(1f, keyDrop + keyRecovery) : 1f;
                DrawBumpEnvelope(envArea, peak, keyDrop, keyRecovery, height, span);

                if (looping && peak < keyDrop / span) DrawBumpEnvelope(envArea, peak + 1f, keyDrop, keyRecovery, height, span);
                if (looping && peak + keyRecovery / span > 1f) DrawBumpEnvelope(envArea, peak - 1f, keyDrop, keyRecovery, height, span);
            }

            Handles.matrix = previousMatrix;
            Handles.color = previousColor;
            Handles.EndGUI();
        }

        void DrawBumpEnvelope(Rect area, float peak, float drop, float recovery, float height, float span)
        {
            if (drop == 0f && recovery == 0f && peak >= 0f && peak <= 1f)
            {
                float x = Mathf.Lerp(area.xMin, area.xMax, peak);
                Handles.DrawLine(new Vector3(x, area.yMax), new Vector3(x, area.yMax - height));
                return;
            }

            int count = BuildBumpPolygon(area, peak, drop, recovery, height, span, bumpPentagon);

            if (count < 3) return;

            Vector3[] polygon = count == 3 ? bumpTriangle : count == 4 ? bumpQuadrilateral : bumpPentagon;
            if (polygon != bumpPentagon) Array.Copy(bumpPentagon, polygon, count);

            Handles.DrawAAConvexPolygon(polygon);
        }

        /// <summary> Clip the triangular envelope to the visible time range while retaining the slope at each cut </summary>
        static int BuildBumpPolygon(Rect area, float peak, float drop, float recovery, float height, float span, Vector3[] points)
        {
            float left = Mathf.Max(0f, peak - drop / span);
            float right = Mathf.Min(1f, peak + recovery / span);

            if (!(right > left)) return 0;

            float leftX = Mathf.Lerp(area.xMin, area.xMax, left);
            float rightX = Mathf.Lerp(area.xMin, area.xMax, right);
            float baseline = area.yMax;
            bool clipDrop = peak - drop < 0f || (span > 1f && drop > 0f);
            bool clipRecovery = peak + recovery > 1f || (span > 1f && recovery > 0f);
            int count = 0;

            points[count++] = new Vector3(leftX, baseline);

            if (clipDrop && left != peak)
                points[count++] = new Vector3(leftX, baseline - height * EvaluateBump(left - peak, drop, recovery, 0f, 0f));

            if (peak >= left && peak <= right)
                points[count++] = new Vector3(Mathf.Lerp(area.xMin, area.xMax, peak), baseline - height);

            if (clipRecovery && right != peak)
                points[count++] = new Vector3(rightX, baseline - height * EvaluateBump(right - peak, drop, recovery, 0f, 0f));

            points[count++] = new Vector3(rightX, baseline);

            return count;
        }

        void DrawKeyMarkers(Rect ruler, BumpTrack track, float clipProgress)
        {
            Color previousColor = GUI.color;

            if (track != null)
            {
                Texture icon = EditorGUIUtility.IconContent("animationkeyframe").image;

                foreach (BumpKey key in track.Keys)
                {
                    float x = Mathf.Round(Mathf.Lerp(ruler.xMin, ruler.xMax, key.Progress));
                    GUI.color = key.Progress == selectedProgress ? previousColor * new Color(0.3f, 0.65f, 1f) : previousColor;
                    GUI.DrawTexture(ADTimelineGUI.KeyMarkerRect(x, ruler.y + KeyRowOffset + KeyMarkerPadding, KeyMarkerSize), icon, ScaleMode.ScaleToFit);
                }
            }

            GUI.color = previousColor;

            float cursor = Mathf.Round(Mathf.Lerp(ruler.xMin, ruler.xMax, clipProgress));
            EditorGUI.DrawRect(new Rect(cursor, ruler.y, 1f, ruler.height), new Color(0.8f, 0.8f, 0.8f));
        }

        void HandleKeyTimeline(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set, AnimationClip analysisClip, BumpTrack track, Rect background, Rect ruler, int lastFrame)
        {
            Event evt = Event.current;
            int id = GUIUtility.GetControlID(set.GetHashCode(), FocusType.Keyboard, background);
            EventType type = evt.GetTypeForControl(id);

            if (type == EventType.MouseUp && evt.button == 0 && GUIUtility.hotControl == id)
            {
                AnimationDesignerWindow.ReleaseTimelineControl(id, save.EditorOwner);
                keyDrag = default;
                evt.Use();
                return;
            }

            if (!GUI.enabled) return;

            float hitProgress = type == EventType.MouseDown && evt.mousePosition.y >= ruler.y + KeyRowOffset + 2f ? HitStepKey(track, ruler, evt) : -1f;
            void RemoveTimelineKey(float target)
            {
                if (!save) return;
                BumpTrack current = GetTrack(set, analysisClip);
                if (current == null) return;

                int index = current.Keys.FindIndex(key => key.Progress == target);
                if (index < 0) return;

                current.Keys.RemoveAt(index);
                if (selectedProgress == target) selectedProgress = -1f;

                CommitKeyEdit(save, set, analysisClip, current, "Delete Hips Step Keyframe");
            }

            if (selectedProgress >= 0 && ADTimelineGUI.UseDeleteKey(id))
            {
                RemoveTimelineKey(selectedProgress);

                return;
            }

            int actionFrame = ADTimelineGUI.MouseFrame(ruler, evt.mousePosition.x, lastFrame);
            int actionHit = hitProgress >= 0f ? FrameAt(hitProgress, lastFrame) : -1;

            if (ADTimelineGUI.HandleKeyActions(background, actionFrame, actionHit, set, GetType(), () => track.Keys.Find(key => key.Progress == hitProgress), destination =>
            {
                if (!save) return;

                BumpTrack current = GetTrack(set, analysisClip) ?? new BumpTrack();
                if (!AddKeyAtFrame(current, destination, lastFrame)) return;

                CommitKeyEdit(save, set, analysisClip, current, "Add Hips Step Keyframe");
                PreviewKeyProgress(save.EditorOwner, main, selectedProgress);
            }, (destination, data) =>
            {
                if (!save) return;

                BumpTrack current = GetTrack(set, analysisClip) ?? new BumpTrack();
                int index = current.Keys.FindIndex(key => FrameAt(key.Progress, lastFrame) == destination);
                BumpKey key = (BumpKey)data;
                key.Progress = index >= 0 ? current.Keys[index].Progress : (float)destination / Mathf.Max(1, lastFrame);

                if (index >= 0) current.Keys[index] = key;
                else current.Keys.Add(key);

                current.Keys.Sort((a, b) => a.Progress.CompareTo(b.Progress));
                selectedProgress = key.Progress;
                CommitKeyEdit(save, set, analysisClip, current, "Paste Hips Step Keyframe");
                PreviewKeyProgress(save.EditorOwner, main, selectedProgress);
            }, () =>
            {
                selectedProgress = -1f;
                keyDrag = default;
                if (save.EditorOwner) save.EditorOwner.Repaint();
                SceneView.RepaintAll();
            }, () => RemoveTimelineKey(hitProgress))) return;

            if (type == EventType.MouseDown && evt.button == 0 && background.Contains(evt.mousePosition))
            {
                selectedProgress = hitProgress;
                keyDrag = selectedProgress >= 0f ? new ADTimelineGUI.KeyframeDrag(evt.mousePosition.x, selectedProgress) : default;
                movedDuringDrag = false;

                AnimationDesignerWindow.CaptureTimelineControl(id, save.EditorOwner, hitProgress < 0f);
                GUIUtility.keyboardControl = id;

                int frame = ADTimelineGUI.MouseFrame(ruler, evt.mousePosition.x, lastFrame);
                PreviewKeyProgress(save.EditorOwner, main, keyDrag.HasKey ? selectedProgress : (float)frame / lastFrame);
                evt.Use();
                return;
            }

            if (type != EventType.MouseDrag || GUIUtility.hotControl != id) return;

            bool hasFrame = keyDrag.TryGetFrame(ruler, evt.mousePosition.x, lastFrame, out int draggedFrame);
            evt.Use();

            if (!hasFrame) return;
            if (!keyDrag.HasKey)
            {
                PreviewKeyProgress(save.EditorOwner, main, (float)draggedFrame / lastFrame);
                return;
            }

            if (!MoveSelectedKey(track, draggedFrame, lastFrame)) return;

            CommitKeyEdit(save, set, analysisClip, track, movedDuringDrag ? null : "Move Hips Step Keyframe");
            movedDuringDrag = true;

            PreviewKeyProgress(save.EditorOwner, main, selectedProgress);
        }

        static float HitStepKey(BumpTrack track, Rect ruler, Event evt)
        {
            if (track == null) return -1f;

            float nearest = -1f;
            float distance = 9f;

            foreach (BumpKey key in track.Keys)
            {
                float x = Mathf.Lerp(ruler.xMin, ruler.xMax, key.Progress);
                if (evt.button == 1)
                {
                    Rect marker = ADTimelineGUI.KeyMarkerRect(Mathf.Round(x), ruler.y + KeyRowOffset + KeyMarkerPadding, KeyMarkerSize);

                    if (ADTimelineGUI.HitKeyMarker(marker, evt.mousePosition, ref distance)) nearest = key.Progress;
                    continue;
                }

                float delta = Mathf.Abs(evt.mousePosition.x - x);

                if (delta >= distance) continue;

                distance = delta;
                nearest = key.Progress;
            }

            return nearest;
        }

        static int FrameAt(float progress, int lastFrame) => Mathf.RoundToInt(Mathf.Clamp01(progress) * lastFrame);

        int SelectedKeyIndex(BumpTrack track)
        {
            if (track == null || selectedProgress < 0f) return -1;

            return track.Keys.FindIndex(key => key.Progress == selectedProgress);
        }

        bool AddKeyAtFrame(BumpTrack track, int frame, int lastFrame)
        {
            frame = Mathf.Clamp(frame, 0, lastFrame);

            int existing = track.Keys.FindIndex(key => FrameAt(key.Progress, lastFrame) == frame);

            if (existing >= 0)
            {
                selectedProgress = track.Keys[existing].Progress;
                return false;
            }

            selectedProgress = (float)frame / lastFrame;
            track.Keys.Add(new BumpKey(selectedProgress));
            track.Keys.Sort((a, b) => a.Progress.CompareTo(b.Progress));

            return true;
        }

        bool MoveSelectedKey(BumpTrack track, int frame, int lastFrame)
        {
            int index = SelectedKeyIndex(track);

            if (index < 0) return false;

            frame = Mathf.Clamp(frame, 0, lastFrame);
            if (FrameAt(selectedProgress, lastFrame) == frame) return false;
            if (track.Keys.Exists(key => FrameAt(key.Progress, lastFrame) == frame)) return false;

            BumpKey key = track.Keys[index];
            key.Progress = (float)frame / lastFrame;
            track.Keys[index] = key;
            track.Keys.Sort((a, b) => a.Progress.CompareTo(b.Progress));

            selectedProgress = key.Progress;

            return true;
        }

        void DrawSelectedKey(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set, AnimationClip analysisClip, BumpTrack track, int lastFrame)
        {
            int index = SelectedKeyIndex(track);

            if (index < 0) return;

            GUILayout.Space(4f);
            int currentFrame = FrameAt(selectedProgress, lastFrame);

            EditorGUILayout.BeginHorizontal();

            EditorGUIUtility.labelWidth = 48;
            int frame = EditorGUILayout.DelayedIntField("Frame:", currentFrame);

            if (frame != currentFrame && MoveSelectedKey(track, frame, lastFrame))
            {
                CommitKeyEdit(save, set, analysisClip, track, "Move Hips Step Keyframe");
                PreviewKeyProgress(save.EditorOwner, main, selectedProgress);
                index = SelectedKeyIndex(track);
            }

            GUILayout.FlexibleSpace();
            BumpKey key = track.Keys[index];

            EditorGUI.BeginChangeCheck();

            EditorGUIUtility.labelWidth = 100;
            key.DepthMultiplier = DrawKeyMultiplier("Bump Depth", "Multiplier of the default bump depth.", key.DepthMultiplier);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            EditorGUIUtility.labelWidth = 90;
            key.DropMultiplier = DrawKeyMultiplier("Bump Drop", "Multiplier of the default drop time.", key.DropMultiplier);
            
            GUILayout.FlexibleSpace();

            EditorGUIUtility.labelWidth = 118;
            key.RecoveryMultiplier = DrawKeyMultiplier("Bump Recovery", "Multiplier of the default recovery time.", key.RecoveryMultiplier);
            EditorGUIUtility.labelWidth = 0;

            EditorGUILayout.EndHorizontal();

            if (!EditorGUI.EndChangeCheck()) return;

            track.Keys[index] = key;

            CommitKeyEdit(save, set, analysisClip, track, "Edit Hips Step Keyframe");
        }

        static float DrawKeyMultiplier(string label, string tooltip, float multiplier)
        {
            float edited = ADFields.FloatField(new GUIContent(label + " (×):", tooltip), multiplier);

            if (float.IsNaN(edited) || float.IsInfinity(edited)) return multiplier;

            return Mathf.Max(0f, edited);
        }

        void CommitKeyEdit(AnimationDesignerSave save, CustomModuleSet set, AnimationClip analysisClip, BumpTrack track, string undoName)
        {
            if (undoName != null) RecordUndo(save, undoName);

            StoreTrack(set, analysisClip, track);

            save._SetDirty();
            GUI.changed = true;

            if (save.EditorOwner) save.EditorOwner.Repaint();
        }

        static void PreviewKeyProgress(AnimationDesignerWindow window, ADClipSettings_Main main, float progress)
        {
            if (!window) return;

            window.RefreshKeyframeTiming();

            float clipStart = window.GetClipLeftTrim();
            float clipEnd = window.GetClipRightTrim(true);
            if (main.ClipTimeReverse) progress = 1f - progress;

            window.PreviewAnimationProgress(Mathf.InverseLerp(clipStart, clipEnd, progress));
        }
    }

}
