using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Multi-step fishing tutorial. A parent CanvasGroup fades the whole UI and each step panel has its own
    /// CanvasGroup for the crossfade between steps. Each fishing mode has its own sequence of panels, and panels
    /// that are the same in several modes are listed in each sequence. Time is frozen while the tutorial is open.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FishingTutorialUI : MonoBehaviour
    {
        private const float DefaultFadeDuration = 0.5f;
        private const float FrozenTimeScale = 0f;
        private const float VisibleAlpha = 1f;
        private const float HiddenAlpha = 0f;
        private const int DefaultSortingOrder = 100;

        [Header("Timing")]
        [Tooltip("Seconds the whole tutorial takes to fade in.")]
        [Min(0f)]
        [SerializeField] private float fadeInDuration = DefaultFadeDuration;

        [Tooltip("Seconds the whole tutorial takes to fade out, and the crossfade between steps.")]
        [Min(0f)]
        [SerializeField] private float fadeOutDuration = DefaultFadeDuration;

        [Tooltip("Sorting order applied to the root canvas so the tutorial draws above the other canvases.")]
        [SerializeField] private int sortingOrder = DefaultSortingOrder;

        [Header("UI References")]
        [Tooltip("Panel sequence of each fishing mode. Modes without a sequence show no tutorial.")]
        [SerializeField] private TutorialSequence[] sequences;

        [Tooltip("Buttons that close the tutorial, one on the last step of each sequence.")]
        [SerializeField] private Button[] finishButtons;

        private CanvasGroup canvasGroup;
        private CanvasGroup[] activePanels;
        private int currentPanelIndex;
        private Coroutine fadeRoutine;
        private float previousTimeScale = 1f;
        private bool isFrozen;
        private FishingCharacterBridge blockedBridge;
        private FishingCharacterBridge requestingBridge;

        /// <summary>True from <see cref="Show"/> until the tutorial has finished fading out.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Returns true when the given fishing mode has a tutorial sequence with at least one panel.</summary>
        public bool HasTutorial(FishingMode mode)
        {
            return FindPanels(mode) != null;
        }

        /// <summary>
        /// Returns true when the given fishing mode has a tutorial and it should be shown now under the global
        /// Display Tutorial setting (Always, Every Session, Player Prefs or Never).
        /// </summary>
        public bool IsDue(FishingMode mode)
        {
            return HasTutorial(mode) && FishingTutorialHistory.IsDue(mode);
        }

        /// <summary>Raised once the tutorial has faded out and the game is running again.</summary>
        public event Action Dismissed;

        private void Awake()
        {
            // Fast play mode entry can keep these from a previous run.
            IsOpen = false;
            isFrozen = false;
            blockedBridge = null;
            activePanels = null;
            canvasGroup = GetComponent<CanvasGroup>();
            if (!HasAnySequence())
            {
                Debug.LogError($"{nameof(FishingTutorialUI)}: No tutorial sequence has panels assigned.", this);
                enabled = false;
                return;
            }

            SetGroupState(canvasGroup, HiddenAlpha, false);
            HideAllPanels();

            // Draw above the other scene canvases, which share sorting order 0 and would otherwise cover the tutorial.
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas != null)
            {
                rootCanvas = rootCanvas.rootCanvas;
                rootCanvas.overrideSorting = true;
                rootCanvas.sortingOrder = sortingOrder;
            }

            SetFinishListeners(true);
        }

        private void OnDestroy()
        {
            SetFinishListeners(false);
        }

        private void OnDisable()
        {
            Unfreeze();
        }

        /// <summary>
        /// Fades in the first step of the given fishing mode's tutorial and freezes the game.
        /// Does nothing if the tutorial is already open or the mode has no sequence.
        /// </summary>
        public void Show(FishingMode mode)
        {
            Show(mode, null);
        }

        /// <summary>
        /// Fades in the first step of the given fishing mode's tutorial and freezes the game, blocking the gameplay input
        /// of the character that opened it. Does nothing if the tutorial is already open or the mode has no sequence.
        /// </summary>
        /// <param name="mode">Fishing mode whose tutorial is shown.</param>
        /// <param name="requester">Character that opened the tutorial. Null uses the Fishing UI Character, or the first character in the scene.</param>
        public void Show(FishingMode mode, FishingCharacterBridge requester)
        {
            if (IsOpen)
            {
                return;
            }

            requestingBridge = requester;

            // The tutorial may have been left disabled in the scene to keep it out of the way while editing.
            // Activating it runs Awake, which hides the UI before the fade starts.
            ActivateHierarchy();
            if (!enabled)
            {
                return;
            }

            CanvasGroup[] panels = FindPanels(mode);
            if (panels == null)
            {
                return;
            }

            activePanels = panels;
            IsOpen = true;
            FishingTutorialHistory.MarkShown(mode);
            ApplyStepCount();
            Freeze();
            RestartFade(FadeInRoutine());
        }

        /// <summary>Fades the tutorial out, unfreezes the game and raises <see cref="Dismissed"/>.</summary>
        public void Hide()
        {
            if (!IsOpen)
            {
                return;
            }

            RestartFade(FadeOutRoutine());
        }

        /// <summary>Goes to the next step. Wired to the Next buttons.</summary>
        public void NextButton()
        {
            if (activePanels != null && currentPanelIndex < activePanels.Length - 1)
            {
                StartCoroutine(CycleToPanel(currentPanelIndex + 1));
            }
        }

        /// <summary>Goes to the previous step. Wired to the Previous buttons.</summary>
        public void PreviousButton()
        {
            if (activePanels != null && currentPanelIndex > 0)
            {
                StartCoroutine(CycleToPanel(currentPanelIndex - 1));
            }
        }

        private CanvasGroup[] FindPanels(FishingMode mode)
        {
            if (sequences == null)
            {
                return null;
            }

            foreach (TutorialSequence sequence in sequences)
            {
                if (sequence.Mode == mode && sequence.Panels != null && sequence.Panels.Length > 0)
                {
                    return sequence.Panels;
                }
            }

            return null;
        }

        private bool HasAnySequence()
        {
            if (sequences == null)
            {
                return false;
            }

            foreach (TutorialSequence sequence in sequences)
            {
                if (sequence.Panels != null && sequence.Panels.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void HideAllPanels()
        {
            foreach (TutorialSequence sequence in sequences)
            {
                if (sequence.Panels == null)
                {
                    continue;
                }

                foreach (CanvasGroup panel in sequence.Panels)
                {
                    SetGroupState(panel, HiddenAlpha, false);
                }
            }
        }

        // Hides the step markers past the end of the active sequence, so shared panels show the right number of steps.
        private void ApplyStepCount()
        {
            foreach (CanvasGroup panel in activePanels)
            {
                if (panel == null)
                {
                    continue;
                }

                FishingTutorialStepIndicator indicator = panel.GetComponentInChildren<FishingTutorialStepIndicator>(true);
                if (indicator != null)
                {
                    indicator.SetStepCount(activePanels.Length);
                }
            }
        }

        private void SetFinishListeners(bool listen)
        {
            if (finishButtons == null)
            {
                return;
            }

            foreach (Button button in finishButtons)
            {
                if (button == null)
                {
                    continue;
                }

                if (listen)
                {
                    button.onClick.AddListener(Hide);
                }
                else
                {
                    button.onClick.RemoveListener(Hide);
                }
            }
        }

        private void ActivateHierarchy()
        {
            for (Transform current = transform; current != null; current = current.parent)
            {
                if (!current.gameObject.activeSelf)
                {
                    current.gameObject.SetActive(true);
                }
            }
        }

        private void RestartFade(IEnumerator routine)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
            }

            fadeRoutine = StartCoroutine(routine);
        }

        private void Freeze()
        {
            if (isFrozen)
            {
                return;
            }

            isFrozen = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = FrozenTimeScale;

            // The UI shares keys and the mouse button with gameplay: without this, confirming a button also jumps or uses the item.
            blockedBridge = requestingBridge != null ? requestingBridge : FishingUICharacter.Find<FishingCharacterBridge>(this);
            if (blockedBridge != null)
            {
                blockedBridge.SetGameplayInputBlocked(true);
            }
        }

        private void Unfreeze()
        {
            if (!isFrozen)
            {
                return;
            }

            isFrozen = false;
            Time.timeScale = previousTimeScale;
            if (blockedBridge != null)
            {
                blockedBridge.SetGameplayInputBlocked(false);
                blockedBridge = null;
            }
        }

        private IEnumerator FadeInRoutine()
        {
            currentPanelIndex = 0;
            HideAllPanels();
            SetGroupState(activePanels[0], VisibleAlpha, true);

            yield return FadeGroup(canvasGroup, canvasGroup.alpha, VisibleAlpha, fadeInDuration);
            SetGroupState(canvasGroup, VisibleAlpha, true);
            FocusPanelButton(activePanels[currentPanelIndex]);
            fadeRoutine = null;
        }

        private IEnumerator FadeOutRoutine()
        {
            canvasGroup.interactable = false;
            yield return FadeGroup(canvasGroup, canvasGroup.alpha, HiddenAlpha, fadeOutDuration);
            SetGroupState(canvasGroup, HiddenAlpha, false);
            HideAllPanels();
            activePanels = null;

            Unfreeze();
            IsOpen = false;
            fadeRoutine = null;
            Dismissed?.Invoke();
        }

        private IEnumerator CycleToPanel(int targetIndex)
        {
            CanvasGroup currentPanel = activePanels[currentPanelIndex];
            CanvasGroup targetPanel = activePanels[targetIndex];
            if (currentPanel == null || targetPanel == null)
            {
                yield break;
            }

            // The target is interactable early, but its alpha is 0 so it is invisible until the crossfade ends.
            SetGroupState(targetPanel, HiddenAlpha, true);
            currentPanel.interactable = false;

            float duration = Mathf.Max(fadeOutDuration, fadeInDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                currentPanel.alpha = Mathf.Lerp(VisibleAlpha, HiddenAlpha, progress);
                targetPanel.alpha = Mathf.Lerp(HiddenAlpha, VisibleAlpha, progress);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            currentPanelIndex = targetIndex;
            SetGroupState(currentPanel, HiddenAlpha, false);
            targetPanel.alpha = VisibleAlpha;
            FocusPanelButton(targetPanel);
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            group.alpha = to;
        }

        private static void SetGroupState(CanvasGroup group, float alpha, bool interactive)
        {
            if (group == null)
            {
                return;
            }

            group.alpha = alpha;
            group.interactable = interactive;
            group.blocksRaycasts = interactive;
        }

        // Selects the panel's button so keyboard and gamepad can confirm without the mouse. A finish button wins on the last step.
        private void FocusPanelButton(CanvasGroup panel)
        {
            if (panel == null || EventSystem.current == null)
            {
                return;
            }

            Button button = FindFinishButtonIn(panel) ?? panel.GetComponentInChildren<Button>();
            if (button != null)
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            }
        }

        private Button FindFinishButtonIn(CanvasGroup panel)
        {
            if (finishButtons == null)
            {
                return null;
            }

            foreach (Button button in finishButtons)
            {
                if (button != null && button.transform.IsChildOf(panel.transform))
                {
                    return button;
                }
            }

            return null;
        }

        /// <summary>Ordered tutorial panels shown for one fishing mode.</summary>
        [Serializable]
        private struct TutorialSequence
        {
            [Tooltip("Fishing mode this sequence explains.")]
            [SerializeField] private FishingMode mode;

            [Tooltip("Step panels in display order. Each one needs its own CanvasGroup. Panels can be shared with other sequences.")]
            [SerializeField] private CanvasGroup[] panels;

            public FishingMode Mode => mode;

            public CanvasGroup[] Panels => panels;
        }
    }
}
