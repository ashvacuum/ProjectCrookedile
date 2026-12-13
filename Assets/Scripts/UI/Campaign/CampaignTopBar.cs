using Crookedile.Data;
using Crookedile.Data.Campaign;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign Top Bar's read-outs: Day out of the campaign's length, the Credibility bar (the run's health),
    /// Funds, Deck and the Hours Left dial, all from <see cref="RunState.Current"/>. The clock is its own panel,
    /// <see cref="CampaignClockUI"/>. Shows nothing while no run exists.
    /// </summary>
    public class CampaignTopBar : UIPanel
    {
        [Tooltip("The campaign's pool (the same one CampaignFlow plays); its day count follows the slash after Day.")]
        [SerializeField]
        private EncounterPoolData _pool;

        [Tooltip("Hidden while no run exists.")]
        [SerializeField]
        private GameObject _content;

        [SerializeField]
        private TMP_Text _day;

        [Tooltip("Horizontally filled Image: Credibility out of its cap.")]
        [SerializeField]
        private Image _credibilityFill;

        [Tooltip("\"90 / 100\" on the Credibility bar.")]
        [SerializeField]
        private TMP_Text _credibility;

        [SerializeField]
        private TMP_Text _funds;

        [SerializeField]
        private TMP_Text _deck;

        [SerializeField]
        private TMP_Text _hoursLeft;

        [Tooltip("Radial-filled Image: the share of today's hours still left.")]
        [SerializeField]
        private Image _hoursDial;

        private void OnEnable()
        {
            RefreshOn<RunCredibilityChangedEvent>();
            RefreshOn<RunFundsChangedEvent>();
            RefreshOn<RunHoursChangedEvent>();
            RefreshOn<RunDeckChangedEvent>();
            RefreshOn<DayStartedEvent>();
            // The run is made or loaded in CampaignFlow.Start, which publishes nothing.
            QueueRefresh();
        }

        protected override void Refresh()
        {
            var state = RunState.Current;
            if (_content != null)
                _content.SetActive(state != null);
            if (state == null)
                return;

            string days = _pool != null ? $"<size=60%> / {_pool.Days}</size>" : string.Empty;
            _day.text = $"{state.Day}{days}";

            int max = state.MaxCredibility;
            _credibility.text = max > 0 ? $"{state.Credibility} / {max}" : state.Credibility.ToString();
            _credibilityFill.fillAmount = max > 0 ? Mathf.Clamp01((float)state.Credibility / max) : 1f;

            _funds.text = $"₱ {state.Funds}";
            _deck.text = state.Deck.Count.ToString();

            int hours = state.MinutesRemaining / CampaignTravelData.MINUTES_PER_HOUR;
            int minutes = state.MinutesRemaining % CampaignTravelData.MINUTES_PER_HOUR;
            _hoursLeft.text = minutes == 0 ? $"{hours}h" : $"{hours}h<size=60%>{minutes:00}</size>";
            int budget = state.MaxHours * CampaignTravelData.MINUTES_PER_HOUR;
            _hoursDial.fillAmount = budget > 0 ? (float)state.MinutesRemaining / budget : 0f;
        }
    }
}
