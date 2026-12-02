using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FIMSpace.AnimationTools
{
    public partial class ADArmatureBakeHelper
    {
        internal static bool AffectsHumanoidFootPlacement(int muscleIndex)
        {
            if (muscleIndex < 0 || muscleIndex >= HumanTrait.MuscleCount) return false;

            HumanBodyBones bone = (HumanBodyBones)HumanTrait.BoneFromMuscle(muscleIndex);

            switch (bone)
            {
                case HumanBodyBones.LeftUpperLeg:
                case HumanBodyBones.RightUpperLeg:
                case HumanBodyBones.LeftLowerLeg:
                case HumanBodyBones.RightLowerLeg:
                case HumanBodyBones.LeftFoot:
                case HumanBodyBones.RightFoot:
                    return true;

                case HumanBodyBones.Spine:
                case HumanBodyBones.Chest:
                case HumanBodyBones.UpperChest:
                case HumanBodyBones.LeftShoulder:
                case HumanBodyBones.RightShoulder:
                case HumanBodyBones.LeftUpperArm:
                case HumanBodyBones.RightUpperArm:
                    return true;

                case HumanBodyBones.Neck:
                case HumanBodyBones.LeftLowerArm:
                case HumanBodyBones.RightLowerArm:
                    return muscleIndex != HumanTrait.MuscleFromBone((int)bone, 0);
            }

            return false;
        }

        private class ADHumanoidMuscle
        {
            public AnimationCurve curve;
            private int muscleIndex = -1;
            private string propertyName;
            private bool affectsFootPlacement;

            public ADHumanoidMuscle(int muscleIndex)
            {
                this.muscleIndex = muscleIndex;
                propertyName = HumanTrait.MuscleName[muscleIndex];
                affectsFootPlacement = AffectsHumanoidFootPlacement(muscleIndex);
                propertyName = CorrectFingersPropertyNames(propertyName);
                Reset();
            }

            public void SaveCurves(ADBoneReference.EWrapBakeAlgrithmType wrapLoopMode, ref AnimationClip clip, float reduction, float legsReduMul)
            {
                if (ADBoneReference.LoopBakedPose)
                {
                    ADBoneReference.WrapBake(wrapLoopMode, curve);
                }

                if (affectsFootPlacement) reduction *= 1f - Mathf.Clamp01(legsReduMul);

                if (reduction > 0f) curve = AnimationGenerateUtils.ReduceKeyframes(curve, reduction);
                clip.SetCurve(string.Empty, typeof(Animator), propertyName, curve);
            }

            public void Reset()
            {
                curve = new AnimationCurve();
            }

            public void SetKeyframe(float time, float[] muscles)
            {
                curve.AddKey(time, muscles[muscleIndex]);
            }


            #region Utils

            public static string CorrectFingersPropertyNames(string b)
            {
                if (b == "Left Index 1 Stretched") return "LeftHand.Index.1 Stretched";
                if (b == "Left Index 2 Stretched") return "LeftHand.Index.2 Stretched";
                if (b == "Left Index 3 Stretched") return "LeftHand.Index.3 Stretched";

                if (b == "Left Middle 1 Stretched") return "LeftHand.Middle.1 Stretched";
                if (b == "Left Middle 2 Stretched") return "LeftHand.Middle.2 Stretched";
                if (b == "Left Middle 3 Stretched") return "LeftHand.Middle.3 Stretched";

                if (b == "Left Ring 1 Stretched") return "LeftHand.Ring.1 Stretched";
                if (b == "Left Ring 2 Stretched") return "LeftHand.Ring.2 Stretched";
                if (b == "Left Ring 3 Stretched") return "LeftHand.Ring.3 Stretched";

                if (b == "Left Little 1 Stretched") return "LeftHand.Little.1 Stretched";
                if (b == "Left Little 2 Stretched") return "LeftHand.Little.2 Stretched";
                if (b == "Left Little 3 Stretched") return "LeftHand.Little.3 Stretched";

                if (b == "Left Thumb 1 Stretched") return "LeftHand.Thumb.1 Stretched";
                if (b == "Left Thumb 2 Stretched") return "LeftHand.Thumb.2 Stretched";
                if (b == "Left Thumb 3 Stretched") return "LeftHand.Thumb.3 Stretched";

                if (b == "Left Index Spread") return "LeftHand.Index.Spread";
                if (b == "Left Middle Spread") return "LeftHand.Middle.Spread";
                if (b == "Left Ring Spread") return "LeftHand.Ring.Spread";
                if (b == "Left Little Spread") return "LeftHand.Little.Spread";
                if (b == "Left Thumb Spread") return "LeftHand.Thumb.Spread";

                if (b == "Right Index 1 Stretched") return "RightHand.Index.1 Stretched";
                if (b == "Right Index 2 Stretched") return "RightHand.Index.2 Stretched";
                if (b == "Right Index 3 Stretched") return "RightHand.Index.3 Stretched";

                if (b == "Right Middle 1 Stretched") return "RightHand.Middle.1 Stretched";
                if (b == "Right Middle 2 Stretched") return "RightHand.Middle.2 Stretched";
                if (b == "Right Middle 3 Stretched") return "RightHand.Middle.3 Stretched";

                if (b == "Right Ring 1 Stretched") return "RightHand.Ring.1 Stretched";
                if (b == "Right Ring 2 Stretched") return "RightHand.Ring.2 Stretched";
                if (b == "Right Ring 3 Stretched") return "RightHand.Ring.3 Stretched";

                if (b == "Right Little 1 Stretched") return "RightHand.Little.1 Stretched";
                if (b == "Right Little 2 Stretched") return "RightHand.Little.2 Stretched";
                if (b == "Right Little 3 Stretched") return "RightHand.Little.3 Stretched";

                if (b == "Right Thumb 1 Stretched") return "RightHand.Thumb.1 Stretched";
                if (b == "Right Thumb 2 Stretched") return "RightHand.Thumb.2 Stretched";
                if (b == "Right Thumb 3 Stretched") return "RightHand.Thumb.3 Stretched";

                if (b == "Right Index Spread") return "RightHand.Index.Spread";
                if (b == "Right Middle Spread") return "RightHand.Middle.Spread";
                if (b == "Right Ring Spread") return "RightHand.Ring.Spread";
                if (b == "Right Little Spread") return "RightHand.Little.Spread";
                if (b == "Right Thumb Spread") return "RightHand.Thumb.Spread";

                return b;
            }


            #endregion

        }
    }
}
