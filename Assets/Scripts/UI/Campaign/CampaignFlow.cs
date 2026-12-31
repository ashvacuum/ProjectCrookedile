using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Data.Unlocks;
using Crookedile.Gameplay.Campaign;
using Crookedile.Gameplay.City;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign scene's composition root: shows <see cref="RunState.Current"/> through the HUD (pins, day actions,
    /// the choice popup) and forwards every press to a <see cref="CampaignController"/>, which owns every rule, the
    /// checkpoint and the end of the run.
    /// </summary>
    [Debuggable("Campaign", LogLevel.Info)]
    public class CampaignFlow : MonoBehaviour
    {
        #region Inspector
        [Header("Content")]
        [Tooltip("Pool the day's locations are drawn from.")]
        [SerializeField]
        private EncounterPoolData _pool;

        [Header("New run (used when entering this scene with no run in memory or on disk)")]
        [SerializeField]
        private OriginType _debugOrigin = OriginType.FaithLeader;

        [Tooltip("Locations offered per day.")]
        [Min(1)]
        [SerializeField]
        private int _locationsPerDay = 6;

        [Tooltip("Hours available each day.")]
        [Min(1)]
        [SerializeField]
        private int _maxHours = RunState.DEFAULT_MAX_HOURS;

        [Tooltip("Campaign seed. 0 = random each run.")]
        [SerializeField]
        private int _debugSeed;

        [Header("Map")]
        [Tooltip("Pins for today's locations on the city; selecting one opens its card.")]
        [SerializeField]
        private LocationPinsView _pins;

        [Tooltip("The selected location's card, whose Go enters it.")]
        [SerializeField]
        private LocationCard _card;

        [Tooltip("The burger menu; its Save & Quit saves the run here and quits.")]
        [SerializeField]
        private CampaignMenu _menu;

        [Tooltip("Wait and End Day in the map's corner.")]
        [SerializeField]
        private DayActionsPanel _dayActions;

        [Tooltip("The popup for events, their results and ally picks.")]
        [SerializeField]
        private ChoicePopup _choice;

        [Tooltip(
            "Card picker for the card choices outcomes raise: the same rendered cards as the deck view."
        )]
        [SerializeField]
        private Battle.CardPickerPanel _cardPicker;

        [Tooltip("The top bar, which shows cards entering and leaving the deck.")]
        [SerializeField]
        private CampaignTopBar _topBar;

        [Tooltip("The morning report: every district's Poll Rating and what moved it.")]
        [SerializeField]
        private PollRatingView _polls;

        [Tooltip("A district levelling up, ahead of the pick of its community reward.")]
        [SerializeField]
        private CommunityRewardView _levelUp;

        [Tooltip("The end of a run, won or lost: what ended it and what it added up to.")]
        [SerializeField]
        private RunSummaryView _summary;

        [Tooltip("A shop's hub: its section tiles, one-off offers and Leave.")]
        [SerializeField]
        private ShopPanel _shop;

        [Tooltip("A shop's card ukay-ukay: its cards in a crate, lifted on highlight.")]
        [SerializeField]
        private CardStallView _stall;

        #endregion

        #region Runtime state
        private CampaignController _controller;
        private CampaignMapView _mapView;

        #endregion

        #region Lifecycle
        private void Awake()
        {
            _mapView = FindFirstObjectByType<CampaignMapView>();
            _controller = new CampaignController(
                _pool,
                _locationsPerDay,
                _ => SceneLoader.Instance?.LoadScene("main")
            );
            // Selecting a pin (click or gamepad lock) opens its card; the card's Go enters.
            if (_pins != null && _card != null)
            {
                _pins.Selected += _card.Show;
                _card.Closed += () => _pins.Select(null);
                _card.GoPressed += EnterLocation;
            }
            if (_mapView != null)
                _mapView.DistrictPressed += ShowDistrict;
            if (_polls != null)
                _polls.DistrictPressed += ShowDistrict;
            if (_menu != null)
                // The map saves on every change; Continue on the main menu picks this run back up from disk.
                _menu.SaveQuitRequested += () =>
                {
                    _controller.Checkpoint();
                    RunState.Clear();
                    SceneLoader.Instance?.LoadScene("title");
                };
            if (_dayActions != null)
            {
                _dayActions.WaitPressed += () => WaitAndRefresh().Forget();
                _dayActions.EndPressed += EndDay;
            }
        }

        // Allies recruited since the map was last drawn, so a silent elite grant shows up in the day panel's note.
        private readonly List<string> _newAllies = new List<string>();

        // What community work just did, for the next map refresh's note.
        private string _workDone;

        // What to reopen on the map once every pick in front of it is answered.
        private System.Action _afterPicks;

        // Late stops that appeared since the map was last drawn: named in the day panel's note, and gold on the map.
        private readonly List<EncounterData> _newStops = new List<EncounterData>();

        private void OnEnable()
        {
            Core.EventBus.Subscribe<AllyRecruitedEvent>(OnAllyRecruited);
            Core.EventBus.Subscribe<LateStopAppearedEvent>(OnLateStopAppeared);
        }

        private void OnDisable()
        {
            Core.EventBus.Unsubscribe<AllyRecruitedEvent>(OnAllyRecruited);
            Core.EventBus.Unsubscribe<LateStopAppearedEvent>(OnLateStopAppeared);
        }

        private void OnLateStopAppeared(LateStopAppearedEvent e) => _newStops.Add(e.Encounter);

        private void OnAllyRecruited(AllyRecruitedEvent e) =>
            _newAllies.Add(string.IsNullOrEmpty(e.Ally.AllyName) ? e.Ally.name : e.Ally.AllyName);

        private void Start() => StartAndShow().Forget();

        private async UniTaskVoid StartAndShow()
        {
            // A run that ended in battle or was abandoned comes back here to be summed up, not to a new one.
            if (RunState.Current == null && SaveSystem.TakeEndedRun() is { } ended)
            {
                _dayActions?.Hide();
                FindFirstObjectByType<CampaignCity>()
                    ?.ShowBackdrop(ended.Run.Seed, _pool != null ? _pool.Travel : null, ended.Run.ClockMinute);
                await UniTask.WaitUntil(() => SceneLoader.Instance == null || !SceneLoader.Instance.IsCovered);
                ShowRunEnd(ended);
                return;
            }
            StartOrContinueRun();
            CampaignClockUI.SyncToRunTime();
            if (RunState.Current?.PendingBattle == null) // else the battle scene is loading
            {
                // The rest of a visit's time runs on the clock once the map is fully revealed, not under the cover.
                await UniTask.WaitUntil(() => SceneLoader.Instance == null || !SceneLoader.Instance.IsCovered);
                await ReturnFromLocation();
                RefreshView();
            }
        }

        /// <summary>A debate the player has fixed can be skipped at the door; anything else is entered straight away.</summary>
        private void EnterLocation(EncounterData location)
        {
            var state = RunState.Current;
            if (location is not BattleEncounterData debate || state == null || !state.CanSkip(debate) || !_controller.CanEnter(debate))
            {
                EnterLocation(location, skipDebate: false).Forget();
                return;
            }
            int gain = OutreachConfig.Current.PollRatingForWin.For(debate);
            _choice.Open(
                debate.LocalizedName,
                $"You can skip {state.FixedDebates} more {(state.FixedDebates == 1 ? "debate" : "debates")}.",
                null,
                null,
                new List<ChoicePopup.Choice>
                {
                    new ChoicePopup.Choice(
                        "Skip it",
                        $"You win: +{gain} Poll Rating here, and you pick its reward card. No Funds or ally.",
                        true,
                        () => Go(skip: true)
                    ),
                    new ChoicePopup.Choice("Debate anyway", "Win it yourself for the full reward. The fix keeps.", true, () => Go(skip: false)),
                    new ChoicePopup.Choice("Back", null, true, _choice.Close),
                },
                escapeCloses: true
            );

            void Go(bool skip)
            {
                _choice.Close();
                EnterLocation(location, skip).Forget();
            }
        }

        private async UniTaskVoid EnterLocation(EncounterData location, bool skipDebate)
        {
            if (!_controller.CanEnter(location))
            {
                _controller.Enter(location);
                RefreshView();
                return;
            }

            HideMapInput();
            var state = RunState.Current;
            int start = state != null ? state.PlanVisit(location).StartMinute : 0;
            if (!_controller.Enter(location, skipDebate: skipDebate))
            {
                RefreshView();
                return;
            }
            // Leaving for a battle or event: the camera glides onto the location and zooms in while the clock runs the
            // travel. A battle's scene load closes the iris over the same time; an event just opens over the map. The
            // visit's own time runs when the map pulls back out.
            if (state != null && (_controller.OpenEvent != null || state.PendingBattle != null))
            {
                float seconds =
                    state.PendingBattle != null ? LoadingScreen.CloseSeconds
                    : _mapView != null ? _mapView.ZoomInSeconds
                    : 0f;
                UniTask leave = UniTask.WhenAll(
                    CampaignClockUI.AnimateTo(start, seconds),
                    _mapView != null ? _mapView.ZoomInOn(location, seconds) : UniTask.CompletedTask
                );
                if (_controller.OpenEvent != null)
                    await leave;
            }
            if (_controller.OpenEvent == null && RunState.Current?.PendingBattle == null)
            {
                await CampaignClockUI.AnimatePending();
            }
            RefreshView();
        }

        // Back on the map after a visit: the camera pulls out from the location while the clock runs the visit's
        // hours over the same time. With no location to pull out from, the clock runs on its own.
        private UniTask ReturnFromLocation()
        {
            float seconds = _mapView != null ? _mapView.ZoomOutSeconds : 0f;
            if (seconds <= 0f)
                return CampaignClockUI.AnimatePending();
            return UniTask.WhenAll(CampaignClockUI.AnimatePending(seconds), _mapView.ZoomOut(seconds));
        }

        private async UniTaskVoid WaitAndRefresh()
        {
            _controller.Wait(15);
            await PassTime();
        }

        // Time was spent on the map itself: what it brought in arrives while the clock catches up.
        private async UniTask PassTime()
        {
            _controller.Advance();
            HideMapInput();
            await CampaignClockUI.AnimatePending();
            RefreshView();
        }

        private void HideMapInput()
        {
            _choice.Close();
            _card?.Show(null);
            _pins?.Show(null);
            _dayActions?.Hide();
        }

        /// <summary>The run in memory, else the saved one, else a new run with the inspector's origin and seed.</summary>
        private void StartOrContinueRun()
        {
            _controller.EnsureRun(_debugOrigin, _debugSeed, _maxHours);
            _controller.Arrive();
        }

        #endregion

        #region View

        private void RefreshView()
        {
            // Every rebuild follows a settled change, so it's the checkpoint. An event that's
            // open but unanswered is saved to reopen; once answered it isn't, or a resume could
            // choose again.
            _controller.Checkpoint();
            _card?.Show(null);
            _pins?.Show(null);
            _dayActions?.Hide();

            var state = RunState.Current;
            if (state == null)
                ShowRunEnd(SaveSystem.TakeEndedRun());
            else if (state.PendingCardChoice != null)
                ShowCardChoice(state.PendingCardChoice);
            else if (state.PendingAllyOffer.Count > 0)
                ShowAllyOffer(state.PendingAllyOffer);
            else if (_controller.OpenShop != null)
                ShowShop();
            else if (_controller.OpenEvent != null)
                ShowEvent();
            else if (_controller.OfferReward())
                ShowLevelUp(state);
            else
            {
                ShowMap(state);
                var next = _afterPicks;
                _afterPicks = null;
                next?.Invoke();
            }
        }

        private void ShowChoice(
            string title,
            string body,
            Sprite image,
            string result,
            params ChoicePopup.Choice[] choices
        ) => _choice.Open(title, body, image, result, choices);

        private static void MainMenu() => SceneLoader.Instance?.LoadScene("title");

        private void ShowRunEnd(EndedRun ended)
        {
            _choice.Close();
            if (ended == null || _summary == null)
                MainMenu();
            else
                _summary.Open(ended, _pool != null ? _pool.Days : ended.Run.Day, MainMenu);
        }

        private void ShowMap(RunState state)
        {
            if (_pool == null)
            {
                GameLogger.LogWarning(
                    "Campaign",
                    "No EncounterPool assigned on CampaignFlow.",
                    this
                );
                _choice.Close();
                return;
            }

            // The campaign runs to the pool's last day; past it the run is over. Without this
            // the player rolls into day 8 with nothing eligible and loops forever.
            if (_controller.FinishIfComplete()) // surviving every day wins the run
            {
                ShowRunEnd(SaveSystem.TakeEndedRun());
                return;
            }

            _choice.Close();

            // Today's locations are pins on the map. HQ isn't one: going home is End Day, offered at the end of the day.
            var pinned = state.TodaysLocations.FindAll(loc => loc != null && loc != Hq(state));
            _pins?.Show(pinned, _newStops);

            var notes = new List<string>();
            foreach (var stop in _newStops)
                notes.Add(
                    $"{(state.PlanVisit(stop).CanEnter ? "Just in" : "Out of reach")}: {stop.LocalizedName}, {CampaignTravelData.FormatClock(stop.OpeningMinute)} to {CampaignTravelData.FormatClock(stop.ClosingMinute)}"
                );
            _newStops.Clear();
            if (_workDone != null)
            {
                notes.Add(_workDone);
                _workDone = null;
            }
            if (_newAllies.Count > 0)
            {
                notes.Add($"Joined your campaign: {string.Join(", ", _newAllies)}");
                _newAllies.Clear();
            }
            if (pinned.Count == 0)
                notes.Add("Nothing on offer today. End the day to move on.");

            // On a boss day there is no ending the day: ending it IS facing the boss. Without this the finale is
            // skippable. Otherwise the day ends when its time runs out (RunState.DayCanEnd): until nothing else fits,
            // End Day is not offered, so the day can't be cut short for free; Wait burns the clock down.
            string end = null;
            var boss = state.UnresolvedBoss;
            if (boss != null)
            {
                end =
                    $"Face {(string.IsNullOrEmpty(boss.DisplayName) ? boss.name : boss.DisplayName)}";
                notes.Add(
                    "The finale: no travel or time cost, and the campaign can't end without it."
                );
            }
            else if (state.DayCanEnd())
                end = "End the day (HQ)";
            else
                notes.Add("The day ends at HQ once nothing else fits in your remaining time.");

            _dayActions.Show(state.MinutesRemaining >= 15, end, string.Join("\n", notes));

            var classes = SaveSystem.NewClasses();
            if (classes.Count > 0)
                ShowNewClasses(classes, () => OpenPollReport(state));
            else
                OpenPollReport(state);
        }

        // The day's first news. It counts as read once closed, so quitting with it open shows it again.
        private void OpenPollReport(RunState state)
        {
            if (state.PollReportDue && _polls != null)
                _polls.OpenMorning(() =>
                {
                    state.MarkPollReportRead();
                    _controller.Checkpoint();
                });
        }

        /// <summary>Classes this run just opened, on the morning it reached their day. Told once, when it is closed.</summary>
        private void ShowNewClasses(List<OriginType> classes, System.Action then)
        {
            var names = new List<string>();
            var pitches = new List<string>();
            Sprite portrait = null;
            foreach (var origin in classes)
                if (OriginDatabase.Shared.TryGet(origin, out var entry))
                {
                    names.Add(entry.DisplayName);
                    pitches.Add($"<b>{entry.DisplayName}</b>: {entry.Description}");
                    portrait = portrait != null ? portrait : entry.Portrait;
                }
            _choice.Open(
                $"Unlocked: {string.Join(", ", names)}",
                string.Join("\n", pitches) + "\nStart a new campaign from the main menu to play as them.",
                portrait,
                null,
                new[]
                {
                    new ChoicePopup.Choice(
                        "Back to the campaign",
                        null,
                        true,
                        () =>
                        {
                            SaveSystem.MarkUnlocksSeen(classes.ConvertAll(UnlockRules.SeenId));
                            _choice.Close();
                            then();
                        }
                    ),
                }
            );
        }

        private void ShowDistrict(DistrictData district) => ShowDistrict(district, null);

        /// <summary>
        /// A district's popup: its Poll Rating, what that gives in fights there, what tonight will take, and the ways
        /// to raise it, clean and dirty. <paramref name="result"/> says what the last one did.
        /// </summary>
        private void ShowDistrict(DistrictData district, string result)
        {
            var state = RunState.Current;
            if (state == null || state.PendingBattle != null || _controller.OpenEvent != null || _controller.OpenShop != null)
                return;

            var standing = state.StandingIn(district);
            var opinion = state.OpinionFromPollRating(district);
            var (notVisited, fade) = state.PollLossTonight(district);
            var lines = new List<string>
            {
                $"Poll Rating {standing.PollRating}: {standing.EarnedPollRating} earned, {standing.BoughtPollRating} bought",
                $"Fights here start with {opinion.Standard:+0;-0;+0} Opinion"
                    + (
                        opinion.Elite == opinion.Standard && opinion.Boss == opinion.Standard
                            ? null
                            : $" (elites {opinion.Elite:+0;-0;+0}, bosses {opinion.Boss:+0;-0;+0})"
                    ),
            };
            if (notVisited > 0)
                lines.Add($"Tonight: -{notVisited} unless you go there today");
            if (fade > 0)
                lines.Add($"Tonight: -{fade} as the bought rating fades");
            if (standing.TrollFarmMornings > 0)
                lines.Add(
                    $"Troll farm: +{OutreachConfig.Current.TrollFarmPollRating} each morning, {standing.TrollFarmMornings} more"
                );
            lines.Add($"Familiarity: {standing.Familiarity}");
            var rewards = OutreachConfig.Current.CommunityRewards;
            if (standing.Investments < rewards.Count && rewards[standing.Investments] is { } reward)
            {
                lines.Add($"Community reward {standing.Investments + 1} of {rewards.Count}: {reward.GetPlayerText()}");
                lines.Add(
                    state.InvestedToday ? "You've earned today's community reward. Come back tomorrow for this one."
                    : OutreachConfig.Current.DebateWinsInvest ? "Do community work or win a debate here to earn it. One community a day."
                    : "Do community work here to earn it. One community a day."
                );
            }
            _choice.Open(
                district.DisplayName,
                string.Join("\n", lines),
                null,
                result,
                new[]
                {
                    AdChoice(state, district),
                    CommunityWorkChoice(state, district),
                    PlayDirtyChoice(state, district),
                    new ChoicePopup.Choice("Back to the map", null, true, _choice.Close),
                },
                escapeCloses: true
            );
        }

        private ChoicePopup.Choice AdChoice(RunState state, DistrictData district)
        {
            var config = OutreachConfig.Current;
            int price = state.AdPrice(district);
            bool open = state.CanRunAd(district);
            return new ChoicePopup.Choice(
                $"Run ads: {NumberText.Pesos(price)}",
                open
                    ? $"+{config.AdPollRating} bought Poll Rating, fading {config.BoughtPollRatingDecayPerNight} a night. The next ad here today costs {NumberText.Pesos(price + config.AdPriceStep)}."
                    : $"You only have {NumberText.Pesos(state.Funds)}.",
                open,
                () => RunAd(district)
            );
        }

        private ChoicePopup.Choice CommunityWorkChoice(RunState state, DistrictData district)
        {
            var config = OutreachConfig.Current;
            bool here = state.CurrentDistrict == district;
            bool open = here && state.CanDoCommunityWork;
            return new ChoicePopup.Choice(
                $"Community work: {Duration(config.CommunityWorkMinutes)}",
                open ? $"+{config.CommunityWorkPollRating} earned Poll Rating. It doesn't fade.{FamiliarityNote(state, district)}"
                : here ? "Not enough time left today."
                : "You have to be in this district.",
                open,
                () => CommunityWork(district).Forget()
            );
        }

        private ChoicePopup.Choice PlayDirtyChoice(RunState state, DistrictData district)
        {
            bool here = state.CurrentDistrict == district;
            return new ChoicePopup.Choice(
                "Play dirty",
                here ? "Fast money and fast votes. Each move adds a Scandal to your deck." : "You have to be in this district.",
                here,
                () => ShowDirtyMoves(district, null)
            );
        }

        /// <summary>The dirty moves open in the district the player is in. <paramref name="result"/> says what the last one did.</summary>
        private void ShowDirtyMoves(DistrictData district, string result)
        {
            var state = RunState.Current;
            if (state == null || state.PendingBattle != null || _controller.OpenEvent != null || _controller.OpenShop != null)
                return;

            var choices = new List<ChoicePopup.Choice>();
            foreach (var move in OutreachConfig.Current.DirtyMoves)
                choices.Add(
                    new ChoicePopup.Choice(
                        move.Price > 0 ? $"{move.Name}: {NumberText.Pesos(move.Price)}" : move.Name,
                        state.PlayedDirtyToday(move) ? "You've already done this today."
                            : state.Funds < move.Price ? $"You only have {NumberText.Pesos(state.Funds)}."
                            : $"{RunOutcome.DescribeForPlayer(move.Outcomes).Replace("\n", ". ")}.",
                        state.CanPlayDirty(move),
                        () => PlayDirty(district, move).Forget()
                    )
                );
            choices.Add(new ChoicePopup.Choice("Back", null, true, () => ShowDistrict(district)));
            int scandals = state.ScandalCount;
            _choice.Open(
                $"Play dirty: {district.DisplayName}",
                $"You have {NumberText.Pesos(state.Funds)} and {scandals} {(scandals == 1 ? "Scandal" : "Scandals")} in your deck.\n"
                    + "Enemies hit harder for each one still in your hand when your turn ends, but each one also makes "
                    + "one more card in a debate's reward fit your build.",
                null,
                result,
                choices,
                escapeCloses: true
            );
        }

        private async UniTaskVoid PlayDirty(DistrictData district, DirtyMove move)
        {
            bool done = false;
            var cards = ShowDeckChange(() => done = _controller.PlayDirty(move));
            if (!done)
                return;
            _choice.Close();
            await cards;
            // The card or ally it offers is picked first; the moves reopen once the map is back.
            _afterPicks = () => ShowDirtyMoves(district, move.Result);
            RefreshView();
        }

        private static string FamiliarityNote(RunState state, DistrictData district)
        {
            var now = state.StandingIn(district).Familiarity;
            return now < Familiarity.Trusted && state.CanInvestIn(district) ? $" Familiarity rises to {now + 1}." : null;
        }

        private static string Duration(int minutes) =>
            minutes % CampaignTravelData.MINUTES_PER_HOUR != 0 ? $"{minutes} minutes"
            : minutes == CampaignTravelData.MINUTES_PER_HOUR ? "1 hour"
            : $"{minutes / CampaignTravelData.MINUTES_PER_HOUR} hours";

        // The popup stays up, so another ad is one press away.
        private void RunAd(DistrictData district)
        {
            if (!_controller.RunAd(district))
                return;
            // An open location card says what the rating gives in its fight.
            if (_card != null && _card.Location != null)
                _card.Show(_card.Location);
            ShowDistrict(district, $"The ads are out: +{OutreachConfig.Current.AdPollRating} Poll Rating.");
        }

        private async UniTaskVoid CommunityWork(DistrictData district)
        {
            if (!_controller.DoCommunityWork())
                return;
            _workDone = $"{district.DisplayName} saw you help: +{OutreachConfig.Current.CommunityWorkPollRating} Poll Rating.";
            await PassTime();
        }

        // End Day is going home to HQ: free (the overnight return costs nothing), it opens today's HQ event, whose
        // options each end the day. With no HQ event today it just ends the day. On a boss day it faces the boss.
        private async void EndDay()
        {
            var state = RunState.Current;
            if (state == null)
                return;
            var boss = state.UnresolvedBoss;
            var hq = Hq(state);
            var cards = UniTask.CompletedTask;
            if (boss != null)
                _controller.Enter(boss, chargeHours: false);
            else if (hq != null)
                _controller.Enter(hq, chargeHours: false);
            else
                cards = ShowDeckChange(_controller.EndDay);
            if (_controller.OpenEvent == null && state.PendingBattle == null)
            {
                HideMapInput();
                await cards;
                await CampaignClockUI.AnimatePending();
            }
            RefreshView();
        }

        private static EncounterData Hq(RunState state) =>
            state.TodaysLocations.Find(loc => loc is EventEncounterData { EndsDay: true });

        /// <summary>
        /// The card pick an outcome raised. Upgrading or removing a deck card has no cancel: it's the consequence of a
        /// choice the player already made, and <see cref="RunState.RequestCardChoice"/> refuses to open on an empty
        /// candidate list, so every picker shown has an answer. A new card can be skipped.
        /// </summary>
        private void ShowCardChoice(RunState.CardChoice choice)
        {
            _choice.Close();
            _shop.Close();
            var candidates = choice.Candidates.FindAll(card => card != null);
            bool skippable = choice.Kind == RunState.CardChoiceKind.Gain;
            _cardPicker.OpenSingle(
                choice.Prompt,
                candidates,
                "Choose",
                card => Pick(card).Forget(),
                skippable,
                previewFor: choice.Kind == RunState.CardChoiceKind.Upgrade ? CardData.UpgradePreview : null,
                cancelLabel: "Skip",
                goesWith: choice.Kind == RunState.CardChoiceKind.Remove ? RunState.Current.TiedTo : null
            );

            async UniTaskVoid Pick(CardData card)
            {
                if (card != null || skippable)
                {
                    GameLogger.LogInfo("Campaign", $"Card choice: '{(card != null ? card.CardName : "skipped")}'.", this);
                    await ShowDeckChange(() => RunState.Current.ResolveCardChoice(card));
                }
                RefreshView();
            }
        }

        /// <summary>The district the player just earned a reward in levels up on screen, then the reward's pick opens.</summary>
        private void ShowLevelUp(RunState state)
        {
            _choice.Close();
            var (district, number) = state.OfferedReward;
            _levelUp.Open(state, district, number, RefreshView);
        }

        /// <summary>A pick between allies. No skip: <see cref="AllyDatabase.Draw"/> never offers an empty list.</summary>
        private void ShowAllyOffer(List<AllyData> offer)
        {
            var choices = new List<ChoicePopup.Choice>();
            foreach (var ally in offer.ToArray())
            {
                if (ally == null)
                    continue;
                choices.Add(
                    new ChoicePopup.Choice(
                        ally.AllyName,
                        ally.Description,
                        true,
                        () =>
                        {
                            RunState.Current.ResolveAllyOffer(ally);
                            GameLogger.LogInfo(
                                "Campaign",
                                $"Ally chosen: '{ally.AllyName}'.",
                                this
                            );
                            RefreshView();
                        }
                    )
                );
            }
            _choice.Open("Choose an ally", RunState.Current.PendingAllyOfferReason, null, null, choices);
        }

        private void ShowEvent()
        {
            var openEvent = _controller.OpenEvent;
            string title = openEvent.LocalizedName;
            string body = RunState.Current?.NameTheStory(openEvent.LocalizedBody) ?? openEvent.LocalizedBody;
            void Leave() => LeaveEvent().Forget();

            async UniTaskVoid LeaveEvent()
            {
                HideMapInput();
                _controller.CloseEvent();
                _controller.Advance();
                if (RunState.Current?.PendingBattle == null)
                    await ReturnFromLocation();
                RefreshView();
            }

            if (_controller.ResultText != null)
            {
                ShowChoice(
                    title,
                    body,
                    openEvent.Image,
                    _controller.ResultText,
                    new ChoicePopup.Choice("Continue", null, true, Leave)
                );
                return;
            }

            if (openEvent.Options.Count == 0)
            {
                ShowChoice(
                    title,
                    body,
                    openEvent.Image,
                    "(no options authored)",
                    new ChoicePopup.Choice("Leave", null, true, Leave)
                );
                return;
            }

            // Locked options stay listed and unpressable, with the reason under them. Hiding them would make a gated
            // event read as a shorter event. An open option says only the extra time it takes: what it does is for
            // the result panel.
            var state = RunState.Current;
            var choices = new List<ChoicePopup.Choice>();
            foreach (var option in openEvent.Options)
            {
                if (option == null)
                    continue;
                choices.Add(
                    new ChoicePopup.Choice(
                        openEvent.LabelOf(option),
                        option.DescribeForChoice(state),
                        option.IsAvailable(state),
                        () => Choose(option).Forget()
                    )
                );
            }
            _choice.Open(title, body, openEvent.Image, null, choices);

            // Any card it gave, took or upgraded is shown, then its own hours run on the clock, then the result.
            async UniTaskVoid Choose(EventOption option)
            {
                int minute = state.ClockMinute;
                int day = state.Day;
                bool chosen = false;
                UniTask cards = ShowDeckChange(() => chosen = _controller.ChooseOption(option));
                if (!chosen)
                    return;
                _choice.Close();
                await cards;
                if (state.Day == day)
                    await CampaignClockUI.Advance(state.ClockMinute - minute);
                RefreshView();
            }
        }

        /// <summary>
        /// Runs <paramref name="change"/>, then plays what it did to the deck over the map: every way the campaign
        /// adds, removes or upgrades a card goes through here. Done when the last card has landed or burned.
        /// </summary>
        private UniTask ShowDeckChange(System.Action change)
        {
            var state = RunState.Current;
            var before = new List<CardData>(state.Deck);
            change();
            return _topBar != null ? _topBar.ShowDeckChanges(DeckDiff.Between(before, state.Deck)) : UniTask.CompletedTask;
        }

        /// <summary>Which shop screen is up. View state only: a resumed shop opens on its first screen.</summary>
        private enum ShopScreen
        {
            Hub,
            Cards,
            Allies,
            Shred,
        }

        private ShopScreen _shopScreen;
        private ShopEncounterData _shopShown; // the shop _shopScreen belongs to

        /// <summary>
        /// A shop with one section and no offers has no hub: it opens straight into that section,
        /// and backing out of the section leaves the shop.
        /// </summary>
        private static bool HasHub(ShopEncounterData shop) =>
            shop.Offers.Count > 0
            || (shop.CardStall != null ? 1 : 0)
                + (shop.AllyCounter != null ? 1 : 0)
                + (shop.Shredder != null ? 1 : 0)
                != 1;

        private void ShowShop()
        {
            ShopEncounterData shop = _controller.OpenShop;
            if (_shopShown != shop)
            {
                _shopShown = shop;
                _shopScreen =
                    HasHub(shop) ? ShopScreen.Hub
                    : shop.CardStall != null ? ShopScreen.Cards
                    : shop.AllyCounter != null ? ShopScreen.Allies
                    : ShopScreen.Shred;
            }
            // A section's card picker is answering; its callback refreshes once it closes.
            if (_cardPicker.IsOnStack)
                return;

            string title = shop.LocalizedName;
            switch (_shopScreen)
            {
                case ShopScreen.Cards:
                    ShowCardStall(shop, title);
                    break;
                case ShopScreen.Allies:
                    ShowAllyCounter(shop, title);
                    break;
                case ShopScreen.Shred:
                    ShowShredder(shop, title);
                    break;
                default:
                    ShowShopHub(shop, title);
                    break;
            }
        }

        private void OpenSection(ShopScreen screen)
        {
            _shopScreen = screen;
            RefreshView();
        }

        /// <summary>Back from a section: to the hub, or out of a shop that has none.</summary>
        private void BackFromSection()
        {
            if (HasHub(_controller.OpenShop))
                OpenSection(ShopScreen.Hub);
            else
                LeaveShop();
        }

        private void LeaveShop()
        {
            _shop.Close();
            _stall.Close();
            _choice.Close();
            _shopShown = null;
            _controller.CloseShop();
            _controller.Advance();
            RefreshView();
        }

        private void ShowShopHub(ShopEncounterData shop, string title)
        {
            _choice.Close();
            _stall.Close();
            RunState state = RunState.Current;

            var tiles = new List<ChoicePopup.Choice>();
            if (shop.CardStall != null)
            {
                var prices = state
                    .ShopCards.Where(c => c != null)
                    .Select(shop.CardStall.PriceOf)
                    .ToList();
                tiles.Add(
                    new ChoicePopup.Choice(
                        "Card Ukay-ukay",
                        prices.Count == 0
                            ? "Sold out"
                            : $"{prices.Count} cards · {NumberText.Pesos(prices.Min())}–{NumberText.Pesos(prices.Max())}",
                        prices.Count > 0,
                        () => OpenSection(ShopScreen.Cards)
                    )
                );
            }
            if (shop.AllyCounter != null)
            {
                int count = state.ShopAllies.Count(a => a != null);
                tiles.Add(
                    new ChoicePopup.Choice(
                        "Hire an Ally",
                        count == 0 ? "No one for hire" : $"{count} for hire",
                        count > 0,
                        () => OpenSection(ShopScreen.Allies)
                    )
                );
            }
            if (shop.Shredder != null)
            {
                int price = shop.Shredder.Price;
                tiles.Add(
                    new ChoicePopup.Choice(
                        "Remove a Card",
                        !_controller.CanShred ? "Used"
                            : state.Funds < price ? $"Need {NumberText.Pesos(price)}"
                            : $"{NumberText.Pesos(price)} · Shred one card",
                        _controller.CanShred && state.Funds >= price && state.GetRemovableCards().Count > 0,
                        () => OpenSection(ShopScreen.Shred)
                    )
                );
            }

            var choices = new List<ChoicePopup.Choice>();
            foreach (ShopOffer offer in shop.Offers)
            {
                if (offer == null)
                    continue;
                bool sold = _controller.OfferSold(offer);
                bool canApply = offer.CanApply(state);
                bool validPrice = offer.Price > 0;
                bool affordable = state.Funds >= offer.Price;
                string detail = $"{NumberText.Pesos(offer.Price)} — {offer.Description}";
                if (sold)
                    detail = "Sold";
                else if (!validPrice)
                    detail = "Invalid price";
                else if (!canApply)
                    detail = "No eligible item in your deck";
                else if (!affordable)
                    detail = $"Need {NumberText.Pesos(offer.Price)} · You have {NumberText.Pesos(state.Funds)}";

                choices.Add(
                    new ChoicePopup.Choice(
                        offer.DisplayName,
                        detail,
                        !sold && validPrice && canApply && affordable,
                        () =>
                        {
                            ShowDeckChange(() => _controller.Purchase(offer)).Forget();
                            RefreshView();
                        }
                    )
                );
            }
            choices.Add(
                new ChoicePopup.Choice("Leave shop", "Return to the campaign map.", true, LeaveShop)
            );

            _shop.Open(title, shop.Body, state.Funds, tiles, choices);
        }

        private void ShowCardStall(ShopEncounterData shop, string title)
        {
            _shop.Close();
            _choice.Close();
            RunState state = RunState.Current;
            if (state.ShopCards.All(c => c == null))
            {
                _stall.Close();
                BackFromSection();
                return;
            }
            _stall.Open(
                $"{title} · Card Ukay-ukay",
                state.Funds,
                shop.CardStall.Crate(state, shop.ID),
                shop.CardStall.Bins,
                shop.CardStall.PriceOf,
                slot =>
                {
                    ShowDeckChange(() => _controller.BuyCard(slot)).Forget();
                    RefreshView();
                },
                BackFromSection
            );
        }

        private void ShowAllyCounter(ShopEncounterData shop, string title)
        {
            _shop.Close();
            _stall.Close();
            RunState state = RunState.Current;
            if (state.ShopAllies.Count == 0)
            {
                _choice.Close();
                BackFromSection();
                return;
            }

            var choices = new List<ChoicePopup.Choice>();
            foreach (var ally in state.ShopAllies.ToArray())
            {
                if (ally == null)
                    continue;
                int price = shop.AllyCounter.PriceOf(ally);
                bool affordable = state.Funds >= price;
                choices.Add(
                    new ChoicePopup.Choice(
                        $"Hire {ally.AllyName} — {NumberText.Pesos(price)}",
                        affordable ? ally.Description : $"Need {NumberText.Pesos(price)} · {ally.Description}",
                        affordable,
                        () =>
                        {
                            _controller.HireAlly(ally);
                            RefreshView();
                        }
                    )
                );
            }
            choices.Add(
                new ChoicePopup.Choice(
                    "Back",
                    HasHub(shop) ? "Back to the shop." : "Leave the shop.",
                    true,
                    BackFromSection
                )
            );
            _choice.Open(
                $"{title} · Hire an Ally",
                $"Choose one ally. Wallet {NumberText.Pesos(state.Funds)}",
                null,
                null,
                choices
            );
        }

        private void ShowShredder(ShopEncounterData shop, string title)
        {
            _shop.Close();
            _stall.Close();
            _choice.Close();
            RunState state = RunState.Current;
            int price = shop.Shredder.Price;
            if (!_controller.CanShred || state.GetRemovableCards().Count == 0)
            {
                BackFromSection();
                return;
            }
            _cardPicker.OpenSingle(
                $"{title} · Remove a Card · Wallet {NumberText.Pesos(state.Funds)}",
                state.GetRemovableCards(),
                "Shred",
                card =>
                {
                    if (card != null)
                        ShowDeckChange(() => _controller.Shred(card)).Forget();
                    BackFromSection();
                },
                skippable: true,
                confirmFor: _ =>
                    state.Funds >= price ? ($"Shred — {NumberText.Pesos(price)}", true) : ($"Need {NumberText.Pesos(price)}", false),
                goesWith: state.TiedTo
            );
        }

        #endregion
    }
}
