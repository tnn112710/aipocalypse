using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunfishCreations.Controller.Mobile
{
    /// <summary>
    /// Root of the touch controls. Shows them on mobile (or when forced for testing), keeps them inside the device safe area,
    /// hides them while gameplay input is blocked, and stops finger drags from also rotating the camera through the
    /// pointer delta bindings while the on-screen sticks are active.
    /// </summary>
    public class MobileControlsController : MonoBehaviour
    {
        private static readonly string[] SuppressedPathPrefixes = { "<Pointer>/delta", "<Touchscreen>/primaryTouch/tap", "<Mouse>/leftButton" };
        private const string DisabledBindingPath = "";
        private const float VisibleAlpha = 1f;
        private const float HiddenAlpha = 0f;

        [Tooltip("Container with every touch control. Activated only while the controls should be shown.")]
        [SerializeField] private RectTransform controlsRoot;

        [Tooltip("Fades the controls out and makes them untouchable while gameplay input is blocked.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("Actions whose pointer, touch tap and mouse click bindings are disabled while the controls are shown, so finger drags do not rotate the camera and taps do not trigger the main action. Assign Player/Look and Player/MainAction.")]
        [SerializeField] private InputActionReference[] actionsToSuppress;

        [Tooltip("Also suppress the pointer delta bindings used by every Cinemachine Input Axis Controller found in the scene.")]
        [SerializeField] private bool suppressCinemachineLookPointerBindings = true;

        [Tooltip("Show the controls on any platform, for testing in the Editor. They are always shown on mobile platforms.")]
        [SerializeField] private bool forceShow;

        private struct SuppressedBinding
        {
            public InputAction Action;
            public int BindingIndex;
        }

        private readonly List<SuppressedBinding> suppressedBindings = new List<SuppressedBinding>();
        private Rect appliedSafeArea;

        private static bool areOwnControlsShown;
        private static int otherControlsCount;

        /// <summary>True while any touch controls are shown. Other systems use it to hide keyboard and gamepad prompts.</summary>
        public static bool AreControlsActive => areOwnControlsShown || otherControlsCount > 0;

        // Play mode can be entered without a domain reload, which would keep the flags from the previous run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetControlsActive()
        {
            areOwnControlsShown = false;
            otherControlsCount = 0;
        }

        /// <summary>
        /// Reports touch controls that are not this component (for example another controller's), so
        /// <see cref="AreControlsActive"/> is true and prompts switch to their touch versions. Call
        /// <see cref="RemoveOtherControls"/> once for every call when those controls hide.
        /// </summary>
        public static void AddOtherControls()
        {
            otherControlsCount++;
        }

        /// <summary>Withdraws one <see cref="AddOtherControls"/>.</summary>
        public static void RemoveOtherControls()
        {
            otherControlsCount = Mathf.Max(0, otherControlsCount - 1);
        }

        /// <summary>True when the controls are currently shown.</summary>
        public bool IsShown => controlsRoot != null && controlsRoot.gameObject.activeSelf;

        private void OnEnable()
        {
            bool shouldShow = forceShow || Application.isMobilePlatform;
            controlsRoot.gameObject.SetActive(shouldShow);
            areOwnControlsShown = shouldShow;

            if (shouldShow)
            {
                ApplySafeArea();
                SuppressPointerBindings();
            }
        }

        private void OnDisable()
        {
            RestorePointerBindings();
            areOwnControlsShown = false;
        }

        private void Update()
        {
            if (!IsShown)
            {
                return;
            }

            bool blocked = ThirdPersonInputReader.IsBlocked;
            canvasGroup.alpha = blocked ? HiddenAlpha : VisibleAlpha;
            canvasGroup.blocksRaycasts = !blocked;

            if (appliedSafeArea != Screen.safeArea)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            appliedSafeArea = Screen.safeArea;
            Vector2 anchorMin = appliedSafeArea.position;
            Vector2 anchorMax = appliedSafeArea.position + appliedSafeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            controlsRoot.anchorMin = anchorMin;
            controlsRoot.anchorMax = anchorMax;
            controlsRoot.offsetMin = Vector2.zero;
            controlsRoot.offsetMax = Vector2.zero;
        }

        // Binding overrides live on the shared actions asset, which survives play mode when Domain Reload is off,
        // so every override made here is undone in RestorePointerBindings.
        private void SuppressPointerBindings()
        {
            var actions = new HashSet<InputAction>();

            if (actionsToSuppress != null)
            {
                foreach (InputActionReference reference in actionsToSuppress)
                {
                    if (reference != null && reference.action != null)
                    {
                        actions.Add(reference.action);
                    }
                }
            }

            if (suppressCinemachineLookPointerBindings)
            {
                CollectCinemachineActions(actions);
            }

            foreach (InputAction action in actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (!IsSuppressedPath(action.bindings[i].effectivePath))
                    {
                        continue;
                    }

                    action.ApplyBindingOverride(i, DisabledBindingPath);
                    suppressedBindings.Add(new SuppressedBinding { Action = action, BindingIndex = i });
                }
            }
        }

        private static bool IsSuppressedPath(string bindingPath)
        {
            foreach (string prefix in SuppressedPathPrefixes)
            {
                if (bindingPath.StartsWith(prefix))
                {
                    return true;
                }
            }

            return false;
        }

        private static void CollectCinemachineActions(HashSet<InputAction> actions)
        {
            foreach (CinemachineInputAxisController axisController in FindObjectsByType<CinemachineInputAxisController>(FindObjectsSortMode.None))
            {
                foreach (var controller in axisController.Controllers)
                {
                    InputActionReference reference = controller.Input != null ? controller.Input.InputAction : null;
                    if (reference != null && reference.action != null)
                    {
                        actions.Add(reference.action);
                    }
                }
            }
        }

        private void RestorePointerBindings()
        {
            foreach (SuppressedBinding suppressed in suppressedBindings)
            {
                suppressed.Action.RemoveBindingOverride(suppressed.BindingIndex);
            }

            suppressedBindings.Clear();
        }
    }
}
