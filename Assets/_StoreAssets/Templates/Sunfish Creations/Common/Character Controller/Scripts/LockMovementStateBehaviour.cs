using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Add this behaviour to any Animator state (landing, pickup, use item, ...) to prevent the character
    /// from moving or jumping while that state is active.
    /// </summary>
    public class LockMovementStateBehaviour : StateMachineBehaviour
    {
        private ThirdPersonMotor motor;

        /// <inheritdoc />
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            ThirdPersonMotor resolvedMotor = ResolveMotor(animator);
            if (resolvedMotor != null)
            {
                resolvedMotor.AddMovementLock(this);
            }
        }

        /// <inheritdoc />
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (motor != null)
            {
                motor.RemoveMovementLock(this);
            }
        }

        private ThirdPersonMotor ResolveMotor(Animator animator)
        {
            if (motor == null && animator != null)
            {
                motor = animator.transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            }

            return motor;
        }
    }
}
