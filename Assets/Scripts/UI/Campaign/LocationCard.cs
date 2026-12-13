using System;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The selected location's card at the bottom of the map: picture, Battle or Event tag, district, first-visit
    /// and traffic notes, name, blurb, then Travel (+ Wait) + Activity = Total, when the player arrives and is done,
    /// and Go. A location that can't be entered now keeps Go off and says why. Reads the run's visit plan, so the
    /// numbers follow the clock; <see cref="GoPressed"/> goes to <see cref="CampaignFlow"/>, which enters.
    /// </summary>
    public class LocationCard : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [Tooltip("Optional picture on the left; hidden when the location has none.")]
        [SerializeField]
        private Image _picture;

        [Tooltip("Kind tag background, coloured Battle or Event.")]
        [SerializeField]
        private Image _kindTag;

        [SerializeField]
        private TMP_Text _kind;

        [SerializeField]
        private TMP_Text _district;

        [Tooltip("FIRST VISIT badge, shown while the run hasn't been here.")]
        [SerializeField]
        private GameObject _firstVisit;

        [Tooltip("Traffic and ally notes about the trip; hidden when there are none.")]
        [SerializeField]
        private TMP_Text _notes;

        [SerializeField]
        private TMP_Text _name;

        [SerializeField]
        private TMP_Text _blurb;

        [Tooltip("\"3h + 2h = 5h\" with Travel, Activity and Total captions (and Wait when the place isn't open yet).")]
        [SerializeField]
        private TMP_Text _times;

        [Tooltip("Arrival and finish times, or why the location can't be entered now.")]
        [SerializeField]
        private TMP_Text _when;

        [SerializeField]
        private Button _go;

        [SerializeField]
        private TMP_Text _goLabel;

        [SerializeField]
        private Button _close;

        [SerializeField]
        private Color _battleColour = new Color(0.62f, 0.18f, 0.15f);

        [SerializeField]
        private Color _eventColour = new Color(0.12f, 0.4f, 0.36f);

        [Tooltip("Colour of the reason a location can't be entered now.")]
        [SerializeField]
        private Color _blockedColour = new Color(0.95f, 0.45f, 0.35f);

        /// <summary>Go was pressed for the shown location.</summary>
        public event Action<EncounterData> GoPressed;

        /// <summary>The card's close button was pressed.</summary>
        public event Action Closed;

        /// <summary>The location shown, or null while hidden.</summary>
        public EncounterData Location { get; private set; }

        private void Awake()
        {
            _go.onClick.AddListener(PressGo);
            _close.onClick.AddListener(() => Closed?.Invoke());
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            RefreshOn<RunHoursChangedEvent>();
            RefreshOn<DayStartedEvent>();
        }

        /// <summary>Shows <paramref name="location"/>, or hides the card when null.</summary>
        public void Show(EncounterData location)
        {
            Location = location;
            _root.SetActive(location != null);
            if (location != null)
                Refresh();
        }

        /// <summary>Presses Go, if the shown location can be entered now.</summary>
        public void PressGo()
        {
            if (Location != null && _go.interactable)
                GoPressed?.Invoke(Location);
        }

        protected override void Refresh()
        {
            var state = RunState.Current;
            var location = Location;
            if (state == null || location == null)
                return;
            var plan = state.PlanVisit(location);

            _picture.sprite = location.Image;
            _picture.gameObject.SetActive(location.Image != null);

            bool battle = location is BattleEncounterData;
            _kind.text = battle ? "Battle" : "Event";
            _kindTag.color = battle ? _battleColour : _eventColour;
            _district.text = location.District != null ? location.District.DisplayName : "Right here";
            _firstVisit.SetActive(!state.IsVisited(location.ID));

            string notes = string.Empty;
            if (plan.CanEnter && plan.TrafficMultiplier > 1.01f)
            {
                int clear = Mathf.RoundToInt((plan.TravelMinutes + plan.TravelMinutesSaved) / plan.TrafficMultiplier);
                notes = $"Traffic: travel here +{LocationPinsView.Duration(plan.TravelMinutes + plan.TravelMinutesSaved - clear)}";
            }
            if (plan.TravelMinutesSaved + plan.EncounterMinutesSaved > 0)
                notes += (notes.Length > 0 ? "\n" : string.Empty)
                    + $"Allies save {LocationPinsView.Duration(plan.TravelMinutesSaved + plan.EncounterMinutesSaved)}";
            _notes.text = notes;
            _notes.gameObject.SetActive(notes.Length > 0);

            _name.text = string.IsNullOrEmpty(location.DisplayName) ? location.name : location.DisplayName;
            _blurb.text = location.Blurb ?? string.Empty;

            int total = plan.FinishMinute - state.ClockMinute;
            string wait = plan.WaitMinutes > 0 ? $"  +  {Column(plan.WaitMinutes, "Wait")}" : string.Empty;
            _times.text =
                $"{Column(plan.TravelMinutes, "Travel")}{wait}  +  {Column(plan.EncounterMinutes, "Activity")}"
                + $"  =  {Column(total, "Total", "#DBA845")}";

            if (plan.CanEnter)
            {
                _when.text =
                    $"<size=60%>ARRIVE</size> {CampaignTravelData.FormatClock(plan.ArrivalMinute)}"
                    + $"\n<size=60%>DONE</size> <color=#DBA845>{CampaignTravelData.FormatClock(plan.FinishMinute)}</color>";
                _when.color = Color.white;
            }
            else
            {
                _when.text = plan.BlockedReason;
                _when.color = _blockedColour;
            }

            _go.interactable = plan.CanEnter;
            _goLabel.text = plan.CanEnter
                ? $"<color=#2A1C0C>A</color>  Go: spend {LocationPinsView.Duration(total)}"
                : "Can't go now";
        }

        // One time with its caption under it, e.g. "3h" over "TRAVEL".
        private static string Column(int minutes, string caption, string colour = null)
        {
            string time = LocationPinsView.Duration(Mathf.Max(0, minutes));
            if (colour != null)
                time = $"<color={colour}>{time}</color>";
            return $"{time}<size=45%> {caption.ToUpperInvariant()}</size>";
        }
    }
}
