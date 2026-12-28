using System;
using Crookedile.Data.Campaign;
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

        public void ShowPoll(int rating)
        {
            if (_shownPoll == rating)
                return;
            _shownPoll = rating;
            _poll.Show(rating);
        }
    }
}
