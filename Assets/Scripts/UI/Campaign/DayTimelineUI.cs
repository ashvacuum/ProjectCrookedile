using Crookedile.Data;
using Crookedile.Data.Campaign;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The Top Bar's day timeline, from the day's start to midnight: time already spent, the route being
    /// considered (hatched, red when traffic slows it), the time left after it, and a NOW mark. Each segment is
    /// placed by its anchors along the track, so the track's width never enters the math.
    /// </summary>
    public class DayTimelineUI : UIPanel
    {
        [Tooltip("Day start to now.")]
        [SerializeField]
        private RectTransform _spent;

        [Tooltip("Now to the end of the route being considered. Hidden with no route.")]
        [SerializeField]
        private Image _route;

        [Tooltip("End of the route (or now) to the end of today's hours.")]
        [SerializeField]
        private RectTransform _left;

        [Tooltip("Thin marker at the current time.")]
        [SerializeField]
        private RectTransform _nowMark;

        [Tooltip("The day's start time, at the left end.")]
        [SerializeField]
        private TMP_Text _startLabel;

        [Tooltip("\"NOW 2:00 PM · AFTER ROUTE 7:00 PM\" above the track.")]
        [SerializeField]
        private TMP_Text _clockLabel;

        [Tooltip("Route colour on clear roads.")]
        [SerializeField]
        private Color _routeClear = new Color(0.85f, 0.62f, 0.25f);

        [Tooltip("Route colour, and the AFTER ROUTE text's, when traffic slows the trip.")]
        [SerializeField]
        private Color _routeTraffic = new Color(0.85f, 0.25f, 0.22f);

        private CampaignVisitPlan? _plan;

        /// <summary>Shows <paramref name="plan"/> as the route on the timeline, or clears it when null.</summary>
        public void ShowRoute(CampaignVisitPlan? plan)
        {
            _plan = plan;
            QueueRefresh();
        }

        private void OnEnable()
        {
            RefreshOn<RunHoursChangedEvent>();
            RefreshOn<DayStartedEvent>();
            QueueRefresh();
        }

        protected override void Refresh()
        {
            var state = RunState.Current;
            if (state == null)
                return;

            int start = state.Travel != null ? state.Travel.DayStartMinute : CampaignTravelData.DEFAULT_START_MINUTE;
            float span = Mathf.Max(1, CampaignTravelData.MINUTES_PER_DAY - start);
            float At(int minute) => Mathf.Clamp01((minute - start) / span);

            int now = state.ClockMinute;
            int after = _plan?.FinishMinute ?? now;
            int end = now + state.MinutesRemaining;

            Place(_spent, At(start), At(now));
            Place(_route.rectTransform, At(now), At(after));
            Place(_left, At(after), At(end));
            _nowMark.anchorMin = new Vector2(At(now), _nowMark.anchorMin.y);
            _nowMark.anchorMax = new Vector2(At(now), _nowMark.anchorMax.y);
            _nowMark.anchoredPosition = new Vector2(0f, _nowMark.anchoredPosition.y);
            _route.gameObject.SetActive(_plan.HasValue);

            bool traffic = _plan.HasValue && _plan.Value.TrafficMultiplier > 1f;
            _route.color = traffic ? _routeTraffic : _routeClear;

            _startLabel.text = CampaignTravelData.FormatClock(start);
            string clock = $"NOW {CampaignTravelData.FormatClock(now)}";
            if (_plan.HasValue)
            {
                string colour = ColorUtility.ToHtmlStringRGB(traffic ? _routeTraffic : _routeClear);
                clock += $"  ·  <color=#{colour}>AFTER ROUTE {CampaignTravelData.FormatClock(after)}</color>";
            }
            _clockLabel.text = clock;
        }

        private static void Place(RectTransform segment, float from, float to)
        {
            segment.anchorMin = new Vector2(from, segment.anchorMin.y);
            segment.anchorMax = new Vector2(to, segment.anchorMax.y);
            segment.offsetMin = new Vector2(0f, segment.offsetMin.y);
            segment.offsetMax = new Vector2(0f, segment.offsetMax.y);
        }
    }
}
