using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Drives locomotion and jump animation from the Rigidbody motor and accepted jump events.
    /// Also exposes safe animator setters so states and items never need to own the Animator.
    /// </summary>
    public class ThirdPersonAnimationDriver : MonoBehaviour
    {
        private const string HorizontalRawParameterName = "HorizontalRaw";
        private const float DefaultRawInputSmoothTime = 0.1f;
        private const string VerticalRawParameterName = "VerticalRaw";
        private static readonly int HorizontalRawParameterHash = Animator.StringToHash(HorizontalRawParameterName);
        private static readonly int VerticalRawParameterHash = Animator.StringToHash(VerticalRawParameterName);

        private const string StrafeParameterName = "Strafe";
        private const string StrafeXParameterName = "StrafeX";
        private const string StrafeYParameterName = "StrafeY";
        private const string StrafeSpeedParameterName = "StrafeSpeed";
        private const float MinimumStrafePlaybackSpeed = 1f;
        private static readonly int StrafeParameterHash = Animator.StringToHash(StrafeParameterName);
        private static readonly int StrafeXParameterHash = Animator.StringToHash(StrafeXParameterName);
        private static readonly int StrafeYParameterHash = Animator.StringToHash(StrafeYParameterName);
        private static readonly int StrafeSpeedParameterHash = Animator.StringToHash(StrafeSpeedParameterName);

        // Fast turn: the Fast_Turn clip turns to the left, so a right turn plays it mirrored.
        private const string FastTurnParameterName = "FastTurn";
        private const string FastTurnMirrorParameterName = "FastTurnMirror";
        private static readonly int FastTurnParameterHash = Animator.StringToHash(FastTurnParameterName);
        private static readonly int FastTurnMirrorParameterHash = Animator.StringToHash(FastTurnMirrorParameterName);

        private const string SpeedParameterName = "Speed";
        private const string StateIdParameterName = "StateID";
        private const string StateTriggerParameterName = "StateTrigger";
        private const string StateStatusParameterName = "StateStatus";
        private const string GroundedParameterName = "Grounded";
        private const float DefaultSpeedDampTime = 0.1f;
        private const float IdleAnimatorSpeed = 0f;
        private const float WalkAnimatorSpeed = 0.5f;
        private const float RunAnimatorSpeed = 1f;
        private const float DescendingVerticalSpeedThreshold = -0.05f;
        private const float LandingVerticalSpeedTolerance = 0.25f;

        // Walking off a ledge: how long the motor must be ungrounded and falling before the in-air animation plays.
        // Short enough to feel instant on a real drop, long enough to ignore stairs, bumps and slope crests.
        private const float LedgeFallAnimationDelay = 0.15f;
        private static readonly int SpeedParameterHash = Animator.StringToHash(SpeedParameterName);
        private static readonly int StateIdParameterHash = Animator.StringToHash(StateIdParameterName);
        private static readonly int StateTriggerParameterHash = Animator.StringToHash(StateTriggerParameterName);
        private static readonly int StateStatusParameterHash = Animator.StringToHash(StateStatusParameterName);
        private static readonly int GroundedParameterHash = Animator.StringToHash(GroundedParameterName);

        [Tooltip("Animator on the child model used to display the character animations.")]
        [SerializeField] private Animator animator;

        [Tooltip("Asset that maps state names (Locomotion, Jump and any system specific states) to the animator's StateID values.")]
        [SerializeField] private CharacterAnimationStateIdsBase stateIds;

        [Tooltip("How quickly the locomotion blend responds to motor speed changes.")]
        [SerializeField] private float speedDampTime = DefaultSpeedDampTime;

        [Tooltip("When enabled, the raw move input is written to the HorizontalRaw and VerticalRaw animator floats (if they exist).")]
        [SerializeField] private bool publishRawInput;

        [Tooltip("Seconds over which the published raw input blends toward the real input, so keyboard presses do not snap. 0 disables smoothing. 0.1 works well for most characters.")]
        [Min(0f)]
        [SerializeField] private float rawInputSmoothTime = DefaultRawInputSmoothTime;

        private Vector2 smoothedRawMove;

        private readonly Dictionary<int, AnimatorControllerParameterType> parameterTypes = new Dictionary<int, AnimatorControllerParameterType>();
        private ThirdPersonInputReader inputReader;
        private ThirdPersonMotor motor;
        private ThirdPersonJump jump;
        private StrafeModeController strafeMode;
        private bool jumpAnimationActive;
        private bool jumpAnimationHasBeenAirborne;
        private bool jumpAnimationIsDescending;
        private bool hasGroundedParameter;
        private float ungroundedFallTime;

        private void Awake()
        {
            motor = GetComponent<ThirdPersonMotor>();
            jump = GetComponent<ThirdPersonJump>();
            inputReader = GetComponent<ThirdPersonInputReader>();
            strafeMode = transform.root.GetComponentInChildren<StrafeModeController>(true);

            if (motor == null)
            {
                Debug.LogError($"{nameof(ThirdPersonAnimationDriver)} on {name} requires a {nameof(ThirdPersonMotor)} component.", this);
            }

            if (jump == null)
            {
                Debug.LogError($"{nameof(ThirdPersonAnimationDriver)} on {name} requires a {nameof(ThirdPersonJump)} component.", this);
            }

            if (animator == null)
            {
                Debug.LogError($"{nameof(ThirdPersonAnimationDriver)} on {name} requires an Animator reference assigned in the Inspector.", this);
            }
            else
            {
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                {
                    parameterTypes[parameter.nameHash] = parameter.type;
                }

                hasGroundedParameter = IsParameterOfType(GroundedParameterHash, AnimatorControllerParameterType.Bool);
                if (!hasGroundedParameter)
                {
                    Debug.LogWarning($"{nameof(ThirdPersonAnimationDriver)} on {name}: Animator has no '{GroundedParameterName}' bool parameter.", this);
                }
            }
        }

        private void OnEnable()
        {
            if (jump != null)
            {
                jump.Jumped += OnJumped;
            }

            if (motor != null)
            {
                motor.FastTurnStarted += OnFastTurnStarted;
                motor.FastTurnEnded += OnFastTurnEnded;
            }
        }

        private void OnDisable()
        {
            if (jump != null)
            {
                jump.Jumped -= OnJumped;
            }

            if (motor != null)
            {
                motor.FastTurnStarted -= OnFastTurnStarted;
                motor.FastTurnEnded -= OnFastTurnEnded;
                motor.ClearMovementLocks();
            }

            SetBool(FastTurnParameterHash, false);
        }

        // FastTurn stays true for the whole turn, so a cancelled turn (jump, letting go) leaves the clip at once.
        private void OnFastTurnStarted(bool turnsRight)
        {
            SetBool(FastTurnMirrorParameterHash, turnsRight);
            SetBool(FastTurnParameterHash, true);
        }

        private void OnFastTurnEnded()
        {
            SetBool(FastTurnParameterHash, false);
        }

        private void Update()
        {
            if (motor == null)
            {
                return;
            }

            if (animator == null)
            {
                return;
            }

            float animatorSpeed = ConvertMotorSpeedToAnimatorSpeed(motor.CurrentSpeed);
            animator.SetFloat(SpeedParameterHash, animatorSpeed, speedDampTime, Time.deltaTime);

            if (hasGroundedParameter)
            {
                animator.SetBool(GroundedParameterHash, motor.IsGrounded);
            }

            UpdateStrafeParameters();

            if (publishRawInput && inputReader != null)
            {
                Vector2 rawMove = inputReader.Move;
                float blend = rawInputSmoothTime > 0f ? Mathf.Clamp01(Time.deltaTime / rawInputSmoothTime) : 1f;
                smoothedRawMove = Vector2.Lerp(smoothedRawMove, rawMove, blend);
                SetFloat(HorizontalRawParameterHash, smoothedRawMove.x);
                SetFloat(VerticalRawParameterHash, smoothedRawMove.y);
            }

            UpdateLedgeFall();

            if (jumpAnimationActive)
            {
                float verticalVelocity = motor.VerticalVelocity;
                if (verticalVelocity > 0f)
                {
                    jumpAnimationHasBeenAirborne = true;
                }
                else if (jumpAnimationHasBeenAirborne && verticalVelocity < DescendingVerticalSpeedThreshold)
                {
                    jumpAnimationIsDescending = true;
                }

                bool hasLanded = jumpAnimationIsDescending
                    && motor.IsGrounded
                    && Mathf.Abs(verticalVelocity) <= LandingVerticalSpeedTolerance;

                if (hasLanded)
                {
                    SetAnimationState(CharacterAnimationStateIdsBase.LocomotionName);
                    jumpAnimationActive = false;
                    jumpAnimationHasBeenAirborne = false;
                    jumpAnimationIsDescending = false;
                }
            }
        }

        // Falling without a jump (walking off a ledge) never sets the Jump state, so the animator's
        // "StateID == Jump and not Grounded" transition into the in-air loop would never fire. This writes the Jump
        // state id (without the StateTrigger, so Jump_Start is skipped) and reuses the jump landing logic to return.
        private void UpdateLedgeFall()
        {
            bool isFalling = !motor.IsGrounded && motor.VerticalVelocity < DescendingVerticalSpeedThreshold;
            if (jumpAnimationActive || !isFalling)
            {
                ungroundedFallTime = 0f;
                return;
            }

            ungroundedFallTime += Time.deltaTime;
            if (ungroundedFallTime < LedgeFallAnimationDelay || !IsInState(CharacterAnimationStateIdsBase.LocomotionName))
            {
                return;
            }

            if (SetAnimationState(CharacterAnimationStateIdsBase.JumpName))
            {
                jumpAnimationActive = true;
                jumpAnimationHasBeenAirborne = true;
                jumpAnimationIsDescending = true;
            }

            ungroundedFallTime = 0f;
        }

        // True when the StateID parameter currently holds the id of the named state.
        private bool IsInState(string stateName)
        {
            return stateIds != null
                && stateIds.TryGetId(stateName, out int id)
                && IsParameterOfType(StateIdParameterHash, AnimatorControllerParameterType.Int)
                && animator.GetInteger(StateIdParameterHash) == id;
        }

        /// <summary>True if the animator has a parameter with the given hash.</summary>
        /// <param name="parameterHash">Hash from <see cref="Animator.StringToHash"/>.</param>
        public bool HasParameter(int parameterHash)
        {
            return parameterTypes.ContainsKey(parameterHash);
        }

        // Strafe locomotion: the 2D blend reads the velocity in the body's own frame, scaled so walking speed reaches the
        // clips at radius 1. Faster movement (sprint) plays the same clips faster through the StrafeSpeed multiplier.
        private void UpdateStrafeParameters()
        {
            bool isStrafing = strafeMode != null && strafeMode.isActiveAndEnabled && strafeMode.IsStrafing;
            SetBool(StrafeParameterHash, isStrafing);

            float walkSpeed = motor.WalkSpeed;
            Vector2 bodyRelativeMove = Vector2.zero;
            float playbackSpeed = MinimumStrafePlaybackSpeed;
            if (walkSpeed > 0f)
            {
                Vector3 localVelocity = animator.transform.InverseTransformDirection(motor.PlanarVelocity);
                bodyRelativeMove = Vector2.ClampMagnitude(new Vector2(localVelocity.x, localVelocity.z) / walkSpeed, 1f);
                playbackSpeed = Mathf.Max(MinimumStrafePlaybackSpeed, motor.CurrentSpeed / walkSpeed);
            }

            SetFloatDamped(StrafeXParameterHash, bodyRelativeMove.x);
            SetFloatDamped(StrafeYParameterHash, bodyRelativeMove.y);
            SetFloatDamped(StrafeSpeedParameterHash, playbackSpeed);
        }

        private void SetFloatDamped(int parameterHash, float value)
        {
            if (IsParameterOfType(parameterHash, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(parameterHash, value, speedDampTime, Time.deltaTime);
            }
        }

        /// <summary>Sets a float parameter. Silently ignored if the parameter does not exist.</summary>
        /// <param name="parameterHash">Hash of the parameter name.</param>
        /// <param name="value">Value to set.</param>
        public void SetFloat(int parameterHash, float value)
        {
            if (animator != null && IsParameterOfType(parameterHash, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(parameterHash, value);
            }
        }

        /// <summary>Sets a bool parameter. Silently ignored if the parameter does not exist.</summary>
        /// <param name="parameterHash">Hash of the parameter name.</param>
        /// <param name="value">Value to set.</param>
        public void SetBool(int parameterHash, bool value)
        {
            if (animator != null && IsParameterOfType(parameterHash, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(parameterHash, value);
            }
        }

        /// <summary>Sets an int parameter. Silently ignored if the parameter does not exist.</summary>
        /// <param name="parameterHash">Hash of the parameter name.</param>
        /// <param name="value">Value to set.</param>
        public void SetInteger(int parameterHash, int value)
        {
            if (animator != null && IsParameterOfType(parameterHash, AnimatorControllerParameterType.Int))
            {
                animator.SetInteger(parameterHash, value);
            }
        }

        /// <summary>Fires a trigger parameter. Silently ignored if the parameter does not exist.</summary>
        /// <param name="parameterHash">Hash of the parameter name.</param>
        public void SetTrigger(int parameterHash)
        {
            if (animator != null && IsParameterOfType(parameterHash, AnimatorControllerParameterType.Trigger))
            {
                animator.SetTrigger(parameterHash);
            }
        }

        /// <summary>Resets a trigger parameter. Silently ignored if the parameter does not exist.</summary>
        /// <param name="parameterHash">Hash of the parameter name.</param>
        public void ResetTrigger(int parameterHash)
        {
            if (animator != null && IsParameterOfType(parameterHash, AnimatorControllerParameterType.Trigger))
            {
                animator.ResetTrigger(parameterHash);
            }
        }

        /// <summary>
        /// Writes the id of the named state (from the <see cref="CharacterAnimationStateIdsBase"/> asset) to the StateID parameter.
        /// </summary>
        /// <param name="stateName">State name, for example "Fishing".</param>
        /// <returns>True if the state was found and written.</returns>
        public bool SetAnimationState(string stateName)
        {
            if (stateIds == null)
            {
                Debug.LogWarning($"{nameof(ThirdPersonAnimationDriver)} on {name}: no {nameof(CharacterAnimationStateIdsBase)} asset assigned.", this);
                return false;
            }

            if (!stateIds.TryGetId(stateName, out int id))
            {
                Debug.LogWarning($"{nameof(ThirdPersonAnimationDriver)} on {name}: state '{stateName}' is not defined in '{stateIds.name}'.", this);
                return false;
            }

            SetInteger(StateIdParameterHash, id);
            return true;
        }

        /// <summary>
        /// Writes the StateStatus parameter. StateID says which state the character is in; StateStatus says which
        /// variation or phase of that state the animator should play. The meaning of each number belongs to the
        /// system that owns the state, and 0 is always the default.
        /// </summary>
        /// <param name="status">Status number. 0 is the default.</param>
        public void SetAnimationStatus(int status)
        {
            SetInteger(StateStatusParameterHash, status);
        }

        /// <summary>
        /// Writes the id of the named state and fires the StateTrigger so the animator transitions into it.
        /// </summary>
        /// <param name="stateName">State name defined in the <see cref="CharacterAnimationStateIdsBase"/> asset.</param>
        /// <returns>True if the state was found and written.</returns>
        public bool PlayAnimationState(string stateName)
        {
            if (!SetAnimationState(stateName))
            {
                return false;
            }

            SetTrigger(StateTriggerParameterHash);
            return true;
        }

        /// <summary>
        /// True while the base layer is playing the named animator state at or past the given normalized time.
        /// </summary>
        /// <param name="animatorStateName">Name of the state in the animator controller.</param>
        /// <param name="normalizedTime">Normalized time (0 to 1) of the state.</param>
        public bool HasAnimatorStateReachedTime(string animatorStateName, float normalizedTime)
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return stateInfo.IsName(animatorStateName) && stateInfo.normalizedTime >= normalizedTime;
        }

        private bool IsParameterOfType(int parameterHash, AnimatorControllerParameterType type)
        {
            return parameterTypes.TryGetValue(parameterHash, out AnimatorControllerParameterType found) && found == type;
        }

        private void OnJumped()
        {
            if (animator == null)
            {
                return;
            }

            SetAnimationState(CharacterAnimationStateIdsBase.JumpName);
            SetTrigger(StateTriggerParameterHash);
            jumpAnimationActive = true;
            jumpAnimationHasBeenAirborne = motor != null && motor.VerticalVelocity > 0f;
            jumpAnimationIsDescending = false;
        }

        private float ConvertMotorSpeedToAnimatorSpeed(float currentSpeed)
        {
            if (currentSpeed <= 0f)
            {
                return IdleAnimatorSpeed;
            }

            float walkSpeed = motor.WalkSpeed;
            float sprintSpeed = motor.SprintSpeed;

            if (walkSpeed <= 0f)
            {
                return sprintSpeed > 0f
                    ? Mathf.Clamp01(currentSpeed / sprintSpeed) * RunAnimatorSpeed
                    : RunAnimatorSpeed;
            }

            if (currentSpeed <= walkSpeed)
            {
                float walkBlend = Mathf.Clamp01(currentSpeed / walkSpeed);
                return Mathf.Lerp(IdleAnimatorSpeed, WalkAnimatorSpeed, walkBlend);
            }

            if (sprintSpeed <= walkSpeed)
            {
                return RunAnimatorSpeed;
            }

            float runBlend = Mathf.InverseLerp(walkSpeed, sprintSpeed, currentSpeed);
            return Mathf.Lerp(WalkAnimatorSpeed, RunAnimatorSpeed, runBlend);
        }
    }
}
