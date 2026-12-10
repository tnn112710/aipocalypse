using System;
using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_IKCoordsKeyframe : ADCustomModuleBase, IADIKTargetModule
    {
        public override string ModuleTitleName => "Keyframes/IK Coords Keyframe";
        public override bool SupportBlending => true;

        const string LimbEndVariable = "IK Limb End";
        const string LimbNameVariable = "IK Limb Name";
        const string KeysVariable = "IK Coordinate Keys";

        public enum EIKKeyframeMode { None = 0, Set = 1, Additive = 2, SetWorldSpace = 3, AlignTo = 4 }

        [Serializable]
        struct Key
        {
            public int Frame;
            public string AlignReference;
            [NonSerialized] public ADTransformMemory AlignTarget;
            public Vector3 Position;
            public Vector3 Rotation;
            public float Blend;
            public EIKKeyframeMode PositionMode;
            public EIKKeyframeMode RotationMode;
            public float PositionBlend;
            public float RotationBlend;
            public Vector3 HintOffset;
            public float HintBlend;
            public AnimationCurve Transition;

            // Legacy JSON fields retained for migration
            public bool UsePosition;
            public bool UseRotation;
        }

        [Serializable]
        class KeyList
        {
            public int Version;
            public List<Key> Keys = new List<Key>();
        }

        [NonSerialized] int selectedFrame = -1;
        [NonSerialized] Rect transitionCurveRect;

        [NonSerialized] ADTimelineGUI.KeyframeDrag keyDrag;
        [NonSerialized] CustomModuleSet cachedSet;
        [NonSerialized] Transform cachedRoot;
        [NonSerialized] string cachedStorage;
        [NonSerialized] KeyList cachedKeys;

        [NonSerialized] ADArmatureLimb previewLimb;
        [NonSerialized] Pose previewTarget;
        [NonSerialized] Pose previewInput;

        [NonSerialized] ADArmatureLimb previewHintLimb;
        [NonSerialized] Vector3 previewHintInput;
        [NonSerialized] EADIKTargetChannels previewChannels;

        static string LimbEnd(ADArmatureLimb limb)
        {
            if (limb == null) return "";
            if (limb.Bones.Count < 3) return "";

            ADBoneID end = limb.LastBone;

            if (end == null) return "";

            return string.IsNullOrEmpty(end.BonePath) ? end.BoneName : end.BonePath;
        }

        ADArmatureLimb SelectedLimb(AnimationDesignerSave save, CustomModuleSet set)
        {
            string end = GetVariable(LimbEndVariable, set)?.GetStringValue();

            if (string.IsNullOrEmpty(end)) return null;

            string name = GetVariable(LimbNameVariable, set)?.GetStringValue();

            ADArmatureLimb match = null;
            bool multipleMatches = false;

            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (LimbEnd(limb) != end) continue;
                if (limb.GetName == name) return limb;

                multipleMatches |= match != null;
                match = limb;
            }

            return multipleMatches ? null : match;
        }

        static ADTransformMemory ReadAlignTarget(Key key, AnimationDesignerSave save)
        {
            var target = string.IsNullOrEmpty(key.AlignReference) ? new ADTransformMemory() : JsonUtility.FromJson<ADTransformMemory>(key.AlignReference);
            target.Allocate(save, "IK Align " + key.Frame, "Align To:", "Target for this key's aligned position and rotation.");
            if (target.HasRememberedReference) target.InitializeReference(save);

            return target;
        }

        List<Key> Keys(CustomModuleSet set)
        {
            string storage = GetVariable(KeysVariable, set)?.GetStringValue();

            Transform root = S ? S.LatestAnimator : null;
            if (cachedKeys == null || cachedStorage != storage || cachedSet != set || cachedRoot != root)
            {
                cachedKeys = string.IsNullOrEmpty(storage) ? new KeyList { Version = 1 } : JsonUtility.FromJson<KeyList>(storage);
                cachedStorage = storage;
                cachedSet = set;
                cachedRoot = root;

                if (cachedKeys.Version < 1)
                {
                    for (int i = 0; i < cachedKeys.Keys.Count; i++)
                    {
                        Key key = cachedKeys.Keys[i];
                        key.PositionMode = key.UsePosition ? EIKKeyframeMode.Set : EIKKeyframeMode.None;
                        key.RotationMode = key.UseRotation ? EIKKeyframeMode.Set : EIKKeyframeMode.None;
                        key.PositionBlend = 1f;
                        key.RotationBlend = 1f;
                        cachedKeys.Keys[i] = key;
                    }

                    cachedKeys.Version = 1;
                }

                if (cachedKeys.Version < 2)
                {
                    for (int i = 0; i < cachedKeys.Keys.Count; i++)
                    {
                        Key key = cachedKeys.Keys[i];
                        key.HintBlend = 0f;
                        cachedKeys.Keys[i] = key;
                    }

                    cachedKeys.Version = 2;
                }

                string previousTarget = null;
                if (cachedKeys.Version < 3)
                {
                    var shared = set.TransformsMemory?.Find(memory => memory.ID == "IK Align Target");
                    if (shared != null && shared.HasRememberedReference) previousTarget = JsonUtility.ToJson(shared);
                    cachedKeys.Version = 3;
                }

                for (int i = 0; i < cachedKeys.Keys.Count; i++)
                {
                    Key key = cachedKeys.Keys[i];

                    if (previousTarget != null && (key.PositionMode == EIKKeyframeMode.AlignTo || key.RotationMode == EIKKeyframeMode.AlignTo)) key.AlignReference = previousTarget;
                    if (!string.IsNullOrEmpty(key.AlignReference)) key.AlignTarget = ReadAlignTarget(key, S);

                    if (key.Transition == null || key.Transition.length == 0) key.Transition = AnimationCurve.Linear(0f, 0f, 1f, 1f);
                    cachedKeys.Keys[i] = key;
                }
            }

            return cachedKeys.Keys;
        }

        void SaveKeys(AnimationDesignerWindow window, CustomModuleSet set)
        {
            cachedStorage = JsonUtility.ToJson(cachedKeys);
            GetVariable(KeysVariable, set, "").SetValue(cachedStorage);

            window.S._SetDirty();
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (!window) return;
            if (!save.LatestAnimator) return;

            ADArmatureLimb limb = SelectedLimb(save, set);
            DrawLimbSelector(window, save, set, limb);

            if (limb == null) return;

            var ik = GetIKClipSettings(save, main);
            var settings = ik.LimbIKSetups.Find(item => item != null && item.Index == limb.GetIndex);

            if (!main.TurnOnIK || settings == null || !settings.Enabled)
            {
                if (GUILayout.Button("Turn On IK for " + limb.GetName))
                {
                    RecordUndo(save, "Enable Limb IK");

                    settings = ik.GetIKSettingsForLimb(limb, save);
                    settings.Enabled = true;
                    main.TurnOnIK = true;

                    save._SetDirty();
                    window.CheckComponentsInitialization(false);
                    window.PreviewKeyframe(window.CurrentKeyframeIndex);
                }

                return;
            }

            if (!limb.LastBone.T) return;

            window.RefreshKeyframeTiming();

            GUILayout.Space(4);
            DrawKeyButtons(window, set, limb);
            DrawInlineKeyframeTimeline(set, save, window);
            DrawSelectedKey(window, set);
        }

        void DrawLimbSelector(AnimationDesignerWindow window, AnimationDesignerSave save, CustomModuleSet set, ADArmatureLimb selected)
        {
            EditorGUILayout.BeginHorizontal();

            GUILayout.Button(new GUIContent(ADGUIResources.FindIcon("ADPackage/AD_IK")), EditorStyles.label, ADInspectorGUI._button_w20h18);
            EditorGUILayout.PrefixLabel("Limb to Keyframe its IK:");

            bool clicked = GUILayout.Button(selected == null ? "None" : selected.GetName, EditorStyles.popup);

            EditorGUILayout.EndHorizontal();

            if (!clicked) return;

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("None"), selected == null, () => SelectLimb(window, save, set, null));

            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (string.IsNullOrEmpty(LimbEnd(limb))) continue;

                string label = limb.GetName;
                if (save.Limbs.Exists(candidate => candidate != limb && candidate?.GetName == label)) label += " (" + (limb.GetIndex + 1) + ")";

                menu.AddItem(new GUIContent(label), limb == selected, () => SelectLimb(window, save, set, limb));
            }

            menu.ShowAsContext();
        }

        void SelectLimb(AnimationDesignerWindow window, AnimationDesignerSave save, CustomModuleSet set, ADArmatureLimb limb)
        {
            if (!window || window.S != save) return;
            if (limb != null && !save.Limbs.Contains(limb)) return;

            RecordUndo(save, "Select IK Keyframe Limb");

            GetVariable(LimbEndVariable, set, "").SetValue(LimbEnd(limb));
            GetVariable(LimbNameVariable, set, "").SetValue(limb == null ? "" : limb.GetName);
            selectedFrame = -1;
            previewLimb = null;

            save._SetDirty();
            window.PreviewKeyframe(window.CurrentKeyframeIndex);
        }

        void DrawKeyButtons(AnimationDesignerWindow window, CustomModuleSet set, ADArmatureLimb limb)
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(new GUIContent(" Add Keyframe", EditorGUIUtility.IconContent("Animation.AddKeyframe").image, "Add Keyframe"), "AnimClipToolbarButton", GUILayout.MaxWidth(100)))
            {
                int frame = Mathf.Clamp(window.CurrentKeyframeIndex, 0, window.LastKeyframeIndex);
                List<Key> keys = Keys(set);
                selectedFrame = frame;

                if (keys.FindIndex(key => key.Frame == frame) < 0) StoreKey(window, set, NewKey(window.S.LatestAnimator, limb, frame));
            }

            bool previousEnabled = GUI.enabled;
            int index = Keys(set).FindIndex(key => key.Frame == selectedFrame);

            GUI.enabled = previousEnabled && index >= 0;
            bool removeClicked = GUILayout.Button(new GUIContent("Remove Keyframe", ADGUIResources.Tex_Remove, " Delete Keyframe"), "AnimClipToolbarButton", GUILayout.MaxWidth(122));
            GUI.enabled = previousEnabled;

            EditorGUILayout.EndHorizontal();

            if (!removeClicked) return;

            RecordUndo(window.S, "Delete IK Keyframe");

            Keys(set).RemoveAt(index);
            selectedFrame = -1;

            SaveKeys(window, set);
            window.PreviewKeyframe(window.CurrentKeyframeIndex);
        }

        internal override void DrawKeyframeTrack(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect track)
        {
            int lastFrame = window.LastKeyframeIndex;
            List<Key> keys = Keys(set);

            ADTimelineGUI.DrawRuler(new Rect(background.x, background.y, background.width, 26f), track, lastFrame, window.KeyframeInterval);
            ADTimelineGUI.DrawEventBackground(new Rect(background.x, background.y + 22f, background.width, 24f));

            if (Event.current.type == EventType.Repaint)
            {
                Texture icon = EditorGUIUtility.IconContent("animationkeyframe").image;
                Color previousColor = GUI.color;

                foreach (Key key in keys)
                {
                    if (key.Frame > lastFrame) continue;

                    float x = ADTimelineGUI.FrameX(track, key.Frame, lastFrame);
                    GUI.color = key.Frame == selectedFrame ? new Color(0.3f, 0.65f, 1f) : previousColor;
                    GUI.DrawTexture(ADTimelineGUI.KeyMarkerRect(x, track.y + 26f), icon, ScaleMode.ScaleToFit);
                }

                GUI.color = previousColor;

                float cursorX = ADTimelineGUI.FrameX(track, window.CurrentKeyframeIndex, lastFrame);
                EditorGUI.DrawRect(new Rect(cursorX, track.y, 1f, track.height), new Color(0.8f, 0.8f, 0.8f));
            }

            HandleTimeline(window, set, track, keys, lastFrame);
        }

        void HandleTimeline(AnimationDesignerWindow window, CustomModuleSet set, Rect track, List<Key> keys, int lastFrame)
        {
            Event evt = Event.current;
            int id = GUIUtility.GetControlID(set.GetHashCode(), FocusType.Keyboard, track);
            EventType type = evt.GetTypeForControl(id);

            if (type == EventType.MouseUp && evt.button == 0 && GUIUtility.hotControl == id)
            {
                AnimationDesignerWindow.ReleaseTimelineControl(id, window);
                keyDrag = default;
                evt.Use();
                return;
            }

            if (!GUI.enabled) return;

            int actionHit = -1;

            if (type == EventType.MouseDown && evt.mousePosition.y >= track.y + 24f)
            {
                float distance = 9f;

                foreach (Key key in keys)
                {
                    if (key.Frame > lastFrame) continue;

                    float x = ADTimelineGUI.FrameX(track, key.Frame, lastFrame);

                    if (evt.button == 1)
                    {
                        Rect marker = ADTimelineGUI.KeyMarkerRect(x, track.y + 26f);

                        if (ADTimelineGUI.HitKeyMarker(marker, evt.mousePosition, ref distance)) actionHit = key.Frame;
                        continue;
                    }

                    float delta = Mathf.Abs(evt.mousePosition.x - x);
                    if (delta >= distance) continue;

                    distance = delta;
                    actionHit = key.Frame;
                }
            }

            void RemoveTimelineKey(int target)
            {
                if (!window || !window.S) return;
                var keys = Keys(set);
                int index = keys.FindIndex(key => key.Frame == target);
                if (index < 0) return;

                RecordUndo(window.S, "Delete IK Keyframe");
                keys.RemoveAt(index);
                if (selectedFrame == target) selectedFrame = -1;

                SaveKeys(window, set);
                window.PreviewKeyframe(window.CurrentKeyframeIndex);
            }

            if (selectedFrame >= 0 && ADTimelineGUI.UseDeleteKey(id))
            {
                RemoveTimelineKey(selectedFrame);

                return;
            }

            int actionFrame = ADTimelineGUI.MouseFrame(track, evt.mousePosition.x, lastFrame);
            if (ADTimelineGUI.HandleKeyActions(track, actionFrame, actionHit, set, GetType(), () => CopyKey(Keys(set).Find(key => key.Frame == actionHit)), destination =>
            {
                if (!window) return;

                ADArmatureLimb limb = SelectedLimb(window.S, set);
                if (limb == null || !limb.LastBone.T) return;
                if (Keys(set).Exists(key => key.Frame == destination)) return;

                window.PreviewKeyframe(destination);
                StoreKey(window, set, NewKey(window.S.LatestAnimator, limb, destination));
            }, (destination, data) =>
            {
                if (!window) return;

                Key key = CopyKey((Key)data);
                key.AlignTarget = string.IsNullOrEmpty(key.AlignReference) ? null : ReadAlignTarget(key, window.S);
                key.Frame = destination;
                StoreKey(window, set, key);
            }, () =>
            {
                selectedFrame = -1;
                keyDrag = default;
                window.Repaint();
                SceneView.RepaintAll();
            }, () => RemoveTimelineKey(actionHit))) return;

            if (type == EventType.MouseDown && evt.button == 0 && track.Contains(evt.mousePosition))
            {
                int hit = -1;
                float distance = 9f;

                if (evt.mousePosition.y >= track.y + 24f)
                {
                    foreach (Key key in keys)
                    {
                        if (key.Frame > lastFrame) continue;

                        float delta = Mathf.Abs(evt.mousePosition.x - ADTimelineGUI.FrameX(track, key.Frame, lastFrame));

                        if (delta >= distance) continue;

                        distance = delta;
                        hit = key.Frame;
                    }
                }

                keyDrag = hit >= 0 ? new ADTimelineGUI.KeyframeDrag(evt.mousePosition.x, hit, lastFrame) : default;
                selectedFrame = hit;

                AnimationDesignerWindow.CaptureTimelineControl(id, window, hit < 0);
                GUIUtility.keyboardControl = id;
                int frame = ADTimelineGUI.MouseFrame(track, evt.mousePosition.x, lastFrame);
                window.ScrubKeyframe(hit >= 0 ? selectedFrame : frame);
                evt.Use();
            }
            else if (type == EventType.MouseDrag && GUIUtility.hotControl == id)
            {
                bool hasFrame = keyDrag.TryGetFrame(track, evt.mousePosition.x, lastFrame, out int frame);
                evt.Use();

                if (!hasFrame) return;

                if (keyDrag.HasKey) MoveKey(window, set, frame);
                else window.ScrubKeyframe(frame, skipUnchangedFrame: true);
            }
        }

        void DrawSelectedKey(AnimationDesignerWindow window, CustomModuleSet set)
        {
            List<Key> keys = Keys(set);
            int index = keys.FindIndex(key => key.Frame == selectedFrame);

            if (index < 0) return;

            Key selected = keys[index];
            EIKKeyframeMode previousPositionMode = selected.PositionMode;
            EIKKeyframeMode previousRotationMode = selected.RotationMode;

            GUILayout.Space(4);
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 42f;
            int frame = EditorGUILayout.IntField("Frame:", selected.Frame, GUILayout.Width(95f));
            EditorGUIUtility.labelWidth = 80f;
            GUILayout.Space(8);
            selected.Blend = ADFields.Slider("Key Blend:", selected.Blend, 0f, 1f);
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = previousLabelWidth;

            ADInspectorGUI.DrawUILineCommon(8);

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 80f;
            selected.PositionMode = (EIKKeyframeMode)EditorGUILayout.EnumPopup(new GUIContent(" Position:", ADGUIResources.Tex_Movement, "None leaves the input IK target unchanged. Set uses a target relative to the character root. Additive offsets the input target in root space. Set World Space fixes the target at world coordinates. Align To follows the selected transform with a local offset."), selected.PositionMode);
            EditorGUIUtility.labelWidth = 40f;
            GUILayout.Space(8);
            EditorGUIUtility.fieldWidth = 24;
            if (selected.PositionMode == EIKKeyframeMode.None) GUI.color = new Color(1f, 1f, 1f, 0.7f);
            selected.PositionBlend = ADFields.Slider("Blend:", selected.PositionBlend, 0f, 1f);
            GUI.color = Color.white;
            EditorGUIUtility.fieldWidth = 0;
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (selected.PositionMode != EIKKeyframeMode.None)
            {
                if (selected.PositionMode == EIKKeyframeMode.AlignTo) DrawAlignTarget();

                GUIContent positionLabel = new GUIContent(selected.PositionMode == EIKKeyframeMode.AlignTo ? "Align Position Offset:" : selected.PositionMode == EIKKeyframeMode.Additive ? "Position Offset:" : "Target Position:");
                EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(positionLabel).x + 6f;

                EditorGUILayout.BeginHorizontal();
                selected.Position = ADFields.Vector3Field(positionLabel, selected.Position);

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Capture the animation IK position at the playhead, before this module applies its keyframes."), ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18))
                {
                    if (CaptureAnimationPosition(window, set, ref selected)) GUI.changed = true;
                }

                EditorGUILayout.EndHorizontal();
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            ADInspectorGUI.DrawUILineCommon(8);

            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 80f;

            selected.RotationMode = (EIKKeyframeMode)EditorGUILayout.EnumPopup(new GUIContent(" Rotation:", ADGUIResources.Tex_Rotation, "None leaves the input IK rotation unchanged. Set uses a rotation relative to the character root. Additive rotates the input target around root-space axes. Set World Space uses an absolute world rotation. Align To follows the selected transform rotation with a local offset."), selected.RotationMode);
            EditorGUIUtility.labelWidth = 40f;
            GUILayout.Space(8);
            EditorGUIUtility.fieldWidth = 24;
            if (selected.RotationMode == EIKKeyframeMode.None) GUI.color = new Color(1f, 1f, 1f, 0.7f);
            selected.RotationBlend = ADFields.Slider("Blend:", selected.RotationBlend, 0f, 1f);
            
            GUI.color = Color.white;
            EditorGUIUtility.fieldWidth = 0;
            EditorGUILayout.EndHorizontal();

            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (selected.RotationMode != EIKKeyframeMode.None)
            {
                if (selected.RotationMode == EIKKeyframeMode.AlignTo) DrawAlignTarget();

                GUIContent rotationLabel = new GUIContent(selected.RotationMode == EIKKeyframeMode.AlignTo || selected.RotationMode == EIKKeyframeMode.Additive ? "Rotation Offset:" : "Target Rotation:");
                EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(rotationLabel).x + 6f;

                EditorGUILayout.BeginHorizontal();
                selected.Rotation = ADFields.Vector3Field(rotationLabel, selected.Rotation);

                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Refresh, "Capture the animation IK rotation at the playhead, before this module applies its keyframes."), ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18))
                {
                    if (CaptureAnimationRotation(window, set, ref selected)) GUI.changed = true;
                }

                EditorGUILayout.EndHorizontal();
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }

            ADInspectorGUI.DrawUILineCommon(8);

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField(new GUIContent(" Hint Offset:", ADGUIResources.TexTargetingIcon, "Additive knee or elbow hint offset in character space."), GUILayout.Width(110f));
            EditorGUIUtility.labelWidth = 40f;
            selected.HintBlend = ADFields.Slider("Blend:", selected.HintBlend, 0f, 1f);
            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            selected.HintOffset = ADFields.Vector3Field(GUIContent.none, selected.HintOffset);

            bool changed = EditorGUI.EndChangeCheck();

            if (frame != selected.Frame) MoveKey(window, set, Mathf.Clamp(frame, 0, window.LastKeyframeIndex));

            selected.Frame = selectedFrame;

            if (changed)
            {
                ConvertKeyModes(window, set, previousPositionMode, previousRotationMode, ref selected);
                StoreKey(window, set, selected);
            }

            DrawTransitionCurve(window, set, selectedFrame);

            void DrawAlignTarget()
            {
                if (selected.AlignTarget == null)
                {
                    selected.AlignTarget = ReadAlignTarget(selected, window.S);
                    Key cached = keys[index];
                    cached.AlignTarget = selected.AlignTarget;
                    keys[index] = cached;
                }

                if (selected.AlignTarget.DrawGUI())
                {
                    selected.AlignReference = selected.AlignTarget.HasRememberedReference ? JsonUtility.ToJson(selected.AlignTarget) : null;
                    GUI.changed = true;
                }
            }
        }

        static Key CopyKey(Key source)
        {
            source.Transition = AnimationDesignerWindow.CopyCurve(source.Transition);
            source.AlignTarget = null;

            return source;
        }

        static float TransitionProgress(Key from, Key to, float frame)
        {
            if (from.Frame == to.Frame) return 0f;
            if (frame <= from.Frame) return 0f;
            if (frame >= to.Frame) return 1f;

            float progress = Mathf.InverseLerp(from.Frame, to.Frame, frame);

            if (from.Transition == null || from.Transition.length == 0) return progress;

            return from.Transition.Evaluate(progress);
        }

        void DrawTransitionCurve(AnimationDesignerWindow window, CustomModuleSet set, int frame)
        {
            List<Key> keys = Keys(set);
            int index = keys.FindIndex(key => key.Frame == frame);

            if (index < 0) return;
            if (index >= keys.Count - 1) return;

            Key key = keys[index];

            if (key.Transition == null || key.Transition.length == 0)
            {
                key.Transition = AnimationCurve.Linear(0f, 0f, 1f, 1f);
                keys[index] = key;
            }

            AnimationCurve ReadCurve()
            {
                set = ADCurveEditorWindow.ResolveCurveModule(window, set);
                if (set == null) return null;

                var current = Keys(set);
                int currentIndex = current.FindIndex(item => item.Frame == frame);
                if (currentIndex < 0) return null;

                return current[currentIndex].Transition ?? AnimationCurve.Linear(0f, 0f, 1f, 1f);
            }

            AnimationCurve storedCurve = key.Transition;
            AnimationCurve curve = AnimationDesignerWindow.CopyCurve(storedCurve);
            Rect range = ADInlineCurveEditor.GetCurveRange(storedCurve, new Rect(0f, 0f, 1f, 1f));

            GUIContent label = new GUIContent("Transition Curve:", "Interpolation to the next key for position, rotation and hint offset. X is segment progress, Y is interpolation weight. Values outside 0 to 1 allow overshoot.");
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = EditorStyles.label.CalcSize(label).x + 6f;

            Action<AnimationCurve> apply = edited =>
            {
                if (!window || !window.S) return;

                List<Key> currentKeys = Keys(set);
                int currentIndex = currentKeys.FindIndex(current => current.Frame == frame);

                if (currentIndex < 0) return;

                Key current = currentKeys[currentIndex];
                AnimationCurve copy = AnimationDesignerWindow.CopyCurve(edited);
                ADInlineCurveEditor.CopyCurveRange(current.Transition, copy);
                current.Transition = copy;

                StoreKey(window, set, current);
            };

            ADInspectorGUI.DrawUILineCommon(8);

            EditorGUI.BeginChangeCheck();
            Rect clickRect = transitionCurveRect;
            clickRect.xMin += EditorGUIUtility.labelWidth;
            Event evt = Event.current;

            if (GUI.enabled && clickRect.Contains(evt.mousePosition))
            {
                if (evt.type == EventType.ContextClick)
                {
                    evt.Use();

                    float progress = Mathf.InverseLerp(frame, keys[index + 1].Frame, window.CurrentKeyframeIndex);
                    GenericMenu menu = new GenericMenu();
                    AnimationDesignerWindow.AddCurveMenuItems(menu, storedCurve, range, progress, false, apply, enableTimeOffset: false);
                    ADCurveEditorWindow.AddDockableOption(menu, window, storedCurve ?? curve, range, apply, enablePlayback: false, fieldOwner: set, fieldFrame: frame, curveName: label.text, readCurve: ReadCurve);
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

                    ADCurveEditorWindow.Open(window, storedCurve ?? curve, range, apply, enablePlayback: false, fieldOwner: set, fieldFrame: frame, curveName: label.text, readCurve: ReadCurve);
                }
            }

            curve = EditorGUILayout.CurveField(label, curve, Color.cyan, range);
            if (evt.type == EventType.Repaint) transitionCurveRect = GUILayoutUtility.GetLastRect();

            bool changed = EditorGUI.EndChangeCheck();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (changed) apply(curve);
        }

        /// <summary> Capture the freshly sampled IK input before this module applies its keys </summary>
        bool CaptureAnimationPosition(AnimationDesignerWindow window, CustomModuleSet set, ref Key key)
        {
            previewChannels = EADIKTargetChannels.None;
            window.PreviewKeyframe(window.CurrentKeyframeIndex);

            ADArmatureLimb limb = SelectedLimb(window.S, set);

            if (previewLimb != limb) return false;
            if ((previewChannels & EADIKTargetChannels.Position) == 0) return false;

            Transform root = window.S.LatestAnimator;
            Vector3 position = root.TransformPoint(previewInput.position);
            key.Position = EncodePosition(key, root, position, position);

            return true;
        }

        /// <summary> Capture the freshly sampled IK rotation before this module applies its keys </summary>
        bool CaptureAnimationRotation(AnimationDesignerWindow window, CustomModuleSet set, ref Key key)
        {
            previewChannels = EADIKTargetChannels.None;
            window.PreviewKeyframe(window.CurrentKeyframeIndex);

            ADArmatureLimb limb = SelectedLimb(window.S, set);

            if (previewLimb != limb) return false;
            if ((previewChannels & EADIKTargetChannels.Rotation) == 0) return false;

            Transform root = window.S.LatestAnimator;
            Quaternion rotation = root.rotation * previewInput.rotation;
            key.Rotation = EncodeRotation(key, root, rotation, rotation).eulerAngles;

            return true;
        }

        /// <summary> Re-express a key against its freshly sampled input target without changing the resolved pose </summary>
        void ConvertKeyModes(AnimationDesignerWindow window, CustomModuleSet set, EIKKeyframeMode previousPositionMode, EIKKeyframeMode previousRotationMode, ref Key key)
        {
            if (previousPositionMode != key.PositionMode && key.PositionMode == EIKKeyframeMode.AlignTo) key.Position = Vector3.zero;

            bool convertPosition = previousPositionMode != key.PositionMode && previousPositionMode != EIKKeyframeMode.None && key.PositionMode != EIKKeyframeMode.None && key.PositionMode != EIKKeyframeMode.AlignTo;
            if (previousRotationMode != key.RotationMode && key.RotationMode == EIKKeyframeMode.AlignTo) key.Rotation = Vector3.zero;

            bool convertRotation = previousRotationMode != key.RotationMode && previousRotationMode != EIKKeyframeMode.None && key.RotationMode != EIKKeyframeMode.None && key.RotationMode != EIKKeyframeMode.AlignTo;

            if (!convertPosition && !convertRotation) return;

            previewChannels = EADIKTargetChannels.None;
            window.PreviewKeyframe(key.Frame);

            ADArmatureLimb limb = SelectedLimb(window.S, set);
            Transform root = window.S.LatestAnimator;

            bool needsPositionInput = previousPositionMode == EIKKeyframeMode.Additive || key.PositionMode == EIKKeyframeMode.Additive;
            bool needsRotationInput = previousRotationMode == EIKKeyframeMode.Additive || key.RotationMode == EIKKeyframeMode.Additive;
            bool hasPosition = !needsPositionInput || (previewLimb == limb && (previewChannels & EADIKTargetChannels.Position) != 0);
            bool hasRotation = !needsRotationInput || (previewLimb == limb && (previewChannels & EADIKTargetChannels.Rotation) != 0);

            Key previous = key;
            previous.PositionMode = previousPositionMode;
            previous.RotationMode = previousRotationMode;

            if (convertPosition)
            {
                if (hasPosition)
                {
                    Vector3 input = root.TransformPoint(previewInput.position);
                    Vector3 position = ResolvePosition(previous, root, input);
                    key.Position = EncodePosition(key, root, input, position);
                }
                else
                {
                    key.PositionMode = previousPositionMode;
                }
            }

            if (convertRotation)
            {
                if (hasRotation)
                {
                    Quaternion input = root.rotation * previewInput.rotation;
                    Quaternion rotation = ResolveRotation(previous, root, input);
                    key.Rotation = EncodeRotation(key, root, input, rotation).eulerAngles;
                }
                else
                {
                    key.RotationMode = previousRotationMode;
                }
            }

            if ((convertPosition && !hasPosition) || (convertRotation && !hasRotation))
                Debug.LogWarning("[Animation Designer] The IK input target could not be sampled. Enable the module and limb IK before switching modes involving Additive. The unavailable mode change was cancelled to preserve the pose.");
        }

        void MoveKey(AnimationDesignerWindow window, CustomModuleSet set, int frame)
        {
            if (frame == selectedFrame) return;

            List<Key> keys = Keys(set);
            int index = keys.FindIndex(key => key.Frame == selectedFrame);

            if (index < 0) return;
            if (keys.Exists(key => key.Frame == frame)) return;

            RecordUndo(window.S, "Move IK Keyframe");

            Key moved = keys[index];
            moved.Frame = frame;
            keys.RemoveAt(index);
            InsertKey(keys, moved);
            selectedFrame = frame;

            SaveKeys(window, set);
            window.ScrubKeyframe(frame);
        }

        void StoreKey(AnimationDesignerWindow window, CustomModuleSet set, Key key)
        {
            RecordUndo(window.S, "Edit IK Keyframe");

            if (key.Transition == null || key.Transition.length == 0) key.Transition = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            List<Key> keys = Keys(set);
            int index = keys.FindIndex(existing => existing.Frame == key.Frame);

            if (index >= 0) keys[index] = key;
            else InsertKey(keys, key);

            selectedFrame = key.Frame;

            SaveKeys(window, set);
            window.ScrubKeyframe(key.Frame);
        }

        static void InsertKey(List<Key> keys, Key key)
        {
            int index = keys.FindIndex(existing => existing.Frame > key.Frame);

            if (index >= 0) keys.Insert(index, key);
            else keys.Add(key);
        }

        Key NewKey(Transform root, ADArmatureLimb limb, int frame)
        {
            Transform tip = limb.LastBone.T;
            bool cachedPosition = previewLimb == limb && (previewChannels & EADIKTargetChannels.Position) != 0;
            bool cachedRotation = previewLimb == limb && (previewChannels & EADIKTargetChannels.Rotation) != 0;

            return new Key
            {
                Frame = frame,
                Position = cachedPosition ? previewTarget.position : root.InverseTransformPoint(tip.position),
                Rotation = (cachedRotation ? previewTarget.rotation : Quaternion.Inverse(root.rotation) * tip.rotation).eulerAngles,
                Blend = 1f,
                PositionMode = EIKKeyframeMode.Set,
                RotationMode = EIKKeyframeMode.Set,
                PositionBlend = 1f,
                RotationBlend = 1f,
                HintBlend = 0f,
                Transition = AnimationCurve.Linear(0f, 0f, 1f, 1f)
            };
        }

        Vector3 ResolvePosition(Key key, Transform root, Vector3 input)
        {
            if (key.PositionMode == EIKKeyframeMode.None) return input;
            if (key.PositionMode == EIKKeyframeMode.AlignTo)
            {
                ADTransformMemory target = key.AlignTarget;
                if (target == null || !target.IsSet) return input;

                return target.Position + target.TransformDirection(key.Position);
            }

            if (key.PositionMode == EIKKeyframeMode.SetWorldSpace) return key.Position;
            if (key.PositionMode == EIKKeyframeMode.Additive) return input + root.TransformVector(key.Position);

            return root.TransformPoint(key.Position);
        }

        Quaternion ResolveRotation(Key key, Transform root, Quaternion input)
        {
            if (key.RotationMode == EIKKeyframeMode.None) return input;
            if (key.RotationMode == EIKKeyframeMode.AlignTo)
            {
                ADTransformMemory target = key.AlignTarget;
                if (target == null || !target.IsSet) return input;

                return target.Rotation * Quaternion.Euler(key.Rotation);
            }

            if (key.RotationMode == EIKKeyframeMode.SetWorldSpace) return Quaternion.Euler(key.Rotation);

            Quaternion rotation = root.rotation * Quaternion.Euler(key.Rotation);
            if (key.RotationMode == EIKKeyframeMode.Additive) return rotation * Quaternion.Inverse(root.rotation) * input;

            return rotation;
        }

        Vector3 EncodePosition(Key key, Transform root, Vector3 input, Vector3 position)
        {
            if (key.PositionMode == EIKKeyframeMode.AlignTo)
            {
                ADTransformMemory target = key.AlignTarget;
                if (target == null || !target.IsSet) return Vector3.zero;

                return Quaternion.Inverse(target.Rotation) * (position - target.Position);
            }

            if (key.PositionMode == EIKKeyframeMode.SetWorldSpace) return position;
            if (key.PositionMode == EIKKeyframeMode.Additive) return root.InverseTransformVector(position - input);

            return root.InverseTransformPoint(position);
        }

        Quaternion EncodeRotation(Key key, Transform root, Quaternion input, Quaternion rotation)
        {
            if (key.RotationMode == EIKKeyframeMode.AlignTo)
            {
                ADTransformMemory target = key.AlignTarget;
                if (target == null || !target.IsSet) return Quaternion.identity;

                return Quaternion.Inverse(target.Rotation) * rotation;
            }

            if (key.RotationMode == EIKKeyframeMode.SetWorldSpace) return rotation;

            Quaternion local = Quaternion.Inverse(root.rotation) * rotation;
            if (key.RotationMode == EIKKeyframeMode.Additive) local *= Quaternion.Inverse(input) * root.rotation;

            return local;
        }

        /// <summary> Blend resolved endpoint poses against the same input so changes between modes remain continuous </summary>
        void BlendTarget(Key from, Key to, float t, Transform root, float weight, EADIKTargetChannels channels, ref Pose target)
        {
            if ((channels & EADIKTargetChannels.Position) != 0)
            {
                Vector3 input = target.position;
                Vector3 a = Vector3.Lerp(input, ResolvePosition(from, root, input), Mathf.Clamp01(from.Blend) * Mathf.Clamp01(from.PositionBlend));
                Vector3 b = Vector3.Lerp(input, ResolvePosition(to, root, input), Mathf.Clamp01(to.Blend) * Mathf.Clamp01(to.PositionBlend));

                target.position = Vector3.Lerp(input, Vector3.LerpUnclamped(a, b, t), weight);
            }

            if ((channels & EADIKTargetChannels.Rotation) != 0)
            {
                Quaternion input = target.rotation;
                Quaternion a = Quaternion.Slerp(input, ResolveRotation(from, root, input), Mathf.Clamp01(from.Blend) * Mathf.Clamp01(from.RotationBlend));
                Quaternion b = Quaternion.Slerp(input, ResolveRotation(to, root, input), Mathf.Clamp01(to.Blend) * Mathf.Clamp01(to.RotationBlend));

                target.rotation = Quaternion.Slerp(input, Quaternion.SlerpUnclamped(a, b, t), weight);
            }
        }

        void IADIKTargetModule.ApplyIKTarget(ADArmatureLimb limb, CustomModuleSet set, float frame, float progress, float blend, EADIKTargetChannels channels, ref Pose target)
        {
            if (!S || !S.LatestAnimator) return;
            if (SelectedLimb(S, set) != limb) return;

            Transform root = S.LatestAnimator;

            if (channels == EADIKTargetChannels.Hint)
            {
                if (!AnimationDesignerWindow.isBaking)
                {
                    previewHintLimb = limb;
                    previewHintInput = root.InverseTransformPoint(target.position);
                }

                List<Key> hintKeys = Keys(set);

                if (hintKeys.Count == 0) return;

                int nextHint = 0;

                while (nextHint < hintKeys.Count - 1 && hintKeys[nextHint].Frame < frame) nextHint++;

                Key fromHint = hintKeys[Mathf.Max(0, nextHint - 1)];
                Key toHint = hintKeys[nextHint];
                float hintTime = TransitionProgress(fromHint, toHint, frame);

                Vector3 fromOffset = fromHint.HintOffset * Mathf.Clamp01(fromHint.Blend) * Mathf.Clamp01(fromHint.HintBlend);
                Vector3 toOffset = toHint.HintOffset * Mathf.Clamp01(toHint.Blend) * Mathf.Clamp01(toHint.HintBlend);
                Vector3 offset = Vector3.LerpUnclamped(fromOffset, toOffset, hintTime);
                offset *= Mathf.Clamp01(blend * GetEvaluatedBlend(set, progress));
                target.position += root.TransformVector(offset);

                return;
            }

            if (!AnimationDesignerWindow.isBaking)
            {
                if (previewLimb != limb)
                {
                    previewLimb = limb;
                    previewChannels = EADIKTargetChannels.None;
                }

                if ((channels & EADIKTargetChannels.Position) != 0) previewInput.position = root.InverseTransformPoint(target.position);
                if ((channels & EADIKTargetChannels.Rotation) != 0) previewInput.rotation = Quaternion.Inverse(root.rotation) * target.rotation;
            }

            List<Key> keys = Keys(set);
            float weight = Mathf.Clamp01(blend * GetEvaluatedBlend(set, progress));

            if (keys.Count > 0 && weight > 0f)
            {
                int next = 0;

                while (next < keys.Count - 1 && keys[next].Frame < frame) next++;

                Key from = keys[Mathf.Max(0, next - 1)];
                Key to = keys[next];
                float t = TransitionProgress(from, to, frame);

                BlendTarget(from, to, t, root, weight, channels, ref target);
            }

            if (AnimationDesignerWindow.isBaking) return;

            if (previewLimb != limb)
            {
                previewLimb = limb;
                previewChannels = EADIKTargetChannels.None;
            }

            if ((channels & EADIKTargetChannels.Position) != 0) previewTarget.position = root.InverseTransformPoint(target.position);
            if ((channels & EADIKTargetChannels.Rotation) != 0) previewTarget.rotation = Quaternion.Inverse(root.rotation) * target.rotation;

            previewChannels |= channels;
        }

        /// <summary> Edit the selected key's character-space hint offset before blending </summary>
        bool DrawHintHandle(AnimationDesignerWindow window, CustomModuleSet set, ADArmatureLimb limb, Transform root, ref Key key)
        {
            var ik = GetIKClipSettings(window.S, window.Anim_MainSet);
            var limbIK = ik.LimbIKSetups.Find(item => item != null && item.Index == limb.GetIndex && item.Enabled);

            if (limbIK == null) return false;

            int jointIndex = limbIK.IKType == ADClipSettings_IK.IKSet.EIKType.ArmIK ? 2 : 1;
            Vector3 input = root.TransformPoint(previewHintInput);
            Vector3 position = input + root.TransformVector(key.HintOffset);
            Matrix4x4 previousMatrix = Handles.matrix;
            Color previousColor = Handles.color;

            Handles.matrix = Matrix4x4.identity;
            Handles.color = Color.yellow;
            Handles.DrawDottedLine(limb.Bones[jointIndex].pos, position, 4f);

            Color previousLabelColor = EditorStyles.label.normal.textColor;
            EditorStyles.label.normal.textColor = Color.yellow;
            Handles.Label(position, "Hint Offset:", EditorStyles.label);
            EditorStyles.label.normal.textColor = previousLabelColor;

            Quaternion orientation = Tools.pivotRotation == PivotRotation.Local ? root.rotation : Quaternion.identity;
            Handles.color = previousColor;

            EditorGUI.BeginChangeCheck();
            Vector3 edited = ADHandles.PositionHandle(position, orientation, 0.65f, worldScale: true);
            bool changed = EditorGUI.EndChangeCheck();
            Handles.color = previousColor;
            Handles.matrix = previousMatrix;

            if (!changed) return false;

            key.HintOffset = root.InverseTransformVector(edited - input);
            StoreKey(window, set, key);

            return true;
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (AnimationDesignerWindow.isBaking) return;
            if (!window) return;
            if (!set.Enabled) return;

            AnimationDesignerSave save = window.S;
            ADClipSettings_Main main = window.Anim_MainSet;

            if (!save || !save.LatestAnimator) return;
            if (main == null || !main.TurnOnIK) return;

            ADArmatureLimb limb = SelectedLimb(save, set);

            if (limb == null || !limb.LastBone.T) return;

            var ik = GetIKClipSettings(save, main);

            if (!ik.LimbIKSetups.Exists(item => item != null && item.Index == limb.GetIndex && item.Enabled)) return;

            Transform root = save.LatestAnimator;
            int lastFrame = window.LastKeyframeIndex;
            List<Key> keys = Keys(set);
            int index = keys.FindIndex(key => key.Frame == selectedFrame && key.Frame <= lastFrame);

            if (index < 0)
            {
                int frame = Mathf.Clamp(window.CurrentKeyframeIndex, 0, lastFrame);
                index = keys.FindIndex(key => key.Frame == frame);
            }

            Key keyframe = index >= 0 ? keys[index] : NewKey(root, limb, Mathf.Clamp(window.CurrentKeyframeIndex, 0, lastFrame));

            if (index >= 0 && keyframe.Frame == selectedFrame && keyframe.HintBlend > 0f && previewHintLimb == limb)
            {
                if (DrawHintHandle(window, set, limb, root, ref keyframe)) return;
            }

            bool hasInputPosition = previewLimb == limb && (previewChannels & EADIKTargetChannels.Position) != 0;
            bool hasInputRotation = previewLimb == limb && (previewChannels & EADIKTargetChannels.Rotation) != 0;
            Vector3 inputPosition = hasInputPosition ? root.TransformPoint(previewInput.position) : limb.LastBone.T.position;
            Quaternion inputRotation = hasInputRotation ? root.rotation * previewInput.rotation : limb.LastBone.T.rotation;

            Vector3 position = ResolvePosition(keyframe, root, inputPosition);
            Quaternion rotation = ResolveRotation(keyframe, root, inputRotation);
            Vector3 handlePosition = position;
            Quaternion handleRotation = rotation;
            Matrix4x4 previousMatrix = Handles.matrix;

            Handles.matrix = Matrix4x4.identity;
            EditorGUI.BeginChangeCheck();

            if (keyframe.PositionMode != EIKKeyframeMode.None) handlePosition = Handles.PositionHandle(position, Tools.pivotRotation == PivotRotation.Local ? root.rotation : Quaternion.identity);
            if (keyframe.RotationMode != EIKKeyframeMode.None) handleRotation = Handles.RotationHandle(rotation, handlePosition);

            bool changed = EditorGUI.EndChangeCheck();
            Handles.matrix = previousMatrix;

            if (!changed) return;

            bool positionChanged = !handlePosition.Equals(position);
            bool rotationChanged = !handleRotation.Equals(rotation);

            if (!positionChanged && !rotationChanged) return;

            if (index < 0)
            {
                keyframe.PositionMode = positionChanged ? EIKKeyframeMode.Set : EIKKeyframeMode.None;
                keyframe.RotationMode = rotationChanged ? EIKKeyframeMode.Set : EIKKeyframeMode.None;
            }

            if (positionChanged)
            {
                keyframe.Position = EncodePosition(keyframe, root, inputPosition, handlePosition);
            }

            if (rotationChanged)
            {
                keyframe.Rotation = EncodeRotation(keyframe, root, inputRotation, handleRotation).eulerAngles;
            }

            StoreKey(window, set, keyframe);
        }
    }

}
