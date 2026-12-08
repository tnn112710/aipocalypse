using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Add this to an Animator state to enable or disable the rod hand IK on enter, exit,
    /// or once the state reaches a normalized time.
    /// </summary>
    public class FishingHandIKBehaviour : StateMachineBehaviour
    {
        [Tooltip("Target IK state applied when this behaviour fires.")]
        [SerializeField] private bool enableIK = true;

        [Tooltip("Apply the IK state when the state is entered.")]
        [SerializeField] private bool executeOnStateEnter;

        [Tooltip("Apply the IK state when the state is exited.")]
        [SerializeField] private bool executeOnStateExit;

        [Tooltip("Apply the IK state once when the state reaches the activation time.")]
        [SerializeField] private bool executeOnStateUpdate;

        [Tooltip("Normalized time (0 to 1) of the state at which the IK state is applied.")]
        [Range(0f, 1f)]
        [SerializeField] private float activationTime = 0.5f;

        private FishingRodIK rodIK;
        private bool hasTriggered;

        /// <inheritdoc />
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            hasTriggered = false;
            rodIK = animator.transform.root.GetComponentInChildren<FishingRodIK>(true);

            if (executeOnStateEnter)
            {
                ApplyIKState();
            }
        }

        /// <inheritdoc />
        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (!executeOnStateUpdate || hasTriggered || stateInfo.normalizedTime % 1f < activationTime)
            {
                return;
            }

            hasTriggered = true;
            ApplyIKState();
        }

        /// <inheritdoc />
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            // Skip when the same state is re-entered.
            if (animator.GetCurrentAnimatorStateInfo(layerIndex).fullPathHash == stateInfo.fullPathHash)
            {
                return;
            }

            if (executeOnStateExit)
            {
                ApplyIKState();
            }
        }

        private void ApplyIKState()
        {
            if (rodIK != null)
            {
                rodIK.RequestIKFromAnimator(enableIK);
            }
        }
    }
}
