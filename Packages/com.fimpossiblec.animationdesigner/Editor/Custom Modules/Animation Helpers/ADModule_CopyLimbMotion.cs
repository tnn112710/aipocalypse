using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_CopyLimbMotion : ADModule_CopyMotion
    {
        public override string ModuleTitleName => "Animation Helper/Copy Limb Motion";

        private int PairIndex;
        private AnimationDesignerSave ActiveSave;

        protected override ADVariable V(CustomModuleSet set, string id, object initial)
        {
            if (id.StartsWith("SourceReference") || id.StartsWith("TargetReference")) id += " " + PairIndex;

            return base.V(set, id, initial);
        }

        ADArmatureLimb Limb(CustomModuleSet set, string id, AnimationDesignerSave save)
        {
            string name = V(set, id + " Limb", "").GetStringValue();

            return save.Limbs.Find(limb => limb.LimbName == name);
        }

        internal override Transform ResolveBone(CustomModuleSet set, string id, Transform root)
        {
            if (id != "Source" && id != "Target") return base.ResolveBone(set, id, root);
            if (ActiveSave == null) return null;

            var limb = Limb(set, id, ActiveSave);

            if (limb == null) return null;
            if (PairIndex >= limb.Bones.Count) return null;

            return limb.Bones[PairIndex].T;
        }

        int ValidatePairs(CustomModuleSet set, AnimationDesignerSave save)
        {
            ActiveSave = save;
            PairIndex = 0;

            if (save == null) return 0;

            var target = Limb(set, "Target", save);
            var source = Limb(set, "Source", save);

            if (target == null) return 0;
            if (source == null) return 0;
            if (target == source) return 0;

            int count = Mathf.Min(target.Bones.Count, source.Bones.Count);
            ADMotionSpace space = (ADMotionSpace)V(set, "Space", (int)ADMotionSpace.Character).GetIntValue();
            Transform custom = base.ResolveBone(set, "Space Bone", save.LatestAnimator);

            for (int i = 0; i < count; i++)
            {
                Transform t = target.Bones[i].T;
                Transform s = source.Bones[i].T;

                if (t == null) return 0;
                if (s == null) return 0;
                if (!ADMotionUtilities.TryGetFrame(space, t, save.LatestAnimator, custom, out Transform frame)) return 0;
                if (!ADMotionUtilities.TryGetFrame(space, s, save.LatestAnimator, custom, out frame)) return 0;

                for (int j = 0; j < count; j++)
                {
                    Transform other = target.Bones[j].T;

                    if (other == null) return 0;
                    if (s == other || s.IsChildOf(other)) return 0;
                    if (custom != null && (custom == other || custom.IsChildOf(other))) return 0;
                }
            }

            return count;
        }

        internal override bool CaptureReference(CustomModuleSet set, AnimationDesignerSave save, bool useTPose)
        {
            int count = ValidatePairs(set, save);
            V(set, "Reference Captured", false).SetValue(false);

            if (count == 0) return false;

            bool captured = true;
            System.Action capture = () =>
            {
                for (PairIndex = 0; PairIndex < count; PairIndex++) captured &= base.CaptureReference(set, save, false);

                PairIndex = 0;
            };

            if (useTPose) captured = ADMotionUtilities.WithTPose(save, capture) && captured;
            else capture();

            V(set, "Reference Captured", false).SetValue(captured);

            return captured;
        }

        internal override void ApplyCopy(CustomModuleSet set, AnimationDesignerSave save, float progress)
        {
            int count = ValidatePairs(set, save);

            if (count == 0) return;

            // Process the target chain in its configured proximal-to-distal order
            for (PairIndex = 0; PairIndex < count; PairIndex++) base.ApplyCopy(set, save, progress);

            PairIndex = 0;
        }

        protected override Transform DrawBone(CustomModuleSet set, AnimationDesignerSave save, string id)
        {
            ActiveSave = save;
            PairIndex = 0;

            if (id != "Source" && id != "Target") return base.DrawBone(set, save, id);

            var selected = Limb(set, id, save);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(id + " Limb");

            if (GUILayout.Button(selected == null ? "Choose Limb" : selected.LimbName, EditorStyles.popup))
            {
                GenericMenu menu = new GenericMenu();

                foreach (var limb in save.Limbs)
                {
                    var choice = limb;
                    menu.AddItem(new GUIContent(choice.LimbName), choice == selected, () =>
                    {
                        Undo.RecordObject(save, "Change Copy Limb Motion Limb");
                        V(set, id + " Limb", "").SetValue(choice.LimbName);
                        V(set, "Reference Captured", false).SetValue(false);

                        EditorUtility.SetDirty(save);
                    });
                }

                menu.ShowAsContext();
            }

            EditorGUILayout.EndHorizontal();

            return ResolveBone(set, id, save.LatestAnimator);
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (save == null) return;

            ActiveSave = save;
            PairIndex = 0;
            EditorGUILayout.HelpBox("Pairs bones by their order in the limbs, starting at the first bone. If lengths differ, only the common number of bones is copied. Use Parent space for local joint motion.", MessageType.None);
            base.InspectorGUI_ModuleBody(progress, main, save, modules, set);

            if (ValidatePairs(set, save) == 0) EditorGUILayout.HelpBox("Select two non-overlapping limbs with valid bones and an independent reference space.", MessageType.Warning);
        }
    }

}
