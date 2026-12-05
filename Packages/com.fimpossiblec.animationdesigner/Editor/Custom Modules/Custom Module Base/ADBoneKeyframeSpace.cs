using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public enum EKeyframeSpace { Local, World, Character }

    internal static class ADBoneKeyframeSpace
    {
        /// <summary> Map positions and offsets from the selected space into the bone parent's local space </summary>
        internal static Matrix4x4 PositionMatrix(EKeyframeSpace space, Transform bone, Transform character)
        {
            if (space == EKeyframeSpace.Local) return Matrix4x4.identity;

            Matrix4x4 worldToParent = bone.parent ? bone.parent.worldToLocalMatrix : Matrix4x4.identity;

            if (space == EKeyframeSpace.World) return worldToParent;

            return worldToParent * character.localToWorldMatrix;
        }

        /// <summary> Map rotations from the selected space into the bone parent's local space </summary>
        internal static Quaternion Rotation(EKeyframeSpace space, Transform bone, Transform character)
        {
            if (space == EKeyframeSpace.Local) return Quaternion.identity;

            Quaternion worldToParent = bone.parent ? Quaternion.Inverse(bone.parent.rotation) : Quaternion.identity;

            if (space == EKeyframeSpace.World) return worldToParent;

            return worldToParent * character.rotation;
        }
    }

}
