using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A district levelling up: its Poll Rating moves by what the player did there today, then its reward bar fills to
    /// the reward just earned. Every reward the district gives stands along the bar, so the next one can be read before
    /// it is earned. The button goes on to the pick, and can be pressed before the bars settle. Reads the run; never
    /// changes it.
    /// </summary>
    public class CommunityRewardView : UIView
    {
        [SerializeField]
        private TMP_Text _title;

        [Tooltip("The line under the title: which reward this is.")]
        [SerializeField]
        private TMP_Text _note;

        [Tooltip("The Poll Ratings list, which builds the district's row.")]
        [SerializeField]
        private PollRatingView _polls;

        [Tooltip("Layout the district's Poll Rating row is added to.")]
        [SerializeField]
        private Transform _rating;

        [Tooltip("The filled part of the reward bar, stretched from the left of its trough.")]
        [SerializeField]
        private RectTransform _fill;

        [Tooltip("Spans the reward bar; the rewards are placed along it.")]
        [SerializeField]
        private RectTransform _stops;

        [SerializeField]
        private RewardStop _stopPrefab;

        [Tooltip("What the next reward here is and how to earn it.")]
        [SerializeField]
        private TMP_Text _next;

        [SerializeField]
        private Button _chooseButton;

        [Tooltip("The icon of a reward that is an ally.")]
        [SerializeField]
        private Sprite _allyIcon;

        [Tooltip("The icon of every other reward.")]
        [SerializeField]
        private Sprite _cardIcon;

        [Tooltip("Seconds before the Poll Rating moves, so the popup has landed.")]
        [SerializeField]
        [Min(0f)]
        private float _firstDelay = 0.4f;

        [Tooltip("Seconds from the Poll Rating starting to move to the reward bar starting to fill.")]
        [SerializeField]
        [Min(0f)]
        private float _barDelay = 0.7f;

        [Tooltip("Seconds the reward bar takes to fill.")]
        [SerializeField]
        [Min(0f)]
        private float _fillSeconds = 0.7f;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private Action _onChoose;

        public override bool EscapeClosable => false;

        public override GameObject DefaultSelection => _chooseButton.gameObject;

        private void Awake()
        {
            _chooseButton.onClick.AddListener(CloseAsPopup);
            gameObject.SetActive(false);
        }

        /// <param name="number">Which of the district's rewards was earned, from 1.</param>
        /// <param name="onChoose">Runs once the player goes on to the pick.</param>
        public void Open(RunState state, DistrictData district, int number, Action onChoose)
        {
            _onChoose = onChoose;
            foreach (var spawned in _spawned)
                Destroy(spawned);
            _spawned.Clear();
            if (!IsOnStack)
                PushAsPopup();

            var rewards = OutreachConfig.Current.CommunityRewards;
            _title.text = district.DisplayName;
            _note.text = $"Community reward {number} of {rewards.Count} earned";
            _next.text =
                number < rewards.Count && rewards[number] is { } next
                    ? $"Next here: {next.GetPlayerText()}. {HowToEarn}"
                    : "That's every reward this community gives.";

            var row = _polls.AddRow(state, district, state.Day, _rating, null);
            _spawned.Add(row.gameObject);
            row.Play(_firstDelay);

            RewardStop earned = null;
            for (int i = 0; i < rewards.Count; i++)
            {
                var stop = Instantiate(_stopPrefab, _stops);
                _spawned.Add(stop.gameObject);
                var rect = (RectTransform)stop.transform;
                rect.anchorMin = rect.anchorMax = new Vector2((i + 1f) / rewards.Count, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                stop.Show(
                    rewards[i] is OfferAlliesOutcome or OfferKeyAlliesOutcome ? _allyIcon : _cardIcon,
                    rewards[i]?.GetPlayerText(),
                    earned: i + 1 < number
                );
                if (i + 1 == number)
                    earned = stop;
            }

            Fill((number - 1f) / rewards.Count);
            DOVirtual
                .Float((number - 1f) / rewards.Count, (float)number / rewards.Count, _fillSeconds, Fill)
                .SetDelay(_firstDelay + _barDelay)
                .SetEase(Ease.InOutCubic)
                .SetUpdate(true)
                .SetLink(row.gameObject) // gone with this reward's row, so a reopened view never has two fills running
                .OnComplete(() => earned?.Earn());
        }

        private static string HowToEarn =>
            OutreachConfig.Current.DebateWinsInvest
                ? "Win a debate or do community work here on another day."
                : "Do community work here on another day.";

        private void Fill(float amount) => _fill.anchorMax = new Vector2(amount, 1f);

        public override void OnPushed() => EventSystem.current?.SetSelectedGameObject(_chooseButton.gameObject);

        public override void OnPopped()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            var choose = _onChoose;
            _onChoose = null;
            choose?.Invoke();
        }
    }
}
