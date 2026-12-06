using System;
using Unity.Cinemachine;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Zooms the first-person camera in and out with the mouse scroll wheel or the held zoom buttons (gamepad L2 / L1)
    /// by changing its field of view.
    /// Only reacts while this camera is live, so zooming in third person still belongs to the orbit camera.
    /// Raises <see cref="ZoomedOutPastWidest"/> when the player keeps zooming out after reaching the widest field of view.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public class FirstPersonCameraZoom : MonoBehaviour
    {
        private const float DefaultMinFieldOfView = 45f;
        private const float DefaultStartFieldOfView = 70f;
        private const float DefaultMaxFieldOfView = 80f;
        private const float DefaultFieldOfViewStep = 5f;
        private const float DefaultZoomSmoothing = 10f;
        private const float DefaultLimitHoldSeconds = 0.2f;
        // A held button reaches the limit steadily, so it rests there longer before switching camera mode.
        private const float HeldLimitHoldSeconds = 0.5f;

        [Tooltip("Input reader that provides the zoom input. Found on the character when empty.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Smallest field of view in degrees (fully zoomed in).")]
        [SerializeField] private float minFieldOfView = DefaultMinFieldOfView;

        [Tooltip("Field of view in degrees the camera starts at. Set it below the largest field of view so the player can still zoom out a little.")]
        [SerializeField] private float startFieldOfView = DefaultStartFieldOfView;

        [Tooltip("Largest field of view in degrees (fully zoomed out). Zooming out past it switches back to third person.")]
        [SerializeField] private float maxFieldOfView = DefaultMaxFieldOfView;

        [Tooltip("Field of view change in degrees per scroll wheel notch.")]
        [SerializeField] private float fieldOfViewStep = DefaultFieldOfViewStep;

        [Tooltip("How quickly the field of view moves to the target value.")]
        [SerializeField] private float zoomSmoothing = DefaultZoomSmoothing;

        [Tooltip("Seconds the zoom must rest at the widest field of view before zooming out again raises ZoomedOutPastWidest. Stops one long scroll from passing straight through the limit.")]
        [SerializeField] private float limitHoldSeconds = DefaultLimitHoldSeconds;

        private CinemachineCamera firstPersonCamera;
        private float targetFieldOfView;
        private float widestReachedTime;

        /// <summary>Raised when the player zooms out while the camera already rests at the widest field of view.</summary>
        public event Action ZoomedOutPastWidest;

        private void Awake()
        {
            firstPersonCamera = GetComponent<CinemachineCamera>();

            if (inputReader == null)
            {
                inputReader = transform.root.GetComponentInChildren<ThirdPersonInputReader>(true);
            }

            minFieldOfView = Mathf.Min(minFieldOfView, maxFieldOfView);
            targetFieldOfView = StartFieldOfView;
        }

        private void OnEnable()
        {
            // Play Mode can restart without reloading the scene, so always begin at the start field of view.
            if (firstPersonCamera != null)
            {
                targetFieldOfView = StartFieldOfView;
                SetFieldOfView(StartFieldOfView);
            }

            widestReachedTime = Time.unscaledTime;
        }

        private float StartFieldOfView => Mathf.Clamp(startFieldOfView, minFieldOfView, maxFieldOfView);

        private void Update()
        {
            if (inputReader == null || !CinemachineCore.IsLive(firstPersonCamera))
            {
                return;
            }

            ApplyScroll(inputReader.GetZoomNotches(Time.unscaledDeltaTime));

            float current = firstPersonCamera.Lens.FieldOfView;
            SetFieldOfView(Mathf.Lerp(current, targetFieldOfView, 1f - Mathf.Exp(-zoomSmoothing * Time.unscaledDeltaTime)));
        }

        private void ApplyScroll(float notches)
        {
            if (notches == 0f)
            {
                return;
            }

            bool wasAtWidest = targetFieldOfView >= maxFieldOfView;
            targetFieldOfView = Mathf.Clamp(targetFieldOfView - notches * fieldOfViewStep, minFieldOfView, maxFieldOfView);

            float requiredRestSeconds = inputReader.IsZoomHeld ? Mathf.Max(limitHoldSeconds, HeldLimitHoldSeconds) : limitHoldSeconds;
            if (notches < 0f && wasAtWidest && Time.unscaledTime - widestReachedTime >= requiredRestSeconds)
            {
                ZoomedOutPastWidest?.Invoke();
            }
            else if (!wasAtWidest && targetFieldOfView >= maxFieldOfView)
            {
                widestReachedTime = Time.unscaledTime;
            }
        }

        private void SetFieldOfView(float fieldOfView)
        {
            LensSettings lens = firstPersonCamera.Lens;
            lens.FieldOfView = fieldOfView;
            firstPersonCamera.Lens = lens;
        }
    }
}
