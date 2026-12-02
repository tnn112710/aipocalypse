using System.Collections.Generic;
using FIMSpace.FEditor;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FIMSpace.AnimationTools.ADClipSettings_CustomModules.CustomModuleSet;
using EOrder = FIMSpace.AnimationTools.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FIMSpace.AnimationTools.CustomModules
{
    public class ADModule_BoneRotationKeyframes : ADCustomModuleBase
    {
        public override string ModuleTitleName => "Keyframes/Bone Rotation Keyframes";
        public override bool SupportBlending => true;

        public enum RotationMode { Normal, Additive }

        class PreviewState
        {
            public int SelectedFrame = -1;
            public bool DraggingKeyframe;
            public Transform BaseBone;
            public Quaternion BaseRotation;
            public bool HasBasePose;
            public Quaternion InputRotation;
            public Quaternion RotationSpace;
            public float CurveScale;
            public AnimationCurve[] Sources = new AnimationCurve[3];
            public AnimationCurve[] NormalizedCurves = new AnimationCurve[3];
        }

        readonly Dictionary<CustomModuleSet, PreviewState> previews = new Dictionary<CustomModuleSet, PreviewState>();
        static readonly string[] AxisIDs = new string[] { "Rotation X", "Rotation Y", "Rotation Z", "Key Blend" };
        static readonly Color[] AxisColors = new Color[] { new Color(1f, 0.35f, 0.35f), new Color(0.4f, 1f, 0.4f), new Color(0.4f, 0.65f, 1f) };

        PreviewState State(CustomModuleSet set)
        {
            if (!previews.TryGetValue(set, out PreviewState state))
            {
                state = new PreviewState();
                previews.Add(set, state);
            }

            return state;
        }

        AnimationCurve Curve(CustomModuleSet set, int axis)
        {
            ADVariable variable = GetVariable(AxisIDs[axis], set);

            if (variable == null) variable = GetVariable(AxisIDs[axis], set, new AnimationCurve());

            return variable.GetCurve();
        }

        bool ShortestRotation(CustomModuleSet set) => GetVariable("Shortest Rotation", set, true).GetBoolValue();
        bool SeparateAxis(CustomModuleSet set) => GetVariable("Separate Axis", set, false).GetBoolValue();
        bool FixedAxisRotation(CustomModuleSet set) => GetVariable("FixedAxisRotation", set, false).GetBoolValue();
        RotationMode Mode(CustomModuleSet set) => (RotationMode)GetVariable("Mode", set, 0).GetIntValue();
        EOrder Order(CustomModuleSet set) => (EOrder)GetVariable("Execution Order", set, (int)EOrder.Last_Override).GetIntValue();

        /// <summary> Detach curve data before editing because module presets share curve references when copied </summary>
        AnimationCurve WritableCurve(CustomModuleSet set, int axis)
        {
            AnimationCurve source = Curve(set, axis);
            AnimationCurve copy = new AnimationCurve(source.keys) { preWrapMode = source.preWrapMode, postWrapMode = source.postWrapMode };
            GetVariable(AxisIDs[axis], set).SetValue(copy);

            return copy;
        }

        Transform Bone(CustomModuleSet set, AnimationDesignerSave save)
        {
            string path = GetVariable("Bone Path", set, "").GetStringValue();

            if (!save.LatestAnimator) return null;
            if (string.IsNullOrEmpty(path)) return null;
            if (path == ".") return save.LatestAnimator;

            return save.LatestAnimator.Find(path);
        }

        public override void OnAfterAnimationSampling(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set)
        {
            if (AnimationDesignerWindow.isBaking) return;

            PreviewState state = State(set);

            state.BaseBone = Bone(set, save);
            state.HasBasePose = state.BaseBone != null;

            if (state.HasBasePose)
            {
                state.BaseRotation = state.BaseBone.localRotation;
                CaptureRotationInput(set, save, state.BaseBone);
            }
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationDesignerWindow window = AnimationDesignerWindow.Get;

            if (!window || !save.LatestAnimator) return;

            window.RefreshKeyframeTiming();
            Undo.RecordObject(save, "Edit bone rotation keyframes");

            EditorGUI.BeginChangeCheck();
            DrawSettings(set);
            FGUI_Inspector.DrawUILineCommon();

            DrawBoneSelector(set, save, window);
            GUILayout.Space(6);

            DrawTimeline(set, save, window);
            GUILayout.Space(4);

            DrawSelectedKey(set, save, window);

            if (SeparateAxis(set))
            {
                FGUI_Inspector.DrawUILineCommon(8);
                DrawAxisCurves(set, window);
            }

            FGUI_Inspector.DrawUILineCommon(8);
            GetVariable("Execution Order", set, (int)EOrder.Last_Override).SetValue((int)(EOrder)EditorGUILayout.EnumPopup("Execution Order", Order(set)));

            if (EditorGUI.EndChangeCheck())
            {
                save._SetDirty();
                window.Repaint();
            }
        }

        void DrawBoneSelector(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Space(2);
            DrawKeyButtons(set, save, window);
            GUILayout.Space(4);

            Transform current = Bone(set, save);
            EditorGUIUtility.labelWidth = 50;
            Transform selected = (Transform)EditorGUILayout.ObjectField("Bone", current, typeof(Transform), true);
            EditorGUIUtility.labelWidth = 0;

            if (selected != current) SetBone(set, save, selected);

            GUILayout.Space(4);

            if (GUILayout.Button(FGUI_Resources.Tex_DownFold, EditorStyles.label, FGUI_Inspector._button_w20h18))
            {
                GenericMenu menu = new GenericMenu();

                foreach (Transform bone in save.GetAllArmatureBonesList)
                {
                    Transform boneRef = bone;

                    if (boneRef == null) continue;

                    menu.AddItem(new GUIContent(AnimationUtility.CalculateTransformPath(boneRef, save.LatestAnimator)), boneRef == current, () =>
                    {
                        Undo.RecordObject(save, "Select keyframe bone");
                        SetBone(set, save, boneRef);
                        save._SetDirty();
                    });
                }

                menu.ShowAsContext();
            }

            EditorGUILayout.EndHorizontal();
        }

        void SetBone(CustomModuleSet set, AnimationDesignerSave save, Transform bone)
        {
            if (bone && bone != save.LatestAnimator && !bone.IsChildOf(save.LatestAnimator)) return;

            string path = bone == save.LatestAnimator ? "." : bone ? AnimationUtility.CalculateTransformPath(bone, save.LatestAnimator) : "";
            GetVariable("Bone Path", set, "").SetValue(path);
            State(set).HasBasePose = false;
        }

        List<int> Frames(CustomModuleSet set)
        {
            SortedSet<int> frames = new SortedSet<int>();

            for (int axis = 0; axis < 3; axis++)
            {
                foreach (Keyframe key in Curve(set, axis).keys) frames.Add(Mathf.RoundToInt(key.time));
            }

            return new List<int>(frames);
        }

        GUIStyle timelineRulerStyle;
        GUIStyle timelineEventStyle;
        GUIStyle timelineLabelStyle;

        void PrepareTimelineStyles()
        {
            if (timelineRulerStyle != null) return;

            timelineRulerStyle = GUI.skin.FindStyle("TimeRulerBackground") ?? EditorStyles.toolbar;
            timelineEventStyle = GUI.skin.FindStyle("AnimationEventBackground") ?? EditorStyles.helpBox;
            timelineLabelStyle = GUI.skin.FindStyle("CurveEditorLabelTickmarks") ?? EditorStyles.miniLabel;
        }

        void DrawTimeline(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            PrepareTimelineStyles();
            Rect background = GUILayoutUtility.GetRect(80f, 46f, GUILayout.ExpandWidth(true));
            Rect rect = background;
            rect.xMin += 12f;
            rect.xMax -= 12f;

            DrawTimelineBackground(background);
            DrawTimelineTicks(rect, window);
            DrawTimelineKeys(set, rect, window);
            HandleTimeline(set, save, rect, window);
        }

        void DrawTimelineBackground(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;

            timelineRulerStyle.Draw(new Rect(rect.x, rect.y, rect.width, 26f), false, false, false, false);
            timelineEventStyle.Draw(new Rect(rect.x, rect.y + 22f, rect.width, 24f), false, false, false, false);
        }

        static int TimelineTickStride(int lastFrame, float width)
        {
            float target = lastFrame / Mathf.Max(1f, width / 55f);
            int scale = 1;

            while (target > scale * 5f) scale *= 10;

            if (target <= scale) return scale;
            if (target <= scale * 2f) return scale * 2;

            return scale * 5;
        }

        void DrawTimelineTicks(Rect rect, AnimationDesignerWindow window)
        {
            int lastFrame = window.LastKeyframeIndex;
            int stride = TimelineTickStride(lastFrame, rect.width);
            int minorStride = Mathf.Max(1, stride / 5);
            Color tickColor = EditorGUIUtility.isProSkin ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.35f, 0.35f, 0.35f);

            for (int frame = 0; frame <= lastFrame; frame += minorStride)
            {
                bool major = frame % stride == 0;
                float x = Mathf.Round(FrameX(rect, frame, lastFrame));
                float height = major ? 15f : 5f;
                EditorGUI.DrawRect(new Rect(x, rect.y + 20f - height, 1f, height), tickColor);

                if (major) DrawTimelineTimeLabel(rect, x, frame, window.KeyframeInterval);
            }
        }

        void DrawTimelineTimeLabel(Rect rect, float x, int frame, float interval)
        {
            float time = frame * interval;
            int seconds = Mathf.FloorToInt(time + 0.00001f);
            int remainder = interval > 0f ? Mathf.RoundToInt((time - seconds) / interval) : 0;
            GUIContent label = new GUIContent(seconds + ":" + remainder.ToString("00"));
            float width = timelineLabelStyle.CalcSize(label).x;

            if (x + width + 3f > rect.xMax + 12f) return;

            GUI.Label(new Rect(x + 3f, rect.y, width, 18f), label, timelineLabelStyle);
        }

        static float FrameX(Rect rect, int frame, int lastFrame) => Mathf.Lerp(rect.x, rect.xMax, frame / (float)Mathf.Max(1, lastFrame));

        void DrawTimelineKeys(CustomModuleSet set, Rect rect, AnimationDesignerWindow window)
        {
            Color previousColor = GUI.color;
            Texture icon = EditorGUIUtility.IconContent("animationkeyframe").image;

            foreach (int frame in Frames(set))
            {
                if (frame > window.LastKeyframeIndex) continue;

                float x = Mathf.Round(FrameX(rect, frame, window.LastKeyframeIndex));
                GUI.color = State(set).SelectedFrame == frame ? new Color(0.3f, 0.65f, 1f) : new Color(0.6f, 0.6f, 0.6f);
                GUI.DrawTexture(new Rect(x - 8f, rect.y + 26f, 16f, 16f), icon, ScaleMode.ScaleToFit);
            }

            GUI.color = previousColor;

            float cursor = Mathf.Round(FrameX(rect, window.CurrentKeyframeIndex, window.LastKeyframeIndex));
            EditorGUI.DrawRect(new Rect(cursor, rect.y, 1f, rect.height), new Color(0.8f, 0.8f, 0.8f));
        }

        void HandleTimeline(CustomModuleSet set, AnimationDesignerSave save, Rect rect, AnimationDesignerWindow window)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, rect);

            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                int frame = MouseFrame(e.mousePosition.x, rect, window.LastKeyframeIndex);
                int hit = e.mousePosition.y >= rect.y + 30f ? FindTimelineKey(set, rect, e.mousePosition.x, window.LastKeyframeIndex) : -1;
                PreviewState state = State(set);
                state.DraggingKeyframe = hit >= 0;
                if (state.DraggingKeyframe) state.SelectedFrame = hit;
                GUIUtility.hotControl = id;

                window.PreviewKeyframe(hit >= 0 ? hit : frame);
                e.Use();
            }

            HandleTimelineDrag(set, save, rect, window, id);
        }

        int FindTimelineKey(CustomModuleSet set, Rect rect, float x, int lastFrame)
        {
            int nearest = -1;
            float distance = 9f;

            foreach (int frame in Frames(set))
            {
                if (frame > lastFrame) continue;

                float delta = Mathf.Abs(FrameX(rect, frame, lastFrame) - x);
                if (delta >= distance) continue;

                nearest = frame;
                distance = delta;
            }

            return nearest;
        }

        static int MouseFrame(float x, Rect rect, int lastFrame) => Mathf.RoundToInt(Mathf.InverseLerp(rect.x, rect.xMax, x) * lastFrame);

        void HandleTimelineDrag(CustomModuleSet set, AnimationDesignerSave save, Rect rect, AnimationDesignerWindow window, int id)
        {
            Event e = Event.current;

            if (GUIUtility.hotControl != id) return;

            if (e.type == EventType.MouseDrag)
            {
                int frame = MouseFrame(e.mousePosition.x, rect, window.LastKeyframeIndex);

                if (State(set).DraggingKeyframe)
                {
                    MoveFrame(set, frame);
                    save._SetDirty();
                    frame = State(set).SelectedFrame;
                }

                window.PreviewKeyframe(frame);
                e.Use();
            }

            if (e.type != EventType.MouseUp) return;

            GUIUtility.hotControl = 0;
            State(set).DraggingKeyframe = false;
            e.Use();
        }

        void DrawKeyButtons(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            bool previousEnabled = GUI.enabled;
            //EditorGUILayout.BeginHorizontal();
            GUI.enabled = previousEnabled && Bone(set, save) != null;
            if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add Keyframe"), "AnimClipToolbarButton", FGUI_Inspector._button_w22h20)) AddFrame(set, save, window.CurrentKeyframeIndex);
            GUILayout.Space(2);
            GUI.enabled = previousEnabled && State(set).SelectedFrame >= 0;
            if (GUILayout.Button(new GUIContent(FGUI_Resources.Tex_Remove, "Delete Keyframe"), "AnimClipToolbarButton", FGUI_Inspector._button_w22h20)) DeleteFrame(set);
            GUI.enabled = previousEnabled;
            //EditorGUILayout.EndHorizontal();
        }

        void DrawSettings(CustomModuleSet set)
        {
            EditorGUILayout.BeginHorizontal();
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUIUtility.labelWidth = 50;
            var vMode = GetVariable("Mode", set, 0);
            vMode.SetLayoutOption(GUILayout.MinWidth(120));
            vMode.SetValue((int)(RotationMode)EditorGUILayout.EnumPopup("Mode", Mode(set), vMode.LayoutOptions));

            if (Mode(set) == RotationMode.Additive) DrawFixedAxisButton(set);

            GUILayout.Space(9);
            EditorGUIUtility.labelWidth = 115;
            GetVariable("Shortest Rotation", set, true).SetValue(EditorGUILayout.Toggle(new GUIContent("Shortest Rotation", "Use the shortest rotation between keyframes. Disable to allow full turns, such as 360 or 720 degrees."), ShortestRotation(set)));

            GUILayout.Space(4); GUILayout.FlexibleSpace();

            EditorGUIUtility.labelWidth = 90;
            GetVariable("Separate Axis", set, false).SetValue(EditorGUILayout.Toggle(new GUIContent("Separate Axis", "Enable to control X, Y and Z with separate curves. Disable to interpolate all axes together."), SeparateAxis(set)));
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (SeparateAxis(set)) DrawUnclampedButton(set);

            EditorGUILayout.EndHorizontal();
        }

        void DrawFixedAxisButton(CustomModuleSet set)
        {
            ADVariable fixedAxis = GetVariable("FixedAxisRotation", set, false);
            Color previousBackground = GUI.backgroundColor;
            if (fixedAxis.GetBoolValue()) GUI.backgroundColor = Color.green;

            if (GUILayout.Button(new GUIContent(FGUI_Resources.Tex_Rotation, "FixedAxisRotation\nApply the rotation offset in the character's axes."), GUILayout.Width(24), GUILayout.Height(19)))
            {
                fixedAxis.SetValue(!fixedAxis.GetBoolValue());
                GUI.changed = true;
            }

            GUI.backgroundColor = previousBackground;
        }

        void DrawUnclampedButton(CustomModuleSet set)
        {
            ADVariable unclamped = GetVariable("Unclamped", set, false);
            Color previousBackground = GUI.backgroundColor;
            if (unclamped.GetBoolValue()) GUI.backgroundColor = Color.green;

            if (GUILayout.Button(new GUIContent("Unclamped"), FGUI_Resources.ButtonStyle, GUILayout.Width(90)))
            {
                unclamped.SetValue(!unclamped.GetBoolValue());
                GUI.changed = true;
            }

            GUI.backgroundColor = previousBackground;
        }

        void AddFrame(CustomModuleSet set, AnimationDesignerSave save, int frame)
        {
            Transform bone = Bone(set, save);

            if (!bone) return;

            State(set).SelectedFrame = frame;
            if (Frames(set).Contains(frame)) return;

            PreviewState state = State(set);
            Quaternion baseRotation = state.HasBasePose && state.BaseBone == bone ? state.BaseRotation : bone.localRotation;
            Vector3 rotation = Mode(set) == RotationMode.Additive ? Vector3.zero : CapturedEuler(set, frame, baseRotation);
            SetRotation(set, frame, rotation);
            SetKey(set, 3, frame, 1f);
            GUI.changed = true;
        }

        void DeleteFrame(CustomModuleSet set)
        {
            int frame = State(set).SelectedFrame;

            for (int axis = 0; axis < 4; axis++) RemoveKey(set, axis, frame);

            State(set).SelectedFrame = -1;
            GUI.changed = true;
        }

        void MoveFrame(CustomModuleSet set, int frame)
        {
            int previous = State(set).SelectedFrame;

            if (previous < 0 || frame == previous) return;
            if (Frames(set).Contains(frame)) return;

            for (int axis = 0; axis < 4; axis++) MoveAxisKey(set, axis, previous, frame);

            State(set).SelectedFrame = frame;
            GUI.changed = true;
        }

        void MoveAxisKey(CustomModuleSet set, int axis, int previous, int frame)
        {
            AnimationCurve curve = WritableCurve(set, axis);
            int index = KeyIndex(curve, previous);

            if (index < 0) return;

            Keyframe key = curve[index];
            key.time = frame;
            curve.MoveKey(index, key);
            InvalidateCurves(set);
        }

        void DrawSelectedKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            PreviewState state = State(set);

            if (state.SelectedFrame < 0) return;

            int frame = EditorGUILayout.IntField("Frame", state.SelectedFrame);
            if (frame != state.SelectedFrame) MoveFrame(set, Mathf.Clamp(frame, 0, window.LastKeyframeIndex));

            DrawKeyValues(set,save,window);
        }

        void DrawKeyValues(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            int frame = State(set).SelectedFrame;
            Vector3 rotation = EvaluateEuler(set, frame);
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            rotation = EditorGUILayout.Vector3Field("Local Rotation", rotation);
            if (EditorGUI.EndChangeCheck()) SetRotation(set, frame, rotation);
            DrawCaptureButton(set,save,window);
            EditorGUILayout.EndHorizontal();

            float blend = EvaluateBlend(set, frame);
            EditorGUI.BeginChangeCheck();
            blend = EditorGUILayout.Slider("Blend (%)", blend * 100f, 0f, 100f) * 0.01f;
            if (EditorGUI.EndChangeCheck()) SetKey(set, 3, frame, blend);
        }

        void DrawCaptureButton(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            PreviewState state = State(set);

            if (Mode(set) != RotationMode.Normal) return;
            if (!state.HasBasePose || state.BaseBone != Bone(set, save)) return;
            Vector3 captured = CapturedEuler(set, state.SelectedFrame, state.BaseRotation);
            if ((EvaluateEuler(set, state.SelectedFrame) - captured).sqrMagnitude < 0.0001f) return;

            if (GUILayout.Button(new GUIContent(FGUI_Resources.Tex_Refresh, "Capture Base Animation Rotation"), FGUI_Resources.ButtonStyle, FGUI_Inspector._button_w20h18)) SetRotation(set, state.SelectedFrame, captured);
        }

        /// <summary> Choose equivalent Euler angles nearest the neighboring keys without changing authored rotations </summary>
        Vector3 CapturedEuler(CustomModuleSet set, int frame, Quaternion rotation)
        {
            Vector3 reference = new Vector3(CaptureReferenceAngle(Curve(set, 0), frame), CaptureReferenceAngle(Curve(set, 1), frame), CaptureReferenceAngle(Curve(set, 2), frame));

            return NearestEuler(rotation, reference);
        }

        static Vector3 NearestEuler(Quaternion rotation, Vector3 reference)
        {
            Vector3 angles = rotation.eulerAngles;
            Vector3 alternate = new Vector3(180f - angles.x, angles.y + 180f, angles.z + 180f);
            angles = UnwrapEuler(angles, reference);
            alternate = UnwrapEuler(alternate, reference);

            if ((alternate - reference).sqrMagnitude < (angles - reference).sqrMagnitude) return alternate;

            return angles;
        }

        static Vector3 UnwrapEuler(Vector3 angles, Vector3 reference)
        {
            for (int axis = 0; axis < 3; axis++) angles[axis] = reference[axis] + Mathf.DeltaAngle(reference[axis], angles[axis]);

            return angles;
        }

        static float CaptureReferenceAngle(AnimationCurve curve, int frame)
        {
            int previous = -1;
            int next = -1;

            for (int i = 0; i < curve.length; i++)
            {
                if (curve[i].time < frame) previous = i;
                else if (curve[i].time > frame)
                {
                    next = i;
                    break;
                }
            }

            return CaptureReferenceAngle(curve, frame, previous, next);
        }

        static float CaptureReferenceAngle(AnimationCurve curve, int frame, int previous, int next)
        {
            if (previous < 0 && next < 0) return curve.length > 0 ? curve[0].value : 0f;
            if (previous < 0) return curve[next].value;
            if (next < 0) return curve[previous].value;

            float progress = Mathf.InverseLerp(curve[previous].time, curve[next].time, frame);

            return Mathf.LerpUnclamped(curve[previous].value, curve[next].value, progress);
        }

        void SetRotation(CustomModuleSet set, int frame, Vector3 rotation)
        {
            for (int axis = 0; axis < 3; axis++) SetKey(set, axis, frame, rotation[axis]);

            GUI.changed = true;
        }

        static int KeyIndex(AnimationCurve curve, int frame)
        {
            for (int i = 0; i < curve.length; i++)
            {
                if (Mathf.Abs(curve[i].time - frame) < 0.001f) return i;
            }

            return -1;
        }

        void SetKey(CustomModuleSet set, int axis, int frame, float value)
        {
            AnimationCurve curve = WritableCurve(set, axis);
            int index = KeyIndex(curve, frame);

            if (index < 0) index = curve.AddKey(frame, value);
            else
            {
                Keyframe key = curve[index];
                key.value = value;
                curve.MoveKey(index, key);
            }

            AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.Linear);
            InvalidateCurves(set);
        }

        void RemoveKey(CustomModuleSet set, int axis, int frame)
        {
            AnimationCurve curve = WritableCurve(set, axis);
            int index = KeyIndex(curve, frame);

            if (index >= 0) curve.RemoveKey(index);

            InvalidateCurves(set);
        }

        void InvalidateCurves(CustomModuleSet set)
        {
            PreviewState state = State(set);

            for (int axis = 0; axis < 3; axis++) state.Sources[axis] = null;
        }

        void DrawAxisCurves(CustomModuleSet set, AnimationDesignerWindow window)
        {
            float interval = window.NormalizedKeyframeInterval;

            if (interval <= 0f) return;

            for (int axis = 0; axis < 3; axis++) DrawAxisCurve(set, axis, interval);
        }

        void DrawAxisCurve(CustomModuleSet set, int axis, float interval)
        {
            PreviewState state = State(set);
            RefreshAxisCurve(set, axis, interval);
            Color color = AxisColors[axis];
            Vector2 range = CurveValueRange(state.NormalizedCurves[axis]);

            EditorGUI.BeginChangeCheck();
            AnimationDesignerWindow.DrawCurve(ref state.NormalizedCurves[axis], AxisIDs[axis], 0, 0f, range.x, 1f, range.y, color.r, color.g, color.b, unboundedY: GetVariable("Unclamped", set, false).GetBoolValue());

            if (!EditorGUI.EndChangeCheck()) return;

            AnimationCurve edited = ScaleCurve(state.NormalizedCurves[axis], 1f / interval, true);
            GetVariable(AxisIDs[axis], set).SetValue(edited);
            state.Sources[axis] = edited;
            EnsureBlendKeys(set);
        }

        static Vector2 CurveValueRange(AnimationCurve curve)
        {
            Vector2 range = new Vector2(-180f, 180f);

            foreach (Keyframe key in curve.keys)
            {
                range.x = Mathf.Min(range.x, key.value - 10f);
                range.y = Mathf.Max(range.y, key.value + 10f);
            }

            return range;
        }

        void RefreshAxisCurve(CustomModuleSet set, int axis, float interval)
        {
            PreviewState state = State(set);
            AnimationCurve source = Curve(set, axis);

            if (state.CurveScale != interval) InvalidateCurves(set);
            state.CurveScale = interval;
            if (ReferenceEquals(state.Sources[axis], source)) return;

            state.NormalizedCurves[axis] = ScaleCurve(source, interval, false);
            state.Sources[axis] = source;
        }

        /// <summary> Convert curve time units while preserving tangent slopes and weighted handles </summary>
        static AnimationCurve ScaleCurve(AnimationCurve source, float scale, bool snap)
        {
            AnimationCurve result = new AnimationCurve { preWrapMode = source.preWrapMode, postWrapMode = source.postWrapMode };

            foreach (Keyframe original in source.keys)
            {
                Keyframe key = original;
                key.time = snap ? Mathf.Max(0, Mathf.RoundToInt(key.time * scale)) : key.time * scale;
                key.inTangent /= scale;
                key.outTangent /= scale;
                int existing = snap ? KeyIndex(result, Mathf.RoundToInt(key.time)) : -1;

                if (existing >= 0) result.RemoveKey(existing);
                result.AddKey(key);
            }

            return result;
        }

        void EnsureBlendKeys(CustomModuleSet set)
        {
            List<int> frames = Frames(set);

            foreach (int frame in frames)
            {
                if (KeyIndex(Curve(set, 3), frame) >= 0) continue;

                SetKey(set, 3, frame, 1f);
            }

            AnimationCurve blend = WritableCurve(set, 3);

            for (int i = blend.length - 1; i >= 0; i--)
            {
                if (!frames.Contains(Mathf.RoundToInt(blend[i].time))) blend.RemoveKey(i);
            }
        }

        Vector3 EvaluateEuler(CustomModuleSet set, float frame) => new Vector3(Curve(set, 0).Evaluate(frame), Curve(set, 1).Evaluate(frame), Curve(set, 2).Evaluate(frame));

        float EvaluateBlend(CustomModuleSet set, float frame)
        {
            AnimationCurve blend = Curve(set, 3);

            if (blend.length == 0) return 1f;

            return Mathf.Clamp01(EvaluateLinear(blend, frame));
        }

        static float EvaluateLinear(AnimationCurve curve, float frame)
        {
            if (curve.length == 0) return 0f;
            if (frame <= curve[0].time) return curve[0].value;

            for (int i = 1; i < curve.length; i++)
            {
                Keyframe next = curve[i];
                if (frame > next.time) continue;

                Keyframe previous = curve[i - 1];
                return Mathf.Lerp(previous.value, next.value, Mathf.InverseLerp(previous.time, next.time, frame));
            }

            return curve[curve.length - 1].value;
        }

        void Apply(CustomModuleSet set, AnimationDesignerSave save, float progress, EOrder order)
        {
            if (Order(set) != order) return;
            if (Curve(set, 0).length + Curve(set, 1).length + Curve(set, 2).length == 0) return;

            Transform bone = Bone(set, save);
            AnimationDesignerWindow window = AnimationDesignerWindow.Get;

            if (!bone || !window) return;

            window.RefreshKeyframeTiming();
            if (window.NormalizedKeyframeInterval <= 0f) return;

            ApplyRotation(set, bone, progress / window.NormalizedKeyframeInterval, progress);
        }

        void ApplyRotation(CustomModuleSet set, Transform bone, float frame, float progress)
        {
            CaptureRotationInput(set, AnimationDesignerWindow.Get.S, bone);
            Quaternion target = ApplyKeyRotation(set, EvaluateRotation(set, frame));

            float blend = EvaluateBlend(set, frame) * GetEvaluatedBlend(set, progress);
            bone.localRotation = Quaternion.SlerpUnclamped(bone.localRotation, target, Mathf.Clamp01(blend));
        }

        void CaptureRotationInput(CustomModuleSet set, AnimationDesignerSave save, Transform bone)
        {
            PreviewState state = State(set);
            Quaternion parentRotation = bone.parent ? bone.parent.rotation : Quaternion.identity;
            state.InputRotation = bone.localRotation;
            state.RotationSpace = Quaternion.Inverse(parentRotation) * save.LatestAnimator.rotation;
        }

        Quaternion ApplyKeyRotation(CustomModuleSet set, Quaternion keyRotation)
        {
            if (Mode(set) != RotationMode.Additive) return keyRotation;

            PreviewState state = State(set);
            if (!FixedAxisRotation(set)) return state.InputRotation * keyRotation;

            return state.RotationSpace * keyRotation * Quaternion.Inverse(state.RotationSpace) * state.InputRotation;
        }

        Quaternion ExtractKeyRotation(CustomModuleSet set, Quaternion localRotation)
        {
            if (Mode(set) != RotationMode.Additive) return localRotation;

            PreviewState state = State(set);
            if (!FixedAxisRotation(set)) return Quaternion.Inverse(state.InputRotation) * localRotation;

            return Quaternion.Inverse(state.RotationSpace) * localRotation * Quaternion.Inverse(state.InputRotation) * state.RotationSpace;
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            AnimationDesignerWindow window = AnimationDesignerWindow.Get;
            if (!window) return;
            if (!window.S) return;
            if (AnimationDesignerWindow.isBaking) return;

            Transform bone = Bone(set, window.S);
            if (!bone) return;

            PreviewState state = State(set);
            if (!state.HasBasePose) return;

            int frame = state.SelectedFrame >= 0 ? state.SelectedFrame : window.CurrentKeyframeIndex;
            DrawRotationHandle(set, window, bone, frame);
        }

        void DrawRotationHandle(CustomModuleSet set, AnimationDesignerWindow window, Transform bone, int frame)
        {
            Quaternion parentRotation = bone.parent ? bone.parent.rotation : Quaternion.identity;
            Quaternion keyRotation = Quaternion.Euler(EvaluateEuler(set, frame));
            if (!Frames(set).Contains(frame)) keyRotation = Mode(set) == RotationMode.Additive ? Quaternion.identity : bone.localRotation;

            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.identity;
            EditorGUI.BeginChangeCheck();
            Quaternion rotation = Handles.RotationHandle(parentRotation * ApplyKeyRotation(set, keyRotation), bone.position);
            bool changed = EditorGUI.EndChangeCheck();
            Handles.matrix = previousMatrix;

            if (!changed) return;

            Quaternion localRotation = Quaternion.Inverse(parentRotation) * rotation;
            StoreHandleRotation(set, window, frame, ExtractKeyRotation(set, localRotation));
        }

        void StoreHandleRotation(CustomModuleSet set, AnimationDesignerWindow window, int frame, Quaternion rotation)
        {
            Undo.RecordObject(window.S, "Rotate bone keyframe");
            Vector3 previous = EvaluateEuler(set, frame);
            Vector3 angles = rotation.eulerAngles;

            for (int axis = 0; axis < 3; axis++) angles[axis] = previous[axis] + Mathf.DeltaAngle(previous[axis], angles[axis]);

            if (!Frames(set).Contains(frame)) SetKey(set, 3, frame, 1f);
            SetRotation(set, frame, angles);
            State(set).SelectedFrame = frame;
            window.S._SetDirty();

            window.PreviewKeyframe(window.CurrentKeyframeIndex);
        }

        /// <summary> Keep curve easing, weighted tangents and overshoot while using the shortest angular interval </summary>
        static float EvaluateAngleCurve(AnimationCurve curve, float frame)
        {
            float value = curve.Evaluate(frame);

            if (curve.length < 2) return value;

            frame = WrapAngleCurveTime(curve, frame);
            if (frame <= curve[0].time || frame >= curve[curve.length - 1].time) return value;

            for (int i = 1; i < curve.length; i++)
            {
                if (frame > curve[i].time) continue;

                return RemapAngleSegment(curve[i - 1].value, curve[i].value, value);
            }

            return value;
        }

        static float RemapAngleSegment(float from, float to, float value)
        {
            float delta = to - from;

            if (Mathf.Abs(delta) <= 180f) return value;

            return from + Mathf.DeltaAngle(from, to) * ((value - from) / delta);
        }

        static float WrapAngleCurveTime(AnimationCurve curve, float frame)
        {
            float start = curve[0].time;
            float end = curve[curve.length - 1].time;
            WrapMode mode = frame < start ? curve.preWrapMode : curve.postWrapMode;

            if (frame >= start && frame <= end) return frame;
            if (mode == WrapMode.Loop) return start + Mathf.Repeat(frame - start, end - start);
            if (mode == WrapMode.PingPong) return start + Mathf.PingPong(frame - start, end - start);

            return frame;
        }

        Quaternion EvaluateRotation(CustomModuleSet set, float frame)
        {
            if (SeparateAxis(set))
            {
                if (!ShortestRotation(set)) return Quaternion.Euler(EvaluateEuler(set, frame));

                return Quaternion.Euler(EvaluateAngleCurve(Curve(set, 0), frame), EvaluateAngleCurve(Curve(set, 1), frame), EvaluateAngleCurve(Curve(set, 2), frame));
            }

            List<int> frames = Frames(set);

            if (frames.Count == 0) return Quaternion.identity;
            if (frame <= frames[0]) return Quaternion.Euler(EvaluateEuler(set, frames[0]));

            for (int i = 1; i < frames.Count; i++)
            {
                if (frame > frames[i]) continue;

                Vector3 previous = EvaluateEuler(set, frames[i - 1]);
                Vector3 next = EvaluateEuler(set, frames[i]);

                float blend = Mathf.InverseLerp(frames[i - 1], frames[i], frame);
                if (!ShortestRotation(set)) return Quaternion.Euler(Vector3.LerpUnclamped(previous, next, blend));

                return Quaternion.Euler(Mathf.LerpAngle(previous.x, next.x, blend), Mathf.LerpAngle(previous.y, next.y, blend), Mathf.LerpAngle(previous.z, next.z, blend));
            }

            return Quaternion.Euler(EvaluateEuler(set, frames[frames.Count - 1]));
        }

        public override void OnBeforeIKUpdate(float progress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnBeforeIKUpdate(progress, deltaTime, save, main, modules, set);
            Apply(set, save, progress, EOrder.BeforeEverything);
        }

        public override void OnInheritElasticnessUpdate(float progress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInheritElasticnessUpdate(progress, deltaTime, save, main, modules, set);
            Apply(set, save, progress, EOrder.InheritElasticity);
        }

        public override void OnInfluenceIKUpdate(float progress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInfluenceIKUpdate(progress, deltaTime, save, main, modules, set);
            Apply(set, save, progress, EOrder.AffectIK);
        }

        public override void OnLastUpdate(float progress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnLastUpdate(progress, deltaTime, save, main, modules, set);
            Apply(set, save, progress, EOrder.Last_Override);
        }
    }
}
