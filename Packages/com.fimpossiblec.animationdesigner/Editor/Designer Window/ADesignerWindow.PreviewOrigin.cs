using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        [SerializeField] Transform previewOriginTarget;
        [SerializeField] Vector3 previewOriginPosition;
        [SerializeField] Quaternion previewOriginRotation = Quaternion.identity;
        [SerializeField] Vector3 previewOutputPosition;
        [SerializeField] Quaternion previewOutputRotation = Quaternion.identity;

        bool exportingPreviewOrigin;
        int previewSamplingDepth;

        /// <summary> Read sampled root motion relative to the preview origin, in unscaled character space </summary>
        public void GetSampledRootMotion(out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (!latestAnimator) return;
            if (!isBaking && previewOriginTarget != latestAnimator) return;

            Vector3 originPosition = isBaking ? Vector3.zero : previewOriginPosition;
            Quaternion originRotation = isBaking ? Quaternion.identity : previewOriginRotation;
            position = Quaternion.Inverse(originRotation) * (latestAnimator.localPosition - originPosition);
            rotation = Quaternion.Inverse(originRotation) * latestAnimator.localRotation;
            Vector3 scale = latestAnimator.localScale;

            for (int axis = 0; axis < 3; axis++) position[axis] = Mathf.Abs(scale[axis]) > 0.000001f ? position[axis] / scale[axis] : 0f;
        }

        /// <summary> Returns the stable scene reference for authoring paths independently of sampled root motion </summary>
        public Matrix4x4 GetPreviewOriginMatrix()
        {
            if (!latestAnimator) return Matrix4x4.identity;

            RefreshPreviewOrigin();
            Matrix4x4 parent = latestAnimator.parent ? latestAnimator.parent.localToWorldMatrix : Matrix4x4.identity;

            return parent * Matrix4x4.TRS(previewOriginPosition, previewOriginRotation, latestAnimator.localScale);
        }

        /// <summary> Read the current preview origin in animator parent space without treating pose edits as scene placement </summary>
        internal void GetPoseRootOrigin(Transform animator, out Vector3 position, out Quaternion rotation)
        {
            bool usePreviewOrigin = animator && animator == previewOriginTarget && !IsExportingAnimation;

            position = usePreviewOrigin ? previewOriginPosition : Vector3.zero;
            rotation = usePreviewOrigin ? previewOriginRotation : Quaternion.identity;
        }

        /// <summary> Track scene edits relative to the last pose written by the preview, in parent space </summary>
        void RefreshPreviewOrigin()
        {
            if (isBaking || exportingPreviewOrigin) return;
            if (!latestAnimator) return;
            if (previewSamplingDepth != 0) return;

            if (previewOriginTarget != latestAnimator)
            {
                previewOriginTarget = latestAnimator;
                previewOriginPosition = latestAnimator.localPosition;
                previewOriginRotation = latestAnimator.localRotation;
                RememberPreviewOutput();

                return;
            }

            Vector3 position = latestAnimator.localPosition;
            Quaternion rotation = latestAnimator.localRotation;
            Quaternion deltaRotation = rotation * Quaternion.Inverse(previewOutputRotation);

            if ((position - previewOutputPosition).sqrMagnitude < 0.0000000001f && Quaternion.Angle(rotation, previewOutputRotation) < 0.0001f) return;

            // Rotate around the displayed character pivot, rather than the scene origin
            previewOriginPosition = position + deltaRotation * (previewOriginPosition - previewOutputPosition);
            previewOriginRotation = deltaRotation * previewOriginRotation;
            RememberPreviewOutput();
        }

        /// <summary> Redirect only the sampled translation around the preview reference, leaving facing unchanged </summary>
        internal void RotatePreviewRootTranslation(float angle)
        {
            if (isBaking || exportingPreviewOrigin) return;
            if (!latestAnimator || latestAnimator != previewOriginTarget) return;

            Quaternion rotation = previewOriginRotation * Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.Inverse(previewOriginRotation);
            latestAnimator.localPosition = previewOriginPosition + rotation * (latestAnimator.localPosition - previewOriginPosition);
            RememberPreviewOutput();
        }

        internal Vector3 MorphRootOrigin
        {
            get
            {
                Vector3 origin = isBaking || exportingPreviewOrigin ? Vector3.zero : previewOriginPosition;

                return latestAnimator.parent ? latestAnimator.parent.TransformPoint(origin) : origin;
            }
        }

        internal void RememberPreviewOutput()
        {
            if (isBaking || exportingPreviewOrigin) return;
            if (!previewOriginTarget || previewOriginTarget != latestAnimator) return;

            previewOutputPosition = latestAnimator.localPosition;
            previewOutputRotation = latestAnimator.localRotation;
        }

        /// <summary> Sample in canonical parent space, then place the result relative to the scene reference </summary>
        bool BeginPreviewRootSampling()
        {
            if (isBaking || exportingPreviewOrigin) return false;
            if (!latestAnimator) return false;

            if (previewSamplingDepth == 0)
            {
                RefreshPreviewOrigin();
                latestAnimator.localPosition = Vector3.zero;
                latestAnimator.localRotation = Quaternion.identity;
            }

            previewSamplingDepth++;

            return true;
        }

        void EndPreviewRootSampling()
        {
            previewSamplingDepth--;

            if (previewSamplingDepth != 0) return;
            if (!latestAnimator || latestAnimator != previewOriginTarget) return;

            Vector3 position = previewOriginPosition + previewOriginRotation * latestAnimator.localPosition;
            Quaternion rotation = previewOriginRotation * latestAnimator.localRotation;
            latestAnimator.localPosition = position;
            latestAnimator.localRotation = rotation;
            RememberPreviewOutput();
        }
    }

}
