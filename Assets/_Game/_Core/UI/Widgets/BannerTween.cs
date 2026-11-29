using DG.Tweening;
using UnityEngine;

namespace MB13.Aipocalypse.Core.UI
{
    // The HUD's announcement move (raid banner, breach alert): fades in while the text settles from `punchScale` to 1 over
    // `settle` seconds, holds, fades out. Kill the returned sequence before showing again.
    public static class BannerTween
    {
        public static Sequence Show(CanvasGroup group, Transform text, float fadeIn, float settle, float hold, float fadeOut,
            float punchScale)
        {
            group.alpha = 0f;
            text.localScale = Vector3.one * punchScale;
            return DOTween.Sequence()
                .Append(group.DOFade(1f, fadeIn))
                .Join(text.DOScale(1f, settle).SetEase(Ease.OutBack))
                .AppendInterval(hold)
                .Append(group.DOFade(0f, fadeOut))
                .SetLink(group.gameObject);
        }
    }
}
