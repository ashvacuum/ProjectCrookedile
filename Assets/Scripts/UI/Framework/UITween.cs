using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// The read-out transitions every panel shares: count a number to its new value, slide a fill, punch a
    /// changed label. Each call kills the previous tween on the same target, so rapid changes never stack.
    /// </summary>
    public static class UITween
    {
        /// <summary>Counts <paramref name="text"/> from <paramref name="from"/>, shown until <paramref name="delay"/> is over, to <paramref name="to"/>.</summary>
        public static void Count(
            TMP_Text text,
            int from,
            int to,
            float duration,
            Func<int, string> format,
            float delay = 0f
        )
        {
            if (text == null)
                return;
            DOTween.Kill(text);
            if (from == to || duration <= 0f)
            {
                text.text = format(to);
                return;
            }
            int shown = from;
            if (delay > 0f)
                text.text = format(from);
            DOTween
                .To(
                    () => shown,
                    v =>
                    {
                        shown = v;
                        text.text = format(v);
                    },
                    to,
                    duration
                )
                .SetDelay(delay)
                .SetEase(Ease.OutQuad)
                .SetTarget(text)
                .SetLink(text.gameObject);
        }

        /// <summary>Slides a filled Image's amount to <paramref name="target"/>.</summary>
        public static void Fill(Image image, float target, float duration)
        {
            if (image == null)
                return;
            DOTween.Kill(image);
            if (duration <= 0f)
            {
                image.fillAmount = target;
                return;
            }
            DOTween
                .To(() => image.fillAmount, v => image.fillAmount = v, target, duration)
                .SetEase(Ease.OutQuad)
                .SetTarget(image)
                .SetLink(image.gameObject);
        }

        /// <summary>
        /// Slides a left-anchored bar's right edge to <paramref name="share"/> of its parent (anchorMax.x), so a
        /// 9-sliced sprite keeps its rounded end at any length.
        /// </summary>
        public static void Width(RectTransform bar, float share, float duration, float delay = 0f)
        {
            if (bar == null)
                return;
            DOTween.Kill(bar);
            share = Mathf.Clamp01(share);
            if (duration <= 0f)
            {
                bar.anchorMax = new Vector2(share, bar.anchorMax.y);
                return;
            }
            DOTween
                .To(
                    () => bar.anchorMax.x,
                    x => bar.anchorMax = new Vector2(x, bar.anchorMax.y),
                    share,
                    duration
                )
                .SetDelay(delay)
                .SetEase(Ease.OutQuad)
                .SetTarget(bar)
                .SetLink(bar.gameObject);
        }

        /// <summary>Scales a newly shown element up from nothing, optionally after a delay.</summary>
        public static Tween PopIn(Component target, float delay = 0f, float duration = 0.25f)
        {
            if (target == null)
                return null;
            var t = target.transform;
            t.DOKill(true); // a pop still running finishes first, so its rest size is what we read
            var rest = t.localScale;
            t.localScale = Vector3.zero;
            return t.DOScale(rest, duration).SetDelay(delay).SetEase(Ease.OutBack).SetLink(t.gameObject);
        }

        /// <summary>A quick scale punch to say "this changed".</summary>
        public static void Punch(Component target, float amount = 0.2f, float duration = 0.3f)
        {
            if (target == null)
                return;
            var t = target.transform;
            t.DOKill(true); // back to rest before punching around it (badges rest at 0.8, not 1)
            t.DOPunchScale(t.localScale * amount, duration, 6, 0.5f).SetLink(t.gameObject);
        }
    }
}
