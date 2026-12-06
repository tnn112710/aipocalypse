using System;
using Unity.Cinemachine;
using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Zooms the third person camera in and out with the mouse scroll wheel or the held zoom buttons (gamepad L2 / L1)
    /// by changing the orbit radius.
    /// Only reads input while this camera is live, so zooming in first person belongs to the first-person zoom.
    /// Raises <see cref="ZoomedInPastClosest"/> when the player keeps zooming in after reaching the closest distance.
    /// </summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow))]
    public class ThirdPersonCameraZoom : MonoBehaviour
    {
        private const float DefaultMinRadius = 2f;
        private const float DefaultMaxRadius = 8f;
        private const float DefaultZoomStep = 0.8f;
        private const float DefaultZoomSmoothing = 10f;
        private const float DefaultLimitHoldSeconds = 0.2f;
        // A held button reaches the limit steadily, so it rests there longer before switching camera mode.
        private const float HeldLimitHoldSeconds = 0.5f;

        [Tooltip("Input reader that provides the zoom input.")]
        [SerializeField] private ThirdPersonInputReader inputReader;

        [Tooltip("Closest allowed camera distance.")]
        [SerializeField] private float minRadius = DefaultMinRadius;

        [Tooltip("Farthest allowed camera distance.")]
        [SerializeField] private float maxRadius = DefaultMaxRadius;

        [Tooltip("Distance change per scroll wheel notch.")]
        [SerializeField] private float zoomStep = DefaultZoomStep;

        [Tooltip("How quickly the camera moves to the target distance.")]
        [SerializeField] private float zoomSmoothing = DefaultZoomSmoothing;

        [Tooltip("Seconds the zoom must rest at the closest distance before zooming in again raises ZoomedInPastClosest. Stops one long scroll from passing straight through the limit.")]
        [SerializeField] private float limitHoldSeconds = DefaultLimitHoldSeconds;

        private CinemachineOrbitalFollow orbitalFollow;
        private CinemachineCamera orbitCamera;
        private float targetRadius;
        private float closestReachedTime;

        /// <summary>Raised when the player zooms in while the camera already rests at the closest distance.</summary>
        public event Action ZoomedInPastClosest;

        private void Awake()
        {
            orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
            orbitCamera = GetComponent<CinemachineCamera>();
            if (inputReader == null)
            {
                inputReader = FindFirstObjectByType<ThirdPersonInputReader>();
            }

            targetRadius = Mathf.Clamp(orbitalFollow.Radius, minRadius, maxRadius);
        }

        private void OnEnable()
        {
            // Play Mode can restart without reloading the scene, so the limit timer starts fresh.
            closestReachedTime = Time.unscaledTime;
        }

        private void Update()
        {
            if (inputReader != null && (orbitCamera == null || CinemachineCore.IsLive(orbitCamera)))
            {
                ApplyScroll(inputReader.GetZoomNotches(Time.deltaTime));
            }

            orbitalFollow.Radius = Mathf.Lerp(orbitalFollow.Radius, targetRadius, 1f - Mathf.Exp(-zoomSmoothing * Time.deltaTime));
        }

        private void ApplyScroll(float notches)
        {
            if (notches == 0f)
            {
                return;
            }

            bool wasAtClosest = targetRadius <= minRadius;
            targetRadius = Mathf.Clamp(targetRadius - notches * zoomStep, minRadius, maxRadius);

            float requiredRestSeconds = inputReader.IsZoomHeld ? Mathf.Max(limitHoldSeconds, HeldLimitHoldSeconds) : limitHoldSeconds;
            if (notches > 0f && wasAtClosest && Time.unscaledTime - closestReachedTime >= requiredRestSeconds)
            {
                ZoomedInPastClosest?.Invoke();
            }
            else if (!wasAtClosest && targetRadius <= minRadius)
            {
                closestReachedTime = Time.unscaledTime;
            }
        }
    }
}
