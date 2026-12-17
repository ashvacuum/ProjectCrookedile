using System;
using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// How a panel comes and goes, like a visual novel's text box: on <see cref="Show"/> it fades in while drifting up
    /// into place, on <see cref="Hide"/> it fades out while sinking a little, then switches off. It stops taking clicks
    /// the moment it starts to leave. Runs on unscaled time. Showing a panel that is already up changes nothing, so a
    /// panel refreshed in place doesn't replay its entrance. A panel can instead be posted: it slaps down from a bigger
    /// scale to its own, then its tape strips pop on one after another, as if taped to a board. One instance per panel
    /// root: it remembers the root's resting place, and the tapes'.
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

        [Tooltip("Posted entrance: the scale the panel slaps down from to its own. 1 = no slap; use 0 Rise with it.")]
        [Min(1f)]
        public float Slap = 1f;

        [Tooltip("How the slap moves: OutQuad settles softly, InQuad speeds up into the board for a heavy hit.")]
        public Ease SlapEase = Ease.OutQuad;

        [Tooltip("Tape strips that pop on, in order, once the panel lands. Empty = no tape beat.")]
        public RectTransform[] Tapes = new RectTransform[0];

        [Tooltip("Seconds between one tape popping on and the next.")]
        [Min(0f)]
        public float TapeStagger = 0.08f;

        [Tooltip("Scale a tape pops on from, settling to its own.")]
        [Min(1f)]
        public float TapePop = 1.6f;

        private Vector2 _rest;
        private Vector3 _restScale = Vector3.one;
        private Vector3[] _tapeScales;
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
            group.DOFade(1f, Seconds * (Slap > 1f ? 0.5f : 1f)).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(group).SetLink(root);
            if (rect == null)
                return;
            rect.anchoredPosition = _rest + Vector2.down * Rise;
            rect.DOAnchorPos(_rest, Seconds).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(root);
            if (Slap > 1f)
            {
                rect.localScale = _restScale * Slap;
                rect.DOScale(_restScale, Seconds).SetEase(SlapEase).SetUpdate(true).SetLink(root);
            }
            for (int i = 0; i < Tapes.Length; i++)
            {
                var tape = Tapes[i];
                if (tape == null)
                    continue;
                var rest = _tapeScales[i];
                // Hidden until the panel lands, then each strip pops on big and settles.
                tape.localScale = Vector3.zero;
                DOTween
                    .Sequence()
                    .SetTarget(tape)
                    .SetUpdate(true)
                    .SetLink(root)
                    .AppendInterval(Seconds + i * TapeStagger)
                    .AppendCallback(() => tape.localScale = rest * TapePop)
                    .Append(tape.DOScale(rest, Seconds * 0.6f).SetEase(Ease.OutBack));
            }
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
                _restScale = rect.localScale;
                _tapeScales = new Vector3[Tapes.Length];
                for (int i = 0; i < Tapes.Length; i++)
                    _tapeScales[i] = Tapes[i] != null ? Tapes[i].localScale : Vector3.one;
                _hasRest = true;
            }
            rect.anchoredPosition = _rest;
            rect.localScale = _restScale;
            for (int i = 0; i < Tapes.Length; i++)
            {
                if (Tapes[i] == null)
                    continue;
                Tapes[i].DOKill();
                Tapes[i].localScale = _tapeScales[i];
            }
        }

        private static CanvasGroup Group(GameObject root) =>
            root.TryGetComponent(out CanvasGroup g) ? g : root.AddComponent<CanvasGroup>();
    }
}
