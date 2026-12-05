using System;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    // TODO -> Limiting, Weights, Goal Modes

    /// <summary>
    /// FC: Class for processing IK logics for 3-bones inverse kinematics
    /// </summary>
    [System.Serializable]
    public partial class AD_LimbIK : AD_IKProcessorBase
    {
        [NonSerialized][Tooltip("3-Bones limb array")] private IKBone[] IKBones;
        [Tooltip("Blend value for goal position")][Space(4)][Range(0f, 1f)] public float IKPositionWeight = 1f;
        [Tooltip("Blend value for end bone rotation")][Range(0f, 1f)] public float FootRotationWeight = 1f;
        [Tooltip("Flex style algorithm for different limbs")] public FIK_HintMode AutoHintMode = FIK_HintMode.MiddleForward;


        protected Vector3 targetElbowNormal = Vector3.right;
        protected Quaternion lateEndBoneRotation;
        protected Quaternion postIKAnimatorEndBoneRot;

        /// <summary> For custom slight adjustements of the IK knee/elbow hints </summary>
        public Vector3 ExtraHintAdjustementOffset = Vector3.zero;
        /// <summary> Inverse direction of default calculated hint position </summary>
        public bool InverseHint = false;

        /// <summary> Additional bend-plane rotation around the start-to-target axis after resolving automatic or manual hints </summary>
        public float HintSwivelOffset = 0f;

        /// <summary> World-space redirection of the resolved hint plane before its optional axial swivel </summary>
        [System.NonSerialized] public Quaternion HintRotationOffset = Quaternion.identity;

        /// <summary> Preserve the resolved hint heading while fitting its plane to a redirected leg target </summary>
        [System.NonSerialized] public float HintHeadingBlend = 0f;

        /// <summary> Custom world-space offset applied to the limb solving direction </summary>
        [NonSerialized] public Vector3 CustomHintPositionOffset = Vector3.zero;

        /// <summary> Updating processor with 3-bones oriented inverse kinematics </summary>
        public override void Update()
        {
            if (!Initialized) return;

            Refresh();

            // Foot IK Position ---------------------------------------------------

            float posWeight = IKPositionWeight * IKWeight;
            StartIKBone.sqrMagn = (MiddleIKBone.transform.position - StartIKBone.transform.position).sqrMagnitude;
            MiddleIKBone.sqrMagn = (EndIKBone.transform.position - MiddleIKBone.transform.position).sqrMagnitude;

            targetElbowNormal = GetDefaultFlexNormal();

            if (ExtraHintAdjustementOffset != Vector3.zero)
            {
                targetElbowNormal = Vector3.Lerp(targetElbowNormal, CalculateElbowNormalToPosition(EndIKBone.transform.position + EndIKBone.transform.rotation * ExtraHintAdjustementOffset), ExtraHintAdjustementOffset.magnitude).normalized;
            }

            targetElbowNormal = HintRotationOffset * targetElbowNormal;

            Vector3 swivelAxis = IKTargetPosition - StartIKBone.transform.position;
            float headingBlend = HintHeadingBlend * (1f - Mathf.Clamp01(ManualHintPositionWeight));

            if (Root && headingBlend > 0f) targetElbowNormal = AD_LimbIK.PreserveHintHeading(targetElbowNormal, swivelAxis, Root.up, headingBlend);

            if (HintSwivelOffset != 0f && swivelAxis.sqrMagnitude > 0.00000001f) targetElbowNormal = Quaternion.AngleAxis(HintSwivelOffset, swivelAxis.normalized) * targetElbowNormal;

            Vector3 orientationDirection = GetOrientationDirection(IKTargetPosition, InverseHint ? -targetElbowNormal : targetElbowNormal);
            if (orientationDirection == Vector3.zero) orientationDirection = MiddleIKBone.transform.position - StartIKBone.transform.position;

            if (posWeight > 0f)
            {
                Quaternion sBoneRot = StartIKBone.GetRotation(orientationDirection, targetElbowNormal) * StartBoneRotationOffset;
                if (posWeight < 1f) sBoneRot = Quaternion.LerpUnclamped(StartIKBone.srcRotation, sBoneRot, posWeight);
                StartIKBone.transform.rotation = sBoneRot;

                Quaternion sMidBoneRot = MiddleIKBone.GetRotation(IKTargetPosition - MiddleIKBone.transform.position, MiddleIKBone.GetCurrentOrientationNormal());
                if (posWeight < 1f) sMidBoneRot = Quaternion.LerpUnclamped(MiddleIKBone.srcRotation, sMidBoneRot, posWeight);
                MiddleIKBone.transform.rotation = sMidBoneRot;
            }

            postIKAnimatorEndBoneRot = EndIKBone.transform.rotation;

            EndBoneRotation();
        }


        /// <summary>
        /// Calculating IK pole position normal for desired flexing bend
        /// </summary>
        private Vector3 GetAutomaticFlexNormal()
        {
            Vector3 bendNormal = StartIKBone.GetCurrentOrientationNormal();


            switch (AutoHintMode)
            {
                case FIK_HintMode.Leg:
                    Vector3 offsets = IKTargetRotation * (EndIKBone.forward * internalRotationWeightMul * 2f);

                    if (hasRoot)
                    {
                        offsets += Root.forward * 0.06f;
                        Vector3 toGoal = Root.InverseTransformPoint( IKTargetPosition);
                        toGoal.y = 0f;
                        offsets += (Root.TransformPoint(toGoal) - Root.position) * 0.025f;
                    }

                    float refScale = Vector3.Distance(MiddleIKBone.transform.position, EndIKBone.transform.position) * 0.1f;
                    Vector3 legHint = CalculateElbowNormalToPosition(MiddleIKBone.srcPosition + offsets * refScale);
                    return Vector3.LerpUnclamped(bendNormal.normalized, legHint, 0.85f);

                case FIK_HintMode.MiddleForward: return Vector3.LerpUnclamped(bendNormal.normalized, MiddleIKBone.srcRotation * MiddleIKBone.right, 0.5f);
                case FIK_HintMode.MiddleBack: return MiddleIKBone.srcRotation * -MiddleIKBone.right;

                case FIK_HintMode.EndForward:

                    Vector3 hintPos = MiddleIKBone.srcPosition + EndIKBone.srcRotation * EndIKBone.forward;
                    Vector3 normal = Vector3.Cross(hintPos - StartIKBone.srcPosition, IKTargetPosition - StartIKBone.srcPosition);
                    if (normal == Vector3.zero) return bendNormal;

                    return normal;

                case FIK_HintMode.OnGoal: return Vector3.LerpUnclamped(bendNormal, lateEndBoneRotation * EndIKBone.right, 0.5f);
                
                case FIK_HintMode.UnityHumanoidIK:
                    if (HumanoidAnimator) return CalculateElbowNormalToPosition( HumanoidAnimator.GetIKHintPosition(IsRight ? AvatarIKHint.RightKnee : AvatarIKHint.LeftKnee) );
                    break;
            }

            return bendNormal;
        }

        // Drawing helper gizmos for identifying IK process and setup
        public void OnDrawGizmos()
        {
            if (!Initialized) return;
        }
    }

}
