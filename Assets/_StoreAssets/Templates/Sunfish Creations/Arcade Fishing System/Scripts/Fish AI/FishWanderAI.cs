using System;
using SunfishCreations.Common;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SunfishCreations.Fishing
{
    /// <summary>Behaviour states of a wandering fish.</summary>
    public enum FishWanderState
    {
        SearchingArea,
        MovingToArea,
        Swimming,
        Idle,
        Following
    }

    /// <summary>
    /// Fish AI that finds the closest <see cref="FishWanderArea"/>, swims into it and then roams inside it,
    /// resting idle for a random time after reaching each point. Moves the transform directly (no physics or NavMesh).
    /// </summary>
    public class FishWanderAI : MonoBehaviour
    {
        private const string LogPrefix = "[FishWanderAI]";
        private const string SwimParameterName = "Swim";
        private const float DefaultAreaSearchInterval = 1f;
        private const float DefaultSwimSpeed = 1.5f;
        private const float DefaultTurnSpeed = 120f;
        private const float DefaultMaxPitchAngle = 30f;
        private const float DefaultArrivalDistance = 0.3f;
        private const float DefaultSlowDownDistance = 1.5f;
        private const float DefaultGiveUpTime = 15f;
        private static readonly Vector2 DefaultIdleTimeRange = new Vector2(1f, 4f);

        // Keeps the entry target a bit inside the area so the fish actually crosses its boundary.
        private const float AreaEntryInset = 0.25f;
        // Lowest speed factors, so the fish never stalls while turning or arriving.
        private const float MinAlignmentSpeedFactor = 0.2f;
        private const float MinArrivalSpeedFactor = 0.2f;
        private const float MinDirectionSqrMagnitude = 0.0001f;
        // Extra distance a following fish allows past its stop distance before it swims again, so it does not jitter.
        private const float FollowResumeMargin = 0.2f;
        // Slack past the stop distance that still counts as arrived. Swimming stops exactly at the stop distance, so
        // without it float error can leave the fish a hair outside it forever while the target stands still.
        private const float FollowArrivalTolerance = 0.05f;
        // Animator 'Swim' blend values for resting and swimming.
        private const float IdleBlendValue = 0f;
        private const float SwimBlendValue = 1f;
        // Seconds the 'Swim' blend takes to (mostly) settle when the fish starts or stops swimming.
        private const float SwimBlendDampTime = 0.25f;

        private static readonly int SwimParameterHash = Animator.StringToHash(SwimParameterName);

        [Header("Area")]
        [Tooltip("Area this fish wanders in. Leave empty to use the closest active area.")]
        [SerializeField] private FishWanderArea assignedArea;

        [Tooltip("Seconds between attempts to find an area when none is available.")]
        [Min(0f)]
        [SerializeField] private float areaSearchInterval = DefaultAreaSearchInterval;

        [Header("Movement")]
        [Tooltip("Swim speed in meters per second.")]
        [Min(0f)]
        [SerializeField] private float swimSpeed = DefaultSwimSpeed;

        [Tooltip("Turn speed in degrees per second.")]
        [Min(0f)]
        [SerializeField] private float turnSpeed = DefaultTurnSpeed;

        [Tooltip("Largest up or down tilt of the fish, in degrees.")]
        [Range(0f, 89f)]
        [SerializeField] private float maxPitchAngle = DefaultMaxPitchAngle;

        [Tooltip("Distance to a wander point at which the fish counts as arrived, in meters.")]
        [Min(0.01f)]
        [SerializeField] private float arrivalDistance = DefaultArrivalDistance;

        [Tooltip("Distance to a wander point at which the fish starts slowing down, in meters.")]
        [Min(0f)]
        [SerializeField] private float slowDownDistance = DefaultSlowDownDistance;

        [Tooltip("Seconds the fish tries to reach a wander point before picking a new one (avoids circling a point it cannot reach).")]
        [Min(0.1f)]
        [SerializeField] private float giveUpTime = DefaultGiveUpTime;

        [Header("Idle")]
        [Tooltip("Seconds the fish rests idle after reaching a wander point.")]
        [MinMaxRange]
        [SerializeField] private Vector2 idleTimeRange = DefaultIdleTimeRange;

        [Header("Animation")]
        [Tooltip("Animator with a 'Swim' float parameter that blends Idle (0) and Swim (1). Found in children when empty.")]
        [SerializeField] private Animator animator;

        private Vector3 targetPoint;
        private float stateTimer;
        private bool hasSwimParameter;
        private float swimBlendTarget;
        private Func<Vector3> followTargetProvider;
        private float followStopDistance;
        private Action followArrivedCallback;
        private bool isHoldingAtFollowTarget;
        private bool hasMovementOverride;
        private float overrideTurnSpeed;
        private float overrideSwimSpeed;
        private bool hasFacingOverride;
        private Vector3 facingOverrideDirection;

        private float CurrentSwimSpeed => hasMovementOverride ? overrideSwimSpeed : swimSpeed;

        /// <summary>Current behaviour state.</summary>
        public FishWanderState CurrentState { get; private set; }

        /// <summary>Area the fish is heading to or wandering in, or null.</summary>
        public FishWanderArea CurrentArea { get; private set; }

        /// <summary>
        /// Sends the fish to another area. Pass null to go back to using the closest active area.
        /// </summary>
        /// <param name="area">Area to wander in, or null.</param>
        public void SetArea(FishWanderArea area)
        {
            assignedArea = area;
            ClearFollow();
            EnterSearchingArea();
        }

        /// <summary>
        /// Stops wandering and swims after a target, even outside the wander area. The fish holds its position facing the
        /// target once within the stop distance, and swims again whenever the target moves away.
        /// </summary>
        /// <param name="targetProvider">Returns the world point to swim to. Read every frame, so it can move.</param>
        /// <param name="stopDistance">Distance to the target at which the fish stops, in meters.</param>
        /// <param name="onArrived">Called once, the first time the fish reaches the stop distance.</param>
        public void BeginFollow(Func<Vector3> targetProvider, float stopDistance, Action onArrived)
        {
            if (targetProvider == null)
            {
                return;
            }

            followTargetProvider = targetProvider;
            followStopDistance = Mathf.Max(0f, stopDistance);
            followArrivedCallback = onArrived;
            isHoldingAtFollowTarget = false;
            CurrentState = FishWanderState.Following;
            SetSwimAnimation(true);
        }

        /// <summary>
        /// Replaces the Inspector turn and swim speeds until <see cref="ClearMovementOverride"/> is called or following ends.
        /// Used for sudden moves, such as a hooked fish pulling away.
        /// </summary>
        /// <param name="turnSpeedOverride">Turn speed around the Y axis in degrees per second. While the override is on, the X and Z rotation are locked at 0 and the fish keeps its depth.</param>
        /// <param name="swimSpeedOverride">Swim speed in meters per second.</param>
        public void SetMovementOverride(float turnSpeedOverride, float swimSpeedOverride)
        {
            overrideTurnSpeed = Mathf.Max(0f, turnSpeedOverride);
            overrideSwimSpeed = Mathf.Max(0f, swimSpeedOverride);
            hasMovementOverride = true;
        }

        /// <summary>Goes back to the turn and swim speeds set in the Inspector.</summary>
        public void ClearMovementOverride()
        {
            hasMovementOverride = false;
        }

        /// <summary>
        /// While following, keeps the fish facing a fixed direction instead of the target. It then slides to the target
        /// (front first or dragged backwards) so its stop point stays in front of its nose, for example a hooked fish pulling
        /// away while the player reels it in. Cleared by <see cref="ClearFacingOverride"/> or when following ends.
        /// </summary>
        /// <param name="worldDirection">World direction to face. Ignored when zero.</param>
        public void SetFacingOverride(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                return;
            }

            facingOverrideDirection = worldDirection.normalized;
            hasFacingOverride = true;
        }

        /// <summary>Goes back to facing the follow target.</summary>
        public void ClearFacingOverride()
        {
            hasFacingOverride = false;
        }

        /// <summary>Stops following and goes back to wandering in the current area, or searches for one.</summary>
        public void ResumeWandering()
        {
            ClearFollow();
            if (FishWanderArea.IsUsable(CurrentArea))
            {
                EnterSwimming();
            }
            else
            {
                EnterSearchingArea();
            }
        }

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            hasSwimParameter = HasSwimParameter();
        }

        private void OnEnable()
        {
            // State is rebuilt on every enable so it works with Reload Domain and Reload Scene off.
            CurrentArea = null;
            ClearFollow();
            EnterSearchingArea();
        }

        private void OnDisable()
        {
            SetSwimAnimation(false);
            if (CanDriveSwimParameter())
            {
                animator.SetFloat(SwimParameterHash, swimBlendTarget);
            }
        }

        private void Update()
        {
            bool needsArea = CurrentState != FishWanderState.SearchingArea && CurrentState != FishWanderState.Following;
            if (needsArea && !FishWanderArea.IsUsable(CurrentArea))
            {
                EnterSearchingArea();
            }

            switch (CurrentState)
            {
                case FishWanderState.Following:
                    UpdateFollowing();
                    break;
                case FishWanderState.SearchingArea:
                    UpdateSearchingArea();
                    break;
                case FishWanderState.MovingToArea:
                    UpdateMovingToArea();
                    break;
                case FishWanderState.Swimming:
                    UpdateSwimming();
                    break;
                case FishWanderState.Idle:
                    UpdateIdle();
                    break;
            }

            UpdateSwimAnimation();
        }

        private void UpdateSearchingArea()
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f)
            {
                return;
            }

            FishWanderArea area = FishWanderArea.IsUsable(assignedArea) ? assignedArea : null;
            if (area == null && !FishWanderArea.TryFindClosest(transform.position, out area))
            {
                stateTimer = areaSearchInterval;
                return;
            }

            CurrentArea = area;
            if (area.Contains(transform.position))
            {
                EnterSwimming();
            }
            else
            {
                CurrentState = FishWanderState.MovingToArea;
                SetSwimAnimation(true);
            }
        }

        private void UpdateMovingToArea()
        {
            targetPoint = CurrentArea.ClosestPoint(transform.position, AreaEntryInset);
            SwimTowards(targetPoint);

            if (CurrentArea.Contains(transform.position))
            {
                EnterSwimming();
            }
        }

        private void UpdateSwimming()
        {
            SwimTowards(targetPoint);
            stateTimer -= Time.deltaTime;

            bool hasArrived = (targetPoint - transform.position).sqrMagnitude <= arrivalDistance * arrivalDistance;
            if (hasArrived)
            {
                EnterIdle();
            }
            else if (stateTimer <= 0f)
            {
                EnterSwimming();
            }
        }

        private void UpdateIdle()
        {
            LevelOut();

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                EnterSwimming();
            }
        }

        private void UpdateFollowing()
        {
            targetPoint = followTargetProvider();
            if (hasMovementOverride)
            {
                // The override keeps the fish level, so it also keeps its depth and only follows the target horizontally.
                targetPoint.y = transform.position.y;
            }

            if (hasFacingOverride)
            {
                UpdateFollowingWithFixedFacing();
                return;
            }

            float distance = Vector3.Distance(transform.position, targetPoint);
            float resumeDistance = followStopDistance + (isHoldingAtFollowTarget ? FollowResumeMargin : FollowArrivalTolerance);

            if (distance > resumeDistance)
            {
                isHoldingAtFollowTarget = false;
                SetSwimAnimation(true);
                SwimTowards(targetPoint, followStopDistance);
                return;
            }

            isHoldingAtFollowTarget = true;
            SetSwimAnimation(false);
            TurnTowards(targetPoint);

            if (followArrivedCallback != null)
            {
                Action onArrived = followArrivedCallback;
                followArrivedCallback = null;
                onArrived.Invoke();
            }
        }

        // Faces the override direction and slides straight to the spot that puts the stop point in front of the nose.
        private void UpdateFollowingWithFixedFacing()
        {
            RotateTowards(GetClampedLookRotation(facingOverrideDirection));

            Vector3 holdPosition = targetPoint - transform.forward * followStopDistance;
            transform.position = Vector3.MoveTowards(transform.position, holdPosition, CurrentSwimSpeed * Time.deltaTime);

            isHoldingAtFollowTarget = true;
            SetSwimAnimation(true);
        }

        private void ClearFollow()
        {
            followTargetProvider = null;
            followArrivedCallback = null;
            isHoldingAtFollowTarget = false;
            hasMovementOverride = false;
            hasFacingOverride = false;
        }

        private void EnterSearchingArea()
        {
            CurrentState = FishWanderState.SearchingArea;
            stateTimer = 0f;
            SetSwimAnimation(false);
        }

        private void EnterSwimming()
        {
            CurrentState = FishWanderState.Swimming;
            targetPoint = CurrentArea.GetRandomPoint();
            stateTimer = giveUpTime;
            SetSwimAnimation(true);
        }

        private void EnterIdle()
        {
            CurrentState = FishWanderState.Idle;
            stateTimer = Random.Range(idleTimeRange.x, idleTimeRange.y);
            SetSwimAnimation(false);
        }

        private void SwimTowards(Vector3 target, float stopDistance = 0f)
        {
            Vector3 toTarget = target - transform.position;
            float distance = toTarget.magnitude;
            if (toTarget.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                return;
            }

            TurnTowards(target);

            // Swim along the facing direction so the fish arcs into turns, slowing while facing away or arriving.
            float remainingDistance = Mathf.Max(0f, distance - stopDistance);
            float alignmentFactor = Mathf.Max(MinAlignmentSpeedFactor, Vector3.Dot(transform.forward, toTarget / distance));
            float arrivalFactor = slowDownDistance > 0f
                ? Mathf.Max(MinArrivalSpeedFactor, Mathf.Clamp01(remainingDistance / slowDownDistance))
                : 1f;
            float step = CurrentSwimSpeed * alignmentFactor * arrivalFactor * Time.deltaTime;
            transform.position += transform.forward * Mathf.Min(step, remainingDistance);
        }

        private void TurnTowards(Vector3 target)
        {
            Vector3 toTarget = target - transform.position;
            if (toTarget.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                return;
            }

            RotateTowards(GetClampedLookRotation(toTarget));
        }

        private void LevelOut()
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                return;
            }

            RotateTowards(Quaternion.LookRotation(flatForward, Vector3.up));
        }

        // Without an override the fish turns at the Inspector speed on all axes. With one, the fish is kept level
        // (X and Z locked at 0) and only turns around Y, at the override speed.
        private void RotateTowards(Quaternion desiredRotation)
        {
            if (!hasMovementOverride)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRotation, turnSpeed * Time.deltaTime);
                return;
            }

            float currentYaw = GetYaw(transform.forward);
            float desiredYaw = GetYaw(desiredRotation * Vector3.forward);
            float yaw = Mathf.MoveTowardsAngle(currentYaw, desiredYaw, overrideTurnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static float GetYaw(Vector3 forward)
        {
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        private Quaternion GetClampedLookRotation(Vector3 direction)
        {
            Vector3 horizontal = new Vector3(direction.x, 0f, direction.z);
            if (horizontal.sqrMagnitude < MinDirectionSqrMagnitude)
            {
                horizontal = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
                if (horizontal.sqrMagnitude < MinDirectionSqrMagnitude)
                {
                    horizontal = Vector3.forward;
                }
            }

            float pitch = Mathf.Atan2(direction.y, horizontal.magnitude) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -maxPitchAngle, maxPitchAngle);

            // Negative X rotation tilts the nose up in Unity.
            return Quaternion.LookRotation(horizontal, Vector3.up) * Quaternion.Euler(-pitch, 0f, 0f);
        }

        private bool HasSwimParameter()
        {
            if (animator == null)
            {
                return false;
            }

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.nameHash == SwimParameterHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    return true;
                }
            }

            Debug.LogWarning($"{LogPrefix} Animator on '{animator.name}' has no '{SwimParameterName}' float parameter.", this);
            return false;
        }

        private bool CanDriveSwimParameter()
        {
            return hasSwimParameter && animator != null && animator.isActiveAndEnabled;
        }

        private void SetSwimAnimation(bool isSwimming)
        {
            swimBlendTarget = isSwimming ? SwimBlendValue : IdleBlendValue;
        }

        // Eases the blend toward its target so the Idle and Swim cycles crossfade smoothly. Both clips sit in one blend
        // tree that keeps their cycles in step, so a fish whose clips share a wave shape never loses it mid-blend.
        private void UpdateSwimAnimation()
        {
            if (CanDriveSwimParameter())
            {
                animator.SetFloat(SwimParameterHash, swimBlendTarget, SwimBlendDampTime, Time.deltaTime);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || CurrentState == FishWanderState.SearchingArea || CurrentState == FishWanderState.Idle)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, targetPoint);
            Gizmos.DrawWireSphere(targetPoint, arrivalDistance);
        }
    }
}
