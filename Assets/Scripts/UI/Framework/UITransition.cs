using System;
using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// How a panel comes and goes, like a visual novel's text box: on <see cref="Show"/> it fades in while drifting up
    /// into place, on <see cref="Hide"/> it fades out while sinking a little, then switches off. It stops taking clicks
    /// the moment it starts to leave. Runs on unscaled time. Showing a panel that is already up changes nothing, so a
    /// panel refreshed in place doesn't replay its entrance. One instance per panel root: it remembers the root's
    /// resting position.
    /// </summary>
    [Serializable]
    public class UITransition
    {
        [Tooltip("Seconds the panel takes to come in, and again to go. 0 = it just appears and disappears.")]
        [Min(0f)]
        public float Seconds = 0.22f;

        [Tooltip("Canvas units the panel drifts up into place as it comes in.")]
        public float Rise = 24f;

        [Tooltip("Canvas units the panel sinks as it goes.")]
        public float Sink = 10f;

        private Vector2 _rest;
        private bool _hasRest;
        private bool _leaving;

        public void Show(GameObject root)
        {
            if (root == null)
                return;
            var rect = root.transform as RectTransform;
            var group = Group(root);
            if (root.activeSelf && !_leaving)
            {
                group.alpha = 1f;
                group.blocksRaycasts = true;
                return;
            }
            Stop(group, rect);
            root.SetActive(true);
            _leaving = false;
            group.blocksRaycasts = true;
            if (Seconds <= 0f)
            {
                group.alpha = 1f;
                return;
            }
            group.alpha = 0f;
            group.DOFade(1f, Seconds).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(group).SetLink(root);
            if (rect == null)
                return;
            rect.anchoredPosition = _rest + Vector2.down * Rise;
            rect.DOAnchorPos(_rest, Seconds).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(root);
        }

        public void Hide(GameObject root)
        {
            if (root == null)
                return;
            var rect = root.transform as RectTransform;
            var group = Group(root);
            if (!root.activeInHierarchy || Seconds <= 0f)
            {
                Stop(group, rect);
                _leaving = false;
                root.SetActive(false);
                return;
            }
            if (_leaving)
                return;
            Stop(group, rect);
            _leaving = true;
            group.blocksRaycasts = false;
            group.DOFade(0f, Seconds).SetEase(Ease.InCubic).SetUpdate(true).SetTarget(group).SetLink(root)
                .OnComplete(() =>
                {
                    _leaving = false;
                    root.SetActive(false);
                    if (rect == null)
                        return;
                    rect.DOKill();
                    rect.anchoredPosition = _rest;
                });
            if (rect != null)
                rect.DOAnchorPos(_rest + Vector2.down * Sink, Seconds).SetEase(Ease.InCubic).SetUpdate(true).SetLink(root);
        }

        // Ends any running transition with the panel back at rest, learning where rest is the first time.
        private void Stop(CanvasGroup group, RectTransform rect)
        {
            DOTween.Kill(group);
            if (rect == null)
                return;
            rect.DOKill();
            if (!_hasRest)
            {
                _rest = rect.anchoredPosition;
                _hasRest = true;
            }
            rect.anchoredPosition = _rest;
        }

        private static CanvasGroup Group(GameObject root) =>
            root.TryGetComponent(out CanvasGroup g) ? g : root.AddComponent<CanvasGroup>();
    }
}
