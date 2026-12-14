using Crookedile.Data.Audio;
using Crookedile.Managers;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The defeat screen's Credibility hit, played like an Opinion drop: the bar holds at the old
    /// value, then the fill snaps down with a white flash and a shake, the lost chunk lingers as a
    /// ghost and drains, the number counts down, the loss pops beside it, and the meter's
    /// "Opinion lowered" cue (sound and spark) fires at the new edge.
    ///
    /// Fill and ghost are sized by their right anchor (a share of the track), so sliced bar
    /// sprites keep their caps. <see cref="Play"/> runs once per defeat; <see cref="Hide"/> on a win.
    /// </summary>
    public class CredibilityLossBar : MonoBehaviour
    {
        [Tooltip("The bar's track; fill and ghost are its children, anchored to its left edge.")]
        [SerializeField]
        private RectTransform _track;

        [SerializeField]
        private Image _fill;

        [Tooltip("The lost chunk: drawn behind the fill, holds the old value, then drains.")]
        [SerializeField]
        private Image _ghost;

        [Tooltip("\"Credibility 60 / 100\", counting down with the drain.")]
        [SerializeField]
        private TMP_Text _value;

        [Tooltip("\"−30\", popping in as the bar drops.")]
        [SerializeField]
        private TMP_Text _loss;

        [Tooltip("Line under the bar, e.g. that an elite loss costs more. Hidden when empty.")]
        [SerializeField]
        private TMP_Text _note;

        [Tooltip("Cue played at the bar's new edge: the same entry the Opinion Meter uses for a drop.")]
        [SerializeField]
        private BattleSoundMap _soundMap;

        [SerializeField]
        private BattleAudioTrigger _cue = BattleAudioTrigger.OpinionLowered;

        [SerializeField]
        private Color _fillColor = new Color(0.85f, 0.2f, 0.2f);

        [SerializeField]
        private Color _flashColor = Color.white;

        [SerializeField]
        private Color _ghostColor = new Color(1f, 0.85f, 0.3f);

        [Tooltip("Seconds the full bar shows before the hit lands.")]
        [SerializeField]
        private float _holdBeforeHit = 0.45f;

        [Tooltip("Seconds the lost chunk lingers before draining.")]
        [SerializeField]
        private float _ghostDelay = 0.35f;

        [Tooltip("Seconds the lost chunk takes to drain, and the number to count down.")]
        [SerializeField]
        private float _ghostDuration = 0.7f;

        [SerializeField]
        private float _shakeStrength = 18f;

        private Sequence _play;

        /// <summary>Animates Credibility falling from <paramref name="before"/> to <paramref name="after"/>.</summary>
        public void Play(int before, int after, int max, string note)
        {
            gameObject.SetActive(true);
            _play?.Kill(complete: false);
            max = Mathf.Max(1, max);
            float from = Mathf.Clamp01((float)before / max);
            float to = Mathf.Clamp01((float)after / max);

            SetShare(_fill.rectTransform, from);
            SetShare(_ghost.rectTransform, from);
            _fill.color = _fillColor;
            _ghost.color = _ghostColor;
            _value.text = $"Credibility {before} / {max}";
            _loss.text = $"−{before - after}";
            _loss.transform.localScale = Vector3.zero;
            _note.text = note ?? string.Empty;
            _note.gameObject.SetActive(!string.IsNullOrEmpty(note));

            int shown = before;
            var root = (RectTransform)transform;
            _play = DOTween.Sequence().SetLink(gameObject);
            _play.AppendInterval(_holdBeforeHit);
            _play.AppendCallback(() =>
            {
                // The hit: fill snaps down white, the bar shakes, the loss pops, the cue sparks at the new edge.
                SetShare(_fill.rectTransform, to);
                _fill.color = _flashColor;
                PlayCue(to);
            });
            _play.Append(_fill.DOColor(_fillColor, 0.3f));
            _play.Join(root.DOShakeAnchorPos(0.4f, _shakeStrength, vibrato: 20));
            _play.Join(_loss.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            _play.Join(_value.transform.DOPunchScale(Vector3.one * 0.25f, 0.3f));
            _play.Insert(
                _holdBeforeHit + _ghostDelay,
                DOTween
                    .To(() => _ghost.rectTransform.anchorMax.x, x => SetShare(_ghost.rectTransform, x), to, _ghostDuration)
                    .SetEase(Ease.InQuad)
            );
            _play.Insert(
                _holdBeforeHit,
                DOTween
                    .To(() => shown, v => { shown = v; _value.text = $"Credibility {v} / {max}"; }, after, _ghostDelay + _ghostDuration)
                    .SetEase(Ease.OutCubic)
            );
        }

        public void Hide()
        {
            _play?.Kill(complete: true);
            gameObject.SetActive(false);
        }

        private static void SetShare(RectTransform bar, float share) =>
            bar.anchorMax = new Vector2(share, bar.anchorMax.y);

        private void PlayCue(float share)
        {
            if (_soundMap == null || !_soundMap.TryGet(_cue, out var entry))
                return;
            entry.Sound?.Play();
            if (entry.Visual == null)
                return;
            var c = new Vector3[4];
            _track.GetWorldCorners(c);
            VFXManager.Instance?.PlayAtWorld(entry.Visual, Vector3.Lerp((c[0] + c[1]) * 0.5f, (c[3] + c[2]) * 0.5f, share));
        }
    }
}
