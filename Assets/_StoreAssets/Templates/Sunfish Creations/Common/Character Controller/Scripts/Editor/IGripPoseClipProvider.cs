using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>
    /// Adds a button to the Item Grip Preview that fills the Hold Pose Clip from the character's animations. Implement it
    /// in any editor assembly (with a parameterless constructor); the window finds every implementation automatically, so
    /// other systems can add their own poses without the character controller knowing about them.
    /// </summary>
    public interface IGripPoseClipProvider
    {
        /// <summary>Button label.</summary>
        string Label { get; }

        /// <summary>Button tooltip.</summary>
        string Tooltip { get; }

        /// <summary>Buttons are sorted by this value, lowest first.</summary>
        int Order { get; }

        /// <summary>Finds the pose clip on the given character, or returns null when it has none.</summary>
        /// <param name="animator">Animator of the character that holds the preview.</param>
        AnimationClip FindClip(Animator animator);
    }
}
