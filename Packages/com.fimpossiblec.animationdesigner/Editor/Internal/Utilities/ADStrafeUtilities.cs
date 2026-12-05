using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    internal static class ADStrafeUtilities
    {
        /// <summary> Lean toward the movement on the opposed One Side Yaw half-turn, fading smoothly at forward and backward seams </summary>
        internal static Quaternion EvaluateSpineBackwardBalanceLean(float strafeAngle, float oneSideYaw, float amount)
        {
            if (amount <= 0f) return Quaternion.identity;
            if (oneSideYaw == 0f) return Quaternion.identity;

            float angle = Mathf.DeltaAngle(0f, strafeAngle);
            float opposedAngle = -angle * Mathf.Sign(oneSideYaw);

            if (opposedAngle <= 0f) return Quaternion.identity;
            if (opposedAngle >= 180f) return Quaternion.identity;

            float radians = angle * Mathf.Deg2Rad;
            float lateral = Mathf.Sin(radians);
            float weight = lateral * lateral;
            weight *= Mathf.Clamp01(Mathf.Abs(oneSideYaw)) * Mathf.Clamp01(amount);

            Vector3 movement = new Vector3(lateral, 0f, Mathf.Cos(radians));
            Vector3 leanAxis = Vector3.Cross(Vector3.up, movement);

            return Quaternion.AngleAxis(20f * weight, leanAxis);
        }

        /// <summary> Add backward spine pitch between side movement and a full backward direction </summary>
        internal static Quaternion EvaluateBackwardLean(float strafeAngle, float amount)
        {
            if (amount <= 0f) return Quaternion.identity;

            float angle = Mathf.Abs(Mathf.DeltaAngle(0f, strafeAngle));
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(90f, 180f, angle));
            weight *= Mathf.Clamp01(amount);

            return Quaternion.AngleAxis(-20f * weight, Vector3.right);
        }

        /// <summary> Resolve a neck or head below the leaned torso once, preferring Humanoid mapping and then named hierarchy bones </summary>
        internal static Transform FindSpineLeanCompensationBone(Animator animator, Transform torso)
        {
            if (!torso) return null;

            if (animator && animator.isHuman)
            {
                Transform neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);

                if (neckBone && neckBone != torso && neckBone.IsChildOf(torso)) return neckBone;

                Transform headBone = animator.GetBoneTransform(HumanBodyBones.Head);

                if (headBone && headBone != torso && headBone.IsChildOf(torso)) return headBone;
            }

            Transform neck = null;
            Transform head = null;
            Transform[] bones = torso.GetComponentsInChildren<Transform>(true);

            foreach (Transform bone in bones)
            {
                if (bone == torso) continue;

                if (ADSkeletonRecognize.NameContains(bone.name, ADSkeletonRecognize.NeckNames))
                {
                    if (!neck || neck.IsChildOf(bone)) neck = bone;
                }
                else if (ADSkeletonRecognize.NameContains(bone.name, ADSkeletonRecognize.HeadNames))
                {
                    if (!head || head.IsChildOf(bone)) head = bone;
                }
            }

            return neck ? neck : head;
        }

        /// <summary> Mirror animated pelvis yaw and prevent a leaning torso from orbiting the character's vertical axis </summary>
        internal static void MirrorHipsTwist(Transform root, Transform hips, Quaternion reference, float weight, Transform spine, Vector3 torsoUp)
        {
            if (weight <= 0f) return;
            if (!hips.parent) return;

            Quaternion localDelta = hips.localRotation * Quaternion.Inverse(reference);
            Quaternion worldDelta = hips.parent.rotation * localDelta * Quaternion.Inverse(hips.parent.rotation);
            float twistSin = Vector3.Dot(new Vector3(worldDelta.x, worldDelta.y, worldDelta.z), root.up);
            float twistLength = twistSin * twistSin + worldDelta.w * worldDelta.w;

            if (twistLength <= 0.000001f) return;

            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(twistSin, worldDelta.w) * Mathf.Rad2Deg);
            float mirrorAngle = -2f * twist * weight;
            Quaternion spineRotation = spine ? spine.rotation : Quaternion.identity;
            Vector3 localUp = root.InverseTransformDirection(torsoUp);
            float forwardLean = Mathf.Atan2(Mathf.Abs(localUp.z), Mathf.Max(0.0001f, localUp.y)) * Mathf.Rad2Deg;
            float leanWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 30f, forwardLean));

            hips.rotation = Quaternion.AngleAxis(mirrorAngle, root.up) * hips.rotation;

            if (spine && leanWeight > 0f)
            {
                Quaternion stableSpine = Quaternion.AngleAxis(mirrorAngle, torsoUp) * spineRotation;
                spine.rotation = Quaternion.Slerp(spine.rotation, stableSpine, leanWeight);
            }
        }

        /// <summary> Compress only high foot lifts relative to leg length with continuous, nonnegative trajectory speed </summary>
        internal static float DampHighLegLift(float footHeight, float legLength, float blend)
        {
            if (blend <= 0f) return footHeight;
            if (legLength <= 0.00001f) return footHeight;

            float freeHeight = legLength * 0.2f;
            float excess = footHeight - freeHeight;

            if (excess <= 0f) return footHeight;

            float softRange = legLength * 0.2f;
            float reduction = excess * (excess / (excess + softRange));
            float weight = Mathf.Clamp01(blend);
            weight *= 2f - weight;

            return footHeight - reduction * weight;
        }

        /// <summary> Damp calibrated ankle pitch without flipping the horizontal heading when the foot passes vertical </summary>
        internal static Quaternion StabilizeFootPitch(Quaternion rotation, Quaternion rootRotation, Vector3 localForward, Vector3 localUp, float blend)
        {
            if (blend <= 0f) return rotation;

            Quaternion footFrame = Quaternion.LookRotation(localForward, localUp);
            Quaternion relative = Quaternion.Inverse(rootRotation) * rotation * footFrame;
            float twistLength = relative.x * relative.x + relative.w * relative.w;

            if (twistLength < 0.000001f) return rotation;

            // Decompose pitch in the calibrated foot frame instead of projecting an almost vertical forward vector
            float pitch = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(relative.x, relative.w) * Mathf.Rad2Deg);
            float weight = Mathf.Clamp01(blend) * Mathf.SmoothStep(0f, 1f, twistLength / 0.01f);

            // Soft compression preserves small contact rotations and increases damping continuously with the pitch magnitude
            float softenedPitch = pitch / (1f + Mathf.Abs(pitch) / 45f);
            Quaternion correction = Quaternion.AngleAxis((softenedPitch - pitch) * weight, Vector3.right);

            return rotation * footFrame * correction * Quaternion.Inverse(footFrame);
        }

        internal static bool TryGetReferenceRotation(AnimationDesignerSave save, Transform root, Transform bone, out Quaternion rotation)
        {
            rotation = Quaternion.identity;

            if (!bone) return false;
            if (save.TPose == null) return false;

            Transform current = bone;

            while (current && current != root)
            {
                ADBoneKeyPose reference = null;
                int depth = ADBoneReference.GetDepth(current, root);

                foreach (var pose in save.TPose.BonesCoords)
                {
                    if (pose == null) continue;
                    if (pose.BoneName != current.name) continue;
                    if (pose.BoneDepth != depth) continue;

                    reference = pose;
                    break;
                }

                if (reference == null && current == bone) return false;

                rotation = (reference == null ? current.localRotation : reference.LocalRotation) * rotation;
                current = current.parent;
            }

            return current == root;
        }

        internal static void RotateRootCurves(AnimationClip clip, string prefix, float angle, System.Func<float, float> evaluateBlend, bool generic = false)
        {
            if (Mathf.Abs(angle) < 0.0001f) return;

            var xBinding = EditorCurveBinding.FloatCurve("", generic ? typeof(Transform) : typeof(Animator), prefix + ".x");
            var zBinding = EditorCurveBinding.FloatCurve("", generic ? typeof(Transform) : typeof(Animator), prefix + ".z");
            AnimationCurve x = AnimationUtility.GetEditorCurve(clip, xBinding);
            AnimationCurve z = AnimationUtility.GetEditorCurve(clip, zBinding);

            if (x == null && z == null) return;

            AnimationCurve resultX = new AnimationCurve();
            AnimationCurve resultZ = new AnimationCurve();
            int frames = Mathf.Max(1, Mathf.CeilToInt(clip.length * clip.frameRate));

            for (int frame = 0; frame <= frames; frame++)
            {
                float progress = frame / (float)frames;
                float time = clip.length * progress;
                Vector3 position = new Vector3(x == null ? 0f : x.Evaluate(time), 0f, z == null ? 0f : z.Evaluate(time));
                Quaternion direction = Quaternion.AngleAxis(angle * evaluateBlend(progress), Vector3.up);
                position = direction * position;
                resultX.AddKey(time, position.x);
                resultZ.AddKey(time, position.z);
            }

            for (int i = 0; i < resultX.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(resultX, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(resultX, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyLeftTangentMode(resultZ, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(resultZ, i, AnimationUtility.TangentMode.Linear);
            }

            AnimationUtility.SetEditorCurve(clip, xBinding, resultX);
            AnimationUtility.SetEditorCurve(clip, zBinding, resultZ);
        }
    }

}
