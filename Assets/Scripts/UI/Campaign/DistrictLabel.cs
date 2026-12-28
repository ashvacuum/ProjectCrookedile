using System;
using Crookedile.Data.Campaign;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>A district's label on the campaign map: its icon and name, with its Poll Rating as a bar below.</summary>
    public class DistrictLabel : MonoBehaviour
    {
        [SerializeField]
        private Image _plate;

        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _name;

        [SerializeField]
        private PollBar _poll;

        [SerializeField]
        private Button _button;

        [Tooltip("Seconds the bar takes to move when the rating changes.")]
        [SerializeField]
        [Min(0f)]
        private float _moveSeconds = 0.6f;

        [Tooltip("Seconds the part just won or lost stays marked after that.")]
        [SerializeField]
        [Min(0f)]
        private float _markSeconds = 1.2f;

        private Sequence _move;
        private Color _plateColour;
        private int? _shownPoll;

        /// <summary>A district without voters (HQ) has no bar and can't be pressed.</summary>
        public void Bind(DistrictData district, bool hasVoters, Action pressed)
        {
            name = district.DisplayName;
            _name.text = district.DisplayName;
            _icon.sprite = district.Icon;
            _icon.gameObject.SetActive(district.Icon != null);
            _poll.gameObject.SetActive(hasVoters);
            _button.enabled = hasVoters;
            _button.onClick.AddListener(() => pressed());
            _plateColour = _plate.color;
        }

        /// <summary>Tints the plate, or gives it back its own colour with null.</summary>
        public void Tint(Color? colour) => _plate.color = colour ?? _plateColour;

        /// <summary>Shows the rating. A change from the one shown before moves the bar there, marked for a moment.</summary>
        public void ShowPoll(int rating)
        {
            if (_shownPoll == rating)
                return;
            int? before = _shownPoll;
            _shownPoll = rating;
            _move?.Kill();
            if (before == null)
            {
                _poll.Show(rating);
                return;
            }
            int from = before.Value;
            _move = DOTween
                .Sequence()
                .SetUpdate(true)
                .SetLink(gameObject)
                .Append(DOVirtual.Float(from, rating, _moveSeconds, now => _poll.Show(from, now)).SetEase(Ease.OutCubic))
                .AppendInterval(_markSeconds)
                .AppendCallback(() => _poll.Show(rating));
        }
    }
}
