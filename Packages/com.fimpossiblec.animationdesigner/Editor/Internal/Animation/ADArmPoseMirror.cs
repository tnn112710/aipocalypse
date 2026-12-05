using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
    /// <summary> Mirrored pose transfer between two calibrated arm chains, evaluated after the Animator without sampling clips </summary>
    public sealed class ADArmPoseMirror
    {
        readonly Transform[] left;
        readonly Transform[] right;
        readonly Quaternion[] leftReference;
        readonly Quaternion[] rightReference;
        readonly Quaternion[] leftResult;
        readonly Quaternion[] rightResult;

        /// <summary> Supply matching proximal-to-distal chains and their reference rotations relative to the character root </summary>
        public ADArmPoseMirror(Transform[] left, Transform[] right, Quaternion[] leftReference, Quaternion[] rightReference)
        {
            this.left = (Transform[])left.Clone();
            this.right = (Transform[])right.Clone();
            this.leftReference = (Quaternion[])leftReference.Clone();
            this.rightReference = (Quaternion[])rightReference.Clone();
            leftResult = new Quaternion[left.Length];
            rightResult = new Quaternion[right.Length];
        }

        public bool IsValid
        {
            get
            {
                if (left.Length != right.Length || left.Length != leftReference.Length || right.Length != rightReference.Length) return false;

                for (int i = 0; i < left.Length; i++)
                {
                    if (!left[i] || !right[i]) return false;
                }

                return true;
            }
        }

        /// <summary> Preserve the forward arm swing until the start angle, then smoothly reach the mirrored pose at 180 degrees </summary>
        public static float EvaluateMirrorWeight(float angle, float startAngle = 90f)
        {
            float magnitude = Mathf.Abs(Mathf.DeltaAngle(0f, angle));
            float start = Mathf.Clamp(startAngle, 0f, 170f);
            float progress = Mathf.InverseLerp(start, 180f, magnitude);

            return Mathf.SmoothStep(0f, 1f, progress);
        }

        /// <summary> Reflect the root-space animation delta across the sagittal plane, preserving the destination bone's reference axes </summary>
        public static Quaternion MirrorRotation(Quaternion rootRotation, Quaternion sourceWorldRotation, Quaternion sourceReference, Quaternion destinationReference)
        {
            Quaternion delta = Quaternion.Inverse(rootRotation) * sourceWorldRotation * Quaternion.Inverse(sourceReference);
            Quaternion reflected = new Quaternion(delta.x, -delta.y, -delta.z, delta.w);

            return rootRotation * reflected * destinationReference;
        }

        /// <summary> Mirror only the twist around a parent-space axis relative to the reference pose </summary>
        public static Quaternion MirrorTwist(Quaternion localRotation, Quaternion referenceRotation, Vector3 parentAxis, float weight)
        {
            if (weight <= 0f) return localRotation;
            if (parentAxis.sqrMagnitude < 0.000001f) return localRotation;

            parentAxis.Normalize();
            Quaternion delta = localRotation * Quaternion.Inverse(referenceRotation);
            float projection = Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), parentAxis);
            float length = Mathf.Sqrt(projection * projection + delta.w * delta.w);

            if (length < 0.000001f) return localRotation;

            Vector3 vector = parentAxis * (projection / length);
            Quaternion twist = new Quaternion(vector.x, vector.y, vector.z, delta.w / length);
            Quaternion swing = delta * Quaternion.Inverse(twist);
            float angle = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(projection, delta.w) * Mathf.Rad2Deg);
            Quaternion mirrored = Quaternion.AngleAxis(angle * (1f - 2f * Mathf.Clamp01(weight)), parentAxis);

            return swing * mirrored * referenceRotation;
        }

        /// <summary> Correct accumulated root-space twist using the sampled source, then damp toward the reference without changing swing </summary>
        public static Quaternion CorrectTwist(Quaternion current, Quaternion source, Quaternion reference, float mirror, float damping)
        {
            Quaternion delta = current * Quaternion.Inverse(reference);
            Quaternion sourceDelta = source * Quaternion.Inverse(reference);
            float length = Mathf.Sqrt(delta.y * delta.y + delta.w * delta.w);
            float sourceLength = sourceDelta.y * sourceDelta.y + sourceDelta.w * sourceDelta.w;

            if (length < 0.000001f || sourceLength < 0.000001f) return current;

            Quaternion twist = new Quaternion(0f, delta.y / length, 0f, delta.w / length);
            Quaternion swing = delta * Quaternion.Inverse(twist);
            float currentAngle = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(delta.y, delta.w) * Mathf.Rad2Deg);
            float sourceAngle = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(sourceDelta.y, sourceDelta.w) * Mathf.Rad2Deg);
            float corrected = Mathf.LerpAngle(currentAngle, -sourceAngle, Mathf.Clamp01(mirror));
            corrected = Mathf.LerpAngle(corrected, 0f, Mathf.Clamp01(damping));

            return swing * Quaternion.AngleAxis(corrected, Vector3.up) * reference;
        }

        public void Apply(Quaternion rootRotation, float weight) => Apply(rootRotation, weight, 1f);

        /// <summary> Four-bone chains start with a shoulder whose redirection can be weighted independently </summary>
        public void Apply(Quaternion rootRotation, float weight, float shouldersRedirectAmount)
        {
            weight = Mathf.Clamp01(weight);

            if (weight <= 0f) return;
            if (!IsValid) return;

            // Read both complete chains before modifying either hierarchy
            for (int i = 0; i < left.Length; i++)
            {
                Quaternion leftRotation = left[i].rotation;
                Quaternion rightRotation = right[i].rotation;
                float boneWeight = i == 0 && left.Length == 4 ? weight * Mathf.Clamp01(shouldersRedirectAmount) : weight;

                leftResult[i] = Quaternion.Slerp(leftRotation, MirrorRotation(rootRotation, rightRotation, rightReference[i], leftReference[i]), boneWeight);
                rightResult[i] = Quaternion.Slerp(rightRotation, MirrorRotation(rootRotation, leftRotation, leftReference[i], rightReference[i]), boneWeight);
            }

            for (int i = 0; i < left.Length; i++)
            {
                left[i].rotation = leftResult[i];
                right[i].rotation = rightResult[i];
            }
        }
    }

}
