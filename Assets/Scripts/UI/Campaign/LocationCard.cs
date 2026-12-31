using System;
using System.Collections.Generic;
using System.Text;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.UI.Input;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The selected location's card at the bottom of the map: picture, Battle, Elite, Event or Shop tag, district, first-visit,
    /// Poll Rating and traffic notes, name, blurb, then Travel (+ Wait) + Activity = Total, when the player arrives and is done,
    /// when the place closes, and Go. A location that can't be entered now keeps Go off and says why. Reads the run's
    /// visit plan, so the numbers follow the clock. An elite says what losing costs; an event whose choice leads to one
    /// doesn't; <see cref="GoPressed"/> goes to <see cref="CampaignFlow"/>, which enters.
    /// </summary>
    public class LocationCard : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [Tooltip("How the panel comes in and goes.")]
        [SerializeField]
        private UITransition _transition = new UITransition();

        [Tooltip("Optional picture on the left; hidden when the location has none.")]
        [SerializeField]
        private Image _picture;

        [Tooltip("Kind tag background, coloured Battle, Elite, Event or Shop.")]
        [SerializeField]
        private Image _kindTag;

        [SerializeField]
        private TMP_Text _kind;

        [SerializeField]
        private TMP_Text _district;

        [Tooltip("FIRST VISIT badge, shown while the run hasn't been here.")]
        [SerializeField]
        private GameObject _firstVisit;

        [Tooltip("A battle's head start from Poll Rating, in the notes.")]
        [SerializeField]
        private Color _headStartColour = new Color(0.55f, 0.82f, 0.42f);

        [Tooltip("The same line when the district is against the player and the battle starts behind, and what losing an elite costs.")]
        [SerializeField]
        private Color _behindColour = new Color(1f, 0.45f, 0.38f);

        [Tooltip("What losing an elite costs, a battle's head start from Poll Rating, then traffic and ally notes about the trip; hidden when there are none.")]
        [SerializeField]
        private TMP_Text _notes;

        [SerializeField]
        private TMP_Text _name;

        [SerializeField]
        private TMP_Text _blurb;

        [Tooltip("\"3h + 2h = 5h\" with Travel, Activity and Total captions (and Wait when the place isn't open yet).")]
        [SerializeField]
        private TMP_Text _times;

        [Tooltip("Arrival, finish and closing times, or why the location can't be entered now.")]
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
        private Color _eliteColour = new Color(0.5f, 0.2f, 0.6f);

        [SerializeField]
        private Color _eventColour = new Color(0.12f, 0.4f, 0.36f);

        [SerializeField]
        private Color _shopColour = new Color(0.31f, 0.45f, 0.13f);

        [Tooltip("Colour of the reason a location can't be entered now.")]
        [SerializeField]
        private Color _blockedColour = new Color(0.95f, 0.45f, 0.35f);

        [Tooltip("The closing time takes the blocked colour when the player would arrive this many minutes before it, or fewer.")]
        [SerializeField, Min(0)]
        private int _closingSoonMinutes = 60;

        /// <summary>Go was pressed for the shown location.</summary>
        public event Action<EncounterData> GoPressed;

        /// <summary>The card's close button was pressed.</summary>
        public event Action Closed;

        /// <summary>The location shown, or null while hidden.</summary>
        public EncounterData Location { get; private set; }

        private void Awake()
        {
            ConfigureGoPrompt();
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
            if (location == null)
            {
                _transition.Hide(_root);
                return;
            }
            _transition.Show(_root);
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
            ConfigureGoPrompt();
            var state = RunState.Current;
            var location = Location;
            if (state == null || location == null)
                return;
            var plan = state.PlanVisit(location);

            _picture.sprite = location.Image;
            _picture.gameObject.SetActive(location.Image != null);

            (_kind.text, _kindTag.color) = location switch
            {
                BattleEncounterData { IsElite: true } => ("Elite", _eliteColour),
                BattleEncounterData => ("Battle", _battleColour),
                ShopEncounterData => ("Shop", _shopColour),
                _ => ("Event", _eventColour),
            };
            _district.text = location.District != null ? location.District.DisplayName : "Right here";
            _firstVisit.SetActive(!state.IsVisited(location.ID));

            var notes = new List<string>();
            if (location is BattleEncounterData { IsElite: true } && OriginDatabase.Shared != null)
            {
                var (narrow, crushing) = OriginDatabase.Shared.EliteLossCredibility;
                notes.Add(
                    $"<color=#{ColorUtility.ToHtmlStringRGB(_behindColour)}>Losing costs {narrow} to {crushing} Credibility</color>"
                );
            }
            int headStart = location is BattleEncounterData battle ? state.OpinionFromPollRating(battle) : 0;
            if (headStart != 0)
                notes.Add(
                    $"<color=#{ColorUtility.ToHtmlStringRGB(headStart > 0 ? _headStartColour : _behindColour)}>Poll Rating: start with {headStart:+0;-0} Opinion</color>"
                );
            // One line for the trip: the card has room for three.
            var trip = new List<string>();
            if (plan.CanEnter && plan.TrafficMultiplier > 1.01f)
            {
                int clear = Mathf.RoundToInt((plan.TravelMinutes + plan.TravelMinutesSaved) / plan.TrafficMultiplier);
                trip.Add($"Traffic: travel here +{LocationPinsView.Duration(plan.TravelMinutes + plan.TravelMinutesSaved - clear)}");
            }
            if (plan.TravelMinutesSaved + plan.EncounterMinutesSaved > 0)
                trip.Add($"Allies save {LocationPinsView.Duration(plan.TravelMinutesSaved + plan.EncounterMinutesSaved)}");
            if (trip.Count > 0)
                notes.Add(string.Join(" · ", trip));
            _notes.text = string.Join("\n", notes);
            _notes.gameObject.SetActive(notes.Count > 0);

            _name.text = location.LocalizedName;
            _blurb.text = location.LocalizedBlurb ?? string.Empty;

            int total = plan.FinishMinute - state.ClockMinute;
            var captions = new List<string> { "Travel" };
            var values = new List<string> { Time(plan.TravelMinutes, "#E8735A") };
            if (plan.WaitMinutes > 0)
            {
                captions.Add("Wait");
                values.Add(Time(plan.WaitMinutes));
            }
            captions.Add("Activity");
            values.Add(Time(plan.EncounterMinutes));
            captions.Add("Total");
            values.Add(Time(total, "#DBA845"));
            _times.text = Captioned(captions, values, joined: true);

            if (plan.CanEnter)
            {
                var whenCaptions = new List<string> { "Arrive", "Done" };
                var whenValues = new List<string>
                {
                    CampaignTravelData.FormatClock(plan.ArrivalMinute),
                    $"<color=#DBA845>{CampaignTravelData.FormatClock(plan.FinishMinute)}</color>",
                };
                // Closing after the day ends limits nothing, so it isn't shown.
                if (location.ClosingMinute < state.ClockMinute + state.MinutesRemaining)
                {
                    string closes = CampaignTravelData.FormatClock(location.ClosingMinute);
                    bool soon = location.ClosingMinute - plan.ArrivalMinute <= _closingSoonMinutes;
                    whenCaptions.Add("Closes");
                    whenValues.Add(soon ? $"<color=#{ColorUtility.ToHtmlStringRGB(_blockedColour)}>{closes}</color>" : closes);
                }
                _when.text = Captioned(whenCaptions, whenValues, joined: false);
                _when.color = Color.white;
            }
            else
            {
                _when.text = plan.BlockedReason;
                _when.color = _blockedColour;
            }

            _go.interactable = plan.CanEnter;
            _goLabel.text = plan.CanEnter
                ? $"Go \u2014 spend </allcaps>{LocationPinsView.Duration(total)}<allcaps>"
                : "Can't go now";
        }

        private static string Time(int minutes, string colour = null)
        {
            string time = LocationPinsView.Duration(Mathf.Max(0, minutes));
            return colour != null ? $"<color={colour}>{time}</color>" : time;
        }

        private void ConfigureGoPrompt()
        {
            var prompt = _go.GetComponent<InputPromptDisplay>();
            if (prompt == null)
                prompt = _go.gameObject.AddComponent<InputPromptDisplay>();
            prompt.SetActionPath("UI/Submit");
            prompt.SetShowWhenUnfocused(true);
        }

        // Small gold captions over their values in even columns, e.g. TRAVEL / ACTIVITY / TOTAL over 3h + 2h = 5h. Joined
        // puts "+" between the values and "=" before the last.
        private static string Captioned(IReadOnlyList<string> captions, IReadOnlyList<string> values, bool joined)
        {
            var top = new StringBuilder("<font=\"LilitaOne SDF\"><size=42%><#DBA845>");
            var bottom = new StringBuilder();
            float step = 100f / captions.Count;
            for (int i = 0; i < captions.Count; i++)
            {
                int x = Mathf.RoundToInt(i * step);
                top.Append($"<pos={x}%>{captions[i].ToUpperInvariant()}");
                if (joined && i > 0)
                    bottom.Append($"<pos={Mathf.RoundToInt(x - step * 0.3f)}%>{(i == captions.Count - 1 ? "=" : "+")}");
                bottom.Append($"<pos={x}%>{values[i]}");
            }
            top.Append("</color></size></font>");
            return $"{top}\n{bottom}";
        }
    }
}
