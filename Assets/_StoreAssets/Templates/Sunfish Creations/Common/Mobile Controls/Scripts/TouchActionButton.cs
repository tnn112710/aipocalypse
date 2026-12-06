using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// On-screen button that holds a virtual control pressed while a finger is on it. The base class releases the control
    /// automatically when this component is disabled, so swapping buttons while one is held does not leave input stuck.
    /// </summary>
    public class TouchActionButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
    {
        private const float PressedValue = 1f;
        private const float ReleasedValue = 0f;

        [Tooltip("Virtual control that receives the press, for example <Gamepad>/buttonSouth.")]
        [InputControl(layout = "Button")]
        [SerializeField] private string buttonControlPath;

        protected override string controlPathInternal
        {
            get => buttonControlPath;
            set => buttonControlPath = value;
        }

        /// <summary>Presses the virtual control.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            SendValueToControl(PressedValue);
        }

        /// <summary>Releases the virtual control.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            SendValueToControl(ReleasedValue);
        }
    }
}
