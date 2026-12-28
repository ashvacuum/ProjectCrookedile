using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Big comic lettering across the battle, with a strip under it saying what it means. A subclass decides when to
    /// announce and what. Look only.
    /// </summary>
    public abstract class BattleBannerUI : BattlePanel
    {
        [Tooltip("The big lettering. It moves like the audience's heckles.")]
        [SerializeField]
        private ComicShout _title;

        [Tooltip("The strip under the lettering with what it means.")]
        [SerializeField]
        private CanvasGroup _rule;

        [SerializeField]
        private TMP_Text _ruleText;

        [Tooltip("Seconds the strip stays before it fades.")]
        [SerializeField]
        [Min(0f)]
        private float _ruleHold = 1.7f;

        [Tooltip("Seconds the strip takes to fade.")]
        [SerializeField]
        [Min(0f)]
        private float _ruleFade = 0.4f;

        private void Awake() => Hide();

        protected void Announce(string words, Color colour, string rule, float delay)
        {
            if (_title != null)
                _title.Shout(words, colour, Vector2.zero, delay);
            if (_rule == null)
                return;
            _ruleText?.SetText(rule);
            _rule.DOKill();
            _rule.gameObject.SetActive(true);
            _rule.alpha = 0f;
            DOTween
                .Sequence()
                .SetTarget(_rule)
                .SetLink(gameObject)
                .InsertCallback(delay, () => _rule.alpha = 1f)
                .Insert(delay + _ruleHold, _rule.DOFade(0f, _ruleFade))
                .OnComplete(() => _rule.gameObject.SetActive(false));
        }

        protected void Hide()
        {
            _title?.gameObject.SetActive(false);
            if (_rule == null)
                return;
            _rule.DOKill();
            _rule.gameObject.SetActive(false);
        }
    }
}
