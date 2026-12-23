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

        private static readonly Color OutlineColor = new Color(0.949f, 0.694f, 0.204f, 1f);
        private static Material _silhouette;

        /// <summary>
        /// Lights or hides the gold outline behind a figure, like the one the enemy prefab carries, making it on first
        /// use. Call every frame while lit: the outline sits behind the picture, so it can't be its child and copies
        /// the picture's pose and movement instead.
        /// </summary>
        public static void ShowOutline(ref Image outline, Image figure, bool lit)
        {
            lit &= figure != null && figure.enabled && figure.sprite != null;
            if (outline != null)
                outline.enabled = lit;
            if (!lit)
                return;
            var from = figure.rectTransform;
            if (outline == null)
            {
                if (_silhouette == null)
                    _silhouette = new Material(Shader.Find("GUI/Text Shader")); // flat vertex colour in the sprite's shape
                var made = new GameObject("Read Outline", typeof(RectTransform), typeof(Image), typeof(Outline));
                made.transform.SetParent(from.parent, false);
                made.transform.SetSiblingIndex(from.GetSiblingIndex());
                outline = made.GetComponent<Image>();
                outline.raycastTarget = false;
                outline.color = OutlineColor;
                outline.material = _silhouette;
                outline.preserveAspect = figure.preserveAspect;
                var effect = made.GetComponent<Outline>();
                effect.effectColor = OutlineColor;
                effect.effectDistance = new Vector2(4f, -4f);
                effect.useGraphicAlpha = false;
            }
            var to = outline.rectTransform;
            outline.sprite = figure.sprite;
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = from.sizeDelta;
            to.anchoredPosition = from.anchoredPosition;
            to.localScale = from.localScale;
        }

        /// <summary>The scale of a figure breathing at rest, from 1 up to 1 + amount. Phase is in breaths.</summary>
        public static float Breath(float amount, float seconds, float phase = 0f) =>
            1f + amount * 0.5f * (1f - Mathf.Cos((Time.time / seconds + phase) * 2f * Mathf.PI));
    }
}
