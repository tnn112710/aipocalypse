using UnityEngine;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Locks and hides the mouse cursor in the Game view while enabled. Drop it on any object in the scene.
    /// </summary>
    public class CursorLockController : MonoBehaviour
    {
        [Tooltip("When true, the mouse cursor is locked to the center of the Game view and hidden.")]
        [SerializeField] private bool lockCursor = true;

        [Tooltip("When true, pressing Escape temporarily releases the cursor and clicking in the Game view locks it again.")]
        [SerializeField] private bool allowEscapeToRelease = true;

        private static int releaseRequestCount;

        private bool wasReleasedByRequest;

        /// <summary>True while at least one system has asked for the cursor to be free, for example a menu with buttons.</summary>
        public static bool IsReleaseRequested => releaseRequestCount > 0;

        /// <summary>
        /// Frees and shows the cursor until a matching <see cref="CancelReleaseRequest"/>. Requests stack, so
        /// several systems can ask at once. Clicking in the Game view does not lock the cursor while a request is open.
        /// </summary>
        public static void RequestRelease()
        {
            releaseRequestCount++;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Withdraws one <see cref="RequestRelease"/>. The cursor locks again once no request is left.</summary>
        public static void CancelReleaseRequest()
        {
            releaseRequestCount = Mathf.Max(0, releaseRequestCount - 1);
        }

        // Play mode can be entered without a domain reload, which would keep requests from the previous run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetReleaseRequests()
        {
            releaseRequestCount = 0;
        }

        /// <summary>Whether the cursor should be locked to the Game view.</summary>
        public bool LockCursor
        {
            get => lockCursor;
            set
            {
                lockCursor = value;
                ApplyCursorState();
            }
        }

        private void OnEnable()
        {
            ApplyCursorState();
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                ApplyCursorState();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && !IsReleaseRequested)
            {
                ApplyCursorState();
            }
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (IsReleaseRequested)
            {
                wasReleasedByRequest = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            if (wasReleasedByRequest)
            {
                wasReleasedByRequest = false;
                ApplyCursorState();
            }

            if (!allowEscapeToRelease || !lockCursor)
            {
                return;
            }

            bool escapePressed = UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escapePressed)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            bool clicked = UnityEngine.InputSystem.Mouse.current != null
                && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
            if (clicked && Cursor.lockState != CursorLockMode.Locked)
            {
                ApplyCursorState();
            }
        }

        private void ApplyCursorState()
        {
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
