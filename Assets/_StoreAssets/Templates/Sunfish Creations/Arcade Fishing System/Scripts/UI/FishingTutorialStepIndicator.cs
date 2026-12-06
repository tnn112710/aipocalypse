using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Row of step markers on a tutorial panel. The tutorial hides the markers past the length of the
    /// sequence being shown, so a panel shared by several sequences always shows the right number of steps.
    /// </summary>
    public class FishingTutorialStepIndicator : MonoBehaviour
    {
        [Tooltip("Step markers in order, one per possible tutorial step.")]
        [SerializeField] private GameObject[] steps;

        /// <summary>Shows the first <paramref name="count"/> markers and hides the rest.</summary>
        public void SetStepCount(int count)
        {
            if (steps == null)
            {
                return;
            }

            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] != null)
                {
                    steps[i].SetActive(i < count);
                }
            }
        }
    }
}
