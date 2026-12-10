using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Shared checks for the fishing StateMachineBehaviours.</summary>
    public static class FishingStateMachineUtility
    {
        /// <summary>
        /// True when the Animator is still in the state that is exiting, which happens on self-transitions. False when the
        /// layer is not on the Animator itself, as when the fishing states run in a separate playable such as a Game
        /// Creator 2 State.
        /// </summary>
        /// <param name="animator">Animator passed to OnStateExit.</param>
        /// <param name="stateInfo">State that is exiting.</param>
        /// <param name="layerIndex">Layer passed to OnStateExit.</param>
        public static bool IsReenteringState(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            return layerIndex < animator.layerCount
                && animator.GetCurrentAnimatorStateInfo(layerIndex).fullPathHash == stateInfo.fullPathHash;
        }
    }
}
