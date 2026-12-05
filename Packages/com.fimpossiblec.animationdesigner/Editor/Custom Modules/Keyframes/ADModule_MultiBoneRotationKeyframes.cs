using System;
using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;
using RotationMode = FimpossibleC.AnimationDesigner.ADModule_BoneRotationKeyframes.RotationMode;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_MultiBoneRotationKeyframes : ADModule_FullBodyPoseKeyframes
    {
        protected override string PoseName => "Multi Bone Rotation";

        RotationMode Mode(CustomModuleSet set) => (RotationMode)GetVariable("Mode", set, (int)RotationMode.Normal).GetIntValue();
        EKeyframeSpace Space(CustomModuleSet set) => (EKeyframeSpace)GetVariable("Space", set, (int)EKeyframeSpace.Local).GetIntValue();

        public override EExecutionPriority GetExecutionPriority(CustomModuleSet set) => (EExecutionPriority)GetVariable("Execution Priority", set, (int)EExecutionPriority.Default).GetIntValue();

        protected override PoseKey CapturePose(AnimationDesignerSave save, int frame, PoseKey precedingKey)
        {
            Transform root = save.LatestAnimator;
            List<string> paths = Track(relevantSet).BonePaths;

            if (!root || paths == null) return null;

            var key = new PoseKey { Frame = frame };

            foreach (string path in paths)
            {
                Transform bone = root.Find(path);

                if (!bone) continue;

                Quaternion rotation = ReadRotation(relevantSet, root, bone, bone.localRotation);
                key.Bones.Add(new BonePose { Path = path, Pose = new LocalPose { Rotation = rotation } });
            }

            return key.Bones.Count > 0 ? key : null;
        }

        Quaternion InputRotation(Transform bone)
        {
            foreach (var entry in appliedPose)
            {
                if (entry.Bone == bone) return entry.Before.Rotation;
            }

            return bone.localRotation;
        }

        Quaternion ReadRotation(CustomModuleSet set, Transform root, Transform bone, Quaternion local)
        {
            EKeyframeSpace space = Space(set);
            Quaternion basis = ADBoneKeyframeSpace.Rotation(space, bone, root);

            if (Mode(set) == RotationMode.Normal) return Quaternion.Inverse(basis) * local;

            Quaternion input = InputRotation(bone);

            if (space == EKeyframeSpace.Local) return Quaternion.Inverse(input) * local;

            return Quaternion.Inverse(basis) * local * Quaternion.Inverse(input) * basis;
        }

        static Quaternion LocalRotation(RotationMode mode, EKeyframeSpace space, Transform root, Transform bone, Quaternion input, Quaternion rotation)
        {
            Quaternion basis = ADBoneKeyframeSpace.Rotation(space, bone, root);

            if (mode == RotationMode.Normal) return basis * rotation;
            if (space == EKeyframeSpace.Local) return input * rotation;

            return basis * rotation * Quaternion.Inverse(basis) * input;
        }

        protected override void ApplyBones(CustomModuleSet set, Transform root, PoseKey previous, PoseKey next, float t, float moduleBlend, float keyBlend)
        {
            List<string> paths = Track(set).BonePaths;

            if (paths == null) return;

            RotationMode mode = Mode(set);
            EKeyframeSpace space = Space(set);

            // Apply ancestors first so world and character rotations use the updated parent
            foreach (string path in paths)
            {
                bool hasFrom = previous.PosesByPath.TryGetValue(path, out LocalPose from);
                bool hasTo = next.PosesByPath.TryGetValue(path, out LocalPose to);

                if (!hasFrom && !hasTo) continue;

                float weight = keyBlend;
                Quaternion rotation;

                if (hasFrom && hasTo)
                {
                    rotation = Quaternion.SlerpUnclamped(from.Rotation, to.Rotation, t);
                }
                else
                {
                    rotation = hasFrom ? from.Rotation : to.Rotation;
                    weight = moduleBlend * (hasFrom ? previous.Blend * (1f - t) : next.Blend * t);
                }

                if (weight == 0f) continue;

                Transform bone = root.Find(path);

                if (!bone) continue;

                var before = new LocalPose(bone);
                Quaternion target = LocalRotation(mode, space, root, bone, before.Rotation, rotation);
                bone.localRotation = Quaternion.SlerpUnclamped(before.Rotation, target, weight);

                appliedPose.Add((bone, before, new LocalPose(bone)));
            }
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (!window || !save.LatestAnimator) return;
            if (save.Armature == null) return;

            DrawBoneList(set, save, window);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            float previousWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 48f;
            RotationMode mode = (RotationMode)EditorGUILayout.EnumPopup("Mode:", Mode(set));
            EKeyframeSpace space = (EKeyframeSpace)EditorGUILayout.EnumPopup("Space:", Space(set));
            EditorGUIUtility.labelWidth = previousWidth;
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
            {
                RecordUndo(save, "Change Multi Bone Rotation Settings");
                GetVariable("Mode", set).SetValue((int)mode);
                GetVariable("Space", set).SetValue((int)space);

                save._SetDirty();
                window.ScrubKeyframe(window.CurrentKeyframeIndex);
            }

            ADInspectorGUI.DrawUILineCommon();
            base.InspectorGUI_ModuleBody(progress, main, save, modules, set);
        }

        protected override void DrawExecutionSettings(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            EditorGUILayout.BeginHorizontal();
            float previousWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 106f;
            base.DrawExecutionSettings(set, save, window);
            EditorGUIUtility.labelWidth = previousWidth;

            EditorGUI.BeginChangeCheck();
            EExecutionPriority priority = (EExecutionPriority)EditorGUILayout.EnumPopup(GetExecutionPriority(set), GUILayout.Width(66f));
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
            {
                SetVariableWithUndo(save, GetVariable("Execution Priority", set), (int)priority, "Change Multi Bone Rotation Priority");
                window.ScrubKeyframe(window.CurrentKeyframeIndex);
            }
        }

        void DrawBoneList(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            List<string> paths = Track(set).BonePaths;
            int count = paths == null ? 0 : paths.Count;
            string selector = "MultiBoneRotation:" + ADFUVH.GetObjectId(this) + ":" + set.GetHashCode() + ":";
            string editedPath = null;
            Transform replacement = null;

            EditorGUILayout.LabelField("Bones", EditorStyles.boldLabel);

            for (int i = 0; i <= count; i++)
            {
                bool adding = i == count;
                string path = adding ? null : paths[i];
                Transform bone = adding ? null : save.LatestAnimator.Find(path);
                string rowSelector = selector + (adding ? "add" : "bone/" + path);

                EditorGUILayout.BeginHorizontal();
                float previousWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = adding ? 70f : 50f;

                var label = new GUIContent(adding ? "Add Bone:" : "Bone:", path);
                Transform selected = (Transform)EditorGUILayout.ObjectField(label, bone, typeof(Transform), true);
                EditorGUIUtility.labelWidth = previousWidth;

                GUILayout.Space(4f);
                if (GUILayout.Button(ADGUIResources.Tex_DownFold, EditorStyles.label, ADInspectorGUI._button_w20h18)) OpenBoneSelector(save, rowSelector);

                if (AnimationDesignerWindow._SelectorHelperId == rowSelector && ADSearchable.IsSetted)
                {
                    selected = ADSearchable.Get<Transform>();
                    AnimationDesignerWindow._SelectorHelperId = "";
                }

                bool remove = !adding && GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18);
                EditorGUILayout.EndHorizontal();

                if (!remove && selected == bone) continue;

                editedPath = path;
                replacement = remove ? null : selected;
            }

            if (editedPath == null && !replacement) return;

            bool removing = !replacement;

            // Changing the row count between Layout and Repaint invalidates the current layout
            window.QueueEditorEvent(() =>
            {
                if (!this || !save || window.S != save || relevantSet != set) return;
                if (!removing && !replacement) return;

                if (ChangeBone(set, save, editedPath, replacement)) window.ScrubKeyframe(window.CurrentKeyframeIndex);
            });

            window.Repaint();
        }

        static void OpenBoneSelector(AnimationDesignerSave save, string selector)
        {
            AnimationDesignerWindow._SelectorHelperId = selector;
            Rect rect = AnimationDesignerWindow.GetMenuDropdownRect();
            Transform root = save.LatestAnimator;

            if (root.IsHuman())
            {
                AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Your Character Model Bone", root.GetAnimator(), rect, save.GetNonHumanoidBonesList, true, true, true);

                return;
            }

            List<Transform> bones = save.GetAllArmatureBonesList;

            if (save.SkelRootBone && !bones.Contains(save.SkelRootBone)) bones.Add(save.SkelRootBone);

            AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", bones, rect, false, save);
        }

        bool ChangeBone(CustomModuleSet set, AnimationDesignerSave save, string oldPath, Transform replacement)
        {
            PoseTrack track = Track(set);
            Transform root = save.LatestAnimator;
            string newPath = null;

            if (replacement)
            {
                if (replacement == root || !replacement.IsChildOf(root)) return false;

                newPath = AnimationUtility.CalculateTransformPath(replacement, root);

                if (track.BonePaths != null && track.BonePaths.Contains(newPath)) return false;
            }

            if (oldPath == null && newPath == null) return false;
            if (oldPath != null && (track.BonePaths == null || !track.BonePaths.Contains(oldPath))) return false;

            RecordUndo(save, "Change Rotation Keyframe Bone");

            if (oldPath != null)
            {
                track.BonePaths.Remove(oldPath);

                foreach (PoseKey key in track.Keys)
                {
                    int index = key.Bones.FindIndex(item => item.Path == oldPath);

                    if (index < 0) continue;

                    if (newPath == null)
                    {
                        key.Bones.RemoveAt(index);
                    }
                    else
                    {
                        BonePose pose = key.Bones[index];
                        pose.Path = newPath;
                        key.Bones[index] = pose;
                    }

                    key.InvalidatePoseCache();
                }
            }

            if (newPath != null)
            {
                if (track.BonePaths == null) track.BonePaths = new List<string>();

                track.BonePaths.Add(newPath);
                track.BonePaths.Sort(StringComparer.Ordinal);
            }

            SaveKeys(set, save);

            return true;
        }

        static string BoneName(string path) => path.Substring(path.LastIndexOf('/') + 1);

        protected override void DrawPoseSettings(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key)
        {
            List<string> paths = Track(set).BonePaths;

            if (paths == null) return;

            foreach (string path in paths)
            {
                Transform bone = save.LatestAnimator.Find(path);

                if (!bone) continue;

                bool captured = key.PosesByPath.TryGetValue(path, out LocalPose pose);
                Quaternion rotation = captured ? pose.Rotation : ReadRotation(set, save.LatestAnimator, bone, bone.localRotation);

                EditorGUI.BeginChangeCheck();
                Vector3 angles = ADFields.Vector3Field(BoneName(path) + ":", rotation.eulerAngles);

                if (EditorGUI.EndChangeCheck()) SetRotation(set, save, window, key, path, Quaternion.Euler(angles));
            }
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            AnimationDesignerWindow window = OwnerWindow;

            if (!window || !window.S || AnimationDesignerWindow.isBaking) return;

            Transform root = window.S.LatestAnimator;
            PoseTrack track = Track(set);
            PoseKey key = track.Keys.Find(item => item.Frame == SelectedFrame);

            if (!root || key == null || track.BonePaths == null) return;

            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.identity;

            foreach (string path in track.BonePaths)
            {
                Transform bone = root.Find(path);

                if (!bone) continue;

                Quaternion parent = bone.parent.rotation;
                Quaternion local = bone.localRotation;

                if (key.PosesByPath.TryGetValue(path, out LocalPose pose))
                    local = LocalRotation(Mode(set), Space(set), root, bone, InputRotation(bone), pose.Rotation);

                EditorGUI.BeginChangeCheck();
                Quaternion edited = Handles.RotationHandle(parent * local, bone.position);

                if (EditorGUI.EndChangeCheck()) SetRotation(set, window.S, window, key, path, ReadRotation(set, root, bone, Quaternion.Inverse(parent) * edited));
            }

            Handles.matrix = previousMatrix;
        }

        void SetRotation(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key, string path, Quaternion rotation)
        {
            RecordUndo(save, "Edit Multi Bone Rotation Keyframe");

            var entry = new BonePose { Path = path, Pose = new LocalPose { Rotation = rotation } };
            int index = key.Bones.FindIndex(item => item.Path == path);

            if (index < 0) key.Bones.Add(entry);
            else key.Bones[index] = entry;

            key.InvalidatePoseCache();
            SaveKeys(set, save);
            window.ScrubKeyframe(window.CurrentKeyframeIndex);
        }
    }
}
