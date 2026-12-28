using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Announces the echo chamber across the screen: when the room becomes one, and at the start of every player turn it
    /// still is.
    /// </summary>
    public class EchoBannerUI : BattlePanel
    {
        [Tooltip("The big lettering. It moves like the audience's heckles.")]
        [SerializeField]
        private ComicShout _title;

        [Tooltip("What the lettering says.")]
        [SerializeField]
        private string _words = "ECHO CHAMBER!";

        [SerializeField]
        private Color _titleColor = new Color(1f, 0.85f, 0.3f);

        [Tooltip("Seconds it waits when the chamber forms, so the enemies' stance callouts clear first.")]
        [SerializeField]
        [Min(0f)]
        private float _formDelay = 0.8f;

        [Tooltip("The strip under the lettering with what the rule does.")]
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

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Hide());
            On<BattleEndedEvent>(_ => Hide());
            On<EchoChamberChangedEvent>(evt =>
            {
                if (evt.Active)
                    Announce(_formDelay);
                else
                    Hide();
            });
            On<TurnStartedEvent>(evt =>
            {
                if (evt.IsPlayerTurn && Battle != null && Battle.IsEchoChamber)
                    Announce(0f);
            });
        }

        private void Announce(float delay)
        {
            if (_title != null)
                _title.Shout(_words, _titleColor, Vector2.zero, delay);
            if (_rule == null || Battle == null)
                return;
            _ruleText?.SetText(
                $"Gains -{Battle.EchoChamberGainCut}%, and the crowd takes {Battle.HeckleDamage} when your turn ends"
            );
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

        private void Hide()
        {
            _title?.gameObject.SetActive(false);
            if (_rule == null)
                return;
            _rule.DOKill();
            _rule.gameObject.SetActive(false);
        }
    }
}
