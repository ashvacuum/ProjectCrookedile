using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// A comic speech bubble: <see cref="Say"/> fades it in with a line, holds it, then fades it
    /// out. An empty line hides it. Look only; the caller decides when there is something to say.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SpeechBubble : MonoBehaviour
    {
        [Tooltip("The bubble's text.")]
        [SerializeField]
        private TMP_Text _text;

        [Tooltip("Seconds the bubble stays up before fading out.")]
        [SerializeField]
        [Min(0f)]
        private float _holdSeconds = 3f;

        [Tooltip("Seconds to fade in, and again to fade out.")]
        [SerializeField]
        [Min(0f)]
        private float _fadeSeconds = 0.2f;

        [Tooltip("Scale the bubble grows from as it appears. Not 0: text meshed at zero scale draws solid quads.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _startScale = 0.8f;

        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        /// <summary>Shows <paramref name="line"/> after <paramref name="delay"/> seconds; empty hides the bubble.</summary>
        public void Say(string line, float delay = 0f)
        {
            if (_group == null)
                Awake();
            transform.DOKill();
            _group.DOKill();
            if (string.IsNullOrWhiteSpace(line) || _text == null)
            {
                _group.DOFade(0f, _fadeSeconds).SetLink(gameObject);
                return;
            }

            _text.SetText(line);
            transform.localScale = Vector3.one * _startScale;
            _group.alpha = 0f;
            DOTween
                .Sequence()
                .SetTarget(_group)
                .SetLink(gameObject)
                .AppendInterval(delay)
                .Append(_group.DOFade(1f, _fadeSeconds))
                .Join(transform.DOScale(1f, _fadeSeconds * 1.5f).SetEase(Ease.OutBack))
                .AppendInterval(_holdSeconds)
                .Append(_group.DOFade(0f, _fadeSeconds));
        }
    }
}
