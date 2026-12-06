using UnityEngine;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// A gameplay session that needs the mobile Use button while it runs and may offer a Secondary Action button.
    /// Implement it on a component and register it with <see cref="MobileContextActions"/> while enabled.
    /// </summary>
    public interface IMobileSessionControls
    {
        /// <summary>True while the session runs. The Use button stays visible and Grab and Drop are hidden.</summary>
        bool IsSessionActive { get; }

        /// <summary>Icon for the Use button during the session, or null to keep the default icon.</summary>
        Sprite UseIcon { get; }

        /// <summary>True while the session offers its secondary action, so the Secondary Action button is shown.</summary>
        bool IsSecondaryActionAvailable { get; }
    }
}
