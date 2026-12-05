using System;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    public partial class AD_ArmIK
    {
        // Foot/End Bone rotation helper with root reference
        public Quaternion HandIKBoneMapping { get; protected set; }
        bool customMappingAssigned = false;
        public void SetCustomIKRotationMappingOffset(Quaternion mappingCorrection) { customMappingAssigned = true; HandIKBoneMapping = mappingCorrection; }

        [NonSerialized] public Vector3 HandMiddleOffset;
        private Vector3 shoulderForward;
        private ADUniRotateBone shoulderRotate;
        private Vector3 initHandRootSpaceFlatTowards;

        public bool UseRotationMapping = true;

        /// <summary> >= 1.2 is max </summary>
        [NonSerialized] public float MaxStretching = 1.2f;

        /// <summary> Assigning helpful reference to main root transform of body to help IK rotations </summary>
        public virtual void SetRootReference(Transform mainParentTransform) => SetRootReference(mainParentTransform, initializeRightSide);

        /// <summary> Initialize rotation mapping for the specified arm side while preserving a custom mapping </summary>
        public virtual void SetRootReference(Transform mainParentTransform, bool isRightArm)
        {
            Root = mainParentTransform;
            Quaternion preRot = Root.transform.rotation;
            Root.transform.rotation = Quaternion.identity;

            Vector3 handForwardWorld = (HandIKBone.transform.position - ForeArmIKBone.transform.position).normalized;
            Vector3 handLocalForward = HandIKBone.transform.InverseTransformDirection(handForwardWorld);
            Vector3 handLocalRight = mainParentTransform.forward;
            Vector3 handLocalUp = Vector3.Cross(handLocalForward, handLocalRight);

            Vector3 shoulderForwardWorld = (ShoulderIKBone.transform.position - ShoulderIKBone.transform.parent.position).normalized;
            shoulderForward = ShoulderIKBone.transform.InverseTransformDirection(shoulderForwardWorld);

            if (!customMappingAssigned)
            {
                HandIKBoneMapping = Quaternion.Euler(0f, 0f, isRightArm ? 0f : 180f);
                HandIKBoneMapping *= Quaternion.FromToRotation(handLocalRight, Vector3.right);
                HandIKBoneMapping *= Quaternion.FromToRotation(handLocalUp, Vector3.up);
            }

            shoulderRotate = new ADUniRotateBone(ShoulderTransform, mainParentTransform);
            Root.transform.rotation = preRot;

            initHandRootSpaceFlatTowards = Root.InverseTransformPoint(HandTransform.position);
            initHandRootSpaceFlatTowards.y = 0f;
            initHandRootSpaceFlatTowards.Normalize();
        }



        /// <summary>
        /// Put here any euler rotation (like 0,90,0) which will be mapped for correct hand rotation no matter how bones are rotated in skeleton rig (but root reference needed)
        /// </summary>
        /// <param name="rotation"></param>
        public void SetCustomIKRotation(Quaternion rotation, float blend = 1f, bool fromDefault = false)
        {
            if (blend == 1f)
            {
                if (UseRotationMapping)
                    IKTargetRotation = rotation * HandIKBoneMapping;
                else
                    IKTargetRotation = rotation;
            }
            else
            {
                if (UseRotationMapping)
                {
                    if (fromDefault)
                        IKTargetRotation = Quaternion.LerpUnclamped(IKTargetRotation, rotation * HandIKBoneMapping, blend);
                    else
                        IKTargetRotation = Quaternion.LerpUnclamped(rotation, rotation * HandIKBoneMapping, blend);
                }
                else
                {
                    if (fromDefault)
                        IKTargetRotation = Quaternion.LerpUnclamped(IKTargetRotation, rotation, blend);
                    else
                        IKTargetRotation = Quaternion.LerpUnclamped(rotation, rotation, blend);
                }
            }
        }

        public void CaptureKeyframeAnimation()
        {
            shoulderRotate.CaptureKeyframeAnimation();

            IKBone child = IKBones[0];
            while (child != null)
            {
                child.CaptureSourceAnimation();
                child = (IKBone)child.Child;
            }
        }

        /// <summary> Reference scale for computations - active length from start bone to middle knee </summary>
        public float ScaleReference { get; protected set; }

        public void RefreshLength()
        {
            ScaleReference = (UpperArmIKBone.transform.position - ForeArmIKBone.transform.position).magnitude;
        }

        public void RefreshScaleReference()
        {
            ScaleReference = (UpperArmIKBone.transform.position - ForeArmIKBone.transform.position).magnitude;
        }


        /// <summary> Returning >= 1f when max range for IK point is reached </summary>
        public float GetStretchValue(Vector3 targetPos)
        {
            float toGoal = (UpperArmIKBone.transform.position - targetPos).magnitude;
            return toGoal / limbLength;
        }

        public float GetStretchValueSrc(Vector3 targetPos)
        {
            float toGoal = (UpperArmIKBone.srcPosition - targetPos).magnitude;
            return toGoal / limbLength;
        }

        protected virtual void CalculateLimbLength()
        {
            limbLength = Mathf.Epsilon;

            //if (ShoulderIKBone.transform)
            //{
            //    float shouldLen = (ShoulderIKBone.transform.position - UpperArmIKBone.transform.position).magnitude;
            //    limbLength += shouldLen * ShoulderBlend;
            //}

            limbLength += (UpperArmIKBone.transform.position - ForeArmIKBone.transform.position).magnitude;
            limbLength += (ForeArmIKBone.transform.position - HandIKBone.transform.position).magnitude;
        }

        public bool PreventShoulderThirdQuat { get; set; } = true;
        /// <summary> By default value is 0.75 </summary>
        public float ShoulderSensitivity { get; set; } = 0.75f;
        public float PreventShoulderThirdQuatFactor { get; set; } = 0.01f;
        public float ShoulderRotationLimit = 90f;
        public float LastShoulderStretch { get; set; } = 0f;
        public float limbLength { get; private set; } = 0.1f;

        public float GetUpperArmToHandCurrentLength()
        {
            float dist = (UpperArmIKBone.transform.position - ForeArmIKBone.transform.position).magnitude;
            dist += (ForeArmIKBone.transform.position - HandIKBone.transform.position).magnitude;

            return dist;
        }

        public float GetShoulderLength()
        {
            if (ShoulderTransform == null) return 0f;

            return (UpperArmIKBone.transform.position - ShoulderTransform.position).magnitude;
        }

        // Shoulder -----------------------
        void ComputeShoulder(Vector3 finalIKPos)
        {
            if (!Initialized) return;
            if (ShoulderBlend <= 0f) return;

            float blend = Mathf.Clamp01(IKWeight * _internalIKWeight * IKPositionWeight * ShoulderBlend);

            if (blend <= 0f) return;
            if (ShoulderSensitivity <= 0f) return;

            Vector3 shoulderPosition = ShoulderIKBone.transform.position;
            Vector3 toHand = HandIKBone.transform.position - shoulderPosition;
            Vector3 toGoal = finalIKPos - shoulderPosition;

            if (toHand.sqrMagnitude <= 0.00000001f) return;
            if (toGoal.sqrMagnitude <= 0.00000001f) return;

            // Correct only the remaining aim error from the current pre-IK pose, including procedural torso motion
            Quaternion sourceRotation = ShoulderIKBone.transform.rotation;
            Quaternion correction = Quaternion.FromToRotation(toHand, toGoal);
            Quaternion targetRotation = correction * sourceRotation;

            float armStretch = GetStretchValue(finalIKPos);
            LastShoulderStretch = Mathf.Min(armStretch, 1.2f) * 0.9f;
            float activation = Mathf.InverseLerp(0.6f, 1f, armStretch * 0.85f);

            // Keep the default sensitivity response while approaching full influence without an abrupt clamp
            activation = 1f - Mathf.Pow(1f - activation, ShoulderSensitivity / 0.75f);
            blend *= Mathf.SmoothStep(0f, 1f, activation) * 0.9f;

            Quaternion blendedRotation = Quaternion.Slerp(sourceRotation, targetRotation, blend);

            if (ShoulderRotationLimit < 90f) blendedRotation = Quaternion.RotateTowards(sourceRotation, blendedRotation, Mathf.Max(0f, ShoulderRotationLimit));

            ShoulderIKBone.transform.rotation = blendedRotation;

            if (MaxStretching < 1.2f) CalculateLimbLength();
        }
    }

}
