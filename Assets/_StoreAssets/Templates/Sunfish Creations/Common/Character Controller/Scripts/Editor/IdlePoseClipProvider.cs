using SunfishCreations.Common.Editor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>Item Grip Preview button that uses the character's idle clip: the default animator state's first clip.</summary>
    public class IdlePoseClipProvider : IGripPoseClipProvider
    {
        private const int ButtonOrder = 0;

        /// <inheritdoc />
        public string Label => "Use Idle";

        /// <inheritdoc />
        public string Tooltip => "Fills the Hold Pose Clip with the character's idle animation (the default state of its Animator Controller).";

        /// <inheritdoc />
        public int Order => ButtonOrder;

        /// <inheritdoc />
        public AnimationClip FindClip(Animator animator)
        {
            return GripPoseClipUtility.FindDefaultStateClip(animator);
        }
    }
}
