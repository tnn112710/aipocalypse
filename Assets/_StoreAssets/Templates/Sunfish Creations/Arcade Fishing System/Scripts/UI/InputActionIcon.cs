using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Shows the button icon of a fishing input action on this Image. The action is read from the component that uses it
    /// (the character, the rod controller, the reeler or the session), so the icon matches the real binding, follows the
    /// device the player last used and updates when the action is rebound.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class InputActionIcon : MonoBehaviour
    {
        private const string LabelObjectName = "Label";
        private const string LabelFontName = "LegacyRuntime.ttf";
        private const int LabelMinFontSize = 8;
        private const int LabelMaxFontSize = 64;
        private const float LabelPaddingRatio = 0.2f;
        private const float ResolveRetryInterval = 0.5f;

        [Tooltip("Action whose button is shown.")]
        [SerializeField] private InputIconAction action;

        [Tooltip("Icons used for each button. The Arcade Fishing Input Icons asset is assigned automatically.")]
        [SerializeField] private InputIconSet iconSet;

        private Image image;
        private Text label;
        // NonSerialized: InputAction is a serializable class, so a script reload would otherwise turn the null cache into
        // an empty action that is never resolved again (Play Mode without domain or scene reload keeps it).
        [System.NonSerialized] private InputAction resolvedAction;
        private float nextResolveTime;

        /// <summary>Action whose button is shown. Setting it refreshes the icon.</summary>
        public InputIconAction Action
        {
            get => action;
            set
            {
                action = value;
                resolvedAction = null;
                Refresh();
            }
        }

        private void Awake()
        {
            image = GetComponent<Image>();
            image.preserveAspect = true;
        }

        private void OnEnable()
        {
            FishingInputDevice.Changed += OnInputDeviceChanged;
            InputSystem.onActionChange += OnActionChange;
            FishingUICharacter.Changed += OnUICharacterChanged;

            Refresh();
        }

        private void OnDisable()
        {
            FishingInputDevice.Changed -= OnInputDeviceChanged;
            InputSystem.onActionChange -= OnActionChange;
            FishingUICharacter.Changed -= OnUICharacterChanged;
        }

        private void OnUICharacterChanged(FishingUICharacter changed)
        {
            if (changed != FishingUICharacter.FindFor(this))
            {
                return;
            }

            resolvedAction = null;
            Refresh();
        }

        private void Update()
        {
            // The player can spawn after the UI: keep looking until the action is found.
            if (resolvedAction == null && Time.unscaledTime >= nextResolveTime)
            {
                Refresh();
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            iconSet = InputIconSet.FindDefault();
        }
#endif

        /// <summary>Shows the icon of the current binding for the device the player last used.</summary>
        public void Refresh()
        {
            if (image == null)
            {
                return;
            }

            if (resolvedAction == null)
            {
                nextResolveTime = Time.unscaledTime + ResolveRetryInterval;
                resolvedAction = ResolveAction();
            }

            Sprite icon = null;
            string labelText = string.Empty;
            Color labelColor = Color.clear;
            bool hasIcon = iconSet != null
                && iconSet.TryGetIcon(resolvedAction, FishingInputDevice.IsGamepad, out icon, out labelText, out labelColor)
                && icon != null;
            if (!hasIcon)
            {
                // No binding for this device (for example Cancel Cast on the keyboard), or the player is not in the scene yet.
                image.enabled = false;
                SetLabel(string.Empty, Color.clear);
                return;
            }

            image.enabled = true;
            image.sprite = icon;
            SetLabel(labelText, labelColor);
        }

        private InputAction ResolveAction()
        {
            switch (action)
            {
                case InputIconAction.Cast:
                    FishingCharacterBridge castBridge = FishingUICharacter.Find<FishingCharacterBridge>(this);
                    return castBridge != null ? castBridge.UseAction : null;
                case InputIconAction.Interact:
                    FishingCharacterBridge interactBridge = FishingUICharacter.Find<FishingCharacterBridge>(this);
                    return interactBridge != null ? interactBridge.InteractAction : null;
                case InputIconAction.Fish:
                    SpawnedRodFishingController controller = FishingUICharacter.Find<SpawnedRodFishingController>(this);
                    return controller != null ? controller.FishAction : null;
                case InputIconAction.Reel:
                    FishingReeler reeler = FishingUICharacter.Find<FishingReeler>(this);
                    return reeler != null ? reeler.ReelAction : null;
                case InputIconAction.CancelCast:
                    FishingSession session = FishingUICharacter.Find<FishingSession>(this);
                    return session != null ? session.CancelCastAction : null;
                default:
                    return null;
            }
        }

        private void SetLabel(string text, Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                if (label != null)
                {
                    label.enabled = false;
                }

                return;
            }

            if (label == null)
            {
                label = CreateLabel();
            }

            label.enabled = true;
            label.text = text;
            label.color = color;
        }

        // Only needed for a control without its own icon, so the label is created the first time one is shown.
        private Text CreateLabel()
        {
            GameObject labelObject = new GameObject(LabelObjectName, typeof(RectTransform));
            RectTransform rect = (RectTransform)labelObject.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            Vector2 padding = ((RectTransform)transform).rect.size * LabelPaddingRatio * 0.5f;
            rect.offsetMin = padding;
            rect.offsetMax = -padding;

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>(LabelFontName);
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = LabelMinFontSize;
            text.resizeTextMaxSize = LabelMaxFontSize;
            text.raycastTarget = false;
            return text;
        }

        private void OnInputDeviceChanged(bool isGamepad)
        {
            Refresh();
        }

        private void OnActionChange(object changed, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged)
            {
                Refresh();
            }
        }
    }
}
