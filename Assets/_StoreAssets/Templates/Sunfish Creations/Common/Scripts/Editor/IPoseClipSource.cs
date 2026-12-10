using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Supplies extra clips a character plays outside its Animator Controller (for example through playables), so the
    /// edit-mode hold previews can find them by name. Every implementation in a loaded editor assembly is used
    /// automatically; it needs a parameterless constructor.
    /// </summary>
    public interface IPoseClipSource
    {
        /// <summary>Returns the extra clips the character of this animator can play; empty when it has none.</summary>
        /// <param name="animator">Animator of the character.</param>
        IEnumerable<AnimationClip> GetClips(Animator animator);
    }
}
