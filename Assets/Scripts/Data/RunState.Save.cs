using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Save;

namespace Crookedile.Data
{
    /// <summary>Converting a run to and from its save data (<see cref="RunSaveData"/>).</summary>
    public partial class RunState
    {
        // Set by Restore: ConfigureTravel then keeps the saved clock and resolves this district.
        private bool _isRestored;
        private string _restoredDistrictName;

        /// <summary>Starts this run's unlock snapshot. Call once, when the run starts.</summary>
        public void SetUnlockedContent(IEnumerable<string> contentIds) =>
            UnlockedContent = new HashSet<string>(contentIds ?? new string[0]);

        /// <summary>Starts this run's snapshot of the profile's counters. Call once, when the run starts.</summary>
        public void SetCountersAtStart(IDictionary<string, int> counters) =>
            CountersAtStart = new Dictionary<string, int>(counters);

        /// <summary>
        /// The run as save data. <paramref name="openEventId"/> is an unanswered event, and
        /// <paramref name="openShopId"/> is a shop that should reopen on Continue.
        /// </summary>
        public RunSaveData ToSaveData(string openEventId = null, string openShopId = null)
        {
            var data = new RunSaveData
            {
                SavedUtcTicks = System.DateTime.UtcNow.Ticks,
                Origin = (int)Origin,
                IsCampaignRun = IsCampaignRun,
                Seed = Seed,
                RngState = Rng != null ? Rng.GetState() : new uint[4],
                Funds = Funds,
                Credibility = Credibility,
                MaxHours = MaxHours,
                Day = Day,
                MinutesRemaining = MinutesRemaining,
                ElapsedMinutes = ElapsedMinutes,
                EventsVisitedToday = EventsVisitedToday,
                DistrictName = CurrentDistrict != null ? CurrentDistrict.name : null,
                AllyIds = new List<string>(),
                VisitedLocationIds = new List<string>(VisitedLocationIds),
                Flags = new List<string>(Flags),
                TodaysLocationsDay = TodaysLocationsDay,
                TodaysLocationIds = new List<string>(),
                LateStopIds = LateStops.Where(stop => stop != null).Select(stop => stop.ID).ToList(),
                PendingBattleId = PendingBattle != null ? PendingBattle.ID : null,
                NextEncounterId = NextEncounter != null ? NextEncounter.ID : null,
                OpenEventId = openEventId,
                OpenShopId = openShopId,
                NextBattleHostility = NextBattleHostility,
                FixedDebates = FixedDebates,
                HeldUpVisitId = HeldUpVisit != null ? HeldUpVisit.ID : null,
                HeldUpVisitSkips = HeldUpVisitSkips,
                BlackmailingAllyId = BlackmailingAlly != null ? BlackmailingAlly.Id : null,
                StoryHeldId = StoryHeld != null ? StoryHeld.ID : null,
                HushMoneyPaid = HushMoneyPaid,
                LastShakedownDay = _lastShakedownDay,
                NextBattleCardIds = _nextBattleCards.Select(card => card.ID).ToList(),
                CurrentBattleIndex = CurrentBattleIndex,
                UnlockedContent = new List<string>(UnlockedContent),
                RunCounters = new Dictionary<string, int>(RunCounters),
                CountersAtStart = new Dictionary<string, int>(CountersAtStart),
                CardsSinceRare = CardsSinceRare,
                MaxCredibilityBonus = MaxCredibilityBonus,
            };

            foreach (var card in Deck)
                if (card != null)
                    data.Deck.Add(
                        new RunSaveData.CardEntry { Id = card.ID, Upgraded = card.IsUpgraded }
                    );
            // Deck.Add above skips nulls, so index the saved deck, not Deck.
            var savedDeck = Deck.Where(card => card != null).ToList();
            foreach (var (scandal, tied) in _ties)
                data.Ties.Add((savedDeck.IndexOf(scandal), savedDeck.IndexOf(tied)));
            foreach (var (card, diesOn) in _stories)
                data.Stories.Add((card.ID, diesOn));
            foreach (var ally in Allies)
                if (ally != null)
                    data.AllyIds.Add(ally.Id);
            foreach (var ally in PendingAllyOffer)
                if (ally != null)
                    data.PendingAllyOfferIds.Add(ally.Id);
            data.PendingAllyOfferReason = PendingAllyOfferReason;
            foreach (var card in ShopCards)
                data.ShopCardIds.Add(card != null ? card.ID : null);
            foreach (var ally in ShopAllies)
                if (ally != null)
                    data.ShopAllyIds.Add(ally.Id);
            WriteOutreach(data);
            foreach (var location in TodaysLocations)
                if (location != null)
                    data.TodaysLocationIds.Add(location.ID);
            if (PendingCardChoice != null)
            {
                data.PendingCardChoiceKind = (int)PendingCardChoice.Kind;
                data.PendingCardChoicePrompt = PendingCardChoice.Prompt;
                if (PendingCardChoice.Kind == CardChoiceKind.Gain)
                {
                    data.PendingCardChoiceCardIds.AddRange(PendingCardChoice.Candidates.Select(card => card.ID));
                    data.PendingCardChoiceUpgraded = PendingCardChoice.Candidates.Exists(card => card.IsUpgraded);
                }
                // Deck.Add above skips nulls, so index the saved deck, not Deck.
                var saved = new List<CardData>(Deck);
                saved.RemoveAll(c => c == null);
                foreach (var card in PendingCardChoice.Candidates)
                {
                    int index = saved.IndexOf(card);
                    if (index >= 0)
                        data.PendingCardChoiceDeckIndices.Add(index);
                }
            }

            if (BattleQueue != null)
            {
                data.BattleQueue = new List<List<string>>();
                foreach (var round in BattleQueue)
                {
                    var ids = new List<string>();
                    if (round != null)
                        foreach (var enemy in round)
                            if (enemy != null)
                                ids.Add(enemy.ID);
                    data.BattleQueue.Add(ids);
                }
            }
            return data;
        }

        /// <summary>
        /// Rebuilds a run from save data and makes it <see cref="Current"/>. Content that no
        /// longer resolves (a cut card or encounter) is dropped and listed in
        /// <paramref name="missing"/>, never fatal. <paramref name="openEvent"/> and
        /// <paramref name="openShop"/> are panels to reopen, or null. Call
        /// <see cref="ConfigureTravel"/> afterwards, as for a new run.
        /// </summary>
        public static RunState Restore(
            RunSaveData data,
            SaveContent content,
            out EventEncounterData openEvent,
            out List<string> missing
        ) => Restore(data, content, out openEvent, out _, out missing);

        public static RunState Restore(
            RunSaveData data,
            SaveContent content,
            out EventEncounterData openEvent,
            out ShopEncounterData openShop,
            out List<string> missing
        )
        {
            var lost = new List<string>();
            var run = new RunState
            {
                _isRestored = true,
                _restoredDistrictName = data.DistrictName,
                Origin = (OriginType)data.Origin,
                IsCampaignRun = data.IsCampaignRun,
                Seed = data.Seed,
                Rng = new RunRng(data.RngState),
                Funds = data.Funds,
                Credibility = data.Credibility,
                MaxHours = data.MaxHours,
                Day = data.Day,
                MinutesRemaining = data.MinutesRemaining,
                ElapsedMinutes = data.ElapsedMinutes,
                Deck = new List<CardData>(),
                Allies = new List<AllyData>(),
                VisitedLocationIds = new HashSet<string>(data.VisitedLocationIds),
                Flags = new HashSet<string>(data.Flags),
                NextBattleHostility = data.NextBattleHostility,
                CurrentBattleIndex = data.CurrentBattleIndex,
                UnlockedContent = new HashSet<string>(data.UnlockedContent),
                RunCounters = new Dictionary<string, int>(data.RunCounters),
                CountersAtStart = new Dictionary<string, int>(data.CountersAtStart),
                CardsSinceRare = data.CardsSinceRare,
                MaxCredibilityBonus = data.MaxCredibilityBonus,
            };

            // A run saved before the scripted Day 1 existed is already playing the normal one.
            if (data.Version < 12)
                run.SetFlag(INTRO_SKIPPED_FLAG);

            bool deckIntact = true;
            foreach (var entry in data.Deck)
            {
                var card = content.Card(entry.Id);
                if (card == null)
                {
                    lost.Add($"card {entry.Id}");
                    deckIntact = false;
                    continue;
                }
                run.Deck.Add(
                    entry.Upgraded && card.CanUpgrade ? card.CreateUpgradedInstance() : card
                );
            }

            run.FixedDebates = data.FixedDebates;
            run.HushMoneyPaid = data.HushMoneyPaid;
            run._lastShakedownDay = data.LastShakedownDay;
            run.BlackmailingAlly = content.Ally(data.BlackmailingAllyId);
            run.StoryHeld = data.StoryHeldId != null ? content.Card(data.StoryHeldId) : null;
            foreach (var id in data.NextBattleCardIds)
                run.AddNextBattleCard(content.Card(id));
            foreach (var (id, diesOn) in data.Stories)
                if (content.Card(id) is { } story)
                    run._stories.Add((story, diesOn));
            // A cut card shifts the deck indices, so the ties can't be trusted then; they're dropped.
            if (deckIntact)
                foreach (var (scandal, tied) in data.Ties)
                    if (scandal >= 0 && scandal < run.Deck.Count && tied >= 0 && tied < run.Deck.Count)
                        run._ties.Add((run.Deck[scandal], run.Deck[tied]));

            foreach (var id in data.AllyIds)
            {
                var ally = content.Ally(id);
                if (ally != null)
                    run.Allies.Add(ally);
                else
                    lost.Add($"ally {id}");
            }
            // Saves from before starting allies existed resume without one; v4+ saves hold
            // exactly what the run kept, since an ally can now be lost.
            if (data.Version < 4)
                foreach (var ally in StartingAllies(run.Origin))
                    run.AddAlly(ally);

            foreach (var id in data.PendingAllyOfferIds)
            {
                var ally = content.Ally(id);
                if (ally != null)
                    run.PendingAllyOffer.Add(ally);
                else
                    lost.Add($"ally {id}");
            }
            run.PendingAllyOfferReason = data.PendingAllyOfferReason;

            // A cut card leaves its slot empty, as if sold.
            foreach (var id in data.ShopCardIds)
            {
                var card = id != null ? content.Card(id) : null;
                if (id != null && card == null)
                    lost.Add($"card {id}");
                run.ShopCards.Add(card);
            }
            foreach (var id in data.ShopAllyIds)
            {
                var ally = content.Ally(id);
                if (ally != null)
                    run.ShopAllies.Add(ally);
                else
                    lost.Add($"ally {id}");
            }

            List<EncounterData> Encounters(List<string> ids)
            {
                var found = new List<EncounterData>();
                foreach (var id in ids)
                {
                    var encounter = content.Encounter(id);
                    if (encounter != null)
                        found.Add(encounter);
                    else
                        lost.Add($"encounter {id}");
                }
                return found;
            }
            run.SetTodaysLocations(
                data.TodaysLocationsDay,
                Encounters(data.TodaysLocationIds),
                Encounters(data.LateStopIds)
            );
            run.ReadOutreach(data, content);
            run.RestoreEventRollState(data.EventsVisitedToday);

            run.PendingBattle = run.CurrentEncounter = Resolve<BattleEncounterData>(
                content,
                data.PendingBattleId,
                lost
            );
            run.NextEncounter = Resolve<EncounterData>(content, data.NextEncounterId, lost);
            run.HoldUp(Resolve<EncounterData>(content, data.HeldUpVisitId, lost), data.HeldUpVisitSkips);
            openEvent = Resolve<EventEncounterData>(content, data.OpenEventId, lost);
            openShop = Resolve<ShopEncounterData>(content, data.OpenShopId, lost);

            if (data.BattleQueue != null)
            {
                run.BattleQueue = new List<List<EnemyData>>();
                foreach (var round in data.BattleQueue)
                {
                    var enemies = new List<EnemyData>();
                    foreach (var id in round)
                    {
                        var enemy = content.Enemy(id);
                        if (enemy != null)
                            enemies.Add(enemy);
                        else
                            lost.Add($"enemy {id}");
                    }
                    run.BattleQueue.Add(enemies);
                }
            }

            if (data.PendingCardChoiceKind == (int)CardChoiceKind.Gain)
                run.RequestCardChoice(
                    data.PendingCardChoicePrompt,
                    data.PendingCardChoiceCardIds.Select(content.Card)
                        .Where(card => card != null)
                        .Select(card =>
                            data.PendingCardChoiceUpgraded && card.CanUpgrade ? card.CreateUpgradedInstance() : card
                        )
                        .ToList(),
                    CardChoiceKind.Gain
                );
            // A cut card shifts the deck indices, so the pick can't be trusted then; it's dropped.
            else if (data.PendingCardChoiceKind >= 0 && deckIntact)
                run.RequestCardChoice(
                    data.PendingCardChoicePrompt,
                    data.PendingCardChoiceDeckIndices
                        .Where(i => i >= 0 && i < run.Deck.Count)
                        .Select(i => run.Deck[i])
                        .ToList(),
                    (CardChoiceKind)data.PendingCardChoiceKind
                );

            missing = lost;
            Current = run;
            return run;
        }

        private static T Resolve<T>(SaveContent content, string id, List<string> lost)
            where T : EncounterData
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (content.Encounter(id) is T found)
                return found;
            lost.Add($"encounter {id}");
            return null;
        }
    }
}
