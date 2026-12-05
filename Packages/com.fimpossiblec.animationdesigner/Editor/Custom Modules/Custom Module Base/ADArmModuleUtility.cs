using FimpossibleC.AnimationDesignerInternal;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Current arm targets shared by body reaction modules, before the arm solver runs </summary>
    internal static class ADArmModuleUtility
    {
        internal static bool TryGetArm(AnimationDesignerSave save, ADClipSettings_IK.IKSet settings, out ADArmatureLimb limb, out AD_ArmIK arm)
        {
            limb = null;
            arm = null;

            if (settings == null) return false;
            if (settings.IKType != ADClipSettings_IK.IKSet.EIKType.ArmIK) return false;
            if (settings.Index < 0 || settings.Index >= save.Limbs.Count) return false;

            limb = save.Limbs[settings.Index];

            if (limb == null) return false;
            if (limb.Bones == null || limb.Bones.Count == 0) return false;
            if (limb.LastBone == null || !limb.LastBone.T) return false;

            arm = limb.IKArmProcessor;

            return true;
        }

        /// <summary> Match both target blending and solver weighting used by IKLateUpdateSimulation </summary>
        internal static Vector3 EffectiveHandPosition(ADArmatureLimb limb, ADClipSettings_IK.IKSet settings, AD_ArmIK arm, Transform root, float progress, bool useIK)
        {
            Vector3 animated = limb.LastBone.T.position;

            if (!useIK || !settings.Enabled) return animated;
            if (arm == null || !arm.Initialized) return animated;

            float blend = limb.GetIKBlending(settings, progress, 1f);

            if (blend <= 0f) return animated;

            Vector3 target = settings.GetTargetIKPosition(arm.IKTargetPosition, root, progress, arm, null);
            target = Vector3.LerpUnclamped(arm.IKTargetPosition, target, blend);

            float weight = arm.IKWeight * arm.IKPositionWeight * arm._internalIKWeight;

            return Vector3.LerpUnclamped(animated, target, Mathf.Clamp01(weight));
        }
    }

}
