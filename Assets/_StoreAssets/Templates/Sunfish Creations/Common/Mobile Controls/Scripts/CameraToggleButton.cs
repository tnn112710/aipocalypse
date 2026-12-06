using UnityEngine;
using UnityEngine.EventSystems;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// On-screen button that switches between the third-person and first-person cameras each time it is tapped.
    /// </summary>
    public class CameraToggleButton : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("Controller that switches the camera. Found in the scene automatically when empty.")]
        [SerializeField] private CameraModeController cameraModeController;

        /// <summary>Switches to the camera mode that is not currently active.</summary>
        public void ToggleCameraMode()
        {
            if (cameraModeController == null)
            {
                cameraModeController = FindFirstObjectByType<CameraModeController>();
            }

            if (cameraModeController == null)
            {
                return;
            }

            CameraMode nextMode = cameraModeController.CurrentMode == CameraMode.FirstPerson ? CameraMode.ThirdPerson : CameraMode.FirstPerson;
            cameraModeController.SetMode(nextMode);
        }

        /// <summary>Toggles the camera when the button is tapped.</summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            ToggleCameraMode();
        }
    }
}
