using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.City;
using Cysharp.Threading.Tasks;
using DG.Tweening;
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
        private static CampaignClockUI _instance;
        private static bool _hasPendingTime;
        private static float _displayMinute;
        private static float _pendingToMinute;

        // The day a pending time change starts, or 0: the next sweep runs through the night and announces it.
        private static int _newDay;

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

        [Tooltip("Seconds the clock takes to run through the night into a new day. The sky follows it.")]
        [SerializeField, Min(0f)]
        private float _nightSeconds = 2.6f;

        [Tooltip("Seconds the new day's banner holds before it fades.")]
        [SerializeField, Min(0f)]
        private float _dayBannerSeconds = 1.2f;

        [Tooltip("Font size of the new day's banner.")]
        [SerializeField, Min(10f)]
        private float _dayBannerSize = 220f;

        private TMP_Text _dayBanner;
        private bool _colonLit = true;
        private float _blinkTimer;

        private void OnEnable()
        {
            _instance = this;
            On<RunHoursChangedEvent>(QueueTimeChange);
            On<DayStartedEvent>(QueueTimeChange);
            if (!_hasPendingTime && RunState.Current != null)
            {
                _displayMinute = RunState.Current.ClockMinute;
            }
            QueueRefresh();
        }

        protected override void OnDisable()
        {
            if (_instance == this)
            {
                _instance = null;
                CampaignCity.ShownMinute = null;
            }
            base.OnDisable();
        }

        private void QueueTimeChange(RunHoursChangedEvent _)
        {
            QueueTimeChange();
        }

        private void QueueTimeChange(DayStartedEvent evt)
        {
            QueueTimeChange();
            _newDay = evt.Day;
        }

        private void QueueTimeChange()
        {
            if (RunState.Current == null)
                return;
            _pendingToMinute = RunState.Current.ClockMinute;
            _hasPendingTime = true;
        }

        /// <summary>Initializes the displayed time after a new or restored run is ready.</summary>
        public static void SyncToRunTime()
        {
            if (_hasPendingTime || RunState.Current == null)
                return;
            _displayMinute = RunState.Current.ClockMinute;
            _instance?.QueueRefresh();
        }

        /// <summary>
        /// Shows the clock running forward to <paramref name="minute"/> over <paramref name="seconds"/>, such as the
        /// travel part of a visit while the map closes on it; any time past that stays pending.
        /// </summary>
        public static async UniTask AnimateTo(float minute, float seconds)
        {
            if (_instance == null)
                return;
            float target = minute;
            if (target < _displayMinute)
                target += CampaignTravelData.MINUTES_PER_DAY;
            await DOTween
                .To(
                    () => _displayMinute,
                    value =>
                    {
                        _displayMinute = value;
                        _instance?.QueueRefresh();
                    },
                    target,
                    seconds
                )
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(_instance.gameObject)
                .AsyncWaitForCompletion();
            _displayMinute = minute;
        }

        /// <summary>
        /// Runs the shown time forward by <paramref name="minutes"/> on its own, such as an event choice that takes
        /// hours; the rest of what is pending stays pending. Longer for a longer choice, up to a 4-hour one.
        /// </summary>
        public static UniTask Advance(float minutes)
        {
            if (minutes <= 0f || _instance == null)
                return UniTask.CompletedTask;
            float seconds = Mathf.Clamp(minutes / 240f * 1.8f, 0.5f, 1.8f);
            return AnimateTo(Mathf.Repeat(_displayMinute + minutes, CampaignTravelData.MINUTES_PER_DAY), seconds);
        }

        /// <summary>
        /// Animates deferred campaign time after the current event has resolved, over <paramref name="seconds"/>, or
        /// a time scaled to the jump when that is negative.
        /// </summary>
        public static async UniTask AnimatePending(float seconds = -1f)
        {
            if (!_hasPendingTime || _instance == null)
                return;

            float target = _pendingToMinute;
            if (target < _displayMinute)
                target += CampaignTravelData.MINUTES_PER_DAY;
            float duration =
                seconds >= 0f ? seconds : Mathf.Clamp(Mathf.Abs(target - _displayMinute) * 0.0025f, 0.35f, 1.5f);
            int newDay = _newDay;
            _newDay = 0;
            if (newDay > 0)
                duration = Mathf.Max(duration, _instance._nightSeconds);
            await DOTween
                .To(
                    () => _displayMinute,
                    value =>
                    {
                        _displayMinute = value;
                        _instance?.QueueRefresh();
                    },
                    target,
                    duration
                )
                .SetEase(newDay > 0 ? Ease.InOutSine : Ease.OutQuad)
                .SetUpdate(true)
                .SetLink(_instance.gameObject)
                .AsyncWaitForCompletion();
            _displayMinute = _pendingToMinute;
            _hasPendingTime = false;
            _instance?.QueueRefresh();
            if (newDay > 0 && _instance != null)
                await _instance.AnnounceDay(newDay);
        }

        // "DAY 3" stamps down in the middle of the map, holds, and fades.
        // ponytail: plain clock-font text built in code; a kit strip like the battle result's when it needs art.
        private async UniTask AnnounceDay(int day)
        {
            if (_dayBanner == null)
            {
                var canvas = _time.canvas != null ? _time.canvas.rootCanvas : null;
                if (canvas == null)
                    return;
                var go = new GameObject("Day Banner", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                var rect = (RectTransform)go.transform;
                rect.SetParent(canvas.transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(1400f, 400f);
                _dayBanner = go.GetComponent<TextMeshProUGUI>();
                _dayBanner.font = _time.font;
                _dayBanner.fontSharedMaterial = _time.fontSharedMaterial;
                _dayBanner.fontSize = _dayBannerSize;
                _dayBanner.alignment = TextAlignmentOptions.Center;
                _dayBanner.raycastTarget = false;
            }
            var banner = (RectTransform)_dayBanner.transform;
            banner.SetAsLastSibling();
            _dayBanner.text = $"DAY {day}";
            _dayBanner.alpha = 0f;
            _dayBanner.gameObject.SetActive(true);
            banner.localScale = Vector3.one * 1.8f;
            await DOTween
                .Sequence()
                .Append(banner.DOScale(1f, 0.35f).SetEase(Ease.InQuad))
                .Join(_dayBanner.DOFade(1f, 0.2f))
                .Append(banner.DOPunchScale(Vector3.one * 0.08f, 0.3f, 6))
                .AppendInterval(_dayBannerSeconds)
                .Append(_dayBanner.DOFade(0f, 0.4f))
                .SetUpdate(true)
                .SetLink(gameObject)
                .AsyncWaitForCompletion();
            _dayBanner.gameObject.SetActive(false);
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

            CampaignCity.ShownMinute = _displayMinute;
            int minute = Mathf.RoundToInt(_displayMinute);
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
