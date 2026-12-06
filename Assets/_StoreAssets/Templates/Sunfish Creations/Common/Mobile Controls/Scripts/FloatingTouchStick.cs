using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// Floating on-screen stick. Placed on a transparent touch zone: the stick appears where the finger lands,
    /// follows the drag and writes a Vector2 to the configured virtual control.
    /// </summary>
    public class FloatingTouchStick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [Tooltip("Virtual control that receives the stick value, for example <Gamepad>/leftStick.")]
        [InputControl(layout = "Vector2")]
        [SerializeField] private string stickControlPath;

        [Tooltip("Stick background that is moved to the touch position. Must be a child of this touch zone, centered anchors and pivot.")]
        [SerializeField] private RectTransform stickBase;

        [Tooltip("Knob that follows the finger inside the stick background. Must be a child of the stick background, centered anchors and pivot.")]
        [SerializeField] private RectTransform knob;

        [Tooltip("Distance in canvas units the knob can travel from the center before the stick reaches full deflection.")]
        [SerializeField] private float movementRange = 110f;

        private RectTransform zoneRect;
        private int activePointerId = NoPointer;

        protected override string controlPathInternal
        {
            get => stickControlPath;
            set => stickControlPath = value;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            zoneRect = (RectTransform)transform;
            HideStick();
        }

        protected override void OnDisable()
        {
            activePointerId = NoPointer;
            base.OnDisable();
        }

        /// <summary>Starts the stick at the touch position if no other finger is controlling it.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != NoPointer)
            {
                return;
            }

            activePointerId = eventData.pointerId;
            Vector2 localPoint = ToLocalPoint(eventData);
            stickBase.anchoredPosition = localPoint;
            knob.anchoredPosition = Vector2.zero;
            stickBase.gameObject.SetActive(true);
        }

        /// <summary>Moves the knob and sends the clamped stick value while the controlling finger drags.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            Vector2 offset = ToLocalPoint(eventData) - stickBase.anchoredPosition;
            Vector2 stickValue = Vector2.ClampMagnitude(offset / movementRange, 1f);
            knob.anchoredPosition = stickValue * movementRange;
            SendValueToControl(stickValue);
        }

        /// <summary>Releases the stick and hides it when the controlling finger lifts.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
            {
                return;
            }

            activePointerId = NoPointer;
            SendValueToControl(Vector2.zero);
            HideStick();
        }

        private Vector2 ToLocalPoint(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zoneRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint);
            return localPoint;
        }

        private void HideStick()
        {
            if (stickBase != null)
            {
                stickBase.gameObject.SetActive(false);
            }
        }
    }
}
