using System;
using Unity.Cinemachine;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Switches the character between the third-person and first-person cameras with a Cinemachine blend.
    /// It reacts to the camera buttons of <see cref="ThirdPersonInputReader"/> (keys 1 and 2 by default), keeps the view
    /// direction continuous between the two cameras, turns the body toward the view in first person and hides the head
    /// once the first-person camera is fully live.
    /// </summary>
    public class CameraModeController : MonoBehaviour
    {
        private const string LogPrefix = "[CameraModeController]";
        private const float DefaultBlendSeconds = 0.6f;
        private const int ActiveCameraPriority = 20;
        private const int InactiveCameraPriority = 0;
        // The near clip plane reaches past the camera position, so the head is hidden a bit before the camera touches it.
        private const float NearPlaneMarginMultiplier = 2f;

        [Tooltip("Reader that raises the camera switch buttons. Found on the character when empty.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Motor whose body facing follows the camera in first person. Found on the character when empty.")]
        [SerializeField] private ThirdPersonMotor motor;

        [Tooltip("Third-person orbit camera. Found in the scene when empty. It follows this character if it has no target or its target is disabled.")]
        [SerializeField] private CinemachineCamera thirdPersonCamera;

        [Tooltip("First-person camera (child of the first-person look anchor). Found on the character when empty.")]
        [SerializeField] private CinemachineCamera firstPersonCamera;

        [Tooltip("Look controller of the first-person camera. Found on the character when empty.")]
        [SerializeField] private FirstPersonLook firstPersonLook;

        [Tooltip("Hides the head while in first person. Optional.")]
        [SerializeField] private FirstPersonHeadHider headHider;

        [Tooltip("Brain that blends between the cameras. Found on the main camera when empty.")]
        [SerializeField] private CinemachineBrain brain;

        [Tooltip("Camera mode used when the scene starts.")]
        [SerializeField] private CameraMode startingMode = CameraMode.ThirdPerson;

        [Tooltip("Blend used when switching to the first-person camera.")]
        [SerializeField] private CinemachineBlendDefinition blendToFirstPerson = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, DefaultBlendSeconds);

        [Tooltip("Blend used when switching to the third-person camera.")]
        [SerializeField] private CinemachineBlendDefinition blendToThirdPerson = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, DefaultBlendSeconds);

        [Tooltip("Zooming in past the closest third-person distance switches to first person, and zooming out past the widest first-person field of view switches to third person.")]
        [SerializeField] private bool switchModeWithZoom = true;

        [Tooltip("Zoom of the third-person camera. Found on the third-person camera when empty.")]
        [SerializeField] private ThirdPersonCameraZoom thirdPersonZoom;

        [Tooltip("Zoom of the first-person camera. Found on the first-person camera when empty.")]
        [SerializeField] private FirstPersonCameraZoom firstPersonZoom;

        private StrafeModeController strafeMode;
        private CinemachineOrbitalFollow thirdPersonOrbit;
        private float zoomSwitchUnlockTime;
        private float headHideTime;
        private bool isModeApplied;
        private bool hasStarted;
        private float movementUnlockTime;
        private bool isMovementLockedByBlend;

        /// <summary>Raised after the camera mode changes.</summary>
        public event Action<CameraMode> CameraModeChanged;

        /// <summary>The camera mode currently selected.</summary>
        public CameraMode CurrentMode { get; private set; }

        /// <summary>Switches to the given camera mode, blending between the two cameras.</summary>
        /// <param name="mode">The camera mode to switch to.</param>
        public void SetMode(CameraMode mode)
        {
            if (isModeApplied && mode == CurrentMode)
            {
                return;
            }

            ApplyMode(mode, isModeApplied);
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            if (thirdPersonCamera == null || firstPersonCamera == null)
            {
                Debug.LogError($"{LogPrefix} on {name} needs both a third-person and a first-person {nameof(CinemachineCamera)}.", this);
                enabled = false;
                return;
            }

            // Start without a blend so the scene opens directly in the chosen camera.
            ApplyMode(startingMode, false);
            hasStarted = true;
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.ThirdPersonCameraPressed += OnThirdPersonCameraPressed;
                inputReader.FirstPersonCameraPressed += OnFirstPersonCameraPressed;
            }

            if (thirdPersonZoom != null)
            {
                thirdPersonZoom.ZoomedInPastClosest += OnZoomedInPastClosest;
            }

            if (firstPersonZoom != null)
            {
                firstPersonZoom.ZoomedOutPastWidest += OnZoomedOutPastWidest;
            }

            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);

            // Re-enabled after Start already ran: restore the mode that OnDisable cleaned up.
            if (hasStarted)
            {
                ApplyMode(CurrentMode, false);
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.ThirdPersonCameraPressed -= OnThirdPersonCameraPressed;
                inputReader.FirstPersonCameraPressed -= OnFirstPersonCameraPressed;
            }

            if (thirdPersonZoom != null)
            {
                thirdPersonZoom.ZoomedInPastClosest -= OnZoomedInPastClosest;
            }

            if (firstPersonZoom != null)
            {
                firstPersonZoom.ZoomedOutPastWidest -= OnZoomedOutPastWidest;
            }

            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

            // Leave the character in a normal state: Play Mode can restart without reloading the domain or the scene.
            if (headHider != null)
            {
                headHider.SetHidden(false);
            }

            SetFacingWithoutStrafeMode(MovementFacingMode.TowardMovement);

            ReleaseMovementLock();
            isModeApplied = false;
        }

        private void Update()
        {
            if (isMovementLockedByBlend && Time.time >= movementUnlockTime)
            {
                ReleaseMovementLock();
            }

            // Without a brain there is no camera update to react to, so the head follows the mode and blend timing only.
            if (brain == null)
            {
                UpdateHeadVisibility(null);
            }
        }

        // Runs right after the brain moves the camera and before rendering, so the head never shows for a frame.
        private void OnCameraUpdated(CinemachineBrain updatedBrain)
        {
            if (updatedBrain == brain && isModeApplied)
            {
                UpdateHeadVisibility(updatedBrain.OutputCamera);
            }
        }

        // The head is hidden once first person has settled, and also whenever the camera is inside it, so the blend
        // never shows the inside of the head in either direction.
        private void UpdateHeadVisibility(Camera outputCamera)
        {
            if (headHider == null)
            {
                return;
            }

            bool firstPersonSettled = CurrentMode == CameraMode.FirstPerson && Time.time >= headHideTime;
            bool cameraInsideHead = outputCamera != null
                && headHider.IsInsideHead(outputCamera.transform.position, outputCamera.nearClipPlane * NearPlaneMarginMultiplier);
            headHider.SetHidden(firstPersonSettled || cameraInsideHead);
        }

        private void ResolveReferences()
        {
            if (inputReader == null)
            {
                inputReader = GetComponentInParent<ThirdPersonInputReader>();
            }

            if (inputReader == null)
            {
                inputReader = transform.root.GetComponentInChildren<ThirdPersonInputReader>(true);
            }

            if (motor == null)
            {
                motor = transform.root.GetComponentInChildren<ThirdPersonMotor>(true);
            }

            strafeMode = transform.root.GetComponentInChildren<StrafeModeController>(true);

            if (firstPersonLook == null)
            {
                firstPersonLook = transform.root.GetComponentInChildren<FirstPersonLook>(true);
            }

            if (firstPersonCamera == null)
            {
                firstPersonCamera = transform.root.GetComponentInChildren<CinemachineCamera>(true);
            }

            if (headHider == null)
            {
                headHider = transform.root.GetComponentInChildren<FirstPersonHeadHider>(true);
            }

            if (thirdPersonCamera == null)
            {
                thirdPersonCamera = FindThirdPersonCamera();
            }

            if (brain == null && Camera.main != null)
            {
                brain = Camera.main.GetComponent<CinemachineBrain>();
            }

            if (brain == null)
            {
                brain = FindFirstObjectByType<CinemachineBrain>();
            }

            if (thirdPersonCamera != null)
            {
                thirdPersonOrbit = thirdPersonCamera.GetComponent<CinemachineOrbitalFollow>();

                // A scene camera left without a target, or still following a player that was disabled when this one
                // replaced it, would orbit nothing, so it follows this character instead.
                Transform currentTarget = thirdPersonCamera.Target.TrackingTarget;
                if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
                {
                    thirdPersonCamera.Target.TrackingTarget = transform.root;
                }
            }

            if (thirdPersonZoom == null && thirdPersonCamera != null)
            {
                thirdPersonZoom = thirdPersonCamera.GetComponent<ThirdPersonCameraZoom>();
            }

            if (firstPersonZoom == null && firstPersonCamera != null)
            {
                firstPersonZoom = firstPersonCamera.GetComponent<FirstPersonCameraZoom>();
            }
        }

        // The third-person camera is the scene camera with an orbit component that is not part of this character.
        private CinemachineCamera FindThirdPersonCamera()
        {
            CinemachineOrbitalFollow orbit = FindFirstObjectByType<CinemachineOrbitalFollow>();
            return orbit != null ? orbit.GetComponent<CinemachineCamera>() : null;
        }

        private void OnThirdPersonCameraPressed()
        {
            SetMode(CameraMode.ThirdPerson);
        }

        private void OnFirstPersonCameraPressed()
        {
            SetMode(CameraMode.FirstPerson);
        }

        private void OnZoomedInPastClosest()
        {
            if (CanSwitchWithZoom(CameraMode.ThirdPerson))
            {
                SetMode(CameraMode.FirstPerson);
            }
        }

        private void OnZoomedOutPastWidest()
        {
            if (CanSwitchWithZoom(CameraMode.FirstPerson))
            {
                SetMode(CameraMode.ThirdPerson);
            }
        }

        // Zoom only switches from the mode it belongs to, and never mid-blend so one scroll cannot bounce back and forth.
        private bool CanSwitchWithZoom(CameraMode requiredMode)
        {
            return switchModeWithZoom && isModeApplied && CurrentMode == requiredMode && Time.time >= zoomSwitchUnlockTime;
        }

        private void ApplyMode(CameraMode mode, bool blend)
        {
            float blendSeconds = blend ? (mode == CameraMode.FirstPerson ? blendToFirstPerson.BlendTime : blendToThirdPerson.BlendTime) : 0f;
            zoomSwitchUnlockTime = Time.time + blendSeconds;

            if (mode == CameraMode.FirstPerson)
            {
                EnterFirstPerson(blend);
            }
            else
            {
                EnterThirdPerson(blend);
            }

            CurrentMode = mode;
            isModeApplied = true;
            CameraModeChanged?.Invoke(mode);
        }

        private void EnterFirstPerson(bool blend)
        {
            if (firstPersonLook != null)
            {
                // Match the current view so the blend ends exactly where the player was looking.
                Transform viewSource = brain != null && brain.OutputCamera != null ? brain.OutputCamera.transform : thirdPersonCamera.transform;
                firstPersonLook.SetLookDirection(viewSource.forward);
            }

            SetFacingWithoutStrafeMode(MovementFacingMode.TowardCamera);

            float blendSeconds = blend ? blendToFirstPerson.BlendTime : 0f;
            SetBlend(blend ? blendToFirstPerson : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f));
            SetPriorities(firstPersonCamera, thirdPersonCamera);
            LockMovementForBlend(blendSeconds);

            // The head stays until the blend has finished or the camera reaches it, so it does not pop out early.
            headHideTime = Time.time + blendSeconds;
            if (blendSeconds <= 0f && headHider != null)
            {
                headHider.SetHidden(true);
            }
        }

        private void EnterThirdPerson(bool blend)
        {
            // Without a blend the camera cuts straight out of the head; with one, the head returns once the camera leaves it.
            if (!blend && headHider != null)
            {
                headHider.SetHidden(false);
            }

            SetFacingWithoutStrafeMode(MovementFacingMode.TowardMovement);

            SyncOrbitToFirstPersonView();

            SetBlend(blend ? blendToThirdPerson : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f));
            SetPriorities(thirdPersonCamera, firstPersonCamera);
            LockMovementForBlend(blend ? blendToThirdPerson.BlendTime : 0f);
        }

        // A StrafeModeController owns the facing (it listens to CameraModeChanged); without one, keep the classic behaviour.
        private void SetFacingWithoutStrafeMode(MovementFacingMode facingMode)
        {
            if (strafeMode == null && motor != null)
            {
                motor.SetFacingMode(facingMode);
            }
        }

        // Movement stays locked until the blend is over, so the character cannot walk while the view is in transit.
        private void LockMovementForBlend(float blendSeconds)
        {
            if (motor == null || blendSeconds <= 0f)
            {
                ReleaseMovementLock();
                return;
            }

            movementUnlockTime = Time.time + blendSeconds;
            if (!isMovementLockedByBlend)
            {
                motor.AddMovementLock(this);
                isMovementLockedByBlend = true;
            }
        }

        private void ReleaseMovementLock()
        {
            if (!isMovementLockedByBlend)
            {
                return;
            }

            if (motor != null)
            {
                motor.RemoveMovementLock(this);
            }

            isMovementLockedByBlend = false;
        }

        // The orbit camera keeps reading its own look input while inactive, so it is realigned on every switch back.
        private void SyncOrbitToFirstPersonView()
        {
            if (thirdPersonOrbit == null || firstPersonLook == null || CurrentMode != CameraMode.FirstPerson)
            {
                return;
            }

            thirdPersonOrbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, firstPersonLook.Yaw);
            thirdPersonOrbit.VerticalAxis.Value = Mathf.Clamp(
                firstPersonLook.Pitch,
                thirdPersonOrbit.VerticalAxis.Range.x,
                thirdPersonOrbit.VerticalAxis.Range.y);
        }

        private void SetBlend(CinemachineBlendDefinition blendDefinition)
        {
            if (brain != null)
            {
                brain.DefaultBlend = blendDefinition;
            }
        }

        private static void SetPriorities(CinemachineCamera active, CinemachineCamera inactive)
        {
            active.Priority.Enabled = true;
            active.Priority.Value = ActiveCameraPriority;
            inactive.Priority.Enabled = true;
            inactive.Priority.Value = InactiveCameraPriority;
        }
    }
}
