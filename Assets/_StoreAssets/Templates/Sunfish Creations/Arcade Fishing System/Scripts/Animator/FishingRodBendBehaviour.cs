using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Which rod bend a <see cref="FishingRodBendBehaviour"/> triggers.</summary>
    public enum FishingRodBendType
    {
        Cast,
        PullBack,
        HardBite
    }

    /// <summary>
    /// Add this to an Animator state to bend the rod when the state reaches a normalized time.
    /// Fishing System replacement for the addon's rod bend animator behaviour.
    /// </summary>
    public class FishingRodBendBehaviour : StateMachineBehaviour
    {
        [Tooltip("Which bend is played on the rod.")]
        [SerializeField] private FishingRodBendType bendType;

        [Tooltip("Normalized time (0 to 1) of the state at which the bend starts.")]
        [Range(0f, 1f)]
        [SerializeField] private float animationTime = 0.5f;

        private FishingRodBend rodBend;
        private bool hasTriggered;

        /// <inheritdoc />
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            hasTriggered = false;
            rodBend = animator.transform.root.GetComponentInChildren<FishingRodBend>(true);
        }

        /// <inheritdoc />
        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (hasTriggered || stateInfo.normalizedTime % 1f < animationTime)
            {
                return;
            }

            hasTriggered = true;
            if (rodBend == null)
            {
                return;
            }

            switch (bendType)
            {
                case FishingRodBendType.Cast:
                    rodBend.PlayCastBend();
                    break;
                case FishingRodBendType.PullBack:
                    rodBend.PlayPullBackBend();
                    break;
                case FishingRodBendType.HardBite:
                    rodBend.PlayHardBiteBend();
                    break;
            }
        }
    }
}
