using System;
using System.Collections.Generic;
using Crookedile.Data.Campaign;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A district in the Poll Ratings list: its icon, name and bar. <see cref="Play"/> brings in the reasons one at a
    /// time, each moving the bar by its amount. The whole row is a button.
    /// </summary>
    public class PollRow : MonoBehaviour
    {
        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _name;

        [SerializeField]
        private PollBar _bar;

        [Tooltip("Layout the reason icons are added to.")]
        [SerializeField]
        private Transform _reasons;

        [SerializeField]
        private PollReasonIcon _reasonPrefab;

        [SerializeField]
        private Button _button;

        [Tooltip("Seconds each reason takes to pop in and move the bar.")]
        [SerializeField]
        [Min(0f)]
        private float _reasonSeconds = 0.4f;

        private readonly List<(Transform Icon, int Amount)> _steps = new List<(Transform, int)>();
        private int _before;

        /// <summary>
        /// Shows the district as it stood at <paramref name="before"/>, ahead of any reason. With no
        /// <paramref name="pressed"/> the row is only read, under a heading that already names the district.
        /// </summary>
        public void Show(DistrictData district, int before, Action pressed)
        {
            _button.enabled = _button.targetGraphic.enabled = pressed != null;
            if (pressed != null)
                _button.onClick.AddListener(() => pressed());
            name = district.DisplayName;
            _name.text = pressed != null ? district.DisplayName : "Poll Rating";
            _icon.sprite = district.Icon;
            _icon.enabled = district.Icon != null;
            _before = before;
            _bar.Show(before);
        }

        /// <summary>Adds a reason for <see cref="Play"/> to bring in, after those added before it.</summary>
        public void AddReason(Sprite icon, int amount)
        {
            var reason = Instantiate(_reasonPrefab, _reasons);
            reason.ShowChange(icon, amount);
            reason.transform.localScale = Vector3.zero;
            _steps.Add((reason.transform, amount));
        }

        public void Play(float delay)
        {
            var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject).AppendInterval(delay);
            int rating = _before;
            foreach (var (icon, amount) in _steps)
            {
                int from = rating;
                rating += amount;
                sequence.Append(icon.DOScale(1f, _reasonSeconds).SetEase(Ease.OutBack));
                sequence.Join(
                    DOVirtual.Float(from, rating, _reasonSeconds, now => _bar.Show(_before, now)).SetEase(Ease.OutCubic)
                );
            }
        }
    }
}
