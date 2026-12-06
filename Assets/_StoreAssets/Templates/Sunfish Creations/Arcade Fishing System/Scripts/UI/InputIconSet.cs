using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Button icons for input controls. Picks the icon of an action's binding for the device in use, and falls back to a
    /// blank keycap with the control's name written on it for controls without their own icon.
    /// </summary>
    [CreateAssetMenu(fileName = "Input Icon Set", menuName = "Sunfish Creations/Fishing/Input Icon Set")]
    public class InputIconSet : ScriptableObject
    {
        private const string GamepadLayout = "Gamepad";
        private const string KeyboardLayout = "Keyboard";
        private const string MouseLayout = "Mouse";

#if UNITY_EDITOR
        private const string DefaultAssetSearchFilter = "t:InputIconSet Arcade Fishing Input Icons";
#endif

        [Tooltip("Icon of each control, for example <Keyboard>/f or <Gamepad>/rightTrigger. Copy the path from the binding in the Input Actions editor.")]
        [SerializeField] private ControlIcon[] icons;

        [Tooltip("Blank keycap shown for a keyboard or mouse control that has no icon above. The key name is written on it.")]
        [SerializeField] private Sprite blankKeyboardIcon;

        [Tooltip("Color of the key name written on the blank keyboard keycap.")]
        [SerializeField] private Color keyboardLabelColor = Color.white;

        [Tooltip("Blank button shown for a gamepad control that has no icon above. The button name is written on it.")]
        [SerializeField] private Sprite blankGamepadIcon;

        [Tooltip("Color of the button name written on the blank gamepad button.")]
        [SerializeField] private Color gamepadLabelColor = new Color(0.16f, 0.17f, 0.2f);

        /// <summary>
        /// Finds the icon of the action's first binding for the given device type. Rebinding overrides are honored.
        /// </summary>
        /// <param name="action">Action whose binding is shown.</param>
        /// <param name="isGamepad">True for the gamepad binding, false for the keyboard and mouse binding.</param>
        /// <param name="icon">The control's icon, or the blank keycap when the control has none.</param>
        /// <param name="label">Empty when the control has its own icon, otherwise the control name to write on the blank keycap.</param>
        /// <param name="labelColor">Color for <paramref name="label"/>.</param>
        /// <returns>False when the action has no binding for the device type.</returns>
        public bool TryGetIcon(InputAction action, bool isGamepad, out Sprite icon, out string label, out Color labelColor)
        {
            icon = null;
            label = string.Empty;
            labelColor = isGamepad ? gamepadLabelColor : keyboardLabelColor;
            if (action == null)
            {
                return false;
            }

            for (int bindingIndex = 0; bindingIndex < action.bindings.Count; bindingIndex++)
            {
                InputBinding binding = action.bindings[bindingIndex];
                if (binding.isComposite || binding.isPartOfComposite || !IsForDevice(binding.effectivePath, isGamepad))
                {
                    continue;
                }

                icon = FindIcon(binding.effectivePath);
                if (icon == null)
                {
                    icon = isGamepad ? blankGamepadIcon : blankKeyboardIcon;
                    label = action.GetBindingDisplayString(bindingIndex);
                }

                return true;
            }

            return false;
        }

#if UNITY_EDITOR
        /// <summary>Editor only. Finds the Arcade Fishing Input Icons asset that ships with the package.</summary>
        /// <returns>The default icon set, or null when it is missing.</returns>
        public static InputIconSet FindDefault()
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets(DefaultAssetSearchFilter))
            {
                InputIconSet set = UnityEditor.AssetDatabase.LoadAssetAtPath<InputIconSet>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (set != null)
                {
                    return set;
                }
            }

            return null;
        }
#endif

        private Sprite FindIcon(string controlPath)
        {
            if (icons == null)
            {
                return null;
            }

            foreach (ControlIcon entry in icons)
            {
                if (entry.Icon != null && string.Equals(entry.ControlPath, controlPath, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.Icon;
                }
            }

            return null;
        }

        private static bool IsForDevice(string controlPath, bool isGamepad)
        {
            string layout = InputControlPath.TryGetDeviceLayout(controlPath);
            if (string.IsNullOrEmpty(layout))
            {
                return false;
            }

            if (isGamepad)
            {
                return IsLayoutBasedOn(layout, GamepadLayout);
            }

            return IsLayoutBasedOn(layout, KeyboardLayout) || IsLayoutBasedOn(layout, MouseLayout);
        }

        private static bool IsLayoutBasedOn(string layout, string baseLayout)
        {
            return string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase)
                || InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
        }

        /// <summary>Icon of one input control.</summary>
        [Serializable]
        private struct ControlIcon
        {
            [Tooltip("Control path as written in the binding, for example <Keyboard>/r or <Gamepad>/buttonWest.")]
            [SerializeField] private string controlPath;

            [Tooltip("Icon shown for the control.")]
            [SerializeField] private Sprite icon;

            public string ControlPath => controlPath;

            public Sprite Icon => icon;
        }
    }
}
