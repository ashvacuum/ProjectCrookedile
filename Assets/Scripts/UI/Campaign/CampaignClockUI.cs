using Crookedile.Data;
using Crookedile.Data.Campaign;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The Top Bar's clock: the run's time of day in large type with a blinking colon, on a plate whose colour follows
    /// the hour (dawn, day, dusk, night). The text carries an outline in its material, so it reads on any plate colour.
    /// </summary>
    public class CampaignClockUI : UIPanel
    {
        [SerializeField]
        private TMP_Text _time;

        [Tooltip("The plate behind the time, tinted by the hour.")]
        [SerializeField]
        private Image _plate;

        [Tooltip("Plate colour over the whole day: left is midnight, the middle noon, right midnight again.")]
        [SerializeField]
        private Gradient _dayColours = DefaultDayColours();

        [Tooltip("Seconds the colon stays lit, then the same unlit.")]
        [SerializeField, Min(0.1f)]
        private float _blinkSeconds = 0.5f;

        [Tooltip("Opacity of the colon while it blinks off.")]
        [SerializeField, Range(0f, 1f)]
        private float _colonOffAlpha = 0.2f;

        private bool _colonLit = true;
        private float _blinkTimer;

        private void OnEnable()
        {
            RefreshOn<RunHoursChangedEvent>();
            RefreshOn<DayStartedEvent>();
            QueueRefresh();
        }

        private void Update()
        {
            _blinkTimer += Time.unscaledDeltaTime;
            if (_blinkTimer < _blinkSeconds)
                return;
            _blinkTimer -= _blinkSeconds;
            _colonLit = !_colonLit;
            QueueRefresh();
        }

        protected override void Refresh()
        {
            var state = RunState.Current;
            if (state == null)
                return;

            int minute = state.ClockMinute;
            int hour = minute / CampaignTravelData.MINUTES_PER_HOUR % 24;
            int twelve = hour % 12 == 0 ? 12 : hour % 12;
            string colonAlpha = ((int)((_colonLit ? 1f : _colonOffAlpha) * 255)).ToString("X2");
            _time.text =
                $"{twelve}<alpha=#{colonAlpha}>:<alpha=#FF>{minute % CampaignTravelData.MINUTES_PER_HOUR:00}"
                + $"<size=55%> {(hour < 12 ? "AM" : "PM")}</size>";
            _plate.color = _dayColours.Evaluate((float)(minute % CampaignTravelData.MINUTES_PER_DAY) / CampaignTravelData.MINUTES_PER_DAY);
        }

        private static Gradient DefaultDayColours()
        {
            var night = new Color(0.12f, 0.15f, 0.32f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(night, 0f),
                    new GradientColorKey(new Color(0.85f, 0.52f, 0.45f), 0.27f), // dawn, ~6:30
                    new GradientColorKey(new Color(0.36f, 0.62f, 0.82f), 0.4f), // morning
                    new GradientColorKey(new Color(0.45f, 0.7f, 0.86f), 0.55f), // afternoon
                    new GradientColorKey(new Color(0.93f, 0.55f, 0.2f), 0.74f), // dusk, ~5:45
                    new GradientColorKey(new Color(0.45f, 0.25f, 0.5f), 0.83f), // evening
                    new GradientColorKey(night, 0.92f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            return gradient;
        }
    }
}
