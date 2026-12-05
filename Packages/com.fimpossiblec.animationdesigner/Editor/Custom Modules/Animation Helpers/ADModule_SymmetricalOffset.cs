using System;
using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;
using EOrder = FimpossibleC.AnimationDesigner.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_SymmetricalOffset : ADCustomModuleBase
    {
        public override string ModuleTitleName => "Utilities/Symmetrical Offset";
        public override bool SupportBlending => true;

        EOrder Order(CustomModuleSet set) => (EOrder)GetVariable("Execution Order", set, (int)EOrder.InheritElasticity).GetIntValue();

        static string PairID(string id, int index) => index == 0 ? id : id + " " + index;
        int PairCount(CustomModuleSet set) => Mathf.Max(1, GetVariable("Bone Pair Count", set, 1).GetIntValue());

        Transform Bone(CustomModuleSet set, Transform root, string id)
        {
            string path = GetVariable(id, set, "").GetStringValue();

            if (string.IsNullOrEmpty(path)) return null;

            return root.Find(path);
        }

        void SetBone(CustomModuleSet set, Transform root, string id, Transform bone)
        {
            string path = bone ? AnimationUtility.CalculateTransformPath(bone, root) : "";
            GetVariable(id, set, "").SetValue(path);
        }

        static bool IsBone(Transform bone, Transform root) => !bone || (bone != root && bone.IsChildOf(root));

        static Transform FindSymmetry(Transform root, Transform bone)
        {
            if (!bone) return null;

            Animator animator = root.GetComponent<Animator>();

            if (animator && animator.isHuman)
            {
                for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
                {
                    if (animator.GetBoneTransform((HumanBodyBones)i) != bone) continue;

                    string name = ((HumanBodyBones)i).ToString();
                    string opposite = name.StartsWith("Left") ? "Right" + name.Substring(4) : name.StartsWith("Right") ? "Left" + name.Substring(5) : "";

                    if (Enum.TryParse(opposite, out HumanBodyBones other)) return animator.GetBoneTransform(other);

                    return null;
                }
            }

            string mirrored = System.Text.RegularExpressions.Regex.Replace(bone.name, @"left|right|(?<=^|[_. \-])[lr](?=$|[_. \-])", match =>
            {
                string value = match.Value;
                string replacement = value.Length == 1 ? (value.ToLowerInvariant() == "l" ? "r" : "l") : (value.ToLowerInvariant() == "left" ? "right" : "left");

                if (value == value.ToUpperInvariant()) return replacement.ToUpperInvariant();
                if (char.IsUpper(value[0])) return char.ToUpperInvariant(replacement[0]) + replacement.Substring(1);

                return replacement;
            }, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            if (mirrored == bone.name) return null;

            Transform result = null;

            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate == bone || candidate.name != mirrored) continue;
                if (result) return null;

                result = candidate;
            }

            return result;
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (!save.LatestAnimator) return;

            int count = PairCount(set);
            int remove = -1;

            for (int i = 0; i < count; i++)
            {
                if (DrawPair(save, set, i)) remove = i;

                ADInspectorGUI.DrawUILineCommon(8);
            }

            if (remove >= 0)
            {
                if (OwnerWindow && OwnerWindow.EnableUndo) Undo.RecordObject(save, "Remove symmetrical bone pair");

                for (int i = remove; i < count - 1; i++)
                {
                    GetVariable(PairID("Bone Path", i), set, "").SetValue(GetVariable(PairID("Bone Path", i + 1), set, "").GetStringValue());
                    GetVariable(PairID("Symmetry Bone Path", i), set, "").SetValue(GetVariable(PairID("Symmetry Bone Path", i + 1), set, "").GetStringValue());
                    GetVariable(PairID("Rotation Offset", i), set, Vector3.zero).SetValue(GetVariable(PairID("Rotation Offset", i + 1), set, Vector3.zero).GetVector3Value());
                }

                set.ModuleVariables.Remove(GetVariable(PairID("Bone Path", count - 1), set));
                set.ModuleVariables.Remove(GetVariable(PairID("Symmetry Bone Path", count - 1), set));
                set.ModuleVariables.Remove(GetVariable(PairID("Rotation Offset", count - 1), set));
                count = Mathf.Max(1, count - 1);
                GetVariable("Bone Pair Count", set, 1).SetValue(count);
                save._SetDirty();

                if (OwnerWindow) OwnerWindow.PreviewKeyframe(OwnerWindow.CurrentKeyframeIndex);
            }

            if (GUILayout.Button(new GUIContent(" + Add Another Bone", ADGUIResources.Tex_Bone), ADGUIResources.ButtonStyle, GUILayout.Height(24)))
            {
                if (OwnerWindow && OwnerWindow.EnableUndo) Undo.RecordObject(save, "Add symmetrical bone pair");

                GetVariable("Bone Pair Count", set, 1).SetValue(count + 1);
                save._SetDirty();
            }

            GUILayout.Space(6);
            EditorGUI.BeginChangeCheck();
            EOrder order = (EOrder)EditorGUILayout.EnumPopup("Execution Order:", Order(set));

            if (EditorGUI.EndChangeCheck())
            {
                if (OwnerWindow && OwnerWindow.EnableUndo) Undo.RecordObject(save, "Edit symmetrical execution order");

                GetVariable("Execution Order", set, (int)EOrder.InheritElasticity).SetValue((int)order);
                save._SetDirty();

                if (OwnerWindow) OwnerWindow.PreviewKeyframe(OwnerWindow.CurrentKeyframeIndex);
            }
        }

        bool DrawPair(AnimationDesignerSave save, CustomModuleSet set, int index)
        {
            Transform root = save.LatestAnimator;
            Transform bone = Bone(set, root, PairID("Bone Path", index));
            Transform symmetry = Bone(set, root, PairID("Symmetry Bone Path", index));
            string selectorID = "SymmetricalOffsetBone:" + ADFUVH.GetObjectId(this) + ":" + set.GetHashCode() + ":" + index;
            bool selectorReady = AnimationDesignerWindow._SelectorHelperId == selectorID && ADSearchable.IsSetted;
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            EditorGUIUtility.labelWidth = 42f;
            Transform selected = (Transform)EditorGUILayout.ObjectField("Bone:", bone, typeof(Transform), true);

            if (selectorReady)
            {
                selected = ADSearchable.Get<Transform>();
                AnimationDesignerWindow._SelectorHelperId = "";
                GUI.changed = true;
            }

            GUILayout.Space(4);

            Rect selectorRect = GUILayoutUtility.GetRect(20f, 18f, ADInspectorGUI._button_w20h18);

            if (GUI.Button(selectorRect, ADGUIResources.Tex_DownFold, EditorStyles.label))
            {
                AnimationDesignerWindow._SelectorHelperId = selectorID;
                Rect rect = selectorRect;

                if (root.IsHuman())
                {
                    AnimationDesignerWindow.ShowHumanoidBonesSelector("Choose Your Character Model Bone", root.GetAnimator(), rect, save.GetNonHumanoidBonesList, true, true, true, "Humanoid Bones/", "Other Bones/");
                }
                else
                {
                    List<Transform> bones = new List<Transform>(save.GetAllArmatureBonesList);

                    if (save.SkelRootBone != null && !bones.Contains(save.SkelRootBone)) bones.Add(save.SkelRootBone);

                    AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", bones, rect, false, save);
                }
            }

            GUILayout.Space(4);

            EditorGUIUtility.labelWidth = 22f;
            Transform selectedSymmetry = (Transform)EditorGUILayout.ObjectField(new GUIContent(ADGUIResources.Tex_Symmetry, "Symmetry Bone"), symmetry, typeof(Transform), true);
            bool remove = GUILayout.Button(new GUIContent(ADGUIResources.Tex_Remove, "Remove bone pair"), ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18);
            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            if (selected != bone && IsBone(selected, root)) selectedSymmetry = FindSymmetry(root, selected);

            GUILayout.Space(4);
            var offset = GetVariable(PairID("Rotation Offset", index), set, Vector3.zero);
            Vector3 rotation = ADFields.Vector3Field(new GUIContent("Rotation Offset:", "Local rotation offset on the selected bone. The opposite bone receives its mirrored effect across the character's local YZ plane."), offset.GetVector3Value());

            bool changed = EditorGUI.EndChangeCheck();

            if (bone && !symmetry) EditorGUILayout.HelpBox("Select a symmetry bone if no matching bone was found automatically.", MessageType.Info);
            if (!changed) return remove;

            if (OwnerWindow && OwnerWindow.EnableUndo) Undo.RecordObject(save, "Edit Symmetrical Offset");

            if (IsBone(selected, root)) SetBone(set, root, PairID("Bone Path", index), selected);
            if (IsBone(selectedSymmetry, root) && selectedSymmetry != selected) SetBone(set, root, PairID("Symmetry Bone Path", index), selectedSymmetry);

            offset.SetValue(rotation);
            save._SetDirty();

            if (OwnerWindow) OwnerWindow.ScrubKeyframe(OwnerWindow.CurrentKeyframeIndex);

            return remove;
        }

        void Apply(CustomModuleSet set, AnimationDesignerSave save, float progress, EOrder order)
        {
            if (Order(set) != order) return;
            if (!save.LatestAnimator) return;

            int count = PairCount(set);

            for (int i = 0; i < count; i++) ApplyPair(set, save, progress, i);
        }

        void ApplyPair(CustomModuleSet set, AnimationDesignerSave save, float progress, int index)
        {
            Transform root = save.LatestAnimator;
            Transform bone = Bone(set, root, PairID("Bone Path", index));

            if (!bone) return;

            Transform symmetry = Bone(set, root, PairID("Symmetry Bone Path", index));
            Vector3 offset = GetVariable(PairID("Rotation Offset", index), set, Vector3.zero).GetVector3Value();
            offset *= GetEvaluatedBlend(set, progress);
            Quaternion sourceRotation = bone.rotation;
            Quaternion delta = sourceRotation * Quaternion.Euler(offset) * Quaternion.Inverse(sourceRotation);
            Quaternion characterDelta = Quaternion.Inverse(root.rotation) * delta * root.rotation;
            Quaternion mirrored = new Quaternion(characterDelta.x, -characterDelta.y, -characterDelta.z, characterDelta.w);
            Quaternion mirroredWorld = root.rotation * mirrored * Quaternion.Inverse(root.rotation);
            Quaternion symmetryRotation = symmetry ? symmetry.rotation : Quaternion.identity;

            bone.rotation = delta * sourceRotation;
            if (symmetry && symmetry != bone) symmetry.rotation = mirroredWorld * symmetryRotation;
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
