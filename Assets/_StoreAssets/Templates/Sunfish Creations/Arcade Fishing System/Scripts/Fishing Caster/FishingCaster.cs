using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Handles casting a fishing line and detecting valid water spots.
    /// </summary>
    public class FishingCaster : MonoBehaviour
    {
        private const string LogPrefix = "[FishingCaster]";
        private const string WaterLayerName = "Water";

        private const float DefaultCastDistance = 10f;
        private const float DefaultSearchRadius = 3f;
        private const float DefaultHeightOffset = -1.6f;
        private const float DefaultCastStartHeight = 2.2f;
        private const float DefaultLeftBias = 0.6f;
        private const float DefaultRightBias = 0.3f;
        private const int DefaultBisectionIterations = 8;
        private const float DefaultRetrievalGizmoSize = 0.15f;
        private const float DefaultMinDistance = 10f;

        private const float RayExtraDistance = 0.1f;
        private const float SurfaceSnapRayMargin = 0.5f;
        private const float DownwardBlockTolerance = 0.05f;
        private const float DebugRayDuration = 2f;
        private const float DownwardRayHeightMargin = 10f;
        private const float RetrievalRayStartHeight = 5f;
        private const float RetrievalRayLength = 20f;
        private const float ShoreRayLength = 15f;
        private const float SurfaceRayLength = 10f;
        private const float ShoreSearchStep = 0.5f;
        private const int MaxShoreAttempts = 3;
        private const float MinSegmentLength = 0.01f;
        private const float TargetGizmoRadius = 0.1f;
        private const int AimArcSegments = 16;
        private const float AimSurfaceRayHeightMargin = 10f;
        private const float AimSurfaceRayLength = 50f;
        private const int MaxLineOfSightHits = 32;

        private static readonly RaycastHit[] LineOfSightHits = new RaycastHit[MaxLineOfSightHits];
        private static readonly RaycastHitDistanceComparer HitDistanceComparer = new RaycastHitDistanceComparer();

        private static readonly Color SearchGizmoColor = Color.blue;
        private static readonly Color ShorePushGizmoColor = Color.magenta;

        [Tooltip("Enables or disables the fishing caster behavior.")]
        public bool active = true;

        [Header("Player Radius Casting")]
        [Tooltip("How far in front of the caster to start searching for water.")]
        public float castDistance = DefaultCastDistance;

        [Tooltip("Search radius around the target point for water colliders.")]
        public float searchRadius = DefaultSearchRadius;

        [Tooltip("Vertical offset applied to the search center point.")]
        public float heightOffset = DefaultHeightOffset;

        [Tooltip("Height above the caster where the line-of-sight ray starts.")]
        public float castStartHeight = DefaultCastStartHeight;

        [Header("Cast Bias")]
        [Tooltip("How strongly to pull toward the LEFT when biased left.")]
        public float leftBiasStrength = DefaultLeftBias;

        [Tooltip("How strongly to pull toward the RIGHT when biased right.")]
        public float rightBiasStrength = DefaultRightBias;

        [Tooltip("If true, prefers water spots closer to the target point.")]
        public bool preferCloserSpots = true;

        [Header("Water Detection")]
        [Tooltip("Layer mask for water colliders. Should include your water layer.")]
        public LayerMask waterLayer;

        [Tooltip("Layers that block line of sight to water (e.g., terrain, walls).")]
        public LayerMask blockingLayers;

        [Tooltip("Draw the water search area and the line-of-sight rays in the Scene view.")]
        [SerializeField] private bool drawDebugGizmos;

        [Tooltip("Max iterations for bisection to find the retrieval point.")]
        [Min(1)]
        [SerializeField] private int maxBisectionIterations = DefaultBisectionIterations;

        [Tooltip("Visual size of the retrieval point gizmo.")]
        [SerializeField] private float retrievalGizmoSize = DefaultRetrievalGizmoSize;

        [Header("Line In Water")]
        [Tooltip("Minimum length (XZ) of line lying in the water, from where it enters the water (the shore, or the character when wading) to the bobber. Fixed casts that land closer are pushed out. Prevents 'cheese' casts.")]
        public float minDistance = DefaultMinDistance;

        private Vector3 retrievalPoint;
        private bool hasRetrievalPoint;
        private bool lastCastWasLeft;
        private Vector3 shorePushFoundPoint;
        private Vector3 shorePushLandingPoint;
        private bool hasShorePush;

        /// <summary>Last computed point on the shore where the line is retrieved.</summary>
        public Vector3 RetrievalPoint => retrievalPoint;

        /// <summary>True once a retrieval point has been computed.</summary>
        public bool HasRetrievalPoint => hasRetrievalPoint;

        protected virtual void Reset()
        {
            if (waterLayer == 0)
            {
                waterLayer = LayerMask.GetMask(WaterLayerName);
            }
        }

        /// <summary>
        /// Attempts to find a valid water surface to cast to.
        /// </summary>
        /// <param name="waterHitPoint">Point on the water that was found.</param>
        /// <param name="hitWaterObject">GameObject of the water collider that was found.</param>
        /// <returns>True if water was detected.</returns>
        public virtual bool TryCastToWater(out Vector3 waterHitPoint, out GameObject hitWaterObject)
        {
            waterHitPoint = Vector3.zero;
            hitWaterObject = null;

            if (!active)
            {
                LogVerbose("Fishing Caster is inactive.");
                return false;
            }

            if (!TryFindWater(out waterHitPoint, out hitWaterObject))
            {
                // Always logged: casting while facing away from the water is a common setup puzzle.
                Debug.Log($"{LogPrefix} No water detected. The search runs in front of the character", this);
                return false;
            }

            LogVerbose($"Water detected: '{hitWaterObject.name}' at {waterHitPoint} (retrieval point {retrievalPoint}).");
            return true;
        }

        /// <summary>
        /// Finds the <see cref="FishableArea"/> on the detected water object (or its parents).
        /// </summary>
        /// <param name="hitWaterObject">Water object returned by <see cref="TryCastToWater"/>.</param>
        /// <param name="area">The fishable area found, or null.</param>
        /// <returns>True if a fishable area exists.</returns>
        public bool TryGetFishableArea(GameObject hitWaterObject, out FishableArea area)
        {
            area = hitWaterObject != null ? hitWaterObject.GetComponentInParent<FishableArea>() : null;
            return area != null;
        }

        /// <summary>
        /// Aimed cast mode: finds where a cast of the given length along a horizontal direction lands, following the same
        /// arc the bobber flies. The cast is valid when the arc reaches fishable water without hitting anything first.
        /// </summary>
        /// <param name="arcStart">World point the flight starts from (the rod tip).</param>
        /// <param name="flatDirection">Horizontal aim direction. Its height is ignored.</param>
        /// <param name="distance">Horizontal distance from the caster to the aimed point, in meters.</param>
        /// <param name="arcHeight">Height of the flight arc, as used by <see cref="FishingBobber.EvaluateCastArc"/>.</param>
        /// <param name="result">Landing point, surface normal, validity and fishable area.</param>
        /// <returns>True if the cast lands on fishable water.</returns>
        public bool TrySolveAimedCast(Vector3 arcStart, Vector3 flatDirection, float distance, float arcHeight, out FishingCastAimResult result)
        {
            flatDirection.y = 0f;
            flatDirection = flatDirection.sqrMagnitude > 0f ? flatDirection.normalized : transform.forward;
            Vector3 aimedPoint = transform.position + flatDirection * distance;
            result = new FishingCastAimResult
            {
                LandingPoint = aimedPoint,
                SurfaceNormal = Vector3.up,
                IsValid = false,
                Area = null
            };

            if (!active)
            {
                return false;
            }

            int combinedLayers = waterLayer | blockingLayers;
            float rayStartHeight = Mathf.Max(arcStart.y, transform.position.y + castStartHeight) + AimSurfaceRayHeightMargin;
            Vector3 surfaceRayOrigin = new Vector3(aimedPoint.x, rayStartHeight, aimedPoint.z);
            if (!TryGetFirstBlocker(surfaceRayOrigin, Vector3.down, AimSurfaceRayLength, combinedLayers, out RaycastHit surfaceHit, false))
            {
                return false;
            }

            Collider landingCollider = surfaceHit.collider;
            bool landsOnWater = IsInLayerMask(landingCollider.gameObject.layer, waterLayer);
            result.LandingPoint = landsOnWater ? SnapToWaterSurface(landingCollider, surfaceHit.point) : surfaceHit.point;
            result.SurfaceNormal = landsOnWater ? Vector3.up : surfaceHit.normal;

            if (TryFindArcObstruction(arcStart, result.LandingPoint, arcHeight, landingCollider, combinedLayers, out RaycastHit obstruction))
            {
                result.LandingPoint = obstruction.point;
                result.SurfaceNormal = obstruction.normal;
                return false;
            }

            if (!landsOnWater || !TryGetFishableArea(landingCollider.gameObject, out FishableArea area))
            {
                return false;
            }

            result.IsValid = true;
            result.Area = area;
            return true;
        }

        /// <summary>
        /// Aimed cast mode: stores the shore point the line is retrieved to for a cast that lands on the given water point.
        /// The minimum shore distance is not enforced, because the player picked the spot.
        /// </summary>
        /// <param name="waterPoint">World point on the water where the bobber lands.</param>
        public void CommitAimedCast(Vector3 waterPoint)
        {
            retrievalPoint = FindRetrievalPoint(transform.position, waterPoint);
            hasRetrievalPoint = true;
            hasShorePush = false;
            LogVerbose($"Aimed cast to {waterPoint} (retrieval point {retrievalPoint}).");
        }

        // Walks the flight arc and reports the first collider that is not the landing surface itself.
        private bool TryFindArcObstruction(Vector3 arcStart, Vector3 landingPoint, float arcHeight, Collider landingCollider, int layers, out RaycastHit obstruction)
        {
            Vector3 previous = arcStart;
            for (int i = 1; i <= AimArcSegments; i++)
            {
                Vector3 point = FishingBobber.EvaluateCastArc(arcStart, landingPoint, i / (float)AimArcSegments, arcHeight);
                Vector3 segment = point - previous;
                float segmentLength = segment.magnitude;
                if (segmentLength > MinSegmentLength
                    && TryGetFirstBlocker(previous, segment / segmentLength, segmentLength, layers, out RaycastHit hit, false)
                    && hit.collider != landingCollider
                    && !IsInLayerMask(hit.collider.gameObject.layer, waterLayer))
                {
                    obstruction = hit;
                    return true;
                }

                previous = point;
            }

            obstruction = default;
            return false;
        }

        private bool TryFindWater(out Vector3 waterHitPoint, out GameObject hitWaterObject)
        {
            Vector3 sphereCenter = transform.position + transform.forward * castDistance + Vector3.up * heightOffset;
            LogVerbose($"Cast started from {transform.position}, forward {transform.forward}, sphere center {sphereCenter}.");

            Vector3 randomOffset = Random.insideUnitSphere * searchRadius;
            Vector3 biasDirection;
            float biasStrength;

            if (lastCastWasLeft)
            {
                biasDirection = transform.right;
                biasStrength = rightBiasStrength;
            }
            else
            {
                biasDirection = -transform.right;
                biasStrength = leftBiasStrength;
            }

            lastCastWasLeft = !lastCastWasLeft;

            randomOffset += biasDirection * biasStrength * searchRadius;
            randomOffset.y = 0f;

            if (randomOffset.magnitude > searchRadius)
            {
                randomOffset = randomOffset.normalized * searchRadius;
            }

            if (TryFindValidWaterAt(sphereCenter + randomOffset, out waterHitPoint, out hitWaterObject)
                && EnforceMinDistance(ref waterHitPoint))
            {
                return true;
            }

            // Fallback: try the opposite direction.
            if (TryFindValidWaterAt(sphereCenter - randomOffset, out waterHitPoint, out hitWaterObject))
            {
                LogVerbose("Primary cast failed. Used fallback point in opposite direction.");
                if (EnforceMinDistance(ref waterHitPoint))
                {
                    return true;
                }
            }

            waterHitPoint = Vector3.zero;
            hitWaterObject = null;
            return false;
        }

        private bool TryFindValidWaterAt(Vector3 targetPoint, out Vector3 waterHitPoint, out GameObject hitWaterObject)
        {
            waterHitPoint = Vector3.zero;
            hitWaterObject = null;

            // Collide makes this independent of the project-wide trigger query setting.
            Collider[] waterColliders = Physics.OverlapSphere(targetPoint, searchRadius, waterLayer, QueryTriggerInteraction.Collide);
            if (waterColliders.Length == 0)
            {
                LogVerbose($"No water colliders near point {targetPoint} (radius {searchRadius}, water mask value {waterLayer.value}).");
                return false;
            }

            LogVerbose($"Found {waterColliders.Length} water collider(s) near {targetPoint}: "
                + string.Join(", ", System.Array.ConvertAll(waterColliders, c => $"'{c.name}' (layer '{LayerMask.LayerToName(c.gameObject.layer)}', top y {c.bounds.max.y:F2})")));

            Collider bestWater = null;
            float bestScore = float.MaxValue;
            Vector3 bestHitPoint = Vector3.zero;

            Vector3 startPoint = transform.position + Vector3.up * castStartHeight;
            int combinedLayers = waterLayer | blockingLayers;

            foreach (Collider waterCollider in waterColliders)
            {
                Vector3 closestPoint = waterCollider.ClosestPoint(targetPoint);
                Vector3 directionToWater = (closestPoint - startPoint).normalized;
                float rayDistance = Vector3.Distance(startPoint, closestPoint) + RayExtraDistance;

                bool hitSomething = TryGetFirstBlocker(startPoint, directionToWater, rayDistance, combinedLayers, out RaycastHit hit);
                if (hitSomething && !IsInLayerMask(hit.collider.gameObject.layer, waterLayer))
                {
                    LogVerbose($"'{waterCollider.name}' rejected: line of sight from {startPoint} to {closestPoint} blocked by '{hit.collider.name}' "
                        + $"(layer '{LayerMask.LayerToName(hit.collider.gameObject.layer)}', hit at {hit.point}, distance {hit.distance:F2} of {rayDistance:F2}, "
                        + $"{rayDistance - hit.distance:F2} before the end).");
                    if (drawDebugGizmos)
                    {
                        Debug.DrawRay(startPoint, directionToWater * hit.distance, Color.red, DebugRayDuration);
                    }
                    continue;
                }

                Vector3 downwardStartPoint = new Vector3(targetPoint.x, startPoint.y + DownwardRayHeightMargin, targetPoint.z);
                float downwardDistance = startPoint.y - targetPoint.y + DownwardRayHeightMargin;
                // Only blockers above the water surface (top of the water collider) count, e.g. roofs or bridges.
                if (Physics.Raycast(downwardStartPoint, Vector3.down, out RaycastHit downHit, downwardDistance, blockingLayers, QueryTriggerInteraction.Ignore)
                    && downHit.point.y > waterCollider.bounds.max.y + DownwardBlockTolerance)
                {
                    if (drawDebugGizmos)
                    {
                        Debug.DrawRay(downwardStartPoint, Vector3.down * downHit.distance, Color.yellow, DebugRayDuration);
                    }
                    LogVerbose($"'{waterCollider.name}' blocked from above by '{downHit.collider.name}'.");
                    continue;
                }

                if (drawDebugGizmos)
                {
                    Debug.DrawRay(startPoint, directionToWater * rayDistance, Color.green, DebugRayDuration);
                    Debug.DrawRay(downwardStartPoint, Vector3.down * downwardDistance, Color.cyan, DebugRayDuration);
                }

                float score = preferCloserSpots ? Vector3.Distance(targetPoint, closestPoint) : Random.value;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestWater = waterCollider;
                    bestHitPoint = closestPoint;
                }
            }

            if (bestWater == null)
            {
                LogVerbose($"All {waterColliders.Length} water collider(s) near {targetPoint} were rejected (see messages above).");
                return false;
            }

            waterHitPoint = SnapToWaterSurface(bestWater, bestHitPoint);
            hitWaterObject = bestWater.gameObject;
            return true;
        }

        /// <summary>
        /// Collider.ClosestPoint returns the query point itself when it lies inside the collider, which would leave the hit point below the surface.
        /// This moves the point vertically onto the top surface of the water collider.
        /// </summary>
        private static Vector3 SnapToWaterSurface(Collider waterCollider, Vector3 point)
        {
            Bounds bounds = waterCollider.bounds;
            Vector3 rayOrigin = new Vector3(point.x, bounds.max.y + SurfaceSnapRayMargin, point.z);
            Ray downRay = new Ray(rayOrigin, Vector3.down);
            if (waterCollider.Raycast(downRay, out RaycastHit surfaceHit, bounds.size.y + SurfaceSnapRayMargin * 2f))
            {
                return new Vector3(point.x, surfaceHit.point.y, point.z);
            }

            return point;
        }

        /// <summary>
        /// Adjusts the water hit point so it is at least <see cref="minDistance"/> from the retrieval point,
        /// where the line enters the water.
        /// </summary>
        private bool EnforceMinDistance(ref Vector3 waterHitPoint)
        {
            Vector3 playerPos = transform.position;
            retrievalPoint = FindRetrievalPoint(playerPos, waterHitPoint);
            hasRetrievalPoint = true;
            hasShorePush = false;

            Vector2 bobber2D = new Vector2(waterHitPoint.x, waterHitPoint.z);
            Vector2 retrieval2D = new Vector2(retrievalPoint.x, retrievalPoint.z);

            float shoreDistance = Vector2.Distance(bobber2D, retrieval2D);
            LogVerbose($"Min distance check: water point {waterHitPoint}, retrieval point {retrievalPoint}, distance {shoreDistance:F2} (min {minDistance}).");
            if (shoreDistance >= minDistance)
            {
                return true;
            }

            Vector2 pushDirection = (bobber2D - retrieval2D).normalized;
            if (pushDirection == Vector2.zero)
            {
                pushDirection = new Vector2(transform.forward.x, transform.forward.z).normalized;
            }

            for (int attempt = 1; attempt <= MaxShoreAttempts; attempt++)
            {
                float targetDistance = minDistance + (attempt - 1) * ShoreSearchStep;
                Vector2 candidate2D = retrieval2D + pushDirection * targetDistance;
                Vector3 rayOrigin = new Vector3(candidate2D.x, playerPos.y + RetrievalRayStartHeight, candidate2D.y);

                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, ShoreRayLength, waterLayer, QueryTriggerInteraction.Collide))
                {
                    shorePushFoundPoint = waterHitPoint;
                    waterHitPoint = new Vector3(candidate2D.x, hit.point.y, candidate2D.y);
                    retrievalPoint = new Vector3(retrieval2D.x, hit.point.y, retrieval2D.y);
                    shorePushLandingPoint = waterHitPoint;
                    hasShorePush = true;
                    LogVerbose($"Point found at <color=#{ColorUtility.ToHtmlStringRGB(SearchGizmoColor)}>{shorePushFoundPoint}</color>, "
                        + $"cast moved to <color=#{ColorUtility.ToHtmlStringRGB(ShorePushGizmoColor)}>{shorePushLandingPoint}</color> "
                        + $"due to the Min Distance: {minDistance}m.");
                    return true;
                }
            }

            // Keep the original point rather than failing.
            LogVerbose($"Could not enforce min distance ({minDistance}m). Using original point.");
            return true;
        }

        /// <summary>
        /// Finds the first point in water along the line from the player to the water hit using bisection.
        /// </summary>
        private Vector3 FindRetrievalPoint(Vector3 playerPos, Vector3 waterHitPos)
        {
            Vector2 left = new Vector2(playerPos.x, playerPos.z);
            Vector2 right = new Vector2(waterHitPos.x, waterHitPos.z);

            if (Vector2.Distance(left, right) < MinSegmentLength)
            {
                return waterHitPos;
            }

            int combinedLayers = waterLayer | blockingLayers;
            for (int i = 0; i < maxBisectionIterations; i++)
            {
                Vector2 mid2D = Vector2.Lerp(left, right, 0.5f);
                Vector3 mid3D = new Vector3(mid2D.x, playerPos.y + RetrievalRayStartHeight, mid2D.y);

                if (Physics.Raycast(mid3D, Vector3.down, out RaycastHit hit, RetrievalRayLength, combinedLayers, QueryTriggerInteraction.Collide)
                    && IsInLayerMask(hit.collider.gameObject.layer, waterLayer))
                {
                    right = mid2D;
                }
                else
                {
                    left = mid2D;
                }
            }

            Vector3 result = new Vector3(right.x, waterHitPos.y, right.y);
            Vector3 rayStart = waterHitPos + Vector3.up * RetrievalRayStartHeight;
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit surfaceHit, SurfaceRayLength, waterLayer, QueryTriggerInteraction.Collide))
            {
                result.y = surfaceHit.point.y;
            }

            return result;
        }

        /// <summary>
        /// Finds the closest collider along the ray that counts for line of sight. Trigger volumes that are not water
        /// (for example interaction areas) and colliders of the character itself are ignored.
        /// </summary>
        private bool TryGetFirstBlocker(Vector3 origin, Vector3 direction, float distance, int layers, out RaycastHit blocker, bool logIgnored = true)
        {
            int hitCount = Physics.RaycastNonAlloc(origin, direction, LineOfSightHits, distance, layers, QueryTriggerInteraction.Collide);
            System.Array.Sort(LineOfSightHits, 0, hitCount, HitDistanceComparer);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit candidate = LineOfSightHits[i];
                bool isWater = IsInLayerMask(candidate.collider.gameObject.layer, waterLayer);
                if (!isWater && (candidate.collider.isTrigger || candidate.collider.transform.IsChildOf(transform.root)))
                {
                    if (logIgnored)
                    {
                        LogVerbose($"Ignored '{candidate.collider.name}' for line of sight (trigger or part of the character).");
                    }
                    continue;
                }

                blocker = candidate;
                return true;
            }

            blocker = default;
            return false;
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return ((1 << layer) & mask) != 0;
        }

        private sealed class RaycastHitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            /// <summary>Orders two hits from nearest to farthest.</summary>
            public int Compare(RaycastHit a, RaycastHit b)
            {
                return a.distance.CompareTo(b.distance);
            }
        }

        [System.Diagnostics.Conditional(FishingLog.VerboseDefine)]
        private void LogVerbose(string message)
        {
            FishingLog.Verbose($"{LogPrefix} {message}", this);
        }

        private void OnDrawGizmos()
        {
            if (!drawDebugGizmos)
            {
                return;
            }

            // The search sphere is only used by Fixed casts; Aimed casts land where the player aims.
            if (ArcadeFishingGlobalSettings.CurrentCastMode != FishingCastMode.Aimed)
            {
                Vector3 targetPoint = transform.position + transform.forward * castDistance + Vector3.up * heightOffset;
                Vector3 startPoint = transform.position + Vector3.up * castStartHeight;

                Gizmos.color = SearchGizmoColor;
                Gizmos.DrawWireSphere(targetPoint, searchRadius);

                Gizmos.color = Color.green;
                Gizmos.DrawLine(startPoint, targetPoint);
                Gizmos.DrawSphere(targetPoint, TargetGizmoRadius);

                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(startPoint, TargetGizmoRadius);
            }

            if (hasRetrievalPoint)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(retrievalPoint, retrievalGizmoSize);
            }

            // Shows how the last cast was moved from the point found in the sphere to where the bobber lands.
            if (hasShorePush)
            {
                Gizmos.color = SearchGizmoColor;
                Gizmos.DrawSphere(shorePushFoundPoint, TargetGizmoRadius);

                Gizmos.color = ShorePushGizmoColor;
                Gizmos.DrawLine(shorePushFoundPoint, shorePushLandingPoint);
                Gizmos.DrawSphere(shorePushLandingPoint, TargetGizmoRadius);
            }
        }
    }
}
