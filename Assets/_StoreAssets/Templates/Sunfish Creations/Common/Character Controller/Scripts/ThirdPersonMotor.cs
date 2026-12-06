using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>Defines which direction the character body turns toward while moving.</summary>
    public enum MovementFacingMode
    {
        /// <summary>The body turns toward the direction it is moving (third-person style).</summary>
        TowardMovement,

        /// <summary>The body always turns toward the camera's forward direction (first-person style, enables strafing).</summary>
        TowardCamera
    }

    /// <summary>
    /// Rigidbody locomotion with camera-relative movement, rotation and ground detection.
    /// Uses a "floating capsule": the collider hovers <see cref="stepHeight"/> above the ground and a
    /// ground probe holds the body at ride height with a spring. Small obstacles pass under the collider
    /// and the character smoothly rides over them instead of bumping or being launched.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonInputReader))]
    public class ThirdPersonMotor : MonoBehaviour
    {
        private const float DefaultMoveSpeed = 5f;
        private const float DefaultSprintMultiplier = 1.6f;
        private const float DefaultAcceleration = 40f;
        private const float DefaultDeceleration = 50f;
        private const float DefaultRotationSpeed = 12f;
        private const float DefaultCameraFacingSpeed = 20f;
        private const float DefaultGroundCheckDistance = 0.15f;
        private const float DefaultGroundCheckRadius = 0.45f;
        private const float DefaultMaxSlopeAngle = 50f;
        private const float DefaultStepHeight = 0.35f;
        private const float DefaultRideSpringFrequency = 15f;
        private const float DefaultMaxStepUpSpeed = 4f;
        private const float DefaultMaxSnapDownSpeed = 6f;
        private const float InputDeadZone = 0.01f;
        private const float ProbeRadiusFactor = 0.9f;
        private const float MaxProbeNormalAngle = 85f;
        private const float MinimumNormalY = 0.01f;
        private const int GroundHitBufferSize = 8;

        // Fast turn: reversing direction while running plays a skid, a low pivot and a push off (the Fast_Turn clip).
        // The times below are fractions of the clip and match how the clip was authored.
        private const float FastTurnDurationSeconds = 2f / 3f;
        private const float FastTurnTriggerAngle = 135f;
        private const float FastTurnMinimumSpeedFactor = 0.8f;
        // Releasing one key before pressing the opposite one leaves a short gap with no input, where the character
        // already brakes. The run is remembered for this long so the reversal still counts, as long as some speed is left.
        private const float FastTurnRunMemorySeconds = 0.15f;
        private const float FastTurnMinimumEntrySpeedFactor = 0.3f;
        private const float FastTurnBrakeEndTime = 0.55f;
        private const float FastTurnYawStartTime = 0.1f;
        private const float FastTurnYawEndTime = 0.85f;
        private const float FastTurnExitTime = 0.9f;

        [Tooltip("Camera used as movement reference. Falls back to Camera.main when empty.")]
        [SerializeField] private Transform cameraTransform;

        [Tooltip("Walking speed in meters per second.")]
        [SerializeField] private float moveSpeed = DefaultMoveSpeed;

        [Tooltip("Speed multiplier applied while sprinting.")]
        [SerializeField] private float sprintSpeedMultiplier = DefaultSprintMultiplier;

        [Tooltip("When enabled, run by default and hold the sprint input (Shift) to walk. When disabled, walk by default and hold Shift to run.")]
        [SerializeField] private bool runByDefault;

        [Tooltip("How fast the planar velocity reaches the target speed (m/s^2).")]
        [SerializeField] private float acceleration = DefaultAcceleration;

        [Tooltip("How fast the planar velocity drops when there is no input (m/s^2).")]
        [SerializeField] private float deceleration = DefaultDeceleration;

        [Tooltip("How fast the character turns toward the movement direction.")]
        [SerializeField] private float rotationSpeed = DefaultRotationSpeed;

        [Tooltip("How fast the character turns toward the camera direction while facing the camera (for example in first person).")]
        [SerializeField] private float cameraFacingSpeed = DefaultCameraFacingSpeed;

        [Tooltip("Extra distance below the ride height that still counts as ground (and snaps the character down).")]
        [SerializeField] private float groundCheckDistance = DefaultGroundCheckDistance;

        [Tooltip("Radius of the sphere used for the ground probe. Clamped to slightly less than the capsule radius.")]
        [SerializeField] private float groundCheckRadius = DefaultGroundCheckRadius;

        [Tooltip("Layers considered walkable ground.")]
        [SerializeField] private LayerMask groundLayers = ~0;

        [Tooltip("Slopes steeper than this angle (degrees) are not walkable.")]
        [SerializeField] private float maxSlopeAngle = DefaultMaxSlopeAngle;

        [Header("Floating Capsule (Step Handling)")]
        [Tooltip("Gap (meters) between the bottom of the capsule collider and the ground. Obstacles lower than this pass under the collider and are ridden over smoothly. The collider is shortened by this amount at runtime.")]
        [SerializeField] private float stepHeight = DefaultStepHeight;

        [Tooltip("How quickly (1/s) the character corrects toward its ride height. Higher values give snappier step-ups.")]
        [SerializeField] private float rideSpringFrequency = DefaultRideSpringFrequency;

        [Tooltip("Maximum upward speed (m/s) used to climb onto obstacles.")]
        [SerializeField] private float maxStepUpSpeed = DefaultMaxStepUpSpeed;

        [Tooltip("Maximum downward speed (m/s) used to snap back to the ground after stepping off an obstacle.")]
        [SerializeField] private float maxSnapDownSpeed = DefaultMaxSnapDownSpeed;

        [Header("Fast Turn")]
        [Tooltip("When enabled, reversing direction while running makes the character skid, pivot and push off the other way instead of curving around.")]
        [SerializeField] private bool enableFastTurn = true;

        private readonly RaycastHit[] groundHits = new RaycastHit[GroundHitBufferSize];

        private Rigidbody body;
        private CapsuleCollider capsule;
        private ThirdPersonInputReader input;
        private Vector3 groundNormal = Vector3.up;
        private float groundDistance;
        private float rideDistanceLocal;
        private readonly HashSet<object> movementLockSources = new HashSet<object>();
        private bool isJumping;

        private float fastTurnElapsed;
        private float fastTurnEntrySpeed;
        private float fastTurnAngle;
        private Vector3 fastTurnEntryDirection;
        private Vector3 fastTurnExitDirection;
        private Quaternion fastTurnStartRotation;
        private Vector3 recentRunDirection;
        private float recentRunTimeLeft;

        /// <summary>Raised when a fast turn starts. The argument is true when the character turns to its right.</summary>
        public event Action<bool> FastTurnStarted;

        /// <summary>Raised when a fast turn finishes or is cancelled.</summary>
        public event Action FastTurnEnded;

        /// <summary>True while the character is skidding and pivoting after reversing direction at speed.</summary>
        public bool IsFastTurning { get; private set; }

        /// <summary>Which direction the body currently turns toward while moving.</summary>
        public MovementFacingMode FacingMode { get; private set; } = MovementFacingMode.TowardMovement;

        /// <summary>Changes which direction the body turns toward (movement direction or camera direction).</summary>
        /// <param name="facingMode">The new facing mode.</param>
        public void SetFacingMode(MovementFacingMode facingMode)
        {
            FacingMode = facingMode;
        }

        /// <summary>True when standing on walkable ground.</summary>
        public bool IsGrounded { get; private set; }

        /// <summary>Current horizontal velocity.</summary>
        public Vector3 PlanarVelocity
        {
            get
            {
                Vector3 velocity = body.linearVelocity;
                velocity.y = 0f;
                return velocity;
            }
        }

        /// <summary>Current horizontal speed, useful for driving an Animator.</summary>
        public float CurrentSpeed => PlanarVelocity.magnitude;

        /// <summary>Current vertical Rigidbody velocity in meters per second.</summary>
        public float VerticalVelocity => body.linearVelocity.y;

        /// <summary>Configured walking speed in meters per second.</summary>
        public float WalkSpeed => moveSpeed;

        /// <summary>Configured sprint speed in meters per second.</summary>
        public float SprintSpeed => moveSpeed * sprintSpeedMultiplier;

        /// <summary>True while at least one source is locking planar movement.</summary>
        public bool IsMovementLocked => movementLockSources.Count > 0;

        /// <summary>Registers a source that locks planar movement. Movement stays locked until every source is removed.</summary>
        /// <param name="source">Unique owner of the lock (e.g. the animator state behaviour). Adding the same source twice has no extra effect.</param>
        public void AddMovementLock(object source)
        {
            if (source != null)
            {
                movementLockSources.Add(source);
            }
        }

        /// <summary>Releases a lock previously registered with <see cref="AddMovementLock"/>.</summary>
        /// <param name="source">The owner that registered the lock.</param>
        public void RemoveMovementLock(object source)
        {
            if (source != null)
            {
                movementLockSources.Remove(source);
            }
        }

        /// <summary>Releases every registered movement lock. Use as a safety net when the animator is disabled.</summary>
        public void ClearMovementLocks()
        {
            movementLockSources.Clear();
        }

        /// <summary>Sets the vertical velocity so other scripts never touch the Rigidbody.</summary>
        /// <param name="jumpSpeed">Upward speed in meters per second.</param>
        public void ApplyJumpVelocity(float jumpSpeed)
        {
            Vector3 velocity = body.linearVelocity;
            velocity.y = jumpSpeed;
            body.linearVelocity = velocity;
            IsGrounded = false;
            isJumping = true;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (body == null)
            {
                body = GetComponentInParent<Rigidbody>();
            }

            if (body == null)
            {
                body = transform.root.GetComponentInChildren<Rigidbody>(true);
            }

            capsule = GetComponent<CapsuleCollider>();
            if (capsule == null && body != null)
            {
                capsule = body.GetComponent<CapsuleCollider>();
            }

            if (capsule == null)
            {
                capsule = GetComponentInParent<CapsuleCollider>();
            }

            if (capsule == null)
            {
                capsule = transform.root.GetComponentInChildren<CapsuleCollider>(true);
            }

            input = GetComponent<ThirdPersonInputReader>();
            if (input == null)
            {
                input = GetComponentInParent<ThirdPersonInputReader>();
            }

            if (body == null || capsule == null || input == null)
            {
                Debug.LogError($"{nameof(ThirdPersonMotor)} on {name} requires a Rigidbody, CapsuleCollider, and {nameof(ThirdPersonInputReader)} on this object or in its character hierarchy.", this);
                enabled = false;
                return;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            ApplyFloatingCapsuleShape();
        }

        private void OnEnable()
        {
            // Play Mode can restart without reloading the domain, so a turn left over from the last session is dropped here.
            IsFastTurning = false;
            fastTurnElapsed = 0f;
            recentRunTimeLeft = 0f;
        }

        private void OnDisable()
        {
            EndFastTurn();
        }

        /// <summary>
        /// Raises the bottom of the capsule by <see cref="stepHeight"/> while keeping its top in place,
        /// and records the distance from the capsule center to the original feet level (ride height).
        /// </summary>
        private void ApplyFloatingCapsuleShape()
        {
            float scaleY = Mathf.Max(Mathf.Abs(capsule.transform.lossyScale.y), Mathf.Epsilon);
            float originalHeight = capsule.height;
            Vector3 originalCenter = capsule.center;
            float originalBottomY = originalCenter.y - originalHeight * 0.5f;

            float localStepHeight = Mathf.Max(0f, stepHeight) / scaleY;
            float newHeight = Mathf.Max(originalHeight - localStepHeight, capsule.radius * 2f);
            float appliedRaise = originalHeight - newHeight;

            capsule.height = newHeight;
            capsule.center = originalCenter + Vector3.up * (appliedRaise * 0.5f);
            rideDistanceLocal = capsule.center.y - originalBottomY;
        }

        private void FixedUpdate()
        {
            // A kinematic body is driven by something else (for example a state that locks the player in place).
            if (body != null && body.isKinematic)
            {
                return;
            }

            UpdateGroundState();
            ApplyMovement();
        }

        private void UpdateGroundState()
        {
            IsGrounded = false;
            groundNormal = Vector3.up;

            if (isJumping)
            {
                if (body.linearVelocity.y > 0f)
                {
                    return;
                }

                isJumping = false;
            }

            float horizontalScale = Mathf.Max(Mathf.Abs(capsule.transform.lossyScale.x), Mathf.Abs(capsule.transform.lossyScale.z));
            float probeRadius = Mathf.Min(groundCheckRadius, capsule.radius * horizontalScale * ProbeRadiusFactor);
            float rideDistance = GetRideDistance();
            Vector3 origin = capsule.transform.TransformPoint(capsule.center);
            float castDistance = rideDistance + groundCheckDistance - probeRadius;

            if (castDistance <= 0f)
            {
                return;
            }

            int count = Physics.SphereCastNonAlloc(origin, probeRadius, Vector3.down, groundHits,
                castDistance, groundLayers, QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            bool foundGround = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];

                // Skip our own body, casts that start overlapping something, and near-vertical wall contacts.
                if (IsIgnoredGround(hit) || hit.distance <= 0f || hit.distance >= closest)
                {
                    continue;
                }

                if (Vector3.Angle(hit.normal, Vector3.up) > MaxProbeNormalAngle)
                {
                    continue;
                }

                closest = hit.distance;
                foundGround = true;
            }

            if (!foundGround)
            {
                return;
            }

            groundDistance = closest + probeRadius;
            groundNormal = SampleSurfaceNormal(origin, rideDistance + groundCheckDistance + stepHeight);
            IsGrounded = Vector3.Angle(groundNormal, Vector3.up) <= maxSlopeAngle;
        }

        /// <summary>
        /// Returns the true surface normal straight below the character. Sphere casts report blended normals on
        /// edges (e.g. the edge of a sword), which must not be used to tilt movement, so a ray is used instead.
        /// </summary>
        private Vector3 SampleSurfaceNormal(Vector3 origin, float distance)
        {
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, distance, groundLayers, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            Vector3 normal = Vector3.up;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (IsIgnoredGround(hit) || hit.distance >= closest)
                {
                    continue;
                }

                closest = hit.distance;
                normal = hit.normal;
            }

            return normal;
        }

        /// <summary>
        /// True for hits the character must not stand on: its own body, and colliders it currently passes through
        /// (for example an item it just dropped), so they never lift the character.
        /// </summary>
        private bool IsIgnoredGround(RaycastHit hit)
        {
            return hit.rigidbody == body || Physics.GetIgnoreCollision(capsule, hit.collider);
        }

        private float GetRideDistance()
        {
            return rideDistanceLocal * Mathf.Abs(capsule.transform.lossyScale.y);
        }

        private void ApplyMovement()
        {
            bool isLocked = IsMovementLocked;
            Vector2 moveInput = isLocked ? Vector2.zero : input.Move;
            Vector3 desiredDirection = GetCameraRelativeDirection(moveInput);
            bool hasInput = desiredDirection.sqrMagnitude > InputDeadZone * InputDeadZone;

            bool sprintInputHeld = input.IsSprintHeld;
            bool useSprintSpeed = runByDefault ? !sprintInputHeld : sprintInputHeld;
            float targetSpeed = moveSpeed * (useSprintSpeed ? sprintSpeedMultiplier : 1f);
            Vector3 targetPlanar = hasInput ? desiredDirection * targetSpeed : Vector3.zero;

            Vector3 velocity = body.linearVelocity;
            Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);

            RememberRecentRun(planar);

            if (IsFastTurning && !CanContinueFastTurn(isLocked, hasInput))
            {
                EndFastTurn();
            }

            if (!IsFastTurning && CanStartFastTurn(isLocked, hasInput, planar, desiredDirection))
            {
                StartFastTurn(planar, desiredDirection);
            }

            bool fastTurnOwnsRotation = IsFastTurning;

            if (isLocked)
            {
                planar = Vector3.zero;
            }
            else if (IsFastTurning)
            {
                planar = UpdateFastTurn(planar, hasInput, targetSpeed);
            }
            else
            {
                float rate = hasInput ? acceleration : deceleration;
                planar = Vector3.MoveTowards(planar, targetPlanar, rate * Time.fixedDeltaTime);
            }

            velocity.x = planar.x;
            velocity.z = planar.z;

            if (IsGrounded)
            {
                velocity.y = GetSlopeFollowSpeed(planar) + GetRideSpringSpeed();

                // Cancel gravity while grounded; the ride spring fully controls vertical motion.
                body.AddForce(-Physics.gravity, ForceMode.Acceleration);
            }

            body.linearVelocity = velocity;

            if (fastTurnOwnsRotation)
            {
                return;
            }

            if (FacingMode == MovementFacingMode.TowardCamera)
            {
                RotateTowardCamera();
            }
            else if (hasInput)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
            }
        }

        private bool CanStartFastTurn(bool isLocked, bool hasInput, Vector3 planar, Vector3 desiredDirection)
        {
            if (!enableFastTurn || isLocked || !hasInput || !IsGrounded || isJumping || FacingMode != MovementFacingMode.TowardMovement)
            {
                return false;
            }

            // Only when the character was running a moment ago and still carries speed; slow walking keeps the normal smooth turn.
            if (recentRunTimeLeft <= 0f || planar.magnitude < moveSpeed * FastTurnMinimumEntrySpeedFactor)
            {
                return false;
            }

            return Vector3.Angle(recentRunDirection, desiredDirection) >= FastTurnTriggerAngle
                && Vector3.Angle(planar, desiredDirection) >= FastTurnTriggerAngle;
        }

        // Keeps the direction of the last moment the character moved at running speed, for a short time.
        private void RememberRecentRun(Vector3 planar)
        {
            if (!IsFastTurning && planar.magnitude >= moveSpeed * FastTurnMinimumSpeedFactor)
            {
                recentRunDirection = planar.normalized;
                recentRunTimeLeft = FastTurnRunMemorySeconds;
                return;
            }

            recentRunTimeLeft = Mathf.Max(0f, recentRunTimeLeft - Time.fixedDeltaTime);
        }

        private bool CanContinueFastTurn(bool isLocked, bool hasInput)
        {
            if (isLocked || !IsGrounded || isJumping || FacingMode != MovementFacingMode.TowardMovement)
            {
                return false;
            }

            // Letting go of the stick while still skidding is a normal stop, not a turn.
            return hasInput || GetFastTurnTime() >= FastTurnBrakeEndTime;
        }

        private void StartFastTurn(Vector3 planar, Vector3 desiredDirection)
        {
            IsFastTurning = true;
            recentRunTimeLeft = 0f;
            fastTurnElapsed = 0f;
            fastTurnEntrySpeed = planar.magnitude;
            fastTurnEntryDirection = planar.normalized;
            fastTurnExitDirection = desiredDirection.normalized;
            fastTurnStartRotation = body.rotation;

            Vector3 startForward = Vector3.ProjectOnPlane(fastTurnStartRotation * Vector3.forward, Vector3.up).normalized;
            fastTurnAngle = Vector3.SignedAngle(startForward, fastTurnExitDirection, Vector3.up);

            FastTurnStarted?.Invoke(fastTurnAngle >= 0f);
        }

        /// <summary>
        /// Skid: the body keeps travelling the old way while it brakes. Push off: it accelerates the new way.
        /// The body rotation follows the same eased turn the clip was authored with.
        /// </summary>
        private Vector3 UpdateFastTurn(Vector3 planar, bool hasInput, float targetSpeed)
        {
            float deltaTime = Time.fixedDeltaTime;
            fastTurnElapsed += deltaTime;
            float time = GetFastTurnTime();

            float turnFraction = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FastTurnYawStartTime, FastTurnYawEndTime, time));
            body.MoveRotation(Quaternion.AngleAxis(fastTurnAngle * turnFraction, Vector3.up) * fastTurnStartRotation);

            Vector3 newPlanar;
            if (time < FastTurnBrakeEndTime)
            {
                float speedKept = 1f - Mathf.SmoothStep(0f, 1f, time / FastTurnBrakeEndTime);
                newPlanar = fastTurnEntryDirection * (fastTurnEntrySpeed * speedKept);
            }
            else
            {
                Vector3 pushOffTarget = hasInput ? fastTurnExitDirection * targetSpeed : Vector3.zero;
                float rate = hasInput ? acceleration : deceleration;
                newPlanar = Vector3.MoveTowards(planar, pushOffTarget, rate * deltaTime);
            }

            if (time >= FastTurnExitTime)
            {
                EndFastTurn();
            }

            return newPlanar;
        }

        private float GetFastTurnTime()
        {
            return fastTurnElapsed / FastTurnDurationSeconds;
        }

        private void EndFastTurn()
        {
            if (!IsFastTurning)
            {
                return;
            }

            IsFastTurning = false;
            fastTurnElapsed = 0f;
            FastTurnEnded?.Invoke();
        }

        private void RotateTowardCamera()
        {
            if (cameraTransform == null)
            {
                return;
            }

            Vector3 cameraForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            if (cameraForward.sqrMagnitude < InputDeadZone * InputDeadZone)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(cameraForward.normalized, Vector3.up);
            body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, cameraFacingSpeed * Time.fixedDeltaTime));
        }

        /// <summary>Vertical speed needed to keep the planar velocity tangent to the ground surface.</summary>
        private float GetSlopeFollowSpeed(Vector3 planar)
        {
            if (groundNormal.y < MinimumNormalY)
            {
                return 0f;
            }

            return -(groundNormal.x * planar.x + groundNormal.z * planar.z) / groundNormal.y;
        }

        /// <summary>Vertical speed that moves the body toward ride height (up onto obstacles, down after them).</summary>
        private float GetRideSpringSpeed()
        {
            float heightError = GetRideDistance() - groundDistance;
            return Mathf.Clamp(heightError * rideSpringFrequency, -maxSnapDownSpeed, maxStepUpSpeed);
        }

        private Vector3 GetCameraRelativeDirection(Vector2 moveInput)
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            Vector3 direction = forward * moveInput.y + right * moveInput.x;
            return Vector3.ClampMagnitude(direction, 1f);
        }
    }
}
