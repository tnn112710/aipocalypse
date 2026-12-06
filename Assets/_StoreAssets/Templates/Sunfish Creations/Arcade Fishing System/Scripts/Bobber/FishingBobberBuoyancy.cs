using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Lightweight float simulation for the bobber: a damped spring keeps it on the animated water surface, tilts it with
    /// the waves and leans it when the line drags it. No Rigidbody, so the scripted cast, retract and reel movement stay in
    /// control. Uses <see cref="SunfishWaterSurface"/> when one is under the bobber, otherwise a flat plane at the landing height.
    /// Driven by <see cref="FishingBobber"/>; put it on the bobber root.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public class FishingBobberBuoyancy : MonoBehaviour
    {
        // Runs before FishingLine (2001) so the line follows the final floating pose.
        private const int ExecutionOrder = 2000;
        private const float DefaultWaterlineOffset = 0f;
        private const float DefaultBuoyancyStiffness = 120f;
        private const float DefaultMaxBuoyantAcceleration = 40f;
        private const float DefaultWaterDrag = 10f;
        private const float DefaultGravity = 9.81f;
        private const float DefaultMaxEntrySpeed = 3f;
        private const float DefaultNormalFollow = 0.8f;
        private const float DefaultTiltStiffness = 60f;
        private const float DefaultTiltDamping = 8f;
        private const float DefaultDragLeanPerSpeed = 25f;
        private const float DefaultMaxTiltAngle = 35f;
        private const float DefaultExtraBobAmplitude = 0f;
        private const float DefaultExtraBobSpeed = 2f;
        private const float MaxSimulationStep = 1f / 60f;
        private const float VelocitySmoothingRate = 10f;
        private const float MinLeanSpeed = 0.01f;

        [Header("Floating")]
        [Tooltip("Height of the bobber root above the water surface when it rests, in meters. Negative values sink it deeper.")]
        [SerializeField] private float waterlineOffset = DefaultWaterlineOffset;

        [Tooltip("How strongly the water pushes the bobber back to the waterline. Higher values follow the waves more tightly and bounce faster.")]
        [Min(0f)]
        [SerializeField] private float buoyancyStiffness = DefaultBuoyancyStiffness;

        [Tooltip("Strongest upward acceleration the water can apply, in m/s². Limits how fast a deep plunge pops back up.")]
        [Min(0f)]
        [SerializeField] private float maxBuoyantAcceleration = DefaultMaxBuoyantAcceleration;

        [Tooltip("Damping of the vertical motion while under the waterline. Lower values bounce longer after landing.")]
        [Min(0f)]
        [SerializeField] private float waterDrag = DefaultWaterDrag;

        [Tooltip("Downward acceleration while above the waterline, in m/s².")]
        [Min(0f)]
        [SerializeField] private float gravity = DefaultGravity;

        [Tooltip("Fastest downward speed carried from the cast into the water, in m/s. Controls how deep the landing plunge goes.")]
        [Min(0f)]
        [SerializeField] private float maxEntrySpeed = DefaultMaxEntrySpeed;

        [Header("Tilt")]
        [Tooltip("How much the bobber aligns with the wave slope (0 = stays upright, 1 = fully follows the surface normal).")]
        [Range(0f, 1f)]
        [SerializeField] private float normalFollow = DefaultNormalFollow;

        [Tooltip("How quickly the tilt reaches its target.")]
        [Min(0f)]
        [SerializeField] private float tiltStiffness = DefaultTiltStiffness;

        [Tooltip("Damping of the tilt. Lower values wobble longer.")]
        [Min(0f)]
        [SerializeField] private float tiltDamping = DefaultTiltDamping;

        [Tooltip("Degrees the bobber leans toward its movement per m/s of horizontal speed, e.g. when the line drags it.")]
        [Min(0f)]
        [SerializeField] private float dragLeanPerSpeed = DefaultDragLeanPerSpeed;

        [Tooltip("Maximum tilt away from upright, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float maxTiltAngle = DefaultMaxTiltAngle;

        [Header("Extra Bobbing")]
        [Tooltip("Extra up and down bobbing on top of the waves, in meters. Useful on calm water. 0 disables it.")]
        [Min(0f)]
        [SerializeField] private float extraBobAmplitude = DefaultExtraBobAmplitude;

        [Tooltip("Speed of the extra bobbing.")]
        [Min(0f)]
        [SerializeField] private float extraBobSpeed = DefaultExtraBobSpeed;

        private float restHeight;
        private float verticalVelocity;
        private Vector3 currentUp = Vector3.up;
        private Vector3 upVelocity;
        private Vector3 smoothedHorizontalVelocity;
        private Vector3 lastPosition;
        private Quaternion yawRotation = Quaternion.identity;

        /// <summary>True while the bobber floats on the water.</summary>
        public bool IsFloating { get; private set; }

        /// <summary>Facing of the bobber around the world Y axis, without the wave tilt and drag lean.</summary>
        public Quaternion YawRotation => yawRotation;

        /// <summary>Starts floating from the current position, keeping the current facing.</summary>
        /// <param name="fallbackWaterHeight">Water height used when no <see cref="SunfishWaterSurface"/> is under the bobber.</param>
        /// <param name="entryVerticalSpeed">Vertical speed the bobber hits the water with, in m/s (negative is downward).</param>
        public void BeginFloating(float fallbackWaterHeight, float entryVerticalSpeed)
        {
            restHeight = fallbackWaterHeight;
            verticalVelocity = Mathf.Max(entryVerticalSpeed, -maxEntrySpeed);
            yawRotation = GetYawRotation(transform.rotation);
            currentUp = Vector3.up;
            upVelocity = Vector3.zero;
            smoothedHorizontalVelocity = Vector3.zero;
            lastPosition = transform.position;
            IsFloating = true;
        }

        /// <summary>Stops floating and puts the bobber back upright, keeping its facing.</summary>
        public void StopFloating()
        {
            if (!IsFloating)
            {
                return;
            }

            IsFloating = false;
            transform.rotation = yawRotation;
        }

        private void OnDisable()
        {
            IsFloating = false;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (!IsFloating || deltaTime <= 0f)
            {
                return;
            }

            Vector3 position = transform.position;
            WaterSurfaceSample surface = SampleSurface(position);
            float targetHeight = surface.Height + waterlineOffset
                + Mathf.Sin(Time.time * extraBobSpeed) * extraBobAmplitude;

            // Sub-steps keep the spring stable on low frame rates.
            int steps = Mathf.CeilToInt(deltaTime / MaxSimulationStep);
            float stepTime = deltaTime / steps;
            float height = position.y;
            for (int i = 0; i < steps; i++)
            {
                SimulateHeight(ref height, targetHeight, stepTime);
            }

            UpdateHorizontalVelocity(position, deltaTime);
            Vector3 targetUp = GetTargetUp(surface.Normal);
            for (int i = 0; i < steps; i++)
            {
                SimulateTilt(targetUp, stepTime);
            }

            position.y = height;
            transform.position = position;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, currentUp) * yawRotation;
            lastPosition = position;
        }

        private WaterSurfaceSample SampleSurface(Vector3 position)
        {
            if (SunfishWaterSurface.TrySampleAt(position, out WaterSurfaceSample sample))
            {
                return sample;
            }

            return new WaterSurfaceSample(restHeight, Vector3.up);
        }

        private void SimulateHeight(ref float height, float targetHeight, float stepTime)
        {
            float depth = targetHeight - height;
            float acceleration;
            if (depth > 0f)
            {
                // Under the waterline: buoyancy pushes up, water drag slows it down.
                acceleration = Mathf.Min(buoyancyStiffness * depth, maxBuoyantAcceleration) - waterDrag * verticalVelocity;
            }
            else
            {
                // Above the waterline: the spring pulls it down, but never harder than gravity.
                acceleration = Mathf.Max(buoyancyStiffness * depth, -gravity);
            }

            verticalVelocity += acceleration * stepTime;
            height += verticalVelocity * stepTime;
        }

        private void UpdateHorizontalVelocity(Vector3 position, float deltaTime)
        {
            Vector3 velocity = (position - lastPosition) / deltaTime;
            velocity.y = 0f;
            float blend = 1f - Mathf.Exp(-VelocitySmoothingRate * deltaTime);
            smoothedHorizontalVelocity = Vector3.Lerp(smoothedHorizontalVelocity, velocity, blend);
        }

        private Vector3 GetTargetUp(Vector3 surfaceNormal)
        {
            Vector3 targetUp = Vector3.Slerp(Vector3.up, surfaceNormal, normalFollow);

            // The line pulls the top of the bobber, so it leans toward where it is dragged.
            float speed = smoothedHorizontalVelocity.magnitude;
            if (speed > MinLeanSpeed)
            {
                Vector3 leanAxis = Vector3.Cross(Vector3.up, smoothedHorizontalVelocity / speed);
                targetUp = Quaternion.AngleAxis(speed * dragLeanPerSpeed, leanAxis) * targetUp;
            }

            return Vector3.RotateTowards(Vector3.up, targetUp, maxTiltAngle * Mathf.Deg2Rad, 0f);
        }

        private void SimulateTilt(Vector3 targetUp, float stepTime)
        {
            upVelocity += ((targetUp - currentUp) * tiltStiffness - upVelocity * tiltDamping) * stepTime;
            currentUp = (currentUp + upVelocity * stepTime).normalized;
        }

        private static Quaternion GetYawRotation(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0f ? Quaternion.LookRotation(forward) : Quaternion.identity;
        }
    }
}
