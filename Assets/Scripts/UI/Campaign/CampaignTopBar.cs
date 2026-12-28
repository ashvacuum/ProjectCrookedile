using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.UI.Battle;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign Top Bar's read-outs: Day out of the campaign's length, the Credibility bar (the run's health),
    /// Funds, Deck and the Hours Left dial, all from <see cref="RunState.Current"/>. The clock is its own panel,
    /// <see cref="CampaignClockUI"/>. Shows nothing while no run exists. Cards the deck gains, loses or upgrades play
    /// over the map (<see cref="ShowDeckChanges"/>), and the Deck count follows them.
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

        [Tooltip(
            "9-sliced Image anchored to the bar's left edge; its width (anchorMax.x) is Credibility out of its cap."
        )]
        [SerializeField]
        private Image _credibilityFill;

        [Tooltip("\"90 / 100\" on the Credibility bar.")]
        [SerializeField]
        private TMP_Text _credibility;

        [Tooltip(
            "9-sliced Image behind the fill, anchored the same way: on a loss it holds the old width in the trail "
                + "colour, then slides down to the new one, so the lost Credibility shows."
        )]
        [SerializeField]
        private Image _credibilityTrail;

        [Tooltip("Seconds the loss trail holds before sliding down.")]
        [SerializeField]
        private float _trailHold = 0.35f;

        [Tooltip("Fill colour above the wounded share.")]
        [SerializeField]
        private Color _healthyColor = new Color(0.45f, 0.78f, 0.35f);

        [Tooltip("Fill colour at or below the wounded share.")]
        [SerializeField]
        private Color _woundedColor = new Color(0.95f, 0.73f, 0.21f);

        [Tooltip("Fill colour at or below the critical share.")]
        [SerializeField]
        private Color _criticalColor = new Color(0.86f, 0.24f, 0.2f);

        [Tooltip("Share of max Credibility (0-1) at or below which the bar turns the wounded colour.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _woundedShare = 0.6f;

        [Tooltip("Share of max Credibility (0-1) at or below which the bar turns the critical colour.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _criticalShare = 0.3f;

        [SerializeField]
        private TMP_Text _funds;

        [SerializeField]
        private TMP_Text _deck;

        [SerializeField]
        private TMP_Text _hoursLeft;

        [Tooltip("Radial-filled Image: the share of today's hours still left.")]
        [SerializeField]
        private Image _hoursDial;

        [Tooltip("Seconds a changed read-out takes to count and slide to its new value.")]
        [SerializeField]
        private float _tweenDuration = 0.5f;

        // Values on screen, so a change counts from them. Unset until the first refresh, which snaps.
        private bool _shown;
        private int _shownDay;
        private int _shownCredibility;
        private int _shownFunds;
        private int _shownDeck;
        private int _shownMinutes;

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

            float t = _shown ? _tweenDuration : 0f;

            string days = _pool != null ? $"<size=60%> / {_pool.Days}</size>" : string.Empty;
            _day.text = $"{state.Day}{days}";
            if (_shown && state.Day != _shownDay)
                UITween.Punch(_day, 0.3f);

            int max = state.MaxCredibility;
            UITween.Count(
                _credibility,
                _shown ? _shownCredibility : state.Credibility,
                state.Credibility,
                t,
                v => max > 0 ? $"{v} / {max}" : v.ToString()
            );
            float share = max > 0 ? Mathf.Clamp01((float)state.Credibility / max) : 1f;
            UITween.Width(_credibilityFill.rectTransform, share, t);
            _credibilityFill.color =
                share <= _criticalShare ? _criticalColor
                : share <= _woundedShare ? _woundedColor
                : _healthyColor;
            if (_credibilityTrail != null)
            {
                // A loss leaves the trail at the old width for a beat; a gain or first show snaps it.
                bool loss = _shown && state.Credibility < _shownCredibility;
                UITween.Width(_credibilityTrail.rectTransform, share, loss ? _tweenDuration : 0f, loss ? _trailHold : 0f);
            }
            if (_shown && state.Credibility != _shownCredibility)
                UITween.Punch(_credibility);

            UITween.Count(_funds, _shown ? _shownFunds : state.Funds, state.Funds, t, NumberText.Pesos);
            if (_shown && state.Funds != _shownFunds)
                UITween.Punch(_funds);

            int deck = state.Deck.Count - _deckOnTheWay;
            _deck.text = deck.ToString();
            if (_shown && deck != _shownDeck)
                UITween.Punch(_deck);

            UITween.Count(
                _hoursLeft,
                _shown ? _shownMinutes : state.MinutesRemaining,
                state.MinutesRemaining,
                t,
                FormatHours
            );
            int budget = state.MaxHours * CampaignTravelData.MINUTES_PER_HOUR;
            UITween.Fill(_hoursDial, budget > 0 ? (float)state.MinutesRemaining / budget : 0f, t);

            _shown = true;
            _shownDay = state.Day;
            _shownCredibility = state.Credibility;
            _shownFunds = state.Funds;
            _shownDeck = deck;
            _shownMinutes = state.MinutesRemaining;
        }

        #region Deck changes
        // Cards the deck already holds that are still flying to it, less the removed ones still burning.
        private int _deckOnTheWay;

        /// <summary>
        /// Shows what happened to the deck over the map, one card after another: a new card pops up and flies into the
        /// deck, a removed one burns away, an upgraded one burns away to its upgrade, which flies into the deck. The
        /// Deck count changes as each lands or burns. Done when the last one has.
        /// </summary>
        public async UniTask ShowDeckChanges(DeckDiff diff)
        {
            var animator = CardFlyAnimator.Instance;
            if (diff.IsEmpty || animator == null || BattlePoolManager.Instance == null)
                return;

            _deckOnTheWay += diff.Added.Count - diff.Removed.Count;
            QueueRefresh();
            var shows = new List<UniTask>();
            foreach (var card in diff.Removed)
            {
                var btn = Rent(card);
                var gone = Show(btn, landed: -1);
                animator.AnimateCardRemoved(btn, gone);
            }
            foreach (var (before, after) in diff.Upgraded)
            {
                CardButton old = Rent(before);
                CardButton upgraded = Rent(after);
                animator.AnimateCardUpgraded(
                    old,
                    upgraded,
                    _deck.transform,
                    () => BattlePoolManager.Instance?.ReturnCard(old),
                    Show(upgraded, landed: 0)
                );
            }
            foreach (var card in diff.Added)
            {
                var btn = Rent(card);
                animator.AnimateCardGranted(btn, _deck.transform, Show(btn, landed: 1));
            }
            await UniTask.WhenAll(shows).AttachExternalCancellation(this.GetCancellationTokenOnDestroy());

            CardButton Rent(CardData card)
            {
                var btn = BattlePoolManager.Instance.RentCard(card.CardType, transform);
                btn.Initialize(card, int.MaxValue, card.PrintedCost);
                return btn;
            }

            // What ends a card's show: its button goes back to the pool and the count takes it in.
            System.Action Show(CardButton btn, int landed)
            {
                var done = new UniTaskCompletionSource();
                shows.Add(done.Task);
                return () =>
                {
                    BattlePoolManager.Instance?.ReturnCard(btn);
                    _deckOnTheWay -= landed;
                    QueueRefresh();
                    if (landed == 0)
                        UITween.Punch(_deck);
                    done.TrySetResult();
                };
            }
        }

        #endregion

        private static string FormatHours(int minutesLeft)
        {
            int hours = minutesLeft / CampaignTravelData.MINUTES_PER_HOUR;
            int minutes = minutesLeft % CampaignTravelData.MINUTES_PER_HOUR;
            return minutes == 0 ? $"{hours}h" : $"{hours}h<size=60%>{minutes:00}</size>";
        }
    }
}
