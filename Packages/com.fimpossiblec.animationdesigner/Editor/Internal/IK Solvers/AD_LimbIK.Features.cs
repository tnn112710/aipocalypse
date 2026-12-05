using System;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    public partial class AD_LimbIK : AD_IKProcessorBase
    {
        // Foot/End Bone rotation helper with root reference
        public Quaternion EndBoneMapping { get; protected set; }
        public IKBone FeetIKBone { get { return IKBones[3]; } }


        /// <summary> Assigning helpful reference to main root transform of body to help IK rotations </summary>
        public virtual void SetRootReference(Transform mainParentTransform)
        {
            Root = mainParentTransform;
            EndBoneMapping = Quaternion.FromToRotation(EndIKBone.right, Vector3.right);
            EndBoneMapping *= Quaternion.FromToRotation(EndIKBone.up, Vector3.up);
            if (mainParentTransform) hasRoot = true;
        }


        /// <summary> Reference scale for computations - active length from start bone to middle knee </summary>
        public float ScaleReference { get; protected set; }

        public void RefreshLength()
        {
            ScaleReference = (StartIKBone.transform.position - MiddleIKBone.transform.position).magnitude;
        }

        public void RefreshScaleReference()
        {
            ScaleReference = (StartIKBone.transform.position - MiddleIKBone.transform.position).magnitude;
        }

        float GetCurrentLegToAnkleLength()
        {
            float fullLength = Mathf.Epsilon;
            fullLength += (StartIKBone.transform.position - MiddleIKBone.transform.position).magnitude;
            fullLength += (MiddleIKBone.transform.position - EndIKBone.transform.position).magnitude;
            return fullLength;
        }

        /// <summary> Returning >= 1f when max range for IK point is reached </summary>
        public float GetStretchValue(Vector3 targetPos)
        {
            float toGoal = (StartIKBone.transform.position - targetPos).magnitude;
            return toGoal / GetCurrentLegToAnkleLength();
        }

        public Vector3 GetNotStretchedPositionTowards(Vector3 targetPos, float maxStretch)
        {
            Vector3 toGoal = (targetPos - StartIKBone.transform.position);
            return StartIKBone.transform.position + toGoal.normalized * (GetCurrentLegToAnkleLength() * maxStretch);
        }

        public void ApplyMaxStretchingPreprocessing(float maxStretch, float allowIKRotationFadeout = 2f) => ApplyMaxStretchingPreprocessing(maxStretch, allowIKRotationFadeout, false);

        /// <summary> Adjust heel lift and reach, optionally preserving targets up to the exact stretch limit </summary>
        public void ApplyMaxStretchingPreprocessing(float maxStretch, float allowIKRotationFadeout, bool useExactStretchLimit)
        {
            internalRotationWeightMul = 1f;

            if (!useExactStretchLimit && maxStretch >= 1.1f) return;

            maxStretch = Mathf.Max(0f, maxStretch);

            Vector3 startPosition = StartIKBone.transform.position;
            float toGoal = Vector3.Distance(startPosition, IKTargetPosition);
            float limbUnitLength = GetCurrentLegToAnkleLength();
            float maxDistance = limbUnitLength * maxStretch;
            bool useFeet = hasFeet && !disableFeet && FeetStretchWeight > 0f && maxFeetAngle > 0f;
            float feetLength = 0f;
            float softDistance = 0f;

            if (useFeet)
            {
                feetLength = Vector3.Distance(FeetIKBone.transform.position, EndIKBone.transform.position);

                if (!useExactStretchLimit) softDistance = Mathf.Min(limbUnitLength * 0.04f, feetLength * 0.2f, maxDistance);
            }

            if (toGoal <= maxDistance - softDistance) return;

            float stretch = toGoal / limbUnitLength;

            if (useFeet && feetLength > 0.000001f)
            {
                Vector3 thighToTarget = (IKTargetPosition - startPosition).normalized;
                Vector3 ankleToFeet = GetTargetAnkleToFeetOffset().normalized;
                float feetDot = Mathf.Clamp01(Vector3.Dot(thighToTarget, ankleToFeet));

                float stretchDiff = Mathf.Max(0f, toGoal - maxDistance);
                stretchDiff /= Mathf.Max(feetLength * FeetFadeQuicker, 0.000001f);

                // Approach the heel limit gradually so foot sliding takes over before the toes exhaust their reach
                float heelDemand = stretchDiff * maxFeetAngleFactor * FeetStretchSensitivity;
                heelDemand *= (1f - feetDot) * maxFeetAngleFactor * FeetStretchWeight;

                float heelLimit = Mathf.Max(0f, FeetStretchLimit);
                float heelFactor = 0f;

                if (heelLimit > 0f) heelFactor = heelLimit * (1f - Mathf.Exp(-Mathf.Max(0f, heelDemand) / heelLimit));

                float feetBlend = Mathf.InverseLerp(maxStretch, maxStretch + 0.02f, stretch);
                heelFactor *= Mathf.SmoothStep(0f, 1f, feetBlend);

                // Release toes compensation without abrupt slope changes at either end
                float feetCompensate = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 2f, stretchDiff));
                feetCompensate *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.09f, 1.23f, stretch));

                feetCompensate = Mathf.Lerp(1f, feetCompensate, Mathf.Clamp01(FeetStretchFadeOut));

                if (heelFactor > 0f) OffsetHeel(heelFactor, feetCompensate);

                toGoal = Vector3.Distance(startPosition, IKTargetPosition);
                stretch = toGoal / limbUnitLength;
            }

            if (softDistance > 0f)
            {
                // Match the free target velocity at the start of the soft zone and approach the reach limit asymptotically
                float softStart = maxDistance - softDistance;

                if (toGoal > softStart)
                {
                    float limitedDistance = maxDistance - softDistance * Mathf.Exp(-(toGoal - softStart) / softDistance);
                    IKTargetPosition = startPosition + (IKTargetPosition - startPosition).normalized * limitedDistance;
                }
            }
            else if (toGoal > maxDistance)
            {
                IKTargetPosition = startPosition + (IKTargetPosition - startPosition).normalized * maxDistance;
            }

            if (allowIKRotationFadeout > 0f)
            {
                float rotationFade = Mathf.Clamp01((stretch - maxStretch) * allowIKRotationFadeout);

                if (useFeet) rotationFade = Mathf.SmoothStep(0f, 1f, rotationFade);

                rotationFade *= Mathf.Clamp01(FeetStretchFadeOut);
                internalRotationWeightMul = 1f - rotationFade;
            }
        }


        #region Prepare Feet

        /// <summary> Amount of foot rotation and toes compensation released beyond reach: zero preserves them, one enables full fade-out </summary>
        [NonSerialized] [Range(0f, 1f)] public float FeetStretchFadeOut = 1f;

        [NonSerialized] public float FeetStretchWeight = 1f;
        [NonSerialized] public float FeetStretchSensitivity = 1f;
        [NonSerialized] public float FeetStretchLimit = 1f;
        [NonSerialized] public float FeetFadeQuicker = 1f;
        [NonSerialized] public bool disableFeet = false;
        float maxFeetAngle = 0f;
        float maxFeetAngleFactor = 0f;
        Vector3 ankleToFeet;
        void PrepareFeet()
        {
            Vector3 kneeToAnkle = EndIKBone.transform.position - MiddleIKBone.transform.position;
            kneeToAnkle.Normalize();

            ankleToFeet = FeetIKBone.transform.position - EndIKBone.transform.position;
            ankleToFeet.Normalize();

            maxFeetAngle = Vector3.Angle(ankleToFeet, kneeToAnkle);
            maxFeetAngleFactor = 90f / maxFeetAngle;

            //if ( Root == null)
            //{
            //    UnityEngine.Debug.Log("[IK] Feet requires Root Transform defined!");
            //    hasFeet = false;
            //}
        }

        #endregion


        /// <summary> Fit a bend plane to the target axis without letting projection rotate its heading around the character </summary>
        public static Vector3 PreserveHintHeading(Vector3 normal, Vector3 targetAxis, Vector3 up, float blend)
        {
            if (blend <= 0f) return normal;
            if (targetAxis.sqrMagnitude < 0.000001f) return normal;
            if (normal.sqrMagnitude < 0.000001f) return normal;

            Vector3 axis = targetAxis.normalized;
            Vector3 horizontal = Vector3.ProjectOnPlane(normal.normalized, up);
            float vertical = Vector3.Dot(axis, up);
            float confidence = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.35f, Mathf.Abs(vertical)));
            confidence *= Mathf.SmoothStep(0f, 1f, horizontal.sqrMagnitude / 0.01f);
            blend = Mathf.Clamp01(blend) * confidence;

            if (blend <= 0f) return normal;

            // Change the plane's tilt, not its horizontal heading, to make it perpendicular to the final leg axis
            Vector3 aligned = horizontal * Mathf.Abs(vertical);
            aligned -= up * (Vector3.Dot(horizontal, axis) * Mathf.Sign(vertical));

            return Vector3.Slerp(normal.normalized, aligned.normalized, blend) * normal.magnitude;
        }

        /// <summary> Release excessive ankle yaw toward the knee plane while the foot is in swing </summary>
        public static Quaternion AlignSwingFootRotation(Quaternion rotation, Vector3 localRight, Vector3 bendNormal, Vector3 legAxis, Vector3 up, float weight)
        {
            weight = Mathf.Clamp01(weight);

            if (weight <= 0f) return rotation;
            if (legAxis.sqrMagnitude < 0.000001f) return rotation;

            Vector3 kneeRight = Vector3.ProjectOnPlane(bendNormal, legAxis);
            Vector3 footRight = Vector3.ProjectOnPlane(rotation * localRight, up);
            kneeRight = Vector3.ProjectOnPlane(kneeRight, up);
            float confidence = Mathf.Min(kneeRight.sqrMagnitude, footRight.sqrMagnitude);

            if (confidence < 0.000001f) return rotation;

            kneeRight.Normalize();
            footRight.Normalize();
            weight *= Mathf.SmoothStep(0f, 1f, confidence / 0.01f);
            weight *= Mathf.SmoothStep(0f, 1f, (Vector3.Dot(footRight, kneeRight) + 1f) / 0.2f);

            float angle = Vector3.SignedAngle(footRight, kneeRight, up);
            float correction = angle - angle / (1f + Mathf.Abs(angle) / 25f);

            return Quaternion.AngleAxis(correction * weight, up) * rotation;
        }

        /// <summary> Softly extend an airborne foot along the shin while retaining some animated ankle flexion </summary>
        public static Quaternion ExtendSwingFootRotation(Quaternion rotation, Vector3 footDirection, Vector3 shinDirection, float blend)
        {
            if (blend <= 0f) return rotation;
            if (footDirection.sqrMagnitude < 0.000001f) return rotation;
            if (shinDirection.sqrMagnitude < 0.000001f) return rotation;

            Vector3 foot = footDirection.normalized;
            Vector3 shin = shinDirection.normalized;
            float angle = Vector3.Angle(foot, shin);
            float weight = Mathf.Clamp01(blend) * angle / (angle + 25f);
            weight *= Mathf.SmoothStep(0f, 1f, (Vector3.Dot(foot, shin) + 1f) / 0.2f);

            return Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(foot, shin), weight) * rotation;
        }

        /// <summary> Evaluate the animated toe offset in the requested ankle orientation, preserving its current world length </summary>
        Vector3 GetTargetAnkleToFeetOffset()
        {
            Vector3 offset = FeetIKBone.transform.position - EndIKBone.transform.position;
            offset = Quaternion.Inverse(EndIKBone.transform.rotation) * offset;

            return IKTargetRotation * offset;
        }

        internal void OffsetHeel(float heelRot, float feetCompensate = 1f)
        {
            if (hasFeet == false) return;
            if (disableFeet) return;

            Quaternion preAnkleRot = IKTargetRotation;
            Vector3 toFeet = GetTargetAnkleToFeetOffset();

            Vector3 rotatedOffset = Quaternion.Inverse(preAnkleRot) * (toFeet);

            Vector3 rightAxis;
            if (UseEndBoneMapping) rightAxis = IKTargetRotation * Vector3.right;
            else rightAxis = IKTargetRotation * (EndIKBone.right);// Root.right;

            Quaternion rotationOffset = Quaternion.AngleAxis(heelRot * maxFeetAngle, rightAxis);
            Quaternion newAnkleRot = rotationOffset * preAnkleRot;

            IKTargetRotation = newAnkleRot;

            Vector3 newOffset = newAnkleRot * rotatedOffset;
            rotatedOffset = newOffset - toFeet;

            feetCompensate *= Mathf.Clamp01(IKWeight);

            if (feetCompensate > 0f)
            {
                // Counter-rotate in the current ankle frame; the solver will carry this local correction into the target frame
                Vector3 currentRight = EndIKBone.transform.rotation * (UseEndBoneMapping ? Vector3.right : EndIKBone.right);
                Quaternion compensation = Quaternion.AngleAxis(-heelRot * maxFeetAngle, currentRight);
                Quaternion newFeetRot = compensation * FeetIKBone.transform.rotation;

                if (feetCompensate >= 1f)
                    FeetIKBone.transform.rotation = newFeetRot;
                else
                    FeetIKBone.transform.rotation = Quaternion.Lerp(FeetIKBone.transform.rotation, newFeetRot, feetCompensate);
            }

            IKTargetPosition -= rotatedOffset;
        }
    }

}
