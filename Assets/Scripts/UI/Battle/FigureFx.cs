using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>What the player's and the enemies' figures share: overlays that ride on them, the dissolve, the breath.</summary>
    public static class FigureFx
    {
        /// <summary>An invisible image over a figure, on the same rect, that takes no clicks.</summary>
        public static Image Overlay(Image figure, string name, Material material = null)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform;
            rect.SetParent(figure.rectTransform, false);
            rect.pivot = figure.rectTransform.pivot; // preserveAspect sits the sprite on the pivot
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            var overlay = rect.GetComponent<Image>();
            overlay.preserveAspect = figure.preserveAspect;
            overlay.raycastTarget = false;
            overlay.color = Color.clear;
            overlay.material = material;
            return overlay;
        }

        /// <summary>Shows <paramref name="sprite"/> on an overlay and fades it out.</summary>
        public static Tween FadeOut(Image overlay, Sprite sprite, Color color, float seconds)
        {
            overlay.DOKill();
            overlay.sprite = sprite;
            overlay.color = color;
            return overlay.DOFade(0f, seconds).SetEase(Ease.InOutSine).SetLink(overlay.gameObject);
        }

        /// <summary>The scale of a figure breathing at rest, from 1 up to 1 + amount. Phase is in breaths.</summary>
        public static float Breath(float amount, float seconds, float phase = 0f) =>
            1f + amount * 0.5f * (1f - Mathf.Cos((Time.time / seconds + phase) * 2f * Mathf.PI));
    }
}
