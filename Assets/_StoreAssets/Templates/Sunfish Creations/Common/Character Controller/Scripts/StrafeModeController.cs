using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Opt-in strafe mode. While strafing, the body keeps facing the camera and the character moves in any direction
    /// with the strafe locomotion animations, holding the equipped item steady in front of the chest.
    /// The player toggles it with the Strafe button (T by default), and it turns on by itself in first person when
    /// <c>autoStrafeInFirstPerson</c> is enabled.
    /// This component is the single owner of the motor's facing mode. Other systems that need the body to face the
    /// camera for a while (aiming, for example) ask through <see cref="AddCameraFacingRequest"/> instead of changing the
    /// motor directly.
    /// </summary>
    public class StrafeModeController : MonoBehaviour
    {
        [Tooltip("Strafe automatically while the first-person camera is active, so the body and the equipped item always face the view.")]
        [SerializeField] private bool autoStrafeInFirstPerson = true;

        [Tooltip("Start the scene with strafe mode toggled on.")]
        [SerializeField] private bool strafeEnabledAtStart;

        [Tooltip("Motor whose facing this component controls. Found on the character when empty.")]
        [SerializeField] private ThirdPersonMotor motor;

        [Tooltip("Reader that raises the Strafe button. Found on the character when empty.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Camera mode controller used to detect first person. Optional: without it, strafe mode only follows the toggle.")]
        [SerializeField] private CameraModeController cameraModeController;

        private readonly HashSet<object> cameraFacingRequests = new HashSet<object>();
        private bool isStrafeToggled;
        private bool lastPublishedStrafing;

        /// <summary>Raised when <see cref="IsStrafing"/> changes. The argument is the new value.</summary>
        public event Action<bool> StrafingChanged;

        /// <summary>True when the player toggled strafe mode on with the Strafe button (or through <see cref="SetStrafeToggled"/>).</summary>
        public bool IsStrafeToggled => isStrafeToggled;

        /// <summary>True while the character is in strafe mode, from the toggle or from first-person auto strafe.</summary>
        public bool IsStrafing => isStrafeToggled || (autoStrafeInFirstPerson && IsFirstPerson);

        /// <summary>Whether strafe mode turns on by itself while the first-person camera is active.</summary>
        public bool AutoStrafeInFirstPerson
        {
            get => autoStrafeInFirstPerson;
            set
            {
                autoStrafeInFirstPerson = value;
                Refresh();
            }
        }

        private bool IsFirstPerson => cameraModeController != null && cameraModeController.isActiveAndEnabled && cameraModeController.CurrentMode == CameraMode.FirstPerson;

        /// <summary>Turns the player's strafe toggle on or off.</summary>
        /// <param name="isToggled">True to strafe, false to go back to facing the movement direction.</param>
        public void SetStrafeToggled(bool isToggled)
        {
            isStrafeToggled = isToggled;
            Refresh();
        }

        /// <summary>Flips the player's strafe toggle.</summary>
        public void ToggleStrafe()
        {
            SetStrafeToggled(!isStrafeToggled);
        }

        /// <summary>
        /// Makes the body face the camera until a matching <see cref="RemoveCameraFacingRequest"/>, whatever the strafe state.
        /// Requests stack, so several systems can ask at once.
        /// </summary>
        /// <param name="source">Unique owner of the request. Adding the same source twice has no extra effect.</param>
        public void AddCameraFacingRequest(object source)
        {
            if (source != null && cameraFacingRequests.Add(source))
            {
                ApplyFacing();
            }
        }

        /// <summary>Withdraws a request made with <see cref="AddCameraFacingRequest"/>.</summary>
        /// <param name="source">The owner used when the request was added.</param>
        public void RemoveCameraFacingRequest(object source)
        {
            if (source != null && cameraFacingRequests.Remove(source))
            {
                ApplyFacing();
            }
        }

        private void Reset()
        {
            ResolveReferences();
        }

        private void OnValidate()
        {
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();

            if (motor == null)
            {
                Debug.LogError($"{nameof(StrafeModeController)} on {name} needs a {nameof(ThirdPersonMotor)} on the character.", this);
            }
        }

        private void OnEnable()
        {
            // Play Mode can restart without reloading the domain or the scene, so the runtime state starts fresh here.
            isStrafeToggled = strafeEnabledAtStart;
            cameraFacingRequests.Clear();
            lastPublishedStrafing = false;

            if (inputReader != null)
            {
                inputReader.StrafeTogglePressed += ToggleStrafe;
            }

            if (cameraModeController != null)
            {
                cameraModeController.CameraModeChanged += OnCameraModeChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.StrafeTogglePressed -= ToggleStrafe;
            }

            if (cameraModeController != null)
            {
                cameraModeController.CameraModeChanged -= OnCameraModeChanged;
            }

            cameraFacingRequests.Clear();
            if (motor != null)
            {
                motor.SetFacingMode(MovementFacingMode.TowardMovement);
            }

            if (lastPublishedStrafing)
            {
                lastPublishedStrafing = false;
                StrafingChanged?.Invoke(false);
            }
        }

        private void Start()
        {
            // The camera controller applies its starting mode in Start; read it again once everything is set up.
            Refresh();
        }

        private void OnCameraModeChanged(CameraMode mode)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            ApplyFacing();

            bool isStrafing = IsStrafing;
            if (isStrafing != lastPublishedStrafing)
            {
                lastPublishedStrafing = isStrafing;
                StrafingChanged?.Invoke(isStrafing);
            }
        }

        private void ApplyFacing()
        {
            if (motor == null || !isActiveAndEnabled)
            {
                return;
            }

            bool facesCamera = IsStrafing || cameraFacingRequests.Count > 0;
            motor.SetFacingMode(facesCamera ? MovementFacingMode.TowardCamera : MovementFacingMode.TowardMovement);
        }

        private void ResolveReferences()
        {
            if (motor == null)
            {
                motor = GetComponentInParent<ThirdPersonMotor>(true);
            }

            if (motor == null)
            {
                motor = transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            }

            if (inputReader == null)
            {
                inputReader = GetComponentInParent<ThirdPersonInputReader>(true);
            }

            if (inputReader == null)
            {
                inputReader = transform.root.GetComponentInChildren<ThirdPersonInputReader>(true);
            }

            if (cameraModeController == null)
            {
                cameraModeController = transform.root.GetComponentInChildren<CameraModeController>(true);
            }
        }
    }
}
