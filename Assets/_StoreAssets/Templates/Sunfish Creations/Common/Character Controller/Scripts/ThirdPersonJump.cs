using System;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Simple jump with coyote time and jump buffering. Talks to the motor only through ApplyJumpVelocity.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonMotor), typeof(ThirdPersonInputReader))]
    public class ThirdPersonJump : MonoBehaviour
    {
        private const float DefaultJumpHeight = 1.5f;
        private const float DefaultCoyoteTime = 0.12f;
        private const float DefaultJumpBufferTime = 0.12f;
        private const float NeverTimestamp = -100f;

        [Tooltip("Height of the jump in meters.")]
        [SerializeField] private float jumpHeight = DefaultJumpHeight;

        [Tooltip("Seconds after leaving the ground during which a jump is still allowed.")]
        [SerializeField] private float coyoteTime = DefaultCoyoteTime;

        [Tooltip("Seconds before landing during which a jump press is remembered.")]
        [SerializeField] private float jumpBufferTime = DefaultJumpBufferTime;

        private ThirdPersonMotor motor;
        private ThirdPersonInputReader input;
        private CharacterStateMachine stateMachine;
        private float lastGroundedTime = NeverTimestamp;
        private float lastJumpPressedTime = NeverTimestamp;

        /// <summary>Raised when a jump is performed. Hook for animation and audio.</summary>
        public event Action Jumped;

        private void Awake()
        {
            motor = GetComponent<ThirdPersonMotor>();
            input = GetComponent<ThirdPersonInputReader>();
            stateMachine = transform.root.GetComponentInChildren<CharacterStateMachine>(true);
        }

        private void OnEnable()
        {
            input.JumpPressed += OnJumpPressed;
        }

        private void OnDisable()
        {
            input.JumpPressed -= OnJumpPressed;
        }

        private void OnJumpPressed()
        {
            lastJumpPressedTime = Time.time;
        }

        private void Update()
        {
            if (motor.IsGrounded)
            {
                lastGroundedTime = Time.time;
            }

            bool isBlockedByState = stateMachine != null && stateMachine.IsActionBlocked(CharacterStateAction.Jump);
            if (motor.IsMovementLocked || isBlockedByState)
            {
                lastJumpPressedTime = NeverTimestamp;
                return;
            }

            bool hasBufferedPress = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;

            if (hasBufferedPress && canJump)
            {
                float gravity = Mathf.Abs(Physics.gravity.y);
                motor.ApplyJumpVelocity(Mathf.Sqrt(2f * gravity * jumpHeight));
                lastJumpPressedTime = NeverTimestamp;
                lastGroundedTime = NeverTimestamp;
                Jumped?.Invoke();
            }
        }
    }
}
