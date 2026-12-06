using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Aimed cast preview: an arc from the rod tip to the landing point and a marker on the landing surface.
    /// Both use the Sunfish/Fishing Cast Preview shader, whose color eases between valid and invalid.
    /// Spawned and driven by <see cref="FishingCastAim"/>.
    /// </summary>
    [ShowForCastMode(FishingCastMode.Aimed)]
    public class FishingCastPreview : MonoBehaviour
    {
        private const int DefaultArcSegments = 32;
        private const float DefaultValidityBlendSpeed = 8f;
        private const float DefaultTargetSize = 1.4f;
        private const float DefaultSurfaceLift = 0.03f;
        private const int MinArcSegments = 2;
        private static readonly int ValidityId = Shader.PropertyToID("_Validity");
        private static readonly int ArcLengthId = Shader.PropertyToID("_ArcLength");

        [Tooltip("Line renderer drawing the cast arc. Use a material with the Sunfish/Fishing Cast Preview shader (Shape: Arc) and Texture Mode Stretch.")]
        [SerializeField] private LineRenderer arcLine;

        [Tooltip("Quad renderer lying on the landing surface. Use a material with the Sunfish/Fishing Cast Preview shader (Shape: Target).")]
        [SerializeField] private Renderer targetRenderer;

        [Tooltip("Number of straight segments used to draw the arc.")]
        [Min(MinArcSegments)]
        [SerializeField] private int arcSegments = DefaultArcSegments;

        [Tooltip("How fast the color eases between valid and invalid (per second).")]
        [Min(0f)]
        [SerializeField] private float validityBlendSpeed = DefaultValidityBlendSpeed;

        [Tooltip("Diameter of the landing marker, in meters.")]
        [Min(0.01f)]
        [SerializeField] private float targetSize = DefaultTargetSize;

        [Tooltip("Height the marker floats above the landing surface, in meters, so it does not flicker against it.")]
        [Min(0f)]
        [SerializeField] private float surfaceLift = DefaultSurfaceLift;

        private MaterialPropertyBlock propertyBlock;
        private Vector3[] arcPoints;
        private float validity;
        private bool isShown;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            arcPoints = new Vector3[arcSegments + 1];
            if (arcLine != null)
            {
                arcLine.useWorldSpace = true;
                arcLine.textureMode = LineTextureMode.Stretch;
            }

            Hide();
        }

        /// <summary>Shows the preview for the given cast, or updates it if already shown.</summary>
        /// <param name="arcStart">World point the arc starts from (the rod tip).</param>
        /// <param name="target">Solved landing of the cast.</param>
        /// <param name="arcHeight">Height of the flight arc, as used by <see cref="FishingBobber.EvaluateCastArc"/>.</param>
        /// <param name="aimDirection">Horizontal aim direction, used to orient the marker.</param>
        public void Show(Vector3 arcStart, FishingCastAimResult target, float arcHeight, Vector3 aimDirection)
        {
            float targetValidity = target.IsValid ? 1f : 0f;
            validity = isShown ? Mathf.MoveTowards(validity, targetValidity, validityBlendSpeed * Time.deltaTime) : targetValidity;
            isShown = true;

            float arcLength = UpdateArc(arcStart, target.LandingPoint, arcHeight);
            UpdateTarget(target, aimDirection);
            ApplyProperties(arcLength);
        }

        /// <summary>Hides the arc and the marker.</summary>
        public void Hide()
        {
            isShown = false;
            if (arcLine != null)
            {
                arcLine.enabled = false;
            }

            if (targetRenderer != null)
            {
                targetRenderer.enabled = false;
            }
        }

        private float UpdateArc(Vector3 start, Vector3 end, float arcHeight)
        {
            if (arcLine == null)
            {
                return 0f;
            }

            float length = 0f;
            for (int i = 0; i <= arcSegments; i++)
            {
                arcPoints[i] = FishingBobber.EvaluateCastArc(start, end, i / (float)arcSegments, arcHeight);
                if (i > 0)
                {
                    length += Vector3.Distance(arcPoints[i - 1], arcPoints[i]);
                }
            }

            arcLine.positionCount = arcPoints.Length;
            arcLine.SetPositions(arcPoints);
            arcLine.enabled = true;
            return length;
        }

        private void UpdateTarget(FishingCastAimResult target, Vector3 aimDirection)
        {
            if (targetRenderer == null)
            {
                return;
            }

            Vector3 normal = target.SurfaceNormal.sqrMagnitude > 0f ? target.SurfaceNormal.normalized : Vector3.up;
            Vector3 markerUp = Vector3.ProjectOnPlane(aimDirection, normal);
            if (markerUp.sqrMagnitude < Mathf.Epsilon)
            {
                markerUp = Vector3.ProjectOnPlane(Vector3.forward, normal);
            }

            // A Unity quad faces its local -Z, so pointing +Z into the surface lays it flat on it.
            Transform marker = targetRenderer.transform;
            marker.SetPositionAndRotation(target.LandingPoint + normal * surfaceLift, Quaternion.LookRotation(-normal, markerUp));
            marker.localScale = Vector3.one * targetSize;
            targetRenderer.enabled = true;
        }

        private void ApplyProperties(float arcLength)
        {
            if (arcLine != null)
            {
                arcLine.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(ValidityId, validity);
                propertyBlock.SetFloat(ArcLengthId, arcLength);
                arcLine.SetPropertyBlock(propertyBlock);
            }

            if (targetRenderer != null)
            {
                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(ValidityId, validity);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
