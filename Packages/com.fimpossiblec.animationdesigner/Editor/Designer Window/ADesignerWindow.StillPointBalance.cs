using System;
using System.Collections.Generic;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        [NonSerialized] readonly List<(Transform Bone, Vector3 Position, Quaternion Rotation, Vector3 AppliedPosition, Quaternion AppliedRotation)> stillPointBalancePose = new List<(Transform, Vector3, Quaternion, Vector3, Quaternion)>();

        /// <summary> Combine the weight transfers before any IK solver moves the feet or hands </summary>
        void ApplyStillPointBalance(float progress)
        {
            if (IsCalmingPreview) return;

            Transform root = latestAnimator;
            Transform pelvis = _anim_MainSet.Pelvis;

            if (!root || !pelvis || root == pelvis) return;

            Vector3 pelvisShift = Vector3.zero;
            Vector3 pelvisAngles = Vector3.zero;
            float totalWeight = 0f;

            foreach (var settings in _anim_ikSet.LimbIKSetups)
            {
                if (settings == null || !settings.Enabled || !settings.UseMultiStillPoints) continue;
                if (settings.Index < 0 || settings.Index >= Limbs.Count) continue;

                ADArmatureLimb limb = Limbs[settings.Index];

                if (limb == null || limb.Bones.Count != 3) continue;
                if (limb.FirstBone == null || !limb.FirstBone.T) continue;
                if (!settings.TryGetStillPointStep(limb, root, progress, out var step)) continue;

                float blend = Mathf.Clamp01(limb.GetIKBlending(settings, progress, 1f));
                float load = step.Load * blend;

                if (load <= 0f) continue;

                float length = limb.GetCurrentLimbLength();
                float hipSide = Vector3.Dot(limb.FirstBone.pos - pelvis.position, root.right);
                float side = Mathf.Clamp(hipSide / (length * 0.08f), -1f, 1f);
                float forward = step.ForwardLoad * blend;

                // Unload the stepping leg and let the pelvis turn with forward or backward travel
                pelvisShift -= (root.right * (side * 0.037f) + root.up * 0.012f) * (length * load);
                pelvisAngles.x += forward * 1.5f;
                pelvisAngles.y -= side * forward * 5f;
                pelvisAngles.z -= side * load * 2.5f;

                totalWeight += step.NormalizationWeight * blend;
            }

            if (totalWeight <= 0f) return;

            // Share the body shift between simultaneous steps while preserving strength above one
            float divisor = Mathf.Max(1f, totalWeight);
            pelvisAngles /= divisor;
            ApplyStillPointBone(pelvis, root, pelvisAngles, pelvisShift / divisor);

            Transform spine = null;
            Transform leftArm = null;
            Transform rightArm = null;

            if (currentMecanim && currentMecanim.isHuman)
            {
                spine = currentMecanim.GetBoneTransform(HumanBodyBones.Spine);
                leftArm = currentMecanim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightArm = currentMecanim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }

            if (!spine || !leftArm || !rightArm)
            {
                foreach (var limb in Limbs)
                {
                    if (limb == null || limb.Bones.Count == 0) continue;

                    if (!spine && limb.LimbType == ADArmatureLimb.ELimbType.Spine)
                    {
                        foreach (var bone in limb.Bones)
                        {
                            if (bone == null || !bone.T || bone.T == pelvis || !bone.T.IsChildOf(pelvis)) continue;

                            spine = bone.T;
                            break;
                        }
                    }
                    else if (limb.LimbType == ADArmatureLimb.ELimbType.Arm)
                    {
                        // AD's four-bone arm starts at the clavicle
                        Transform upperArm = limb.Bones[limb.Bones.Count >= 4 ? 1 : 0]?.T;

                        if (!upperArm || upperArm == pelvis || !upperArm.IsChildOf(pelvis)) continue;

                        float side = Vector3.Dot(upperArm.position - pelvis.position, root.right);

                        if (side < 0f && !leftArm) leftArm = upperArm;
                        if (side > 0f && !rightArm) rightArm = upperArm;
                    }
                }
            }

            ApplyStillPointBone(spine, root, -pelvisAngles * 0.7f, Vector3.zero);

            Vector3 armSwing = Vector3.right * (pelvisAngles.y * 0.85f);
            ApplyStillPointBone(leftArm, root, armSwing, Vector3.zero);
            ApplyStillPointBone(rightArm, root, -armSwing, Vector3.zero);
        }

        void ApplyStillPointBone(Transform bone, Transform root, Vector3 angles, Vector3 offset)
        {
            if (!bone || bone == root) return;
            if (angles == Vector3.zero && offset == Vector3.zero) return;

            Vector3 position = bone.localPosition;
            Quaternion rotation = bone.localRotation;

            if (offset != Vector3.zero) bone.position += offset;
            if (angles != Vector3.zero) bone.rotation = root.rotation * Quaternion.Euler(angles) * Quaternion.Inverse(root.rotation) * bone.rotation;

            stillPointBalancePose.Add((bone, position, rotation, bone.localPosition, bone.localRotation));
        }

        /// <summary> Remove our previous sample from channels that still carry it, including unkeyed generic bones </summary>
        void RestoreStillPointBalance()
        {
            for (int i = stillPointBalancePose.Count - 1; i >= 0; i--)
            {
                var pose = stillPointBalancePose[i];

                if (!pose.Bone) continue;

                if (pose.Bone.localPosition.Equals(pose.AppliedPosition) && !pose.Position.Equals(pose.AppliedPosition)) pose.Bone.localPosition = pose.Position;
                if (pose.Bone.localRotation.Equals(pose.AppliedRotation) && !pose.Rotation.Equals(pose.AppliedRotation)) pose.Bone.localRotation = pose.Rotation;
            }

            stillPointBalancePose.Clear();
        }
    }

}
