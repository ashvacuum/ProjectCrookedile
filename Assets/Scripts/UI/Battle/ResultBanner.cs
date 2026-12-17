using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The win or loss word on a kit strip above the result screen. Once the screen has landed the strip is posted,
    /// slower and heavier than any panel, and the two outcomes feel opposite: a win slams down hard with a shake and a
    /// flash, a starburst and sparkles bursting behind it and its letters growing and fading in; a loss thuds down
    /// slowly, its letters dropping and fading in, and the strip droops as if a tape came loose. Look only;
    /// <see cref="PostBattleFlow"/> says what to show.
    /// </summary>
    public class ResultBanner : MonoBehaviour
    {
        [Serializable]
        private struct Outcome
        {
            [Tooltip("The strip that holds the word.")]
            public Sprite Strip;

            [Tooltip("The word's colour on that strip.")]
            public Color Ink;

            [Tooltip("Scale the strip slams down from.")]
            [Min(1f)]
            public float Slap;

            [Tooltip("Seconds the slam takes.")]
            [Min(0.01f)]
            public float SlamSeconds;

            [Tooltip("Screen shake when the strip hits, in pixels of a 1080-high screen.")]
            [Min(0f)]
            public float Shake;

            [Tooltip("Opacity the hit's white flash starts at. 0 = no flash.")]
            [Range(0f, 1f)]
            public float Flash;

            [Tooltip("Degrees the strip droops to after it hits. 0 = stays level.")]
            public float Droop;

            [Tooltip("TMPEffects show tags put before the word, for how each letter arrives (<+grow>, <+move>, <+fade>). Show tags play once and stop; leave out basic tags like <wave>, which loop.")]
            public string Tags;

            [Tooltip("Seconds between one letter appearing and the next.")]
            [Min(0f)]
            public float LetterDelay;
        }

        [Tooltip("The strip that holds the word.")]
        [SerializeField]
        private Image _strip;

        [Tooltip("The win or loss word.")]
        [SerializeField]
        private TMP_Text _word;

        [Tooltip("Optional: the TMPEffects animator on the word, which reads the outcome's tags.")]
        [SerializeField]
        private TMPEffects.Components.TMPAnimator _animator;

        [Tooltip("Optional: the TMPEffects writer on the word, which brings its letters in one at a time.")]
        [SerializeField]
        private TMPEffects.Components.TMPWriter _writer;

        [Tooltip("Shown behind the strip on a win only: the starburst and sparkles, popped in when the strip hits.")]
        [SerializeField]
        private RectTransform _celebration;

        [Tooltip("Optional: spun slowly while the celebration shows (the starburst).")]
        [SerializeField]
        private RectTransform _spinner;

        [Tooltip("Seconds the spinner takes for one turn.")]
        [SerializeField]
        [Min(0.1f)]
        private float _spinSeconds = 12f;

        [Tooltip("Seconds to wait before the slam, so the result screen has landed first.")]
        [SerializeField]
        [Min(0f)]
        private float _delay = 0.3f;

        [SerializeField]
        private Outcome _win = new Outcome
        {
            Ink = new Color(0.17f, 0.11f, 0.11f, 1f),
            Slap = 2.6f,
            SlamSeconds = 0.45f,
            Shake = 28f,
            Flash = 0.5f,
            Droop = 0f,
            Tags = "<+grow start=2.6 d=0.3><+fade d=0.3>",
            LetterDelay = 0.06f,
        };

        [SerializeField]
        private Outcome _loss = new Outcome
        {
            Ink = new Color(0.96f, 0.92f, 0.84f, 1f),
            Slap = 1.7f,
            SlamSeconds = 0.75f,
            Shake = 10f,
            Flash = 0f,
            Droop = -6f,
            Tags = "<+move start=0,90 d=0.6><+fade d=0.5>",
            LetterDelay = 0.14f,
        };

        private readonly UITransition _post = new UITransition { Rise = 0f, Sink = 0f, SlapEase = Ease.InQuad };

        /// <summary>Posts <paramref name="word"/> as a win or a loss.</summary>
        public void Play(string word, bool won)
        {
            var o = won ? _win : _loss;
            if (_strip != null && o.Strip != null)
                _strip.sprite = o.Strip;
            if (_word != null)
            {
                _word.color = o.Ink;
                _word.text = word;
            }
            _post.Slap = o.Slap;
            _post.Seconds = o.SlamSeconds;
            transform.DOKill();
            transform.localEulerAngles = Vector3.zero;
            gameObject.SetActive(false);
            if (_celebration != null)
                _celebration.gameObject.SetActive(false);

            DOTween
                .Sequence()
                .SetUpdate(true)
                .SetLink(transform.parent != null ? transform.parent.gameObject : gameObject)
                .AppendInterval(_delay)
                .AppendCallback(() =>
                {
                    _post.Show(gameObject);
                    // Only an enabled animator parses tags; a disabled one passes them through as plain text.
                    if (_animator != null && _animator.isActiveAndEnabled)
                        _animator.SetText(o.Tags + word);
                    if (_writer != null)
                    {
                        _writer.DefaultDelays.delay = o.LetterDelay;
                        _writer.RestartWriter();
                    }
                })
                .AppendInterval(o.SlamSeconds)
                .AppendCallback(() => Land(o, won));
        }

        private void Land(Outcome o, bool won)
        {
            if (o.Shake > 0f || o.Flash > 0f)
                ScreenImpact.Play(o.Shake, 0.5f, o.Flash);
            if (o.Droop != 0f)
                transform
                    .DOLocalRotate(new Vector3(0f, 0f, o.Droop), 0.9f)
                    .SetEase(Ease.OutBounce)
                    .SetUpdate(true)
                    .SetLink(gameObject);
            if (!won || _celebration == null)
                return;
            _celebration.gameObject.SetActive(true);
            _celebration.localScale = Vector3.zero;
            _celebration.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            if (_spinner != null)
                _spinner
                    .DOLocalRotate(new Vector3(0f, 0f, -360f), _spinSeconds, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1)
                    .SetUpdate(true)
                    .SetLink(gameObject);
        }
    }
}
