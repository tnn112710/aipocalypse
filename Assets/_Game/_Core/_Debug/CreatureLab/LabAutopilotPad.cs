using MB13.Aipocalypse.Core.Interaction;
using MB13.Aipocalypse.Core.LocalizationSystem;
using UnityEngine;
using UnityEngine.Localization;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The autoplay button on the Creature Lab's floor (Prototype_Functionalities, by the fight area): E hands the player to the
    // lab's bot (LabAutopilot) against what's in the fight area. Bound by LabAutopilot at start.
    public sealed class LabAutopilotPad : MonoBehaviour, IFarInteractable
    {
        static readonly LocalizedString AutoplayVerb = Loc.Interaction("verb.autoplay");

        [SerializeField, Tooltip("LabBot mode: stand, backpedal, strafe or kite, + \"+ads\", + \"+human\" (aims like a person)")]
        string _mode = LabAutopilot.DefaultMode;
        [SerializeField, Tooltip("Shown in the prompt (dev label)")] string _label = "the bot";

        LabAutopilot _autopilot;

        public void Bind(LabAutopilot autopilot) => _autopilot = autopilot;

        public bool TryGetPrompt(GameObject actor, out InteractionPrompt prompt)
        {
            prompt = default;
            if (_autopilot == null || _autopilot.Running)
                return false;
            prompt = new InteractionPrompt(AutoplayVerb.Text(), _label);
            return true;
        }

        public void Interact(GameObject actor) => _autopilot?.Start(_mode);
    }
}
