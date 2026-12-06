using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Receives the moment the held fish should disappear from <see cref="FishingFishDespawnBehaviour"/>.</summary>
    public interface IFishingFishDespawnReceiver
    {
        /// <summary>Called when the store animation reaches the point where the fish disappears into the character.</summary>
        void OnFishDespawnTriggered();
    }

    /// <summary>
    /// Add this to the store-fish Animator state to despawn the held fish at a normalized time of the animation.
    /// Fishing System replacement for the addon's spawn fish behaviour (despawn mode).
    /// </summary>
    public class FishingFishDespawnBehaviour : StateMachineBehaviour
    {
        [Tooltip("Normalized time (0 to 1) of the state at which the fish despawns.")]
        [Range(0f, 1f)]
        [SerializeField] private float despawnTime = 0.87f;

        private IFishingFishDespawnReceiver[] receivers;
        private bool hasTriggered;

        /// <inheritdoc />
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            hasTriggered = false;
            receivers = animator.transform.root.GetComponentsInChildren<IFishingFishDespawnReceiver>(true);
        }

        /// <inheritdoc />
        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (!hasTriggered && stateInfo.normalizedTime >= despawnTime)
            {
                Trigger();
            }
        }

        /// <inheritdoc />
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            // Safety net: an interrupted state still despawns the fish so it never stays in the hand.
            if (!hasTriggered && animator.GetCurrentAnimatorStateInfo(layerIndex).fullPathHash != stateInfo.fullPathHash)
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

            foreach (IFishingFishDespawnReceiver receiver in receivers)
            {
                receiver.OnFishDespawnTriggered();
            }
        }
    }
}
