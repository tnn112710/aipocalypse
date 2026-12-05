using System;
using System.Collections.Generic;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public enum ADMotionSpace { Local, Character, World, Custom }
    public enum ADMotionChannels { Rotation, Position, PositionAndRotation }
    public enum ADMotionAxis { X, Y, Z }
    [Flags] public enum ADMotionAxes { None = 0, X = 1, Y = 2, Z = 4, All = X | Y | Z }

    /// <summary> Shared coordinate and quaternion operations for bone motion editing </summary>
    public static class ADMotionUtilities
    {
        public static bool TryGetFrame(ADMotionSpace space, Transform bone, Transform character, Transform custom, out Transform frame)
        {
            frame = null;

            if (bone == null) return false;

            if (space == ADMotionSpace.Local) frame = bone.parent;
            else if (space == ADMotionSpace.Character) frame = character;
            else if (space == ADMotionSpace.Custom) frame = custom;

            if (space == ADMotionSpace.Character && frame == null) return false;
            if (space == ADMotionSpace.Custom && frame == null) return false;
            if (frame == bone) return false;
            if (frame != null && frame.IsChildOf(bone)) return false;

            return true;
        }

        public static Vector3 ReadPosition(Transform bone, Transform frame) => frame ? frame.InverseTransformPoint(bone.position) : bone.position;
        public static Quaternion ReadRotation(Transform bone, Transform frame) => frame ? Quaternion.Inverse(frame.rotation) * bone.rotation : bone.rotation;
        public static Vector3 WorldPosition(Vector3 position, Transform frame) => frame ? frame.TransformPoint(position) : position;
        public static Quaternion WorldRotation(Quaternion rotation, Transform frame) => frame ? frame.rotation * rotation : rotation;
        public static Vector3 Axis(ADMotionAxis axis) => axis == ADMotionAxis.X ? Vector3.right : axis == ADMotionAxis.Y ? Vector3.up : Vector3.forward;

        public static Vector3 MaskPosition(Vector3 current, Vector3 target, ADMotionAxes axes)
        {
            if ((axes & ADMotionAxes.X) == 0) target.x = current.x;
            if ((axes & ADMotionAxes.Y) == 0) target.y = current.y;
            if ((axes & ADMotionAxes.Z) == 0) target.z = current.z;

            return target;
        }

        /// <summary> Scale the shortest rotation from a reference without multiplying Euler angles </summary>
        public static Quaternion ScaleRotation(Quaternion rotation, float amount)
        {
            rotation = rotation.normalized;

            if (rotation.w < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);

            rotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle < 0.00001f) return Quaternion.identity;

            return Quaternion.AngleAxis(angle * amount, axis);
        }

        /// <summary> Scale reference-space rotation-vector components without Euler wrap discontinuities </summary>
        public static Quaternion ScaleRotation(Quaternion rotation, Vector3 amount)
        {
            rotation = rotation.normalized;

            if (rotation.w < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);

            rotation.ToAngleAxis(out float angle, out Vector3 axis);

            if (angle < 0.00001f) return Quaternion.identity;

            Vector3 scaled = Vector3.Scale(axis * angle, amount);
            float magnitude = scaled.magnitude;

            if (magnitude < 0.00001f) return Quaternion.identity;

            return Quaternion.AngleAxis(magnitude, scaled / magnitude);
        }

        /// <summary> Orient the projected bone up and add roll around the target direction </summary>
        public static Quaternion ApplyLookRoll(Quaternion rotation, Vector3 direction, Vector3 localUp, Vector3 overrideUp, float roll)
        {
            if (direction.sqrMagnitude < 0.00000001f) return rotation;

            Vector3 axis = direction.normalized;

            if (overrideUp.sqrMagnitude > 0.00000001f)
            {
                Vector3 currentUp = Vector3.ProjectOnPlane(rotation * localUp, axis);
                Vector3 desiredUp = Vector3.ProjectOnPlane(overrideUp.normalized, axis);

                if (currentUp.sqrMagnitude > 0.00000001f && desiredUp.sqrMagnitude > 0.00000001f)
                    roll += Vector3.SignedAngle(currentUp, desiredUp, axis);
            }

            if (roll == 0f) return rotation;

            return Quaternion.AngleAxis(roll, axis) * rotation;
        }

        public static Quaternion Twist(Quaternion rotation, Vector3 axis)
        {
            Vector3 projected = Vector3.Project(new Vector3(rotation.x, rotation.y, rotation.z), axis);
            float length = Mathf.Sqrt(projected.sqrMagnitude + rotation.w * rotation.w);

            if (length < 0.000001f) return Quaternion.identity;

            return new Quaternion(projected.x / length, projected.y / length, projected.z / length, rotation.w / length);
        }

        /// <summary> Clamp with an optional smooth shoulder around each boundary </summary>
        public static float Limit(float value, float minimum, float maximum, float softness)
        {
            float lower = Mathf.Min(minimum, maximum);
            float upper = Mathf.Max(minimum, maximum);
            float width = (upper - lower) * 0.5f * Mathf.Clamp01(softness);

            if (width < 0.000001f) return Mathf.Clamp(value, lower, upper);

            if (value > upper - width)
            {
                float t = Mathf.Clamp01((value - (upper - width)) / (2f * width));

                return upper - width + width * (2f * t - t * t);
            }

            if (value < lower + width)
            {
                float t = Mathf.Clamp01((lower + width - value) / (2f * width));

                return lower + width - width * (2f * t - t * t);
            }

            return value;
        }

        public static Quaternion LimitRotation(Quaternion rotation, Quaternion reference, ADMotionAxis twistAxis, Vector2 twistLimits, float swingLimit, float softness)
        {
            Vector3 axis = Axis(twistAxis);
            Quaternion delta = (Quaternion.Inverse(reference) * rotation).normalized;

            if (delta.w < 0f) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);

            Quaternion twist = Twist(delta, axis);
            Quaternion swing = (delta * Quaternion.Inverse(twist)).normalized;
            float twistAngle = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(twist.x, twist.y, twist.z), axis), twist.w) * Mathf.Rad2Deg;
            twistAngle = Mathf.DeltaAngle(0f, twistAngle);

            float limitedTwist = Limit(twistAngle, Mathf.Clamp(twistLimits.x, -180f, 180f), Mathf.Clamp(twistLimits.y, -180f, 180f), softness);
            swing.ToAngleAxis(out float swingAngle, out Vector3 swingAxis);

            if (swingAngle > 180f) swingAngle -= 360f;

            float maximumSwing = Mathf.Clamp(swingLimit, 0f, 180f);
            float limitedSwing = Limit(Mathf.Abs(swingAngle), -maximumSwing, maximumSwing, softness);
            Quaternion resultSwing = Mathf.Abs(swingAngle) < 0.00001f ? Quaternion.identity : Quaternion.AngleAxis(limitedSwing * Mathf.Sign(swingAngle), swingAxis);

            return reference * resultSwing * Quaternion.AngleAxis(limitedTwist, axis);
        }

        /// <summary> Read the saved T-pose without leaving changes on the preview skeleton </summary>
        public static bool WithTPose(AnimationDesignerSave save, Action capture)
        {
            if (save == null) return false;
            if (save.LatestAnimator == null) return false;
            if (save.Armature == null) return false;
            if (save.TPose == null) return false;
            if (save.TPose.BonesCoords.Count == 0) return false;

            Transform[] transforms = save.LatestAnimator.GetComponentsInChildren<Transform>(true);
            List<ADBoneKeyPose> poses = new List<ADBoneKeyPose>(transforms.Length);

            for (int i = 0; i < transforms.Length; i++) poses.Add(new ADBoneKeyPose(transforms[i]));

            try
            {
                save.RestoreTPose();
                capture();
            }
            finally
            {
                for (int i = 0; i < poses.Count; i++) poses[i].ApplyCoords();
            }

            return true;
        }
    }

}
