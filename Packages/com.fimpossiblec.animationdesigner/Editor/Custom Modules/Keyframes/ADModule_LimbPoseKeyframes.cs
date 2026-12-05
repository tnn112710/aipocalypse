using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModule_LimbPoseKeyframes : ADModule_FullBodyPoseKeyframes
    {
        protected override string PoseName => "Limb Pose";

        protected override PoseKey CapturePose(AnimationDesignerSave save, int frame, PoseKey precedingKey)
        {
            Transform root = save.LatestAnimator;

            if (!root || save.Limbs == null) return null;

            var key = new PoseKey { Frame = frame, Limbs = new List<LimbPose>() };

            foreach (ADArmatureLimb limb in save.Limbs)
            {
                if (limb == null || limb.Bones == null) continue;

                var pose = new LimbPose { Name = limb.LimbName };

                foreach (ADBoneID entry in limb.Bones)
                {
                    Transform bone = entry?.T;

                    if (!bone || bone == root) continue;
                    if (!bone.IsChildOf(root)) continue;

                    string path = AnimationUtility.CalculateTransformPath(bone, root);
                    pose.Bones.Add(new BonePose { Path = path, Pose = new LocalPose(bone) });
                }

                if (pose.Bones.Count == 0) continue;

                LimbPose previous = precedingKey?.Limbs?.Find(item => item.Name == pose.Name && item.Bones.Count > 0 && item.Bones[0].Path == pose.Bones[0].Path);
                pose.Enabled = previous != null && previous.Enabled;

                key.Limbs.Add(pose);
            }

            if (key.Limbs.Count == 0) return null;

            return key;
        }

        protected override void DrawPoseSettings(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, PoseKey key)
        {
            EditorGUILayout.LabelField("Apply to Limbs:", EditorStyles.boldLabel);

            foreach (LimbPose limb in key.Limbs)
            {
                bool enabled = EditorGUILayout.ToggleLeft(limb.Name, limb.Enabled);

                if (enabled == limb.Enabled) continue;

                RecordUndo(save, "Change Limb Pose Keyframe Limbs");
                limb.Enabled = enabled;
                key.InvalidatePoseCache();

                SaveKeys(set, save);
                window.ScrubKeyframe(window.CurrentKeyframeIndex);
            }
        }
    }

}
