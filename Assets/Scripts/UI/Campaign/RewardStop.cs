using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>One reward along a district's reward bar: its icon on a medallion, and what it gives under it.</summary>
    public class RewardStop : MonoBehaviour
    {
        [SerializeField]
        private Image _medallion;

        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _label;

        [Tooltip("Shown behind a reward as it is earned.")]
        [SerializeField]
        private Image _burst;

        [Tooltip("The medallion of a reward that has been earned.")]
        [SerializeField]
        private Sprite _earnedMedallion;

        [Tooltip("The medallion of a reward still ahead.")]
        [SerializeField]
        private Sprite _aheadMedallion;

        [Tooltip("The icon and text of a reward still ahead.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _aheadAlpha = 0.6f;

        [Tooltip("Seconds the pop takes when the reward is earned.")]
        [SerializeField]
        [Min(0f)]
        private float _popSeconds = 0.45f;

        public void Show(Sprite icon, string label, bool earned)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _label.text = label;
            _burst.gameObject.SetActive(false);
            SetEarned(earned);
        }

        /// <summary>The bar has reached this reward: it lights up and pops.</summary>
        public void Earn()
        {
            SetEarned(true);
            _burst.gameObject.SetActive(true);
            _burst.transform.localScale = Vector3.zero;
            _burst.transform.DOScale(1f, _popSeconds).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            _medallion.transform.DOPunchScale(Vector3.one * 0.35f, _popSeconds, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
        }

        private void SetEarned(bool earned)
        {
            _medallion.sprite = earned ? _earnedMedallion : _aheadMedallion;
            _icon.color = WithAlpha(_icon.color, earned ? 1f : _aheadAlpha);
            _label.alpha = earned ? 1f : _aheadAlpha;
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
