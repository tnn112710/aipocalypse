using UnityEngine;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Spawns ripple rings on the Sunfish Water while this transform touches the water: a trail while it moves, slow rings
    /// while it stays still and a splash when it drops in. Put it at the point that crosses the water, such as the feet of a
    /// wading character or the root of a bobber. Needs a <see cref="SunfishWaterSurface"/> under it and a
    /// <see cref="SunfishWaterRipples"/> in the scene. Only reads its own transform, so it works on any object.
    /// </summary>
    public class WaterRippleEmitter : MonoBehaviour
    {
        private const float DefaultMaxDepth = 0.6f;
        private const float DefaultSurfaceTolerance = 0.05f;
        private const float DefaultTrailSpacing = 0.35f;
        private const float DefaultMinTrailSpeed = 0.2f;
        private const float DefaultFullStrengthSpeed = 4f;
        private const float DefaultMinTrailStrength = 0.3f;
        private const float DefaultIdleInterval = 1.6f;
        private const float DefaultIdleIntervalJitter = 0.6f;
        private const float DefaultMinEntrySpeed = 1.5f;
        // A larger move in one frame is treated as a teleport, not as movement through the water.
        private const float MaxFrameTravelDistance = 2f;

        [Header("Water Contact")]
        [Tooltip("Deepest this transform can be under the surface and still make ripples, in meters. Use about knee height for wading feet.")]
        [Min(0f)]
        [SerializeField] private float maxDepth = DefaultMaxDepth;

        [Tooltip("How far above the surface this transform still counts as touching the water, in meters.")]
        [Min(0f)]
        [SerializeField] private float surfaceTolerance = DefaultSurfaceTolerance;

        [Header("Trail")]
        [Tooltip("Spawn rings while moving through the water.")]
        [SerializeField] private bool emitTrail = true;

        [Tooltip("Horizontal distance travelled between two trail rings, in meters.")]
        [Min(0.01f)]
        [SerializeField] private float trailSpacing = DefaultTrailSpacing;

        [Tooltip("Horizontal speed below which no trail rings are spawned, in m/s. Slower counts as standing still.")]
        [Min(0f)]
        [SerializeField] private float minTrailSpeed = DefaultMinTrailSpeed;

        [Tooltip("Horizontal speed at which trail rings reach full strength, in m/s.")]
        [Min(0.01f)]
        [SerializeField] private float fullStrengthSpeed = DefaultFullStrengthSpeed;

        [Tooltip("Strength of the trail rings at the minimum trail speed, relative to full strength.")]
        [Range(0f, 1f)]
        [SerializeField] private float minTrailStrength = DefaultMinTrailStrength;

        [Tooltip("Look of the trail rings.")]
        [SerializeField] private WaterRippleSettings trailRipple = new WaterRippleSettings(0.6f, 0.5f, 2f, 0.2f);

        [Header("Idle")]
        [Tooltip("Spawn slow rings while standing still in the water.")]
        [SerializeField] private bool emitIdle = true;

        [Tooltip("Average seconds between idle rings.")]
        [Min(0.05f)]
        [SerializeField] private float idleInterval = DefaultIdleInterval;

        [Tooltip("Random seconds added to or removed from each idle interval, so the rings don't pulse like a metronome.")]
        [Min(0f)]
        [SerializeField] private float idleIntervalJitter = DefaultIdleIntervalJitter;

        [Tooltip("Look of the idle rings.")]
        [SerializeField] private WaterRippleSettings idleRipple = new WaterRippleSettings(0.25f, 0.25f, 2.5f, 0.12f);

        [Header("Entry Splash")]
        [Tooltip("Spawn a big ring when this transform drops into the water.")]
        [SerializeField] private bool emitEntrySplash = true;

        [Tooltip("Downward speed needed for the entry splash, in m/s, so walking in from the shore stays quiet.")]
        [Min(0f)]
        [SerializeField] private float minEntrySpeed = DefaultMinEntrySpeed;

        [Tooltip("Look of the entry splash ring.")]
        [SerializeField] private WaterRippleSettings entryRipple = new WaterRippleSettings(1f, 0.8f, 2.5f, 0.4f);

        private Vector3 lastPosition;
        private bool wasInWater;
        private float distanceSinceTrailRipple;
        private float idleTimer;

        /// <summary>True while this transform touches the water.</summary>
        public bool IsInWater => wasInWater;

        /// <summary>Spawns a ring at the water surface under this transform, whether or not it currently touches the water.</summary>
        /// <param name="settings">Look of the ring.</param>
        /// <param name="strengthMultiplier">Scales the ring strength.</param>
        public void Emit(WaterRippleSettings settings, float strengthMultiplier = 1f)
        {
            SunfishWaterRipples.EmitAtSurface(transform.position, settings, strengthMultiplier);
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            wasInWater = false;
            distanceSinceTrailRipple = 0f;
            ResetIdleTimer();
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 frameMove = position - lastPosition;
            lastPosition = position;
            if (frameMove.sqrMagnitude > MaxFrameTravelDistance * MaxFrameTravelDistance)
            {
                frameMove = Vector3.zero;
            }

            bool inWater = TryGetSurfacePoint(position, out Vector3 surfacePoint);
            if (inWater)
            {
                if (!wasInWater)
                {
                    EnterWater(surfacePoint, -frameMove.y / deltaTime);
                }

                UpdateRipples(surfacePoint, new Vector2(frameMove.x, frameMove.z).magnitude, deltaTime);
            }

            wasInWater = inWater;
        }

        private bool TryGetSurfacePoint(Vector3 position, out Vector3 surfacePoint)
        {
            surfacePoint = position;
            if (!SunfishWaterSurface.TrySampleAt(position, out WaterSurfaceSample sample))
            {
                return false;
            }

            float depth = sample.Height - position.y;
            surfacePoint.y = sample.Height;
            return depth >= -surfaceTolerance && depth <= maxDepth;
        }

        private void EnterWater(Vector3 surfacePoint, float downwardSpeed)
        {
            distanceSinceTrailRipple = 0f;
            ResetIdleTimer();
            if (emitEntrySplash && downwardSpeed >= minEntrySpeed)
            {
                SunfishWaterRipples.Emit(surfacePoint, entryRipple);
            }
        }

        private void UpdateRipples(Vector3 surfacePoint, float planarDistance, float deltaTime)
        {
            float planarSpeed = planarDistance / deltaTime;
            if (planarSpeed >= minTrailSpeed)
            {
                ResetIdleTimer();
                if (!emitTrail)
                {
                    return;
                }

                distanceSinceTrailRipple += planarDistance;
                if (distanceSinceTrailRipple >= trailSpacing)
                {
                    distanceSinceTrailRipple = 0f;
                    float speedBlend = Mathf.InverseLerp(minTrailSpeed, fullStrengthSpeed, planarSpeed);
                    SunfishWaterRipples.Emit(surfacePoint, trailRipple, Mathf.Lerp(minTrailStrength, 1f, speedBlend));
                }

                return;
            }

            if (!emitIdle)
            {
                return;
            }

            idleTimer -= deltaTime;
            if (idleTimer <= 0f)
            {
                ResetIdleTimer();
                SunfishWaterRipples.Emit(surfacePoint, idleRipple);
            }
        }

        private void ResetIdleTimer()
        {
            idleTimer = Mathf.Max(idleInterval + Random.Range(-idleIntervalJitter, idleIntervalJitter), 0f);
        }
    }
}
