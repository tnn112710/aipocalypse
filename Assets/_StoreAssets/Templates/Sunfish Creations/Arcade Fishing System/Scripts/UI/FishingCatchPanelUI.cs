using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// "You caught a fish" panel. Fades in shortly after a fish is presented in the hand,
    /// shows its name, weight, icon and rarity, and fades out when the presentation ends.
    /// </summary>
    public class FishingCatchPanelUI : MonoBehaviour
    {
        private const float HiddenAlpha = 0f;
        private const float VisibleAlpha = 1f;
        private const string WeightFormat = "{0:F1}kg";

        [Header("References")]
        [Tooltip("Canvas group controlling the visibility of the panel. Resolved from this object if empty.")]
        [SerializeField] private CanvasGroup panelGroup;

        [Tooltip("Text showing the caught fish's name.")]
        [SerializeField] private Text fishNameText;

        [Tooltip("Text showing the caught fish's weight.")]
        [SerializeField] private Text fishWeightText;

        [Tooltip("Image showing the fish's icon.")]
        [SerializeField] private Image fishIcon;

        [Tooltip("Text showing the caught fish's rarity tier.")]
        [SerializeField] private Text fishRarityText;

        [Header("Rarity Colors")]
        [Tooltip("Rarity text color for Common fish.")]
        [SerializeField] private Color commonColor = new Color(0.19f, 0.19f, 0.19f, 1f);

        [Tooltip("Rarity text color for Uncommon fish.")]
        [SerializeField] private Color uncommonColor = new Color(0f, 0.745f, 0f, 1f);

        [Tooltip("Rarity text color for Rare fish.")]
        [SerializeField] private Color rareColor = new Color(0.4f, 0.5f, 1f, 1f);

        [Header("Panel Settings")]
        [Tooltip("Seconds to wait before the panel opens after the fish is presented.")]
        [Min(0f)]
        [SerializeField] private float openDelay = 0.5f;

        [Tooltip("Seconds the fade-in takes.")]
        [Min(0f)]
        [SerializeField] private float openDuration = 0.76f;

        [Tooltip("Seconds the fade-out takes.")]
        [Min(0f)]
        [SerializeField] private float closeDuration = 0.47f;

        private Coroutine panelRoutine;
        private FishingSession session;

        /// <summary>True while the panel is visible or fading in.</summary>
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (panelGroup == null)
            {
                panelGroup = GetComponent<CanvasGroup>();
            }

            SetHidden();
        }

        private void OnEnable()
        {
            FishingUICharacter.Changed += OnUICharacterChanged;

            BindSession();
        }

        private void OnDisable()
        {
            FishingUICharacter.Changed -= OnUICharacterChanged;

            UnbindSession();
            StopPanelRoutine();
            SetHidden();
        }

        private void OnUICharacterChanged(FishingUICharacter changed)
        {
            if (changed != FishingUICharacter.FindFor(this))
            {
                return;
            }

            UnbindSession();
            StopPanelRoutine();
            SetHidden();
            BindSession();
        }

        private void BindSession()
        {
            session = FishingUICharacter.Find<FishingSession>(this);
            if (session != null)
            {
                session.FishPresented += OnFishPresented;
                session.FishPresentationEnded += OnFishPresentationEnded;
            }
        }

        private void UnbindSession()
        {
            if (session != null)
            {
                session.FishPresented -= OnFishPresented;
                session.FishPresentationEnded -= OnFishPresentationEnded;
                session = null;
            }
        }

        private void OnFishPresented(CaughtFish fish)
        {
            if (fish == null || fish.Data == null)
            {
                return;
            }

            UpdateDisplay(fish.Data, fish.WeightKg);
            StopPanelRoutine();
            IsOpen = true;
            panelRoutine = StartCoroutine(OpenRoutine());
        }

        private void OnFishPresentationEnded()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            StopPanelRoutine();
            panelRoutine = StartCoroutine(FadeRoutine(HiddenAlpha, closeDuration));
        }

        private void UpdateDisplay(FishData data, float weightKg)
        {
            if (fishNameText != null)
            {
                fishNameText.text = data.fishName;
            }

            if (fishWeightText != null)
            {
                fishWeightText.text = string.Format(WeightFormat, weightKg);
            }

            if (fishIcon != null)
            {
                bool hasIcon = data.icon != null;
                if (hasIcon)
                {
                    fishIcon.sprite = data.icon;
                }

                fishIcon.gameObject.SetActive(hasIcon);
            }

            if (fishRarityText != null)
            {
                fishRarityText.text = data.rarity.ToString();
                fishRarityText.color = GetRarityColor(data.rarity);
            }
        }

        private Color GetRarityColor(FishRarity rarity)
        {
            switch (rarity)
            {
                case FishRarity.Uncommon: return uncommonColor;
                case FishRarity.Rare: return rareColor;
                default: return commonColor;
            }
        }

        private IEnumerator OpenRoutine()
        {
            yield return new WaitForSeconds(openDelay);
            yield return FadeRoutine(VisibleAlpha, openDuration);
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration)
        {
            if (panelGroup == null)
            {
                yield break;
            }

            bool fadingIn = targetAlpha > panelGroup.alpha;
            if (fadingIn)
            {
                panelGroup.blocksRaycasts = true;
            }

            float startAlpha = panelGroup.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                panelGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            panelGroup.alpha = targetAlpha;
            panelGroup.interactable = fadingIn;
            panelGroup.blocksRaycasts = fadingIn;
            panelRoutine = null;
        }

        private void StopPanelRoutine()
        {
            if (panelRoutine != null)
            {
                StopCoroutine(panelRoutine);
                panelRoutine = null;
            }
        }

        private void SetHidden()
        {
            IsOpen = false;
            if (panelGroup != null)
            {
                panelGroup.alpha = HiddenAlpha;
                panelGroup.interactable = false;
                panelGroup.blocksRaycasts = false;
            }
        }
    }
}
