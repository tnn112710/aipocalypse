using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Tracks whether the player last used a gamepad or the keyboard and mouse, so prompts and the tutorial show the
    /// matching button icons. Any real use counts: buttons, triggers and sticks on a gamepad, keys and mouse movement
    /// on the keyboard and mouse. Shared by every fishing UI, so they always agree.
    /// </summary>
    public static class FishingInputDevice
    {
        // Ignores stick drift and tiny trigger noise.
        private const float ActuationThreshold = 0.5f;

        private static bool isListening;
        private static bool isGamepad;

        /// <summary>Raised when the player switches between the gamepad and the keyboard and mouse. True means gamepad.</summary>
        public static event Action<bool> Changed;

        /// <summary>True when the last input came from a gamepad, false for the keyboard and mouse.</summary>
        public static bool IsGamepad
        {
            get
            {
                StartListening();
                return isGamepad;
            }
        }

        // Play Mode can start without a domain reload, which would keep the device and listeners of the previous run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            isGamepad = false;
            Changed = null;
            StartListening();
        }

        private static void StartListening()
        {
            if (isListening)
            {
                return;
            }

            isListening = true;
            InputSystem.onEvent += OnInputEvent;
        }

        private static void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            bool isEventFromGamepad = device is Gamepad;

            // Cheap checks first: most events come from the device already in use.
            if (isEventFromGamepad == isGamepad || !(isEventFromGamepad || device is Keyboard || device is Mouse))
            {
                return;
            }

            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>())
            {
                return;
            }

            bool hasActuatedControl = false;
            foreach (InputControl control in eventPtr.EnumerateChangedControls(device, ActuationThreshold))
            {
                hasActuatedControl = control != null;
                break;
            }

            if (!hasActuatedControl)
            {
                return;
            }

            isGamepad = isEventFromGamepad;
            Changed?.Invoke(isGamepad);
        }
    }
}
