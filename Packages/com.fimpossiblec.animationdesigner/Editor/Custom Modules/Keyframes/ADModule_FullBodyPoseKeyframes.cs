using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;
using EOrder = FimpossibleC.AnimationDesigner.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_FullBodyPoseKeyframes : ADCustomModuleBase
    {
        protected virtual string PoseName => "Full Body Pose";
        public override string ModuleTitleName => "Keyframes/" + PoseName + " Keyframes";
        public override bool SupportBlending => true;
        public override bool SupportsDirectPoseSampling => true;

        const string PoseTrackId = "Full Body Pose Track";
        const string ExecutionOrderId = "Execution Order";

        [Serializable]
        protected struct LocalPose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;

            public LocalPose(Transform bone)
            {
                Position = bone.localPosition;
                Rotation = bone.localRotation;
                Scale = bone.localScale;
            }

            public static LocalPose BlendUnclamped(LocalPose a, LocalPose b, float weight)
            {
                return new LocalPose
                {
                    Position = Vector3.LerpUnclamped(a.Position, b.Position, weight),
                    Rotation = Quaternion.SlerpUnclamped(a.Rotation, b.Rotation, weight),
                    Scale = Vector3.LerpUnclamped(a.Scale, b.Scale, weight)
                };
            }

            public void Apply(Transform bone)
            {
                if (!bone.localPosition.Equals(Position)) bone.localPosition = Position;
                if (!bone.localRotation.Equals(Rotation)) bone.localRotation = Rotation;
                if (!bone.localScale.Equals(Scale)) bone.localScale = Scale;
            }
        }

        [Serializable]
        protected struct BonePose
        {
            public string Path;
            public LocalPose Pose;
        }

        [Serializable]
        protected sealed class LimbPose
        {
            public string Name;
            public bool Enabled;
            public List<BonePose> Bones = new List<BonePose>();
        }

        [Serializable]
        protected sealed class PoseKey
        {
            public int Frame;
            public float Blend = 1f;
            public AnimationCurve Transition;
            public List<BonePose> Bones = new List<BonePose>();

            public List<LimbPose> Limbs;

            public bool HasRootPose;
            public Vector3 RootPosition;
            public Quaternion RootRotation;
            public bool ApplyRootPosition;
            public bool ApplyRootRotation;

            [NonSerialized] public AnimationCurve DefaultTransition;
            [NonSerialized] Dictionary<string, LocalPose> posesByPath;

            public void InvalidatePoseCache() => posesByPath = null;

            public Dictionary<string, LocalPose> PosesByPath
            {
                get
                {
                    if (posesByPath != null) return posesByPath;

                    posesByPath = new Dictionary<string, LocalPose>(Bones.Count);

                    foreach (BonePose bone in Bones) posesByPath[bone.Path] = bone.Pose;

                    if (Limbs != null)
                    {
                        foreach (LimbPose limb in Limbs)
                        {
                            if (!limb.Enabled) continue;

                            foreach (BonePose bone in limb.Bones) posesByPath[bone.Path] = bone.Pose;
                        }
                    }

                    return posesByPath;
                }
            }
        }

        [Serializable]
        protected sealed class PoseTrack
        {
            public List<PoseKey> Keys = new List<PoseKey>();
            public List<string> BonePaths;
        }

        PoseTrack cachedTrack;
        string cachedJson;
        int selectedFrame = -1;
        protected int SelectedFrame => selectedFrame;
        ADTimelineGUI.KeyframeDrag keyDrag;
        bool undoRecordedForDrag;
        bool capturingBasePose;

        protected readonly List<(Transform Bone, LocalPose Before, LocalPose Applied)> appliedPose = new List<(Transform, LocalPose, LocalPose)>();
        (Transform Bone, LocalPose Before, LocalPose Applied) appliedRoot;

        EOrder Order(CustomModuleSet set) => (EOrder)GetVariable(ExecutionOrderId, set, (int)EOrder.Last_Override).GetIntValue();

        List<PoseKey> Keys(CustomModuleSet set) => Track(set).Keys;

        protected PoseTrack Track(CustomModuleSet set)
        {
            string json = GetVariable(PoseTrackId, set)?.GetStringValue();

            if (cachedTrack == null || cachedJson != json)
            {
                cachedTrack = string.IsNullOrEmpty(json) ? new PoseTrack() : JsonUtility.FromJson<PoseTrack>(json);
                cachedJson = json;
            }

            return cachedTrack;
        }

        protected void SaveKeys(CustomModuleSet set, AnimationDesignerSave save)
        {
            cachedTrack.Keys.Sort((a, b) => a.Frame.CompareTo(b.Frame));
            cachedJson = JsonUtility.ToJson(cachedTrack);
            ADVariable storage = GetVariable(PoseTrackId, set, "");
            storage.SetValue(cachedJson);
            storage.HideFlag = true;

            save._SetDirty();
        }

        protected virtual PoseKey CapturePose(AnimationDesignerSave save, int frame, PoseKey precedingKey)
        {
            Transform root = save.LatestAnimator;

            if (!root) return null;
            if (save.Armature == null) return null;

            List<Transform> bones = save.GetAllArmatureBonesList;
            bones.Add(save.SkelRootBone);
            bones.Add(save.ReferencePelvis);

            GetRootOrigin(root, out Vector3 originPosition, out Quaternion originRotation);
            Quaternion inverseOrigin = Quaternion.Inverse(originRotation);
            var key = new PoseKey
            {
                Frame = frame,
                HasRootPose = true,
                RootPosition = inverseOrigin * (root.localPosition - originPosition),
                RootRotation = inverseOrigin * root.localRotation
            };

            var paths = new HashSet<string>();

            foreach (Transform bone in bones)
            {
                if (!bone || bone == root) continue;
                if (!bone.IsChildOf(root)) continue;

                string path = AnimationUtility.CalculateTransformPath(bone, root);

                if (paths.Add(path)) key.Bones.Add(new BonePose { Path = path, Pose = new LocalPose(bone) });
            }

            return key.Bones.Count > 0 ? key : null;
        }

        void GetRootOrigin(Transform root, out Vector3 position, out Quaternion rotation)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (window)
            {
                window.GetPoseRootOrigin(root, out position, out rotation);

                return;
            }

            position = Vector3.zero;
            rotation = Quaternion.identity;
        }

        void CaptureKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, int frame, bool sampleBasePose)
        {
            if (!save || !window) return;

            if (sampleBasePose)
            {
                capturingBasePose = true;

                try
                {
                    window.SampleKeyframeForCapture(true);
                }
                finally
                {
                    capturingBasePose = false;
                }
            }

            PoseKey precedingKey = Keys(set).FindLast(item => item.Frame <= frame);
            PoseKey key = CapturePose(save, frame, precedingKey);

            if (key == null)
            {
                if (sampleBasePose) window.PreviewKeyframe(frame);

                return;
            }

            StoreKey(set, save, window, key, "Capture " + PoseName, preserveSettings: true);
        }

        void StoreKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key, string undoName, bool preserveSettings)
        {
            List<PoseKey> keys = Keys(set);
            int existingIndex = keys.FindIndex(item => item.Frame == key.Frame);

            RecordUndo(save, undoName);

            if (existingIndex >= 0)
            {
                if (preserveSettings)
                {
                    PoseKey replaced = keys[existingIndex];
                    key.Blend = replaced.Blend;
                    key.Transition = replaced.Transition;
                    key.ApplyRootPosition = replaced.ApplyRootPosition;
                    key.ApplyRootRotation = replaced.ApplyRootRotation;
                }

                keys[existingIndex] = key;
            }
            else
            {
                keys.Add(key);
            }

            selectedFrame = key.Frame;

            SaveKeys(set, save);
            window.PreviewKeyframe(selectedFrame);
        }

        void RemoveKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, int frame)
        {
            if (!save || !window) return;

            List<PoseKey> keys = Keys(set);
            int index = keys.FindIndex(key => key.Frame == frame);

            if (index < 0) return;

            RecordUndo(save, "Remove " + PoseName + " Keyframe");

            keys.RemoveAt(index);
            if (selectedFrame == frame) selectedFrame = -1;

            SaveKeys(set, save);
            window.PreviewKeyframe(window.CurrentKeyframeIndex);
        }

        internal void ApplyPose(CustomModuleSet set, Transform root, float frame, float progress)
        {
            RestoreAppliedPose();

            if (!root) return;

            float moduleBlend = Mathf.Clamp01(GetEvaluatedBlend(set, progress));

            if (moduleBlend <= 0f) return;

            List<PoseKey> keys = Keys(set);

            if (keys.Count == 0) return;

            int nextIndex = 0;

            while (nextIndex < keys.Count - 1 && frame > keys[nextIndex].Frame) nextIndex++;

            PoseKey previous = keys[Mathf.Max(0, nextIndex - 1)];
            PoseKey next = keys[nextIndex];
            float segmentProgress = Mathf.InverseLerp(previous.Frame, next.Frame, frame);
            float keyBlend = Mathf.Lerp(previous.Blend, next.Blend, segmentProgress) * moduleBlend;

            if (keyBlend <= 0f) return;

            float t = segmentProgress;
            AnimationCurve transition = previous.Transition;

            if (t > 0f && t < 1f && transition != null && transition.length > 0) t = transition.Evaluate(t);

            ApplyRootPose(root, previous, next, t, keyBlend);

            ApplyBones(set, root, previous, next, t, moduleBlend, keyBlend);
        }

        protected virtual void ApplyBones(CustomModuleSet set, Transform root, PoseKey previous, PoseKey next, float t, float moduleBlend, float keyBlend)
        {
            Dictionary<string, LocalPose> from = previous.PosesByPath;
            Dictionary<string, LocalPose> to = next.PosesByPath;

            foreach (var bone in from)
            {
                if (to.TryGetValue(bone.Key, out LocalPose target))
                {
                    ApplyBone(root, bone.Key, LocalPose.BlendUnclamped(bone.Value, target, t), keyBlend);
                }
                else
                {
                    ApplyBone(root, bone.Key, bone.Value, previous.Blend * moduleBlend * (1f - t));
                }
            }

            if (previous == next || t == 0f) return;

            foreach (var bone in to)
            {
                if (!from.ContainsKey(bone.Key)) ApplyBone(root, bone.Key, bone.Value, next.Blend * moduleBlend * t);
            }
        }

        void ApplyRootPose(Transform root, PoseKey previous, PoseKey next, float t, float blend)
        {
            bool fromPosition = previous.HasRootPose && previous.ApplyRootPosition;
            bool toPosition = next.HasRootPose && next.ApplyRootPosition;
            bool fromRotation = previous.HasRootPose && previous.ApplyRootRotation;
            bool toRotation = next.HasRootPose && next.ApplyRootRotation;

            float positionBlend = blend * Mathf.LerpUnclamped(fromPosition ? 1f : 0f, toPosition ? 1f : 0f, t);
            float rotationBlend = blend * Mathf.LerpUnclamped(fromRotation ? 1f : 0f, toRotation ? 1f : 0f, t);

            if (positionBlend == 0f && rotationBlend == 0f) return;

            GetRootOrigin(root, out Vector3 originPosition, out Quaternion originRotation);
            var before = new LocalPose(root);

            if (positionBlend != 0f)
            {
                Vector3 position = fromPosition ? previous.RootPosition : next.RootPosition;

                if (fromPosition && toPosition) position = Vector3.LerpUnclamped(position, next.RootPosition, t);

                Vector3 target = originPosition + originRotation * position;

                root.localPosition = Vector3.LerpUnclamped(before.Position, target, positionBlend);
            }

            if (rotationBlend != 0f)
            {
                Quaternion rotation = fromRotation ? previous.RootRotation : next.RootRotation;

                if (fromRotation && toRotation) rotation = Quaternion.SlerpUnclamped(rotation, next.RootRotation, t);

                Quaternion target = originRotation * rotation;

                root.localRotation = Quaternion.SlerpUnclamped(before.Rotation, target, rotationBlend);
            }

            appliedRoot = (root, before, new LocalPose(root));
        }

        void ApplyBone(Transform root, string path, LocalPose target, float weight)
        {
            if (weight == 0f) return;

            Transform bone = root.Find(path);

            if (!bone) return;

            var before = new LocalPose(bone);
            LocalPose result = LocalPose.BlendUnclamped(before, target, weight);

            result.Apply(bone);
            appliedPose.Add((bone, before, new LocalPose(bone)));
        }

        /// <summary> Remove the previous result from channels the sampler has not overwritten </summary>
        void RestoreAppliedPose(bool restoreRoot = true)
        {
            foreach (var entry in appliedPose) RestorePose(entry.Bone, entry.Before, entry.Applied);

            appliedPose.Clear();

            if (restoreRoot && RestorePose(appliedRoot.Bone, appliedRoot.Before, appliedRoot.Applied))
            {
                if (OwnerWindow) OwnerWindow.RememberPreviewOutput();
            }

            appliedRoot = default;
        }

        static bool RestorePose(Transform bone, LocalPose before, LocalPose applied)
        {
            if (!bone) return false;

            bool restorePosition = !before.Position.Equals(applied.Position) && bone.localPosition.Equals(applied.Position);
            bool restoreRotation = !before.Rotation.Equals(applied.Rotation) && bone.localRotation.Equals(applied.Rotation);
            bool restoreScale = !before.Scale.Equals(applied.Scale) && bone.localScale.Equals(applied.Scale);

            if (restorePosition) bone.localPosition = before.Position;
            if (restoreRotation) bone.localRotation = before.Rotation;
            if (restoreScale) bone.localScale = before.Scale;

            return restorePosition || restoreRotation || restoreScale;
        }

        public override void OnPreUpdateSampling(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set, ref float progress, ref float clipTime)
        {
            base.OnPreUpdateSampling(save, main, set, ref progress, ref clipTime);

            // Preview sampling resets the Animator relative to its scene origin
            RestoreAppliedPose(restoreRoot: OwnerWindow && OwnerWindow.IsExportingAnimation);
        }

        public override void OnAfterAnimationSampling(AnimationDesignerSave save, ADClipSettings_Main main, CustomModuleSet set) => RestoreAppliedPose(restoreRoot: false);

        public override void OnResetState(CustomModuleSet set)
        {
            RestoreAppliedPose();

            base.OnResetState(set);
        }

        public override void OnRemovedFromSave(AnimationDesignerSave save, CustomModuleSet set)
        {
            RestoreAppliedPose();

            base.OnRemovedFromSave(save, set);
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

        void Apply(CustomModuleSet set, AnimationDesignerSave save, float progress, EOrder order)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (capturingBasePose) return;
            if (Order(set) != order) return;
            if (!window) return;
            if (Keys(set).Count == 0) return;

            window.RefreshKeyframeTiming();

            if (window.KeyframeInterval <= 0f) return;

            ApplyPose(set, save.LatestAnimator, window.GetIKKeyframePosition(), progress);
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (!window || !save.LatestAnimator) return;

            window.RefreshKeyframeTiming();

            int frame = Mathf.Clamp(window.CurrentKeyframeIndex, 0, window.LastKeyframeIndex);
            List<PoseKey> keys = Keys(set);
            PoseKey current = keys.Find(key => key.Frame == frame);
            PoseKey selected = keys.Find(key => key.Frame == selectedFrame);
            bool previousEnabled = GUI.enabled;

            EditorGUILayout.BeginHorizontal();

            GUI.enabled = previousEnabled && window.KeyframeInterval > 0f && save.Armature != null;
            string captureLabel = current == null ? "Capture Pose" : "Replace Pose";
            bool capture = GUILayout.Button(new GUIContent(captureLabel, "Save the visible pose at the playhead"), "AnimClipToolbarButton");
            bool captureBase = GUILayout.Button(new GUIContent("Capture Base Pose", "Sample the clip and other enabled modules at the playhead without applying these pose keys"), "AnimClipToolbarButton");

            GUI.enabled = previousEnabled && selected != null;
            bool remove = GUILayout.Button("Remove Keyframe", "AnimClipToolbarButton");
            GUI.enabled = previousEnabled;

            EditorGUILayout.EndHorizontal();

            DrawInlineKeyframeTimeline(set, save, window);

            if (selected != null)
            {
                EditorGUI.BeginChangeCheck();
                float blend = ADFields.Slider(new GUIContent("Key Blend:", "Influence of the captured pose on this keyframe"), selected.Blend, 0f, 1f);

                if (EditorGUI.EndChangeCheck())
                {
                    RecordUndo(save, "Change " + PoseName + " Keyframe");

                    selected.Blend = blend;

                    SaveKeys(set, save);
                    window.ScrubKeyframe(window.CurrentKeyframeIndex);
                }

                DrawPoseSettings(set, save, window, selected);

                PoseKey next = keys.Find(key => key.Frame > selected.Frame);

                if (next != null) DrawTransitionCurve(set, save, window, selected, next);
            }

            EditorGUILayout.Space();
            DrawExecutionSettings(set, save, window);

            if (capture || captureBase) CaptureKey(set, save, window, frame, captureBase);
            if (remove) RemoveKey(set, save, window, selected.Frame);
        }

        protected virtual void DrawExecutionSettings(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            EditorGUI.BeginChangeCheck();
            EOrder order = (EOrder)EditorGUILayout.EnumPopup("Execution Order:", Order(set));

            if (EditorGUI.EndChangeCheck())
            {
                SetVariableWithUndo(save, GetVariable(ExecutionOrderId, set), (int)order, "Change " + PoseName + " Execution Order");

                window.ScrubKeyframe(window.CurrentKeyframeIndex);
            }
        }

        protected virtual void DrawPoseSettings(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key)
        {
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && key.HasRootPose;

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            bool applyPosition = EditorGUILayout.ToggleLeft("Apply Root Position", key.ApplyRootPosition);
            bool applyRotation = EditorGUILayout.ToggleLeft("Apply Root Rotation", key.ApplyRootRotation);
            EditorGUILayout.EndHorizontal();
            bool changed = EditorGUI.EndChangeCheck();

            GUI.enabled = previousEnabled;

            if (!key.HasRootPose) EditorGUILayout.HelpBox("Use Replace Pose to capture the Animator root for this keyframe.", MessageType.Info);
            if (!changed) return;

            RecordUndo(save, "Change " + PoseName + " Root Channels");

            key.ApplyRootPosition = applyPosition;
            key.ApplyRootRotation = applyRotation;

            SaveKeys(set, save);
            window.ScrubKeyframe(window.CurrentKeyframeIndex);
        }

        void DrawTransitionCurve(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key, PoseKey next)
        {
            AnimationCurve stored = key.Transition;

            if (stored == null || stored.length == 0)
            {
                if (key.DefaultTransition == null) key.DefaultTransition = AnimationCurve.Linear(0f, 0f, 1f, 1f);

                stored = key.DefaultTransition;
            }

            AnimationCurve curve = AnimationDesignerWindow.CopyCurve(stored);
            Rect range = ADInlineCurveEditor.GetCurveRange(stored, new Rect(0f, -1f, 1f, 3f));
            GUIContent label = new GUIContent("Transition Curve:", "Blend from this pose to the next, including enabled root channels. X is segment time. Values below 0 or above 1 extrapolate beyond the poses.");

            int frame = key.Frame;

            AnimationCurve ReadCurve()
            {
                set = ADCurveEditorWindow.ResolveCurveModule(window, set);
                if (set == null) return null;

                key = Keys(set).Find(item => item.Frame == frame);
                if (key == null) return null;

                stored = key.Transition ?? AnimationCurve.Linear(0f, 0f, 1f, 1f);

                return stored;
            }

            void ApplyCurve(AnimationCurve edited)
            {
                if (!window || !save) return;
                if (!Keys(set).Contains(key)) return;

                RecordUndo(save, "Edit " + PoseName + " Transition Curve");

                AnimationCurve copy = AnimationDesignerWindow.CopyCurve(edited);
                ADInlineCurveEditor.CopyCurveRange(stored, copy);
                key.Transition = copy;

                SaveKeys(set, save);
                window.ScrubKeyframe(window.CurrentKeyframeIndex);
            }

            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(label).x + 6f;
            Rect rect = EditorGUILayout.GetControlRect();
            Rect clickRect = rect;
            clickRect.xMin += EditorGUIUtility.labelWidth;
            Event evt = Event.current;

            if (GUI.enabled && clickRect.Contains(evt.mousePosition))
            {
                if (evt.type == EventType.ContextClick)
                {
                    evt.Use();

                    float progress = Mathf.InverseLerp(key.Frame, next.Frame, window.CurrentKeyframeIndex);
                    GenericMenu menu = new GenericMenu();
                    AnimationDesignerWindow.AddCurveMenuItems(menu, stored, range, progress, false, ApplyCurve, enableTimeOffset: false);
                    ADCurveEditorWindow.AddDockableOption(menu, window, stored ?? curve, range, ApplyCurve, enablePlayback: false, fieldOwner: key, curveName: label.text, readCurve: ReadCurve);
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

                    ADCurveEditorWindow.Open(window, stored ?? curve, range, ApplyCurve, enablePlayback: false, fieldOwner: key, curveName: label.text, readCurve: ReadCurve);
                }
            }

            EditorGUI.BeginChangeCheck();
            AnimationCurve editedCurve = EditorGUI.CurveField(rect, label, curve, Color.cyan, range);
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUIUtility.labelWidth = labelWidth;

            if (changed) ApplyCurve(editedCurve);
        }

        internal override void DrawKeyframeTrack(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect track)
        {
            int lastFrame = window.LastKeyframeIndex;
            List<PoseKey> keys = Keys(set);

            ADTimelineGUI.DrawRuler(new Rect(background.x, background.y, background.width, 26f), track, lastFrame, window.KeyframeInterval);
            ADTimelineGUI.DrawEventBackground(new Rect(background.x, background.y + 22f, background.width, 24f));

            if (Event.current.type == EventType.Repaint)
            {
                Texture icon = EditorGUIUtility.IconContent("animationkeyframe").image;
                Color previousColor = GUI.color;

                foreach (PoseKey key in keys)
                {
                    if (key.Frame > lastFrame) continue;

                    float x = ADTimelineGUI.FrameX(track, key.Frame, lastFrame);
                    GUI.color = key.Frame == selectedFrame ? new Color(0.3f, 0.65f, 1f) : previousColor;
                    GUI.DrawTexture(ADTimelineGUI.KeyMarkerRect(x, track.y + 26f), icon, ScaleMode.ScaleToFit);
                }

                GUI.color = previousColor;

                float cursor = ADTimelineGUI.FrameX(track, Mathf.Clamp(window.CurrentKeyframeIndex, 0, lastFrame), lastFrame);
                EditorGUI.DrawRect(new Rect(cursor, track.y, 1f, track.height), new Color(0.8f, 0.8f, 0.8f));
            }

            HandleTimeline(set, save, window, background, track, keys, lastFrame);
        }

        void HandleTimeline(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect track, List<PoseKey> keys, int lastFrame)
        {
            Event evt = Event.current;
            int id = GUIUtility.GetControlID(set.GetHashCode(), FocusType.Keyboard, background);
            EventType type = evt.GetTypeForControl(id);

            if (type == EventType.MouseUp && evt.button == 0 && GUIUtility.hotControl == id)
            {
                AnimationDesignerWindow.ReleaseTimelineControl(id, window);
                keyDrag = default;
                undoRecordedForDrag = false;

                evt.Use();
                return;
            }

            if (!GUI.enabled || window.KeyframeInterval <= 0f) return;

            if (selectedFrame >= 0 && ADTimelineGUI.UseDeleteKey(id))
            {
                RemoveKey(set, save, window, selectedFrame);

                return;
            }

            if (type == EventType.MouseDown && background.Contains(evt.mousePosition))
            {
                PoseKey hit = null;
                float nearest = float.MaxValue;

                foreach (PoseKey key in keys)
                {
                    if (key.Frame > lastFrame) continue;

                    float x = ADTimelineGUI.FrameX(track, key.Frame, lastFrame);
                    Rect marker = ADTimelineGUI.KeyMarkerRect(x, track.y + 26f);

                    if (ADTimelineGUI.HitKeyMarker(marker, evt.mousePosition, ref nearest)) hit = key;
                }

                int frame = ADTimelineGUI.MouseFrame(track, evt.mousePosition.x, lastFrame);
                int hitFrame = hit == null ? -1 : hit.Frame;

                if (ADTimelineGUI.HandleKeyActions(background, frame, hitFrame, set, GetType(), () => JsonUtility.ToJson(hit), destination =>
                {
                    if (!window || !save) return;
                    if (!save.LatestAnimator) return;
                    if (Keys(set).Exists(key => key.Frame == destination)) return;

                    window.PreviewKeyframe(destination);
                    CaptureKey(set, save, window, destination, sampleBasePose: true);
                }, (destination, data) =>
                {
                    if (!window || !save) return;

                    PoseKey copied = JsonUtility.FromJson<PoseKey>((string)data);
                    copied.Frame = destination;

                    StoreKey(set, save, window, copied, "Paste " + PoseName + " Keyframe", preserveSettings: false);
                }, () =>
                {
                    selectedFrame = -1;
                    if (window) window.Repaint();
                }, () => RemoveKey(set, save, window, hitFrame))) return;

                if (evt.button != 0) return;

                selectedFrame = hitFrame;
                keyDrag = hit == null ? default : new ADTimelineGUI.KeyframeDrag(evt.mousePosition.x, hitFrame, lastFrame);
                undoRecordedForDrag = false;
                AnimationDesignerWindow.CaptureTimelineControl(id, window, hit == null);
                GUIUtility.keyboardControl = id;

                window.ScrubKeyframe(hit == null ? frame : hitFrame);

                evt.Use();
            }
            else if (type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                bool hasFrame = keyDrag.TryGetFrame(track, evt.mousePosition.x, lastFrame, out int frame);
                evt.Use();

                if (!hasFrame) return;

                if (keyDrag.HasKey) MoveKey(set, save, window, keys, frame);
                else window.ScrubKeyframe(frame, skipUnchangedFrame: true);
            }
        }

        void MoveKey(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, List<PoseKey> keys, int frame)
        {
            if (frame == selectedFrame) return;
            if (keys.Exists(key => key.Frame == frame)) return;

            PoseKey selected = keys.Find(key => key.Frame == selectedFrame);

            if (selected == null) return;

            if (!undoRecordedForDrag)
            {
                if (window.EnableUndo) Undo.RegisterCompleteObjectUndo(save, "Move " + PoseName + " Keyframe");
                undoRecordedForDrag = true;
            }

            selected.Frame = frame;
            selectedFrame = frame;

            SaveKeys(set, save);
            window.ScrubKeyframe(frame);
        }
    }

}
