using System;
using MB13.Aipocalypse.Core.Interaction;
using MB13.Aipocalypse.Core.LocalizationSystem;
using UnityEngine;
using UnityEngine.Localization;

namespace MB13.Aipocalypse.Core.Debugging
{
    public enum LabButtonAction
    {
        // The lab's bot plays the player (LabAutopilot).
        Autoplay,
        // The fight area emptied (LabArena.ResetArena).
        ResetArena,
        // Noon <-> 22:00 (LabArena.ToggleNight).
        DayNight,
        // Its stands play their kind's attacks one by one, named (CreatureShowcase.PlayMoves).
        Moves,
    }

    // A button on the Creature Lab's floor (Prototype_Functionalities, user 2026-12-12): E does its action. Bound by LabArena at
    // start.
    public sealed class LabButton : MonoBehaviour, IFarInteractable
    {
        static readonly LocalizedString AutoplayVerb = Loc.Interaction("verb.autoplay");
        static readonly LocalizedString ResetVerb = Loc.Interaction("verb.reset_arena");
        static readonly LocalizedString DayNightVerb = Loc.Interaction("verb.day_night");
        static readonly LocalizedString MovesVerb = Loc.Interaction("verb.show_moves");

        [SerializeField] LabButtonAction _action;
        [SerializeField, Tooltip("Autoplay: LabBot mode (stand, backpedal, strafe or kite, + \"+ads\", + \"+human\")")]
        string _mode = LabAutopilot.DefaultMode;
        [SerializeField, Tooltip("Shown in the prompt (dev label)")] string _label;
        [SerializeField, Tooltip("Moves: the stands that play their attacks")] CreatureShowcase[] _stands = Array.Empty<CreatureShowcase>();

        LabAutopilot _autopilot;
        LabArena _arena;

        public LabButtonAction Action => _action;

        public void Bind(LabAutopilot autopilot, LabArena arena)
        {
            _autopilot = autopilot;
            _arena = arena;
        }

        public bool TryGetPrompt(GameObject actor, out InteractionPrompt prompt)
        {
            prompt = default;
            if (_arena == null)
                return false;
            switch (_action)
            {
                case LabButtonAction.Autoplay:
                    if (_autopilot.Running)
                        return false;
                    prompt = new InteractionPrompt(AutoplayVerb.Text(), _label);
                    return true;
                case LabButtonAction.ResetArena:
                    prompt = new InteractionPrompt(ResetVerb.Text(), _label);
                    return true;
                case LabButtonAction.DayNight:
                    prompt = new InteractionPrompt(DayNightVerb.Text(), _arena.IsNight ? "12:00" : "22:00");
                    return true;
                case LabButtonAction.Moves:
                    foreach (CreatureShowcase stand in _stands)
                        if (stand != null && stand.Previewing)
                            return false;
                    prompt = new InteractionPrompt(MovesVerb.Text(), _label);
                    return true;
            }
            return false;
        }

        public void Interact(GameObject actor)
        {
            if (_arena == null)
                return;
            switch (_action)
            {
                case LabButtonAction.Autoplay:
                    _autopilot.Start(_mode);
                    break;
                case LabButtonAction.ResetArena:
                    _arena.ResetArena();
                    break;
                case LabButtonAction.DayNight:
                    _arena.ToggleNight();
                    break;
                case LabButtonAction.Moves:
                    foreach (CreatureShowcase stand in _stands)
                        stand?.PlayMoves();
                    break;
            }
        }

#if UNITY_EDITOR
        // The lab builder only.
        public void Configure(LabButtonAction action, string label, CreatureShowcase[] stands = null)
        {
            _action = action;
            _label = label;
            _stands = stands ?? Array.Empty<CreatureShowcase>();
        }
#endif
    }
}
