using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>When in an animation the bobber should be released or retracted.</summary>
    public enum FishingBobberTriggerType
    {
        Release,
        Retract
    }

    /// <summary>Receives bobber triggers from <see cref="FishingBobberTriggerBehaviour"/>.</summary>
    public interface IFishingBobberTriggerReceiver
    {
        /// <summary>Called when an animator state reaches its bobber trigger time.</summary>
        /// <param name="triggerType">Which bobber action should happen.</param>
        void OnBobberTriggered(FishingBobberTriggerType triggerType);
    }

    /// <summary>
    /// Add this to an Animator state to release or retract the bobber when the state reaches a normalized time.
    /// Fishing System replacement for the addon's bobber trigger behaviour.
    /// </summary>
    public class FishingBobberTriggerBehaviour : StateMachineBehaviour
    {
        [Tooltip("Release launches the bobber from the rod tip. Retract pulls it back out of the water.")]
        [SerializeField] private FishingBobberTriggerType triggerType;

        [Tooltip("Normalized time (0 to 1) of the state at which the trigger fires.")]
        [Range(0f, 1f)]
        [SerializeField] private float triggerTime = 0.5f;

        private IFishingBobberTriggerReceiver[] receivers;
        private bool hasTriggered;

        /// <inheritdoc />
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            hasTriggered = false;
            receivers = animator.transform.root.GetComponentsInChildren<IFishingBobberTriggerReceiver>(true);
        }

        /// <inheritdoc />
        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (!hasTriggered && stateInfo.normalizedTime % 1f >= triggerTime)
            {
                Trigger();
            }
        }

        /// <inheritdoc />
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            // Self-transitions re-enter the same state, which must not count as leaving it.
            if (animator.GetCurrentAnimatorStateInfo(layerIndex).fullPathHash == stateInfo.fullPathHash)
            {
                return;
            }

            // Safety net: an interrupted state still fires so the bobber never gets stuck.
            if (!hasTriggered)
            {
                Trigger();
            }
        }

        private void Trigger()
        {
            hasTriggered = true;
            if (receivers == null)
            {
                return;
            }

            foreach (IFishingBobberTriggerReceiver receiver in receivers)
            {
                receiver.OnBobberTriggered(triggerType);
            }
        }
    }
}
