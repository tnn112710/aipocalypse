using UnityEngine;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// A gameplay action that can be offered on the mobile context button while it is available, for example starting to fish.
    /// Implement it on a component and register it with <see cref="MobileContextActions"/> while enabled.
    /// </summary>
    public interface IMobileContextAction
    {
        /// <summary>True while the action can be performed and its button should be shown.</summary>
        bool IsAvailable { get; }

        /// <summary>Icon shown on the button, or null to use the default icon.</summary>
        Sprite Icon { get; }

        /// <summary>Runs the action when the button is tapped.</summary>
        void Perform();
    }
}
