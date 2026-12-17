using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// Animated floating text instance used by <see cref="Managers.FloatingTextManager"/>.
    /// Jumps like a damage number in an old MMO: it swells as it leaps up, as if coming at the screen, then shrinks as
    /// it arcs over and drops back into the distance, drifting to one side and fading. Then invokes
    /// <see cref="OnComplete"/> so the manager can return it to the pool.
    ///
    /// Setup: attach to a prefab that has a <see cref="TMP_Text"/> child and a
    /// <see cref="RectTransform"/>. No external animation libraries required.
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _text;

        [Tooltip("Total time (seconds) the text is visible before fully fading out.")]
        [SerializeField]
        private float _duration = 1.2f;

        [Tooltip("Pixels the text leaps above where it spawned, at the top of its arc.")]
        [SerializeField]
        private float _risePixels = 60f;

        [Tooltip("Pixels it ends above where it spawned, after arcing back down. Under the rise, so it falls back.")]
        [SerializeField]
        private float _endPixels = 20f;

        [Tooltip("Pixels it drifts sideways over its arc, to a random side.")]
        [SerializeField]
        private float _driftPixels = 45f;

        [Tooltip("Scale at the top of the swell, early in the leap.")]
        [SerializeField]
        [Min(0.1f)]
        private float _peakScale = 1.6f;

        [Tooltip("Share of the duration at which the swell peaks (0-1).")]
        [SerializeField]
        [Range(0.05f, 0.9f)]
        private float _peakAt = 0.22f;

        [Tooltip("Scale at the end, small as it sinks into the distance.")]
        [SerializeField]
        [Min(0.05f)]
        private float _endScale = 0.55f;

        [Tooltip("Fraction of _duration spent fading out (0–1). E.g. 0.4 = last 40% fades out).")]
        [SerializeField]
        private float _fadeFraction = 0.4f;

        /// <summary>Assigned by FloatingTextManager. Invoked when the animation ends so
        /// the instance is returned to pool.</summary>
        internal System.Action OnComplete;

        private RectTransform _rt;
        private Material _plain;
        private Material _glowing;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            // Popups are short labels: one line, however narrow the prefab's rect is.
            if (_text != null)
            {
                _text.textWrappingMode = TextWrappingModes.NoWrap;
                _text.overflowMode = TextOverflowModes.Overflow;
            }
        }

        // A soft halo of the glow colour behind the letters (the font's underlay, opened wide and blurred), on a copy
        // of the font material made once per popup; no glow puts the shared material back.
        private void Glow(Color? glow)
        {
            if (_plain == null)
                _plain = _text.fontSharedMaterial;
            if (!glow.HasValue)
            {
                _text.fontSharedMaterial = _plain;
                return;
            }
            if (_glowing == null)
            {
                _glowing = new Material(_plain) { name = _plain.name + " (Glow)" };
                _glowing.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                _glowing.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                _glowing.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                _glowing.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.9f);
                _glowing.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 1f);
            }
            _glowing.SetColor(ShaderUtilities.ID_UnderlayColor, glow.Value);
            _text.fontSharedMaterial = _glowing;
        }

        private void OnDestroy()
        {
            if (_glowing != null)
                Destroy(_glowing);
        }

        /// <summary>
        /// Sets the text and color then begins the float-up + fade-out animation.
        /// Stops any running animation first so re-activation is safe.
        /// </summary>
        public void Animate(string text, Color color, Color? glow = null)
        {
            if (_text != null)
            {
                _text.text = text;
                _text.color = color;
                Glow(glow);
            }

            DOTween.Kill(gameObject);

            Vector2 startPos = _rt.anchoredPosition;
            Color startColor = _text != null ? _text.color : Color.white;
            Color fadeColor = new Color(startColor.r, startColor.g, startColor.b, 0f);
            float fadeStart = _duration * (1f - _fadeFraction);
            float fadeDuration = _duration - fadeStart;

            float side = Random.value < 0.5f ? -1f : 1f;
            DOTween
                .Sequence()
                .SetTarget(gameObject)
                .SetLink(gameObject)
                .Append(
                    DOTween
                        .To(t => Arc(startPos, side, t), 0f, 1f, _duration)
                        .SetEase(Ease.Linear)
                )
                .Insert(
                    fadeStart,
                    DOTween.To(() => _text.color, x => _text.color = x, fadeColor, fadeDuration)
                )
                .OnComplete(Finish);
        }

        // One point of the arc at t (0-1): a parabola up to the rise and back down to the end height, the sideways drift
        // easing out, and the scale swelling to its peak then shrinking away.
        private void Arc(Vector2 start, float side, float t)
        {
            float height = _risePixels * 4f * t * (1f - t) + _endPixels * t * t;
            float drift = _driftPixels * side * (1f - (1f - t) * (1f - t));
            _rt.anchoredPosition = start + new Vector2(drift, height);
            float scale =
                t < _peakAt
                    ? Mathf.Lerp(1f, _peakScale, Mathf.Sin(t / _peakAt * Mathf.PI * 0.5f))
                    : Mathf.Lerp(_peakScale, _endScale, (t - _peakAt) / (1f - _peakAt));
            _rt.localScale = Vector3.one * scale;
        }

        private void Finish()
        {
            var callback = OnComplete;
            OnComplete = null;
            gameObject.SetActive(false);
            callback?.Invoke();
        }

        private void OnDisable()
        {
            DOTween.Kill(gameObject);
            OnComplete = null;
        }
    }
}
