using UnityEngine;
using UnityEngine.UI;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Shows the remaining strike window of a biting fish as a draining, color-graded bar.
    /// Fades in when the window opens and fades out when it closes.
    /// </summary>
    public class FishingStrikeBarUI : MonoBehaviour
    {
        private const float HiddenAlpha = 0f;
        private const float VisibleAlpha = 1f;

        [Tooltip("Filled image whose fill amount shows the remaining strike time.")]
        [SerializeField] private Image fillImage;

        [Tooltip("Canvas group used to fade the bar in and out.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("Fill color over the window. Left (0) is full time, right (1) is no time left.")]
        [SerializeField] private Gradient colorGradient = new Gradient();

        [Tooltip("Seconds taken to fade the bar in or out.")]
        [Min(0f)]
        [SerializeField] private float fadeDuration = 0.2f;

        private FishableArea activeArea;
        private float targetAlpha = HiddenAlpha;
        private FishingSession session;

        private void OnEnable()
        {
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Vertical;
                fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
            }

            FishingUICharacter.Changed += OnUICharacterChanged;

            BindSession();
            SetAlpha(HiddenAlpha);
        }

        private void OnDisable()
        {
            FishingUICharacter.Changed -= OnUICharacterChanged;

            UnbindSession();
            activeArea = null;
            targetAlpha = HiddenAlpha;
        }

        private void OnUICharacterChanged(FishingUICharacter changed)
        {
            if (changed != FishingUICharacter.FindFor(this))
            {
                return;
            }

            UnbindSession();
            activeArea = null;
            targetAlpha = HiddenAlpha;
            SetAlpha(HiddenAlpha);
            BindSession();
        }

        private void BindSession()
        {
            session = FishingUICharacter.Find<FishingSession>(this);
            if (session != null)
            {
                session.StrikeWindowOpened += OnStrikeWindowOpened;
                session.StrikeWindowClosed += OnStrikeWindowClosed;
            }
        }

        private void UnbindSession()
        {
            if (session != null)
            {
                session.StrikeWindowOpened -= OnStrikeWindowOpened;
                session.StrikeWindowClosed -= OnStrikeWindowClosed;
                session = null;
            }
        }

        private void Update()
        {
            UpdateFill();
            UpdateFade();
        }

        private void OnStrikeWindowOpened(FishableArea area)
        {
            // Fin Chase pauses the strike timer and shows its own catch meter instead.
            if (ArcadeFishingGlobalSettings.CurrentFishingMode == FishingMode.FinChase)
            {
                return;
            }

            activeArea = area;
            targetAlpha = VisibleAlpha;
        }

        private void OnStrikeWindowClosed()
        {
            activeArea = null;
            targetAlpha = HiddenAlpha;
        }

        private void UpdateFill()
        {
            if (activeArea == null || fillImage == null || activeArea.BiteWindowTotal <= 0f)
            {
                return;
            }

            float fill = Mathf.Clamp01(activeArea.BiteWindowRemaining / activeArea.BiteWindowTotal);
            fillImage.fillAmount = fill;
            fillImage.color = colorGradient.Evaluate(1f - fill);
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
