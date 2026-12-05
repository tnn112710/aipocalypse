using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;

#if UNITY_6000_4_OR_NEWER
using ObjectId = UnityEngine.EntityId;
#else
using ObjectId = System.Int32;
#endif

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Reuse unmodified humanoid samples across legs and grounding parameter changes </summary>
    internal sealed class ADGroundingPoseCache
    {
        struct Pose
        {
            internal Vector3 Position, Scale;
            internal Quaternion Rotation;

            internal Pose(Transform bone)
            {
                Position = bone.localPosition;
                Rotation = bone.localRotation;
                Scale = bone.localScale;
            }

            internal bool Matches(Transform bone) => Position.Equals(bone.localPosition) && Rotation.Equals(bone.localRotation) && Scale.Equals(bone.localScale);

            internal void Apply(Transform bone)
            {
                bone.localPosition = Position;
                bone.localRotation = Rotation;
                bone.localScale = Scale;
            }
        }

        Animator animator;
        AnimationClip clip;
        Avatar avatar;
        Transform[] bones;
        Pose[] referencePose;
        ObjectId[] parents;
        Matrix4x4 parentMatrix;
        int clipVersion, avatarVersion;
        float feetPivot;
        bool stabilizeFeet;
        Hash128 clipHash, avatarHash;
        readonly Dictionary<float, Pose[]> samples = new Dictionary<float, Pose[]>();

        internal void Prepare(Animator target, AnimationClip animation, Transform[] transforms)
        {
            Hash128 animationHash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(animation));
            Hash128 rigHash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(target.avatar));
            Matrix4x4 matrix = target.transform.parent ? target.transform.parent.localToWorldMatrix : Matrix4x4.identity;

            if (CanReuseSamples(target, animation, transforms, animationHash, rigHash, matrix)) return;

            samples.Clear();
            animator = target;
            clip = animation;
            avatar = target.avatar;
            bones = transforms;
            parentMatrix = matrix;
            feetPivot = target.feetPivotActive;
            stabilizeFeet = target.stabilizeFeet;
            clipVersion = EditorUtility.GetDirtyCount(animation);
            avatarVersion = EditorUtility.GetDirtyCount(avatar);
            clipHash = animationHash;
            avatarHash = rigHash;
            referencePose = new Pose[bones.Length];
            parents = new ObjectId[bones.Length];

            for (int i = 0; i < bones.Length; i++)
            {
                referencePose[i] = new Pose(bones[i]);
                parents[i] = ADFUVH.GetObjectId(bones[i].parent);
            }
        }

        bool CanReuseSamples(Animator target, AnimationClip animation, Transform[] transforms, Hash128 animationHash, Hash128 rigHash, Matrix4x4 matrix)
        {
            if (animator != target) return false;
            if (clip != animation) return false;
            if (avatar != target.avatar) return false;
            if (bones == null || bones.Length != transforms.Length) return false;

            if (clipVersion != EditorUtility.GetDirtyCount(animation)) return false;
            if (avatarVersion != EditorUtility.GetDirtyCount(target.avatar)) return false;
            if (clipHash != animationHash) return false;
            if (avatarHash != rigHash) return false;

            if (!parentMatrix.Equals(matrix)) return false;
            if (feetPivot != target.feetPivotActive) return false;
            if (stabilizeFeet != target.stabilizeFeet) return false;

            for (int i = 0; i < bones.Length; i++)
            {
                ObjectId parent = ADFUVH.GetObjectId(transforms[i].parent);

                if (bones[i] != transforms[i]) return false;
                if (parents[i] != parent) return false;
                if (!referencePose[i].Matches(transforms[i])) return false;
            }

            return true;
        }

        internal bool TryApply(float time)
        {
            Pose[] pose;

            if (!samples.TryGetValue(time, out pose)) return false;

            for (int i = 0; i < bones.Length; i++) pose[i].Apply(bones[i]);

            return true;
        }

        internal void Capture(float time)
        {
            Pose[] pose = new Pose[bones.Length];

            for (int i = 0; i < bones.Length; i++) pose[i] = new Pose(bones[i]);

            samples[time] = pose;
        }
    }

}
