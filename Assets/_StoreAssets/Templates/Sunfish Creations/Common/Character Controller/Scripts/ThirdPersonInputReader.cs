using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Single place that reads player input. Other controller scripts consume this component instead of touching InputActions directly.
    /// </summary>
    public class ThirdPersonInputReader : MonoBehaviour
    {
        [Tooltip("Vector2 action used for character movement.")]
        [SerializeField] private InputActionReference moveAction;

        [Tooltip("Vector2 action used for looking around.")]
        [SerializeField] private InputActionReference lookAction;

        [Tooltip("Button action used for jumping.")]
        [SerializeField] private InputActionReference jumpAction;

        [Tooltip("Button action held to sprint.")]
        [SerializeField] private InputActionReference sprintAction;

        [Tooltip("Vector2 action used for camera zoom (mouse scroll wheel).")]
        [SerializeField] private InputActionReference zoomAction;

        [Tooltip("Axis action held to zoom the camera: positive zooms in, negative zooms out (the Player/Zoom Hold action, bound to the gamepad L2 to zoom in and L1 to zoom out). Optional: found in the same asset as the zoom action when empty.")]
        [SerializeField] private InputActionReference zoomHoldAction;

        [Tooltip("Button action used to interact with / pick up items.")]
        [SerializeField] private InputActionReference interactAction;

        [Tooltip("Button action used to drop the equipped item.")]
        [SerializeField] private InputActionReference dropAction;

        [Tooltip("Main action button: uses the equipped item (cast, swing, fire and so on).")]
        [SerializeField] private InputActionReference mainAction;

        [Tooltip("Button action that switches to the third-person camera (the Player/Previous action, bound to key 1).")]
        [SerializeField] private InputActionReference thirdPersonCameraAction;

        [Tooltip("Button action that switches to the first-person camera (the Player/Next action, bound to key 2).")]
        [SerializeField] private InputActionReference firstPersonCameraAction;

        [Tooltip("Button action that toggles strafe mode (the Player/Strafe action, bound to T and D-pad up). Optional.")]
        [SerializeField] private InputActionReference strafeToggleAction;

        private const string ZoomHoldActionPath = "Player/Zoom Hold";
        // Some platforms report 120 units per scroll wheel notch, others report 1 per notch.
        private const float ScrollUnitsPerNotch = 120f;
        private const float LargeScrollThreshold = 10f;
        // A held zoom button counts as this many scroll wheel notches per second.
        private const float HeldZoomNotchesPerSecond = 6f;

        private static int blockRequestCount;

        private InputAction zoomHold;

        /// <summary>True while at least one system has asked for gameplay input to be ignored, for example a menu.</summary>
        public static bool IsBlocked => blockRequestCount > 0;

        /// <summary>
        /// Makes every reader ignore gameplay input (movement, look, zoom, sprint and button presses) until a matching
        /// <see cref="CancelBlock"/>. Requests stack, so several systems can ask at once.
        /// </summary>
        public static void RequestBlock()
        {
            blockRequestCount++;
        }

        /// <summary>Withdraws one <see cref="RequestBlock"/>. Input works again once no request is left.</summary>
        public static void CancelBlock()
        {
            blockRequestCount = Mathf.Max(0, blockRequestCount - 1);
        }

        // Play mode can be entered without a domain reload, which would keep requests from the previous run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBlockRequests()
        {
            blockRequestCount = 0;
        }

        /// <summary>Raised when the main action button is pressed.</summary>
        public event Action MainActionPressed;

        /// <summary>Raised when the main action button is released.</summary>
        public event Action MainActionReleased;

        /// <summary>Raised when the jump button is pressed.</summary>
        public event Action JumpPressed;

        /// <summary>Raised when the interact button is pressed.</summary>
        public event Action InteractPressed;

        /// <summary>Raised when the drop button is pressed.</summary>
        public event Action DropPressed;

        /// <summary>Raised when the third-person camera button is pressed.</summary>
        public event Action ThirdPersonCameraPressed;

        /// <summary>Raised when the first-person camera button is pressed.</summary>
        public event Action FirstPersonCameraPressed;

        /// <summary>Raised when the strafe toggle button is pressed.</summary>
        public event Action StrafeTogglePressed;

        /// <summary>Current zoom input (scroll wheel vertical value, raw device units).</summary>
        public float Zoom => !IsBlocked && zoomAction != null ? zoomAction.action.ReadValue<Vector2>().y : 0f;

        /// <summary>Current held zoom input, from -1 (zoom out) to 1 (zoom in).</summary>
        public float ZoomHold => !IsBlocked && zoomHold != null ? zoomHold.ReadValue<float>() : 0f;

        /// <summary>True while a zoom button is held, as opposed to the scroll wheel.</summary>
        public bool IsZoomHeld => ZoomHold != 0f;

        /// <summary>
        /// Zoom input for this frame in scroll wheel notches, positive zooming in. Combines the scroll wheel with the
        /// held zoom buttons, which are turned into a steady rate over <paramref name="deltaTime"/>.
        /// </summary>
        /// <param name="deltaTime">Seconds since the last frame.</param>
        public float GetZoomNotches(float deltaTime)
        {
            float scroll = Zoom;
            float wheelNotches = Mathf.Abs(scroll) > LargeScrollThreshold ? scroll / ScrollUnitsPerNotch : scroll;
            return wheelNotches + ZoomHold * HeldZoomNotchesPerSecond * deltaTime;
        }

        /// <summary>Current movement input.</summary>
        public Vector2 Move => !IsBlocked && moveAction != null ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>Current look input.</summary>
        public Vector2 Look => !IsBlocked && lookAction != null ? lookAction.action.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// True when the look input currently comes from a pointer device (mouse delta in pixels) instead of a stick.
        /// Pointer values are already per-frame deltas, while stick values must be scaled by time.
        /// </summary>
        public bool IsLookFromPointer
        {
            get
            {
                if (lookAction == null)
                {
                    return false;
                }

                InputControl activeControl = lookAction.action.activeControl;
                return activeControl != null && activeControl.device is Pointer;
            }
        }

        /// <summary>True while the sprint button is held.</summary>
        public bool IsSprintHeld => !IsBlocked && sprintAction != null && sprintAction.action.IsPressed();

        /// <summary>Main action (uses the equipped item), or null when unassigned. Used to show its button icon.</summary>
        public InputAction MainAction => mainAction != null ? mainAction.action : null;

        /// <summary>Interact action (picks items up), or null when unassigned. Used to show its button icon.</summary>
        public InputAction InteractAction => interactAction != null ? interactAction.action : null;

        /// <summary>True while the main action button is held.</summary>
        public bool IsMainActionHeld => !IsBlocked && mainAction != null && mainAction.action.IsPressed();

        private void OnEnable()
        {
            EnableAction(moveAction, nameof(moveAction));
            EnableAction(lookAction, nameof(lookAction));
            EnableAction(sprintAction, nameof(sprintAction));
            EnableAction(zoomAction, nameof(zoomAction));
            EnableAction(jumpAction, nameof(jumpAction));

            // Optional: older setups have no held zoom, so a missing action is not an error.
            zoomHold = zoomHoldAction != null ? zoomHoldAction.action : FindZoomHoldInZoomAsset();
            zoomHold?.Enable();

            EnableAction(interactAction, nameof(interactAction));
            EnableAction(dropAction, nameof(dropAction));
            EnableAction(mainAction, nameof(mainAction));
            EnableAction(thirdPersonCameraAction, nameof(thirdPersonCameraAction));
            EnableAction(firstPersonCameraAction, nameof(firstPersonCameraAction));

            if (thirdPersonCameraAction != null)
            {
                thirdPersonCameraAction.action.performed += OnThirdPersonCameraPerformed;
            }

            if (firstPersonCameraAction != null)
            {
                firstPersonCameraAction.action.performed += OnFirstPersonCameraPerformed;
            }

            // Optional: strafe mode is opt-in, so a missing reference is not an error.
            if (strafeToggleAction != null)
            {
                strafeToggleAction.action.Enable();
                strafeToggleAction.action.performed += OnStrafeTogglePerformed;
            }

            if (mainAction != null)
            {
                mainAction.action.performed += OnMainActionPerformed;
                mainAction.action.canceled += OnMainActionCanceled;
            }

            if (jumpAction != null)
            {
                jumpAction.action.performed += OnJumpPerformed;
            }

            if (interactAction != null)
            {
                interactAction.action.performed += OnInteractPerformed;
            }

            if (dropAction != null)
            {
                dropAction.action.performed += OnDropPerformed;
            }
        }

        private void OnDisable()
        {
            if (thirdPersonCameraAction != null)
            {
                thirdPersonCameraAction.action.performed -= OnThirdPersonCameraPerformed;
            }

            if (firstPersonCameraAction != null)
            {
                firstPersonCameraAction.action.performed -= OnFirstPersonCameraPerformed;
            }

            if (strafeToggleAction != null)
            {
                strafeToggleAction.action.performed -= OnStrafeTogglePerformed;
            }

            if (mainAction != null)
            {
                mainAction.action.performed -= OnMainActionPerformed;
                mainAction.action.canceled -= OnMainActionCanceled;
            }

            if (jumpAction != null)
            {
                jumpAction.action.performed -= OnJumpPerformed;
            }

            if (interactAction != null)
            {
                interactAction.action.performed -= OnInteractPerformed;
            }

            if (dropAction != null)
            {
                dropAction.action.performed -= OnDropPerformed;
            }
        }

        private void OnThirdPersonCameraPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            ThirdPersonCameraPressed?.Invoke();
        }

        private void OnFirstPersonCameraPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            FirstPersonCameraPressed?.Invoke();
        }

        private void OnStrafeTogglePerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            StrafeTogglePressed?.Invoke();
        }

        private void OnMainActionPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            MainActionPressed?.Invoke();
        }

        private void OnMainActionCanceled(InputAction.CallbackContext context)
        {
            MainActionReleased?.Invoke();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            InteractPressed?.Invoke();
        }

        private void OnDropPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            DropPressed?.Invoke();
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (IsBlocked)
            {
                return;
            }

            JumpPressed?.Invoke();
        }

        private InputAction FindZoomHoldInZoomAsset()
        {
            InputActionAsset asset = zoomAction != null && zoomAction.action != null ? zoomAction.action.actionMap?.asset : null;
            return asset != null ? asset.FindAction(ZoomHoldActionPath) : null;
        }

        private void EnableAction(InputActionReference reference, string fieldName)
        {
            if (reference == null)
            {
                Debug.LogError($"{nameof(ThirdPersonInputReader)}: '{fieldName}' is not assigned.", this);
                return;
            }

            reference.action.Enable();
        }
    }
}
