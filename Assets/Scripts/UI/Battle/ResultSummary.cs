using Crookedile.Utilities;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The result screen's centred row of what the battle left you with: HP (Credibility), coins and cards, each an
    /// icon and a number. A loss counts HP down from where it was, with the cost beside it. An item that doesn't apply
    /// (no run, no coins, no card) hides and the row closes up around the rest. Look only.
    /// </summary>
    public class ResultSummary : MonoBehaviour
    {
        [Tooltip("The HP item, hidden outside a campaign run.")]
        [SerializeField]
        private GameObject _hp;

        [SerializeField]
        private TMP_Text _hpValue;

        [Tooltip("The HP cost beside the number on a loss, e.g. \"−30\". Hidden when HP didn't change.")]
        [SerializeField]
        private TMP_Text _hpChange;

        [Tooltip("The coins item, hidden when there are none.")]
        [SerializeField]
        private GameObject _coins;

        [SerializeField]
        private TMP_Text _coinsValue;

        [Tooltip("The card item, hidden when there's no card on offer.")]
        [SerializeField]
        private GameObject _cards;

        [SerializeField]
        private TMP_Text _cardsValue;

        [Tooltip("Seconds before a lost HP starts counting down, so the result lands first.")]
        [SerializeField]
        [Min(0f)]
        private float _countDelay = 0.9f;

        [Tooltip("Seconds HP takes to count down to its new value.")]
        [SerializeField]
        [Min(0f)]
        private float _countSeconds = 0.8f;

        /// <param name="hpBefore">HP when the battle began; null hides HP (no run).</param>
        /// <param name="hpAfter">HP now.</param>
        /// <param name="coins">Coins on offer; 0 hides the item.</param>
        /// <param name="cards">Cards on offer; 0 hides the item.</param>
        public void Show(int? hpBefore, int hpAfter, int coins, int cards)
        {
            gameObject.SetActive(true);
            SetHp(hpBefore, hpAfter);
            if (_coins != null)
                _coins.SetActive(coins > 0);
            if (_coinsValue != null)
                _coinsValue.SetText(NumberText.Pesos(coins));
            if (_cards != null)
                _cards.SetActive(cards > 0);
            if (_cardsValue != null)
                _cardsValue.SetText($"+{cards}");
        }

        private void SetHp(int? before, int after)
        {
            if (_hp != null)
                _hp.SetActive(before.HasValue);
            if (!before.HasValue || _hpValue == null)
                return;
            int lost = before.Value - after;
            if (_hpChange != null)
            {
                _hpChange.gameObject.SetActive(lost != 0);
                _hpChange.SetText(lost > 0 ? $"−{lost}" : $"+{-lost}");
                _hpChange.alpha = 0f;
            }
            _hpValue.DOKill();
            _hpValue.SetText(before.Value.ToString());
            if (lost == 0)
                return;
            int shown = before.Value;
            DOTween
                .To(() => shown, v => { shown = v; _hpValue.SetText(v.ToString()); }, after, _countSeconds)
                .SetDelay(_countDelay)
                .SetEase(Ease.OutCubic)
                .SetTarget(_hpValue)
                .SetUpdate(true)
                .SetLink(gameObject);
            if (_hpChange != null)
                _hpChange.DOFade(1f, 0.2f).SetDelay(_countDelay).SetUpdate(true).SetLink(gameObject);
        }
    }
}
