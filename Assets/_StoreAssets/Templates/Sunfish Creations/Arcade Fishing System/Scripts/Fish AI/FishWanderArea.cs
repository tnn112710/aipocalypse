using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Upright cylinder volume that fish wander inside. Centered on the transform; rotation and scale are ignored.
    /// </summary>
    public class FishWanderArea : MonoBehaviour
    {
        private const float DefaultRadius = 5f;
        private const float DefaultHeight = 2f;
        private const int GizmoCircleSegments = 32;
        private const int GizmoVerticalLineCount = 4;
        private static readonly Color DefaultGizmoColor = new Color(0.2f, 0.7f, 1f, 1f);

        private static readonly List<FishWanderArea> ActiveAreas = new List<FishWanderArea>();

        [Header("Shape")]
        [Tooltip("Radius of the cylinder, in meters.")]
        [Min(0f)]
        [SerializeField] private float radius = DefaultRadius;

        [Tooltip("Total height of the cylinder, in meters. The cylinder is centered vertically on this object.")]
        [Min(0f)]
        [SerializeField] private float height = DefaultHeight;

        [Header("Debug")]
        [Tooltip("Color of the cylinder gizmo in the Scene view.")]
        [SerializeField] private Color gizmoColor = DefaultGizmoColor;

        /// <summary>Radius of the cylinder, in meters.</summary>
        public float Radius => radius;

        /// <summary>Total height of the cylinder, in meters.</summary>
        public float Height => height;

        /// <summary>World-space center of the cylinder.</summary>
        public Vector3 Center => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            // Play Mode can start without a domain reload, so reset here: the static list would otherwise survive between Play sessions.
            ActiveAreas.Clear();
        }

        private void OnEnable()
        {
            if (!ActiveAreas.Contains(this))
            {
                ActiveAreas.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveAreas.Remove(this);
        }

        /// <summary>Returns a uniformly distributed random point inside the cylinder.</summary>
        public Vector3 GetRandomPoint()
        {
            Vector2 discPoint = Random.insideUnitCircle * radius;
            float halfHeight = height * 0.5f;
            float verticalOffset = Random.Range(-halfHeight, halfHeight);
            return Center + new Vector3(discPoint.x, verticalOffset, discPoint.y);
        }

        /// <summary>
        /// Returns a uniformly distributed random point on a disc just above the bottom of the cylinder.
        /// </summary>
        /// <param name="heightAboveBottom">Distance above the bottom face, in meters. Clamped to the cylinder height.</param>
        public Vector3 GetRandomPointNearBottom(float heightAboveBottom)
        {
            Vector2 discPoint = Random.insideUnitCircle * radius;
            float verticalOffset = -height * 0.5f + Mathf.Clamp(heightAboveBottom, 0f, height);
            return Center + new Vector3(discPoint.x, verticalOffset, discPoint.y);
        }

        /// <summary>True if the world point is inside the cylinder.</summary>
        /// <param name="point">World point to test.</param>
        public bool Contains(Vector3 point)
        {
            Vector3 offset = point - Center;
            Vector2 horizontalOffset = new Vector2(offset.x, offset.z);
            return horizontalOffset.sqrMagnitude <= radius * radius && Mathf.Abs(offset.y) <= height * 0.5f;
        }

        /// <summary>Returns the point inside the cylinder closest to the given world point.</summary>
        /// <param name="point">World point to clamp.</param>
        /// <param name="inset">Distance to shrink the cylinder by on every side, so the result lies a bit inside it.</param>
        public Vector3 ClosestPoint(Vector3 point, float inset = 0f)
        {
            float clampedRadius = Mathf.Max(0f, radius - inset);
            float clampedHalfHeight = Mathf.Max(0f, height * 0.5f - inset);

            Vector3 offset = point - Center;
            Vector2 horizontalOffset = Vector2.ClampMagnitude(new Vector2(offset.x, offset.z), clampedRadius);
            float verticalOffset = Mathf.Clamp(offset.y, -clampedHalfHeight, clampedHalfHeight);
            return Center + new Vector3(horizontalOffset.x, verticalOffset, horizontalOffset.y);
        }

        /// <summary>True if the area exists and is active and enabled, so fish can use it.</summary>
        /// <param name="area">Area to check. May be null.</param>
        public static bool IsUsable(FishWanderArea area)
        {
            return area != null && area.isActiveAndEnabled;
        }

        /// <summary>
        /// Finds the active area whose volume is closest to the position. Distance is measured to the cylinder surface, not its center.
        /// </summary>
        /// <param name="position">World position to search from.</param>
        /// <param name="area">The closest area, or null.</param>
        /// <returns>True if an area was found.</returns>
        public static bool TryFindClosest(Vector3 position, out FishWanderArea area)
        {
            area = null;
            float closestSqrDistance = float.MaxValue;

            foreach (FishWanderArea candidate in ActiveAreas)
            {
                if (candidate == null)
                {
                    continue;
                }

                float sqrDistance = (candidate.ClosestPoint(position) - position).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    area = candidate;
                }
            }

            return area != null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;

            Vector3 halfHeightOffset = Vector3.up * (height * 0.5f);
            Vector3 topCenter = Center + halfHeightOffset;
            Vector3 bottomCenter = Center - halfHeightOffset;

            DrawCircle(topCenter);
            DrawCircle(bottomCenter);

            for (int i = 0; i < GizmoVerticalLineCount; i++)
            {
                Vector3 rimOffset = GetRimOffset(i, GizmoVerticalLineCount);
                Gizmos.DrawLine(topCenter + rimOffset, bottomCenter + rimOffset);
            }
        }

        private void DrawCircle(Vector3 circleCenter)
        {
            Vector3 previousPoint = circleCenter + GetRimOffset(0, GizmoCircleSegments);
            for (int i = 1; i <= GizmoCircleSegments; i++)
            {
                Vector3 nextPoint = circleCenter + GetRimOffset(i, GizmoCircleSegments);
                Gizmos.DrawLine(previousPoint, nextPoint);
                previousPoint = nextPoint;
            }
        }

        private Vector3 GetRimOffset(int index, int count)
        {
            float angle = index * Mathf.PI * 2f / count;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }
    }
}
