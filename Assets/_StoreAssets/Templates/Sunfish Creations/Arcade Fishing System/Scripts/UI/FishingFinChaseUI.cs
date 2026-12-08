using UnityEngine;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Displays the Fin Chase minigame: the moving fish, the catch zone and the catch progress meter.
    /// Fades in when a chase starts and fades out when it ends.
    /// </summary>
    [ShowForFishingMode(FishingMode.FinChase)]
    public class FishingFinChaseUI : MonoBehaviour
    {
        private const float HiddenAlpha = 0f;
        private const float VisibleAlpha = 1f;
        private const float DefaultFadeDuration = 0.3f;
        private static readonly Color DefaultZoneIdleColor = new Color(0.45f, 0.8f, 0.35f, 0.6f);
        private static readonly Color DefaultZoneCatchingColor = new Color(0.45f, 1f, 0.35f, 0.9f);

        [Header("References")]
        [Tooltip("Canvas group used to fade the window in and out. Resolved from this GameObject if empty.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("The fish picture that moves up and down the bar.")]
        [SerializeField] private RectTransform fishIcon;

        [Tooltip("The catch zone the player moves.")]
        [SerializeField] private RectTransform catchZone;

        [Tooltip("The meter next to the bar. It is hidden when Progress Display is Bobber Only.")]
        [SerializeField] private GameObject progressMeter;

        [Tooltip("The part of the meter that fills up. Its Image Type must be Filled, Vertical.")]
        [SerializeField] private Image progressFillBar;

        [Header("Fade")]
        [Tooltip("Seconds the window takes to appear and disappear.")]
        [Min(0f)]
        [SerializeField] private float fadeDuration = DefaultFadeDuration;

        [Header("Colors")]
        [Tooltip("Meter colors. The left color is for an empty meter, the right color for a full one.")]
        [SerializeField] private Gradient progressGradient = new Gradient();

        [Tooltip("Catch zone color when the fish is outside it.")]
        [SerializeField] private Color zoneIdleColor = DefaultZoneIdleColor;

        [Tooltip("Catch zone color when the fish is inside it.")]
        [SerializeField] private Color zoneCatchingColor = DefaultZoneCatchingColor;

        private Image catchZoneImage;
        private bool isDisplaying;
        private FishingFinChase finChase;
        private float targetAlpha = HiddenAlpha;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
            }

            if (catchZone != null)
            {
                catchZoneImage = catchZone.GetComponent<Image>();
            }
        }

        private void OnEnable()
        {
            FishingUICharacter.Changed += OnUICharacterChanged;

            BindFinChase();
            isDisplaying = false;
            targetAlpha = HiddenAlpha;
            SetAlpha(HiddenAlpha);
        }

        private void OnDisable()
        {
            FishingUICharacter.Changed -= OnUICharacterChanged;

            UnbindFinChase();
            isDisplaying = false;
            targetAlpha = HiddenAlpha;
        }

        private void OnUICharacterChanged(FishingUICharacter changed)
        {
            if (changed != FishingUICharacter.FindFor(this))
            {
                return;
            }

            UnbindFinChase();
            isDisplaying = false;
            targetAlpha = HiddenAlpha;
            SetAlpha(HiddenAlpha);
            BindFinChase();
        }

        private void BindFinChase()
        {
            finChase = FishingUICharacter.Find<FishingFinChase>(this);
            if (finChase != null)
            {
                finChase.ChaseStarted += OnChaseStarted;
                finChase.ChaseEnded += OnChaseEnded;
            }
        }

        private void UnbindFinChase()
        {
            if (finChase != null)
            {
                finChase.ChaseStarted -= OnChaseStarted;
                finChase.ChaseEnded -= OnChaseEnded;
                finChase = null;
            }
        }

        private void Update()
        {
            if (isDisplaying)
            {
                UpdateDisplay();
            }

            UpdateFade();
        }

        private void OnChaseStarted()
        {
            isDisplaying = true;
            if (progressMeter != null)
            {
                progressMeter.SetActive(finChase.ShowsUIProgress);
            }

            UpdateDisplay();
            targetAlpha = VisibleAlpha;
        }

        private void OnChaseEnded()
        {
            isDisplaying = false;
            targetAlpha = HiddenAlpha;
        }

        private void UpdateDisplay()
        {
            float fish = finChase.FishPosition;
            float zoneBottom = finChase.ZonePosition;
            float zoneTop = zoneBottom + finChase.ZoneSize;

            if (fishIcon != null)
            {
                fishIcon.anchorMin = new Vector2(fishIcon.anchorMin.x, fish);
                fishIcon.anchorMax = new Vector2(fishIcon.anchorMax.x, fish);
            }

            if (catchZone != null)
            {
                catchZone.anchorMin = new Vector2(catchZone.anchorMin.x, zoneBottom);
                catchZone.anchorMax = new Vector2(catchZone.anchorMax.x, zoneTop);
            }

            if (catchZoneImage != null)
            {
                catchZoneImage.color = finChase.IsFishInsideZone ? zoneCatchingColor : zoneIdleColor;
            }

            if (progressFillBar != null)
            {
                float fillAmount = Mathf.Clamp01(finChase.Progress);
                progressFillBar.fillAmount = fillAmount;
                progressFillBar.color = progressGradient.Evaluate(fillAmount);
            }
        }

        private void UpdateFade()
        {
            if (canvasGroup == null || Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            {
                return;
            }

            float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, step);
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = alpha;
            }
        }
    }
}
