using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Utilities;

namespace Crookedile.Gameplay.Campaign
{
    /// <summary>
    /// The campaign map's rules with no UI: drawing the day, entering encounters, event choices,
    /// chains, ending the day, the save checkpoint and the end of the run. A view reads
    /// <see cref="RunState.Current"/> and this, and forwards clicks; it never changes the run itself.
    /// The playtest harness drives the same calls with <c>saves</c> off, so a bot never writes the
    /// player's save.
    /// </summary>
    [Debuggable("Campaign", LogLevel.Info)]
    public sealed class CampaignController
    {
        private readonly EncounterPoolData _pool;
        private readonly int _locationsPerDay;
        private readonly int _eventsPerDay;
        private readonly bool _saves;
        private readonly Action<BattleEncounterData> _startBattle;

        /// <param name="startBattle">Leaves for the battle once it's set up and saved (a scene load in play).</param>
        /// <param name="eventsPerDay">Maximum paid event visits available each day.</param>
        /// <param name="saves">Checkpoint and end runs through <see cref="SaveSystem"/>. Off for the bot harness.</param>
        public CampaignController(
            EncounterPoolData pool,
            int locationsPerDay,
            Action<BattleEncounterData> startBattle,
            int eventsPerDay = 5,
            bool saves = true
        )
        {
            _pool = pool;
            _locationsPerDay = locationsPerDay;
            _eventsPerDay = Math.Max(0, eventsPerDay);
            _startBattle = startBattle;
            _saves = saves;
        }

        /// <summary>Non-null while an event is open. The map stays visible behind it.</summary>
        public EventEncounterData OpenEvent { get; private set; }

        /// <summary>The chosen option's result text, held until the event closes; null until a choice.</summary>
        public string ResultText { get; private set; }

        /// <summary>Non-null while a shop is open.</summary>
        public ShopEncounterData OpenShop { get; private set; }

        /// <summary>True once the run has outlived the pool's last day: surviving every day wins.</summary>
        public bool IsComplete =>
            _pool != null && RunState.Current is { } run && run.Day > _pool.Days;

        /// <summary>
        /// Makes sure there is a run: the one in memory (back from a battle), else the active
        /// profile's saved run (reopening its event or shop), else a new one.
        /// </summary>
        public void EnsureRun(OriginType origin, int seed, int maxHours)
        {
            if (RunState.Current == null)
            {
                if (SaveSystem.HasRunInProgress && SaveSystem.ContinueRun(_pool, out var openEvent, out var openShop) != null)
                {
                    Open(openEvent);
                    Open(openShop);
                }
                else
                    SaveSystem.StartNewRun(origin, seed, maxHours);
            }
            RunState.Current.ConfigureTravel(_pool != null ? _pool.Travel : null);
        }

        /// <summary>
        /// Entering the map: a run saved on the way into a battle restarts that round (keeping the
        /// rounds already won); otherwise a chain from the last encounter resolves, or the day draws.
        /// </summary>
        public void Arrive()
        {
            var battle = RunState.Current?.PendingBattle;
            if (battle != null)
                StartBattle(battle, resume: true);
            else
                Advance();
        }

        /// <summary>
        /// After anything resolves: a visit a blackmailer held up goes ahead, else a chained encounter is entered
        /// for free (a consequence, not a choice); otherwise today's locations are drawn if they haven't been.
        /// </summary>
        public void Advance()
        {
            if (BeginHeldUpVisit())
                return;
            var state = RunState.Current;
            if (state?.NextEncounter != null)
            {
                var chained = state.NextEncounter;
                state.ClearNextEncounter();
                GameLogger.LogInfo<CampaignController>($"Chaining into '{chained.name}'.");
                if (!Enter(chained, chargeHours: false))
                    DrawToday();
                return;
            }
            DrawToday();
        }

        /// <summary>
        /// Draws today's locations once per day and keeps them on the run, so a return from battle restores them.
        /// Every call also adds the guaranteed encounters whose requirements have come true since the draw, and the
        /// late stops whose time has come.
        /// </summary>
        public void DrawToday()
        {
            var state = RunState.Current;
            if (state == null || _pool == null)
                return;
            if (state.TodaysLocationsDay != state.Day)
            {
                state.SetTodaysLocations(
                    state.Day,
                    _pool.DrawMorning(
                        state.Day,
                        _locationsPerDay,
                        state.Seed,
                        state.VisitedLocationIds,
                        state
                    ),
                    _pool.DrawLateStops(state.Day, state.Seed, state.VisitedLocationIds, state)
                );
                GameLogger.LogInfo<CampaignController>(
                    $"Day {state.Day}: drew {state.TodaysLocations.Count} location(s) from '{_pool.name}'."
                );
            }
            foreach (var encounter in _pool.GuaranteedNow(state).ToList())
                state.AddTodaysLocation(encounter);

            bool eventsLeft = state.EventsVisitedToday < _eventsPerDay;
            if (!eventsLeft)
                state.RemoveNonDayEndingEvents();
            // Before the replacement roll: a stop the player saved hours for beats a filler event.
            state.RevealLateStops(eventsLeft);
            if (eventsLeft)
                EnsureRolledEvent(state);
        }

        private void EnsureRolledEvent(RunState state)
        {
            bool hasAffordableEvent = state.TodaysLocations.Exists(location =>
                location is EventEncounterData && state.PlanVisit(location).CanEnter
            );
            if (hasAffordableEvent)
                return;

            List<string> offeredEventIds = state
                .TodaysLocations.Where(location => location is EventEncounterData)
                .Select(location => location.ID)
                .ToList();
            var rolled = _pool.RollEventForDay(
                state.Day,
                state.Seed,
                state,
                state.EventsVisitedToday,
                offeredEventIds
            );
            if (rolled == null)
                return;
            state.AddTodaysLocation(rolled);
            GameLogger.LogInfo<CampaignController>(
                $"Day {state.Day}: rolled an available event '{rolled.name}'."
            );
        }

        /// <summary>
        /// Commits to an encounter: marks it visited, spends its time unless
        /// <paramref name="chargeHours"/> is false (a chain, HQ, the boss), then starts the battle or
        /// opens the event or shop. A free encounter still counts as visited, or once-per-run entries reached
        /// by a chain would be redrawn. A place on the map may have a blackmailer waiting (<see cref="Shakedown"/>):
        /// their event opens first and the visit follows it. False when it can't be entered.
        /// </summary>
        public bool Enter(EncounterData encounter, bool chargeHours = true, bool skipDebate = false)
        {
            var state = RunState.Current;
            if (state == null || encounter == null)
                return false;
            if (
                encounter is EventEncounterData { EndsDay: false }
                && state.EventsVisitedToday >= _eventsPerDay
            )
                return false;
            if (
                encounter is not EventEncounterData
                && encounter is not BattleEncounterData
                && encounter is not ShopEncounterData
            )
            {
                GameLogger.LogWarning<CampaignController>($"Unsupported encounter '{encounter.name}'.");
                return false;
            }
            if (encounter is BattleEncounterData { Session: null })
            {
                GameLogger.LogWarning<CampaignController>($"'{encounter.name}' has no battle session.");
                return false;
            }

            // Only a place the player picked off the map can have someone waiting; a chain never does.
            bool fromMap = state.TodaysLocations.Contains(encounter);
            if (chargeHours)
            {
                if (!state.TryVisit(encounter))
                {
                    GameLogger.LogWarning<CampaignController>(
                        $"Cannot enter '{encounter.name}': {state.PlanVisit(encounter).BlockedReason}"
                    );
                    return false;
                }
            }
            else
            {
                state.MarkVisited(encounter.ID);
                state.RemoveTodaysLocation(encounter);
                if (encounter is EventEncounterData chainedEvent)
                    state.RecordEventVisit(chainedEvent);
            }

            var shakedown = fromMap ? state.RollShakedown(encounter) : null;
            if (shakedown != null)
            {
                state.HoldUp(encounter, skipDebate);
                GameLogger.LogInfo<CampaignController>($"'{shakedown.name}' holds up '{encounter.name}'.");
                Open(shakedown);
                Checkpoint();
                return true;
            }
            Begin(encounter, skipDebate);
            return true;
        }

        /// <summary>Starts the visit a blackmailer held up, once they've been answered. False when there is none.</summary>
        public bool BeginHeldUpVisit()
        {
            var state = RunState.Current;
            if (state?.HeldUpVisit == null)
                return false;
            Begin(state.ReleaseHeldUpVisit(out bool skips), skips);
            return true;
        }

        /// <summary>Starts a battle, or opens an event or shop, whose time is already spent.</summary>
        private void Begin(EncounterData encounter, bool skipDebate)
        {
            var state = RunState.Current;
            if (encounter is BattleEncounterData fixedDebate && skipDebate && state.CanSkip(fixedDebate))
            {
                state.SkipDebate(fixedDebate);
                GameLogger.LogInfo<CampaignController>($"Skipped fixed debate '{fixedDebate.name}'.");
                Checkpoint();
            }
            else if (encounter is BattleEncounterData battle)
                StartBattle(battle);
            else if (encounter is EventEncounterData evt)
                Open(evt);
            else
            {
                var shop = (ShopEncounterData)encounter;
                // Every visit finds fresh stock: what sold last time is for sale again.
                state.ClearFlag(shop.ShreddedFlag);
                foreach (var offer in shop.Offers)
                    state.ClearFlag(shop.SoldFlag(offer));
                state.SetShopStock(shop.CardStall?.Roll(state), shop.AllyCounter?.Roll(state));
                Open(shop);
            }
        }

        /// <summary>Buys the stall card in <paramref name="slot"/>, adds it to the deck and leaves the slot empty.</summary>
        public bool BuyCard(int slot)
        {
            var state = RunState.Current;
            CardStall stall = OpenShop?.CardStall;
            if (stall == null || slot < 0 || slot >= state.ShopCards.Count)
                return false;
            CardData card = state.ShopCards[slot];
            int price = stall.PriceOf(card);
            if (card == null || state.Funds < price)
                return false;

            state.Pay(price);
            state.AddCardToDeck(card);
            state.ShopCards[slot] = null;
            GameLogger.LogInfo<CampaignController>($"Bought card '{card.CardName}' for {NumberText.Pesos(price)}.");
            Checkpoint();
            return true;
        }

        /// <summary>Hires one ally from the board. Hiring closes the board.</summary>
        public bool HireAlly(AllyData ally)
        {
            var state = RunState.Current;
            AllyCounter counter = OpenShop?.AllyCounter;
            if (counter == null || ally == null || !state.ShopAllies.Contains(ally))
                return false;
            int price = counter.PriceOf(ally);
            if (state.Funds < price)
                return false;

            state.Pay(price);
            state.ShopAllies.Clear();
            state.RecruitAlly(ally);
            GameLogger.LogInfo<CampaignController>($"Hired '{ally.AllyName}' for {NumberText.Pesos(price)}.");
            Checkpoint();
            return true;
        }

        /// <summary>True while the open shop's shredder can still be used.</summary>
        public bool CanShred =>
            OpenShop?.Shredder != null && RunState.Current is { } state && !state.HasFlag(OpenShop.ShreddedFlag);

        /// <summary>Removes a deck card the player already picked, then charges. Once per visit.</summary>
        public bool Shred(CardData card)
        {
            var state = RunState.Current;
            if (!CanShred || card == null || !state.Deck.Contains(card))
                return false;
            int price = OpenShop.Shredder.Price;
            if (state.Funds < price)
                return false;

            state.Pay(price);
            state.RemoveCardFromDeck(card);
            state.SetFlag(OpenShop.ShreddedFlag);
            GameLogger.LogInfo<CampaignController>($"Shredded '{card.CardName}' for {NumberText.Pesos(price)}.");
            Checkpoint();
            return true;
        }

        /// <summary>Charges an offer once and applies its effects. Sold state uses the run's saved flags.</summary>
        public bool Purchase(ShopOffer offer)
        {
            var state = RunState.Current;
            if (state == null || OpenShop == null || offer == null || !OpenShop.Offers.Contains(offer))
                return false;

            string soldFlag = OpenShop.SoldFlag(offer);
            if (state.HasFlag(soldFlag) || offer.Price <= 0 || state.Funds < offer.Price || !offer.CanApply(state))
                return false;

            state.Pay(offer.Price);
            state.SetFlag(soldFlag);
            offer.Apply(state);
            GameLogger.LogInfo<CampaignController>($"Bought '{offer.DisplayName}' for {NumberText.Pesos(offer.Price)}.");
            Checkpoint();
            return true;
        }

        public bool OfferSold(ShopOffer offer) =>
            OpenShop != null && offer != null && RunState.Current?.HasFlag(OpenShop.SoldFlag(offer)) == true;

        public void CloseShop()
        {
            OpenShop = null;
            RunState.Current?.SetShopStock(null, null);
        }

        /// <summary>
        /// Sets up the battle's rounds (keeping the rounds already won on a resume), saves on the way
        /// in so quitting mid-battle restarts it, then leaves for it.
        /// </summary>
        public void StartBattle(BattleEncounterData battle, bool resume = false)
        {
            var state = RunState.Current;
            if (!resume || state.BattleQueue == null)
            {
                state.StartEncounter(battle.Session.BuildBattleQueue());
                if (_saves)
                    SaveSystem.ClearBattleLog(); // a fresh battle has no decisions to replay
            }
            state.SetPendingBattle(battle);
            Checkpoint();
            GameLogger.LogInfo<CampaignController>($"Entering battle '{battle.name}'.");
            _startBattle?.Invoke(battle);
        }

        /// <summary>
        /// Applies an option of the open event and holds its result text. Refuses a locked option:
        /// its outcomes would apply silently and can't be undone. False when refused.
        /// </summary>
        public bool ChooseOption(EventOption option)
        {
            var state = RunState.Current;
            if (OpenEvent == null || ResultText != null || option == null || !option.IsAvailable(state))
            {
                GameLogger.LogWarning<CampaignController>(
                    $"Blocked option '{option?.Label}' ({option?.DescribeForChoice(state)})."
                );
                return false;
            }
            option.Apply(state);
            string story = OpenEvent.ResultTextOf(option);
            string changes = RunOutcome.DescribeForPlayer(option.Outcomes);
            ResultText =
                string.IsNullOrEmpty(story) ? (changes.Length > 0 ? changes : "(no result text authored)")
                : changes.Length > 0 ? $"{story}\n\n{changes}"
                : story;
            GameLogger.LogInfo<CampaignController>($"Chose '{option.Label}' — {option.DescribeOutcomes()}");
            return true;
        }

        /// <summary>
        /// Closes the open event. A choice that left Credibility at 0 ends the run, the same as a
        /// lost battle. Call <see cref="Advance"/> after, to follow a chain the choice set up.
        /// </summary>
        public void CloseEvent()
        {
            var closed = OpenEvent;
            OpenEvent = null;
            ResultText = null;
            if (_saves && RunState.Current is { Credibility: <= 0 })
                SaveSystem.EndRun(RunEnding.LostCredibility, closed);
        }

        /// <summary>Ends the day. On a boss day that is facing the boss instead, which <see cref="Advance"/> enters.</summary>
        public void EndDay()
        {
            RunState.Current?.AdvanceDay();
            GameLogger.LogInfo<CampaignController>($"Day advanced to {RunState.Current?.Day}.");
            Advance();
        }

        /// <summary>Burns clock time on the map.</summary>
        public void Wait(int minutes) => RunState.Current?.TrySpendMinutes(minutes);

        /// <summary>
        /// Before the map opens: puts up the next community reward the player has earned. True while a pick is
        /// waiting for the player.
        /// </summary>
        public bool OfferReward()
        {
            var state = RunState.Current;
            return state != null
                && _pool != null
                && state.Day <= _pool.Days
                && state.PendingBattle == null
                && state.OfferCommunityReward();
        }

        /// <summary>Buys an ad in a district, from anywhere. False when it can't be bought.</summary>
        public bool RunAd(DistrictData district)
        {
            var state = RunState.Current;
            int price = state?.AdPrice(district) ?? 0;
            if (state == null || !state.TryRunAd(district))
                return false;
            GameLogger.LogInfo<CampaignController>($"Ran an ad in '{district.name}' for {NumberText.Pesos(price)}.");
            Checkpoint();
            return true;
        }

        /// <summary>Does a dirty move in the district the player is in. False when it can't be done.</summary>
        public bool PlayDirty(DirtyMove move)
        {
            var state = RunState.Current;
            if (state == null || !state.TryPlayDirty(move))
                return false;
            GameLogger.LogInfo<CampaignController>(
                $"Played dirty in '{state.CurrentDistrict.name}': {move.Name}. Scandals in the deck: {state.ScandalCount}."
            );
            Checkpoint();
            return true;
        }

        /// <summary>
        /// Spends hours on community work where the player is. Time passes, so call <see cref="Advance"/> after it, as
        /// after <see cref="Wait"/>. False when it can't be done.
        /// </summary>
        public bool DoCommunityWork()
        {
            var state = RunState.Current;
            if (state == null || !state.TryCommunityWork())
                return false;
            GameLogger.LogInfo<CampaignController>($"Did community work in '{state.CurrentDistrict.name}'.");
            return true;
        }

        /// <summary>
        /// Ends the run as a win once every day is survived. Returns true when it did; the run
        /// is gone afterwards.
        /// </summary>
        public bool FinishIfComplete()
        {
            if (!IsComplete)
                return false;
            if (_saves)
                SaveSystem.EndRun(RunEnding.Won);
            return true;
        }

        /// <summary>Preflights an encounter so a view can animate travel before committing the visit.</summary>
        public bool CanEnter(EncounterData encounter, bool chargeHours = true)
        {
            var state = RunState.Current;
            if (state == null || encounter == null || !state.TodaysLocations.Contains(encounter))
                return false;
            if (
                encounter is EventEncounterData { EndsDay: false }
                && state.EventsVisitedToday >= _eventsPerDay
            )
                return false;
            if (
                encounter is not EventEncounterData
                && encounter is not BattleEncounterData
                && encounter is not ShopEncounterData
            )
                return false;
            if (encounter is BattleEncounterData { Session: null })
                return false;
            return !chargeHours || state.PlanVisit(encounter).CanEnter;
        }

        /// <summary>
        /// Saves the run with an unanswered event or open shop ready to resume.
        /// </summary>
        public void Checkpoint()
        {
            if (_saves)
                SaveSystem.Checkpoint(
                    OpenEvent != null && ResultText == null ? OpenEvent.ID : null,
                    OpenShop?.ID
                );
        }

        private void Open(EventEncounterData evt)
        {
            OpenEvent = evt;
            ResultText = null;
            OpenShop = null;
        }

        private void Open(ShopEncounterData shop)
        {
            OpenShop = shop;
            OpenEvent = null;
            ResultText = null;
        }
    }
}
