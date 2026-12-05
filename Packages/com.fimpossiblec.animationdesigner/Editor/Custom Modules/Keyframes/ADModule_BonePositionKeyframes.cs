using FimpossibleC.AnimationDesignerInternal;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;
using EOrder = FimpossibleC.AnimationDesigner.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_BonePositionKeyframes : ADCustomModuleBase
    {
        public override string ModuleTitleName => "Keyframes/Bone Position Keyframes";
        public override bool SupportBlending => true;

        public enum PositionMode { Normal, Additive }

        class PreviewState
        {
            public int SelectedFrame = -1;
            public ADTimelineGUI.KeyframeDrag KeyDrag;
            public Transform BaseBone;
            public Vector3 BasePosition;
            public bool HasBasePose;
            public Vector3 InputPosition;
            public Matrix4x4 PositionSpace;
            public float CurveScale;
            public AnimationCurve[] Sources = new AnimationCurve[3];
            public AnimationCurve[] NormalizedCurves = new AnimationCurve[3];
        }

        readonly Dictionary<CustomModuleSet, PreviewState> previews = new Dictionary<CustomModuleSet, PreviewState>();
        static readonly string[] AxisIDs = new string[] { "Position X", "Position Y", "Position Z", "Key Blend" };
        static readonly string[] AxisLabels = new string[] { "Position X:", "Position Y:", "Position Z:", "Key Blend:" };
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

        bool SeparateAxis(CustomModuleSet set) => GetVariable("Separate Axis", set, false).GetBoolValue();
        PositionMode Mode(CustomModuleSet set) => (PositionMode)GetVariable("Mode", set, 0).GetIntValue();
        EKeyframeSpace Space(CustomModuleSet set) => (EKeyframeSpace)GetVariable("Space", set, (int)EKeyframeSpace.Local).GetIntValue();
        public override EExecutionPriority GetExecutionPriority(CustomModuleSet set) => (EExecutionPriority)GetVariable("Execution Priority", set, (int)EExecutionPriority.Default).GetIntValue();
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
                CapturePositionInput(set, save, state.BaseBone);
                state.BasePosition = state.PositionSpace.inverse.MultiplyPoint3x4(state.InputPosition);
            }
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (!window) return;
            if (!save.LatestAnimator) return;

            window.RefreshKeyframeTiming();

            #region Undo Support
            if (OwnerWindow && OwnerWindow.CanStartUndoCheck()) Undo.RecordObject(save, "Edit bone position keyframes");
            #endregion

            EditorGUI.BeginChangeCheck();
            DrawBoneSelector(set, save, window);
            GUILayout.Space(6);

            DrawSettings(set);
            ADInspectorGUI.DrawUILineCommon();

            DrawKeyButtons(set, save, window);
            DrawInlineKeyframeTimeline(set, save, window);
            GUILayout.Space(4);

            DrawSelectedKey(set, save, window);

            if (SeparateAxis(set))
            {
                ADInspectorGUI.DrawUILineCommon(8);
                DrawAxisCurves(set, window);
            }

            ADInspectorGUI.DrawUILineCommon(8);
            EditorGUILayout.BeginHorizontal();
            GetVariable("Execution Order", set, (int)EOrder.InheritElasticity).SetValue((int)(EOrder)EditorGUILayout.EnumPopup("Execution Order:", Order(set)));
            GetVariable("Execution Priority", set, (int)EExecutionPriority.Default).SetValue((int)(EExecutionPriority)EditorGUILayout.EnumPopup(GetExecutionPriority(set), GUILayout.Width(66)));
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
            {
                save._SetDirty();
                window.Repaint();
            }
        }

        void DrawBoneSelector(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            string selectorID = "KeyframeBone:" + ADFUVH.GetObjectId(this) + ":" + set.GetHashCode();

            if (AnimationDesignerWindow._SelectorHelperId == selectorID && ADSearchable.IsSetted)
            {
                Transform selectedBone = ADSearchable.Get<Transform>();
                AnimationDesignerWindow._SelectorHelperId = "";

                #region Undo Support
                Undo.RecordObject(save, "Select keyframe bone");
                #endregion

                SetBone(set, save, selectedBone);

                save._SetDirty();
                window.Repaint();
            }

            EditorGUILayout.BeginHorizontal();

            Transform current = Bone(set, save);
            Color previousColor = GUI.color;
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            if (current == null) GUI.color = new Color(1f, 1f, 0.6f, 1f);

            EditorGUIUtility.labelWidth = 50;
            Transform selected = (Transform)EditorGUILayout.ObjectField("Bone:", current, typeof(Transform), true);
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (selected != current) SetBone(set, save, selected);

            GUILayout.Space(4);

            bool foldDownClicked = GUILayout.Button(ADGUIResources.Tex_DownFold, EditorStyles.label, ADInspectorGUI._button_w20h18);
            GUI.color = previousColor;

            if (foldDownClicked)
            {
                AnimationDesignerWindow._SelectorHelperId = selectorID;
                Rect rect = AnimationDesignerWindow.GetMenuDropdownRect();

                if (save.LatestAnimator.IsHuman())
                {
                    AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Your Character Model Bone", save.LatestAnimator.GetAnimator(), rect, save.GetNonHumanoidBonesList, true, true, true, "Humanoid Bones/", "Other Bones/");
                }
                else
                {
                    List<Transform> bones = new List<Transform>(save.GetAllArmatureBonesList);

                    if (save.SkelRootBone != null && !bones.Contains(save.SkelRootBone)) bones.Add(save.SkelRootBone);

                    AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", bones, rect, false, save);
                }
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

        internal override void DrawKeyframeTrack(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect rect)
        {
            ADTimelineGUI.DrawRuler(new Rect(background.x, background.y, background.width, 26f), rect, window.LastKeyframeIndex, window.KeyframeInterval);
            ADTimelineGUI.DrawEventBackground(new Rect(background.x, background.y + 22f, background.width, 24f));
            DrawTimelineKeys(set, rect, window);
            HandleTimeline(set, save, rect, window);
        }

        static float FrameX(Rect rect, int frame, int lastFrame) => ADTimelineGUI.FrameX(rect, frame, lastFrame);

        void DrawTimelineKeys(CustomModuleSet set, Rect rect, AnimationDesignerWindow window)
        {
            Color previousColor = GUI.color;
            Texture icon = EditorGUIUtility.IconContent("animationkeyframe").image;

            foreach (int frame in Frames(set))
            {
                if (frame > window.LastKeyframeIndex) continue;

                float x = Mathf.Round(FrameX(rect, frame, window.LastKeyframeIndex));

                GUI.color = State(set).SelectedFrame == frame ? new Color(0.3f, 0.65f, 1f) : new Color(0.6f, 0.6f, 0.6f);
                GUI.DrawTexture(ADTimelineGUI.KeyMarkerRect(x, rect.y + 26f), icon, ScaleMode.ScaleToFit);
            }

            GUI.color = previousColor;

            float cursor = Mathf.Round(FrameX(rect, window.CurrentKeyframeIndex, window.LastKeyframeIndex));
            EditorGUI.DrawRect(new Rect(cursor, rect.y, 1f, rect.height), new Color(0.8f, 0.8f, 0.8f));
        }

        void HandleTimeline(CustomModuleSet set, AnimationDesignerSave save, Rect rect, AnimationDesignerWindow window)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(set.GetHashCode(), FocusType.Keyboard, rect);

            void RemoveTimelineKey(int target)
            {
                if (!window || !save) return;
                if (!Frames(set).Contains(target)) return;

                Undo.RecordObject(save, "Remove Bone Keyframe");
                DeleteFrame(set, target);

                save._SetDirty();
                window.PreviewKeyframe(window.CurrentKeyframeIndex);
            }

            if (State(set).SelectedFrame >= 0 && ADTimelineGUI.UseDeleteKey(id))
            {
                RemoveTimelineKey(State(set).SelectedFrame);

                return;
            }

            int actionFrame = ADTimelineGUI.MouseFrame(rect, e.mousePosition.x, window.LastKeyframeIndex);
            int actionHit = FindTimelineKey(set, rect, e, window.LastKeyframeIndex);

            if (ADTimelineGUI.HandleKeyActions(rect, actionFrame, actionHit, set, GetType(), () => CopyTimelineKey(set, actionHit), destination =>
            {
                if (!window || !save) return;
                if (Frames(set).Contains(destination)) return;

                window.PreviewKeyframe(destination);
                Undo.RecordObject(save, "Add Bone Keyframe");
                AddFrame(set, save, destination);

                save._SetDirty();
                window.PreviewKeyframe(destination);
            }, (destination, data) => PasteTimelineKey(set, save, window, destination, (ADTimelineGUI.CurveKeyCopy)data), () =>
            {
                State(set).SelectedFrame = -1;
                State(set).KeyDrag = default;
                window.Repaint();
                SceneView.RepaintAll();
            }, () => RemoveTimelineKey(actionHit))) return;

            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                int frame = ADTimelineGUI.MouseFrame(rect, e.mousePosition.x, window.LastKeyframeIndex);
                int hit = actionHit;
                PreviewState state = State(set);
                state.KeyDrag = hit >= 0 ? new ADTimelineGUI.KeyframeDrag(e.mousePosition.x, hit, window.LastKeyframeIndex) : default;
                if (hit >= 0) state.SelectedFrame = hit;
                AnimationDesignerWindow.CaptureTimelineControl(id, window, hit < 0);
                GUIUtility.keyboardControl = id;

                window.ScrubKeyframe(hit >= 0 ? hit : frame);
                e.Use();
            }

            HandleTimelineDrag(set, save, rect, window, id);
        }

        ADTimelineGUI.CurveKeyCopy CopyTimelineKey(CustomModuleSet set, int frame)
        {
            var copy = new ADTimelineGUI.CurveKeyCopy();

            for (int axis = 0; axis < 4; axis++)
            {
                AnimationCurve curve = Curve(set, axis);
                int index = KeyIndex(curve, frame);
                copy.Keys[axis] = index >= 0 ? curve[index] : new Keyframe(frame, curve.Evaluate(frame));
                if (index < 0) continue;

                copy.Broken[axis] = AnimationUtility.GetKeyBroken(curve, index);
                copy.Left[axis] = AnimationUtility.GetKeyLeftTangentMode(curve, index);
                copy.Right[axis] = AnimationUtility.GetKeyRightTangentMode(curve, index);
            }

            AnimationCurve transition = TransitionVariable(set, frame)?.GetCurve();
            if (transition != null) copy.Transition = AnimationDesignerWindow.CopyCurve(transition);

            return copy;
        }

        void PasteTimelineKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, int frame, ADTimelineGUI.CurveKeyCopy copy)
        {
            if (!window || !save) return;

            Undo.RecordObject(save, "Paste Bone Keyframe");

            for (int axis = 0; axis < 4; axis++)
            {
                AnimationCurve curve = WritableCurve(set, axis);
                int index = KeyIndex(curve, frame);
                if (index >= 0) curve.RemoveKey(index);

                Keyframe key = copy.Keys[axis];
                key.time = frame;
                index = curve.AddKey(key);
                AnimationUtility.SetKeyBroken(curve, index, copy.Broken[axis]);
                AnimationUtility.SetKeyLeftTangentMode(curve, index, copy.Left[axis]);
                AnimationUtility.SetKeyRightTangentMode(curve, index, copy.Right[axis]);
            }

            SetTransition(set, frame, copy.Transition);
            InvalidateCurves(set);
            State(set).SelectedFrame = frame;

            save._SetDirty();
            window.PreviewKeyframe(frame);
        }

        int FindTimelineKey(CustomModuleSet set, Rect rect, Event e, int lastFrame)
        {
            if (e.type != EventType.MouseDown) return -1;
            if (e.button != 1 && e.mousePosition.y < rect.y + 30f) return -1;

            int nearest = -1;
            float distance = 9f;

            foreach (int frame in Frames(set))
            {
                if (frame > lastFrame) continue;

                float x = FrameX(rect, frame, lastFrame);

                if (e.button == 1)
                {
                    Rect marker = ADTimelineGUI.KeyMarkerRect(Mathf.Round(x), rect.y + 26f);

                    if (ADTimelineGUI.HitKeyMarker(marker, e.mousePosition, ref distance)) nearest = frame;
                    continue;
                }

                float delta = Mathf.Abs(x - e.mousePosition.x);

                if (delta >= distance) continue;

                nearest = frame;
                distance = delta;
            }

            return nearest;
        }

        void HandleTimelineDrag(CustomModuleSet set, AnimationDesignerSave save, Rect rect, AnimationDesignerWindow window, int id)
        {
            Event e = Event.current;

            if (GUIUtility.hotControl != id) return;

            PreviewState state = State(set);

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                AnimationDesignerWindow.ReleaseTimelineControl(id, window);
                state.KeyDrag = default;
                e.Use();
                return;
            }

            if (!GUI.enabled) return;
            if (e.type != EventType.MouseDrag) return;

            bool hasFrame = state.KeyDrag.TryGetFrame(rect, e.mousePosition.x, window.LastKeyframeIndex, out int frame);
            e.Use();

            if (!hasFrame) return;

            if (state.KeyDrag.HasKey)
            {
                if (!MoveFrame(set, frame)) return;

                save._SetDirty();
                window.ScrubKeyframe(frame);
            }
            else
            {
                window.ScrubKeyframe(frame, skipUnchangedFrame: true);
            }
        }

        void DrawKeyButtons(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            bool previousEnabled = GUI.enabled;
            EditorGUILayout.BeginHorizontal();
            GUI.enabled = previousEnabled && Bone(set, save) != null;
            if (GUILayout.Button(new GUIContent(" Add Keyframe", EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add Keyframe"), "AnimClipToolbarButton", GUILayout.MaxWidth(100))) AddFrame(set, save, window.CurrentKeyframeIndex);

            GUI.enabled = previousEnabled && State(set).SelectedFrame >= 0;
            if (GUILayout.Button(new GUIContent(" Remove Keyframe", ADGUIResources.Tex_Remove, " Delete Keyframe"), "AnimClipToolbarButton", GUILayout.MaxWidth(122))) DeleteFrame(set, State(set).SelectedFrame);
            GUI.enabled = previousEnabled;

            EditorGUILayout.EndHorizontal();
        }

        void DrawSettings(CustomModuleSet set)
        {
            EKeyframeSpace space = Space(set);
            GetVariable("Space", set, (int)space);

            EditorGUILayout.BeginHorizontal();
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUIUtility.labelWidth = 50;
            var vMode = GetVariable("Mode", set, 0);
            vMode.SetLayoutOption(GUILayout.MinWidth(120));
            vMode.SetValue((int)(PositionMode)EditorGUILayout.EnumPopup("Mode:", Mode(set), vMode.LayoutOptions));

            GUILayout.Space(9);
            EditorGUI.BeginChangeCheck();
            EKeyframeSpace selectedSpace = (EKeyframeSpace)EditorGUILayout.EnumPopup(new GUIContent("Space:", "Local: relative to the bone parent. World: scene coordinates. Character: relative to the animator root. Additive keys apply position offsets in the selected axes."), space);

            if (EditorGUI.EndChangeCheck())
            {
                GetVariable("Space", set, (int)space).SetValue((int)selectedSpace);
                State(set).HasBasePose = false;
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 90;
            GetVariable("Separate Axis", set, false).SetValue(EditorGUILayout.Toggle(new GUIContent("Separate Axis:", "Enable to control X, Y and Z with separate curves. Disable to interpolate all axes together."), SeparateAxis(set)));
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (SeparateAxis(set)) DrawUnclampedButton(set);

            EditorGUILayout.EndHorizontal();
        }

        void DrawUnclampedButton(CustomModuleSet set)
        {
            ADVariable unclamped = GetVariable("Unclamped", set, false);
            Color previousBackground = GUI.backgroundColor;

            if (unclamped.GetBoolValue()) GUI.backgroundColor = Color.green;

            if (GUILayout.Button(new GUIContent("Unclamped"), ADGUIResources.ButtonStyle, GUILayout.Width(90)))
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
            Vector3 basePosition = state.HasBasePose && state.BaseBone == bone ? state.BasePosition : ADBoneKeyframeSpace.PositionMatrix(Space(set), bone, save.LatestAnimator).inverse.MultiplyPoint3x4(bone.localPosition);
            Vector3 position = Mode(set) == PositionMode.Additive ? Vector3.zero : basePosition;

            SetPosition(set, frame, position);

            SetKey(set, 3, frame, 1f);

            GUI.changed = true;
        }

        void DeleteFrame(CustomModuleSet set, int frame)
        {
            for (int axis = 0; axis < 4; axis++) RemoveKey(set, axis, frame);
            SetTransition(set, frame, null);

            if (State(set).SelectedFrame == frame) State(set).SelectedFrame = -1;
            GUI.changed = true;
        }

        bool MoveFrame(CustomModuleSet set, int frame)
        {
            int previous = State(set).SelectedFrame;

            if (previous < 0) return false;
            if (frame == previous) return false;
            if (Frames(set).Contains(frame)) return false;

            AnimationCurve transition = TransitionVariable(set, previous)?.GetCurve();

            for (int axis = 0; axis < 4; axis++) MoveAxisKey(set, axis, previous, frame);
            SetTransition(set, previous, null);
            SetTransition(set, frame, transition);

            State(set).SelectedFrame = frame;
            GUI.changed = true;

            return true;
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

            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 42f;
            int frame = EditorGUILayout.IntField("Frame:", state.SelectedFrame, GUILayout.Width(95f));
            EditorGUIUtility.labelWidth = 40f;
            float blend = EvaluateBlend(set, state.SelectedFrame);
            EditorGUI.BeginChangeCheck();
            blend = ADFields.Slider("Blend:", blend, 0f, 1f);
            bool blendChanged = EditorGUI.EndChangeCheck();
            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (frame != state.SelectedFrame) MoveFrame(set, Mathf.Clamp(frame, 0, window.LastKeyframeIndex));
            if (blendChanged) SetKey(set, 3, state.SelectedFrame, blend);

            DrawKeyValues(set, save, window);
        }

        void DrawKeyValues(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            int frame = State(set).SelectedFrame;
            Vector3 position = EvaluateAxes(set, frame);

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            position = ADFields.Vector3Field(Space(set) + (Mode(set) == PositionMode.Additive ? " Offset:" : " Position:"), position);
            if (EditorGUI.EndChangeCheck()) SetPosition(set, frame, position);
            DrawCaptureButton(set, save, window);
            EditorGUILayout.EndHorizontal();

            if (!SeparateAxis(set) && Frames(set).Exists(next => next > frame))
            {
                ADVariable transition = TransitionVariable(set, frame, true);
                AnimationCurve curve = AnimationDesignerWindow.CopyCurve(transition.GetCurve());
                GUIContent label = new GUIContent("Transition Curve:", "Interpolation from this key to the next. X is segment progress, Y is interpolation weight. Keep endpoints at (0, 0) and (1, 1) for continuous transitions.");
                float previousLabelWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(label).x + 6f;
                EditorGUI.BeginChangeCheck();

                Rect curveRect = EditorGUILayout.GetControlRect();
                Rect clickRect = curveRect;
                clickRect.xMin += EditorGUIUtility.labelWidth;

                AnimationCurve storedCurve = transition.GetCurve();
                Rect range = ADInlineCurveEditor.GetCurveRange(storedCurve, new Rect(0f, 0f, 1f, 1f));
                System.Action<AnimationCurve> apply = edited =>
                {
                    if (!window || !save) return;

                    if (window.EnableUndo) Undo.RecordObject(save, "Edit Position Transition Curve");

                    AnimationCurve copy = AnimationDesignerWindow.CopyCurve(edited);
                    ADInlineCurveEditor.CopyCurveRange(transition.GetCurve(), copy);
                    transition.SetValue(copy);

                    save._SetDirty();
                    window.ScrubKeyframe(window.CurrentKeyframeIndex);
                };

                Event evt = Event.current;

                if (GUI.enabled && clickRect.Contains(evt.mousePosition))
                {
                    if (evt.type == EventType.ContextClick)
                    {
                        evt.Use();

                        int nextFrame = Frames(set).Find(next => next > frame);
                        float progress = Mathf.InverseLerp(frame, nextFrame, window.CurrentKeyframeIndex);
                        GenericMenu menu = new GenericMenu();
                        AnimationDesignerWindow.AddCurveMenuItems(menu, storedCurve, range, progress, false, apply, enableTimeOffset: false);
                        ADCurveEditorWindow.AddDockableOption(menu, window, storedCurve ?? curve, range, apply, enablePlayback: false, fieldOwner: set, fieldFrame: frame, curveName: label.text);
                        menu.ShowAsContext();
                    }
                    else if (evt.type == EventType.MouseDown && evt.button == 1)
                    {
                        evt.Use();
                    }
                    else if (evt.type == EventType.MouseDown && evt.button == 0)
                    {
                        GUIUtility.keyboardControl = 0;
                        evt.Use();

                        ADCurveEditorWindow.Open(window, storedCurve ?? curve, range, apply, enablePlayback: false, fieldOwner: set, fieldFrame: frame, curveName: label.text);
                    }
                }

                curve = EditorGUI.CurveField(curveRect, label, curve, Color.cyan, range);

                bool changed = EditorGUI.EndChangeCheck();
                EditorGUIUtility.labelWidth = previousLabelWidth;

                if (changed)
                {
                    if (window.EnableUndo) Undo.RecordObject(save, "Edit Position Transition Curve");
                    ADInlineCurveEditor.CopyCurveRange(storedCurve, curve);
                    transition.SetValue(curve);

                    save._SetDirty();
                    window.ScrubKeyframe(window.CurrentKeyframeIndex);
                }
            }
        }

        ADVariable TransitionVariable(CustomModuleSet set, int frame, bool create = false)
        {
            ADVariable variable = GetVariable("Position Transition " + frame, set);

            if (variable == null && create) variable = GetVariable("Position Transition " + frame, set, AnimationCurve.Linear(0f, 0f, 1f, 1f));
            if (variable != null)
            {
                variable.HideFlag = true;
                AnimationCurve curve = variable.GetCurve();

                if (curve == null || curve.length == 0) variable.SetValue(AnimationCurve.Linear(0f, 0f, 1f, 1f));
            }

            return variable;
        }

        void SetTransition(CustomModuleSet set, int frame, AnimationCurve curve)
        {
            ADVariable variable = TransitionVariable(set, frame);
            if (variable != null) set.ModuleVariables.Remove(variable);
            if (curve == null) return;

            TransitionVariable(set, frame, true).SetValue(AnimationDesignerWindow.CopyCurve(curve));
        }

        void DrawCaptureButton(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            PreviewState state = State(set);

            if (Mode(set) != PositionMode.Normal) return;
            if (!state.HasBasePose) return;
            if (state.BaseBone != Bone(set, save)) return;

            Vector3 captured = state.BasePosition;

            if ((EvaluateAxes(set, state.SelectedFrame) - captured).sqrMagnitude < 0.0000000001f) return;

            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Capture Base Animation Position"), ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18)) SetPosition(set, state.SelectedFrame, captured);
        }

        void SetPosition(CustomModuleSet set, int frame, Vector3 position)
        {
            for (int axis = 0; axis < 3; axis++) SetKey(set, axis, frame, position[axis]);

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

            if (index < 0)
            {
                index = curve.AddKey(frame, value);
            }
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
            ADCurveField.Draw(ref state.NormalizedCurves[axis], set, "KeyframeAxis" + axis, AxisLabels[axis], new Rect(0f, range.x, 1f, range.y - range.x), color: color, unboundedY: GetVariable("Unclamped", set, false).GetBoolValue(), refreshPreview: false);

            if (!EditorGUI.EndChangeCheck()) return;

            AnimationCurve edited = ScaleCurve(state.NormalizedCurves[axis], 1f / interval, true);

            GetVariable(AxisIDs[axis], set).SetValue(edited);
            state.Sources[axis] = edited;

            EnsureBlendKeys(set);
        }

        static Vector2 CurveValueRange(AnimationCurve curve)
        {
            Vector2 range = new Vector2(-1f, 1f);

            foreach (Keyframe key in curve.keys)
            {
                range.x = Mathf.Min(range.x, key.value - 0.1f);
                range.y = Mathf.Max(range.y, key.value + 0.1f);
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

        Vector3 EvaluateAxes(CustomModuleSet set, float frame) => new Vector3(Curve(set, 0).EvaluateWithTimeOffset(frame), Curve(set, 1).EvaluateWithTimeOffset(frame), Curve(set, 2).EvaluateWithTimeOffset(frame));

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
            AnimationDesignerWindow window = OwnerWindow;

            if (!bone) return;
            if (!window) return;

            window.RefreshKeyframeTiming();

            if (window.NormalizedKeyframeInterval <= 0f) return;

            CapturePositionInput(set, save, bone);
            ApplyPosition(set, bone, progress / window.NormalizedKeyframeInterval, progress);
        }

        void CapturePositionInput(CustomModuleSet set, AnimationDesignerSave save, Transform bone)
        {
            PreviewState state = State(set);
            state.InputPosition = bone.localPosition;
            state.PositionSpace = ADBoneKeyframeSpace.PositionMatrix(Space(set), bone, save.LatestAnimator);
        }

        void ApplyPosition(CustomModuleSet set, Transform bone, float frame, float progress)
        {
            PreviewState state = State(set);
            state.InputPosition = bone.localPosition;

            Vector3 target = ApplyKeyPosition(set, EvaluatePosition(set, frame));
            float blend = EvaluateBlend(set, frame) * GetEvaluatedBlend(set, progress);

            bone.localPosition = Vector3.LerpUnclamped(state.InputPosition, target, Mathf.Clamp01(blend));
        }

        Vector3 ApplyKeyPosition(CustomModuleSet set, Vector3 position)
        {
            PreviewState state = State(set);

            if (Mode(set) != PositionMode.Additive) return state.PositionSpace.MultiplyPoint3x4(position);

            return state.InputPosition + state.PositionSpace.MultiplyVector(position);
        }

        Vector3 ExtractKeyPosition(CustomModuleSet set, Vector3 localPosition)
        {
            PreviewState state = State(set);
            Matrix4x4 inverseSpace = state.PositionSpace.inverse;

            if (Mode(set) != PositionMode.Additive) return inverseSpace.MultiplyPoint3x4(localPosition);

            return inverseSpace.MultiplyVector(localPosition - state.InputPosition);
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            AnimationDesignerWindow window = OwnerWindow;
            if (!window) return;
            if (!window.S) return;
            if (AnimationDesignerWindow.isBaking) return;

            Transform bone = Bone(set, window.S);
            if (!bone) return;

            PreviewState state = State(set);
            if (!state.HasBasePose) return;

            int frame = state.SelectedFrame >= 0 ? state.SelectedFrame : window.CurrentKeyframeIndex;
            DrawPositionHandle(set, window, bone, frame);
        }

        void DrawPositionHandle(CustomModuleSet set, AnimationDesignerWindow window, Transform bone, int frame)
        {
            Vector3 keyPosition = EvaluateAxes(set, frame);

            if (!Frames(set).Contains(frame)) keyPosition = Mode(set) == PositionMode.Additive ? Vector3.zero : ExtractKeyPosition(set, bone.localPosition);

            Vector3 localPosition = ApplyKeyPosition(set, keyPosition);
            Vector3 worldPosition = bone.parent ? bone.parent.TransformPoint(localPosition) : localPosition;
            Quaternion orientation = Quaternion.identity;

            if (Tools.pivotRotation == PivotRotation.Local)
            {
                Quaternion parentRotation = bone.parent ? bone.parent.rotation : Quaternion.identity;
                orientation = parentRotation * ADBoneKeyframeSpace.Rotation(Space(set), bone, window.S.LatestAnimator);
            }

            Matrix4x4 previousMatrix = Handles.matrix;

            Handles.matrix = Matrix4x4.identity;
            EditorGUI.BeginChangeCheck();
            Vector3 position = Handles.PositionHandle(worldPosition, orientation);
            bool changed = EditorGUI.EndChangeCheck();
            Handles.matrix = previousMatrix;

            if (!changed) return;

            localPosition = bone.parent ? bone.parent.InverseTransformPoint(position) : position;

            StoreHandlePosition(set, window, frame, ExtractKeyPosition(set, localPosition));
        }

        void StoreHandlePosition(CustomModuleSet set, AnimationDesignerWindow window, int frame, Vector3 position)
        {
            #region Undo Support
            Undo.RecordObject(window.S, "Move bone keyframe");
            #endregion

            if (!Frames(set).Contains(frame)) SetKey(set, 3, frame, 1f);

            SetPosition(set, frame, position);
            State(set).SelectedFrame = frame;

            window.S._SetDirty();
            window.ScrubKeyframe(window.CurrentKeyframeIndex);
        }

        Vector3 EvaluatePosition(CustomModuleSet set, float frame)
        {
            if (SeparateAxis(set)) return EvaluateAxes(set, frame);

            List<int> frames = Frames(set);

            if (frames.Count == 0) return Vector3.zero;
            if (frame <= frames[0]) return EvaluateAxes(set, frames[0]);

            for (int i = 1; i < frames.Count; i++)
            {
                if (frame > frames[i]) continue;

                Vector3 previous = EvaluateAxes(set, frames[i - 1]);
                Vector3 next = EvaluateAxes(set, frames[i]);
                float blend = Mathf.InverseLerp(frames[i - 1], frames[i], frame);
                AnimationCurve transition = TransitionVariable(set, frames[i - 1])?.GetCurve();

                if (transition != null && transition.length > 0) blend = transition.Evaluate(blend);

                return Vector3.LerpUnclamped(previous, next, blend);
            }

            return EvaluateAxes(set, frames[frames.Count - 1]);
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
