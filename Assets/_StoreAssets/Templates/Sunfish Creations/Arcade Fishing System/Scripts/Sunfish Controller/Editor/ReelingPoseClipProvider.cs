using SunfishCreations.Common.Editor;
using SunfishCreations.Controller.Editor;
using UnityEngine;

namespace SunfishCreations.Fishing.SunfishController.Editor
{
    /// <summary>
    /// Item Grip Preview button that uses the fisher's Reeling Pose clip, the pose the rod is held in (left hand) while
    /// reeling. Only the clip is sampled: the rod IK that also moves the hands while reeling is not applied in the preview.
    /// </summary>
    public class ReelingPoseClipProvider : IGripPoseClipProvider
    {
        private const string ReelingPoseClipName = "Reeling Pose";
        private const int ButtonOrder = 100;

        /// <inheritdoc />
        public string Label => "Use Reeling Pose";

        /// <inheritdoc />
        public string Tooltip => "Fills the Hold Pose Clip with the character's '" + ReelingPoseClipName + "' animation. Pick the Left hand to edit the reeling grip.";

        /// <inheritdoc />
        public int Order => ButtonOrder;

        /// <inheritdoc />
        public AnimationClip FindClip(Animator animator)
        {
            return GripPoseClipUtility.FindClipByName(animator, ReelingPoseClipName);
        }
    }
}
