using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>
    /// Holds the state of the current run (origin, accumulated deck, HP, and battle queue).
    ///
    /// Intentionally minimal — a full <c>RunManager</c> system can layer on top of this
    /// once the map and ally systems are built. Until then, everything that needs to
    /// persist between battles can read from <see cref="Current"/>.
    ///
    /// Not a MonoBehaviour: no scene dependency, no serialization overhead.
    /// Created once at run-start via <see cref="Create"/> and replaced on new run.
    /// </summary>
    public partial class RunState
    {
        public const int DEFAULT_MAX_HOURS = 16;

        #region Static accessor
        /// <summary>The active run, or <c>null</c> if no run has been created yet.</summary>
        public static RunState Current { get; private set; }

        #endregion

        #region Run data
        /// <summary>The player's chosen origin for this run.</summary>
        public OriginType Origin { get; private set; }

        /// <summary>
        /// The player's current deck — includes starter cards plus all cards
        /// picked up via reward screens during this run.
        /// </summary>
        public List<CardData> Deck { get; private set; }

        /// <summary>
        /// Allies acquired this run. Their passives are registered with every battle's
        /// PassiveResolver, so they behave exactly like origin passives in battle.
        /// </summary>
        public List<AllyData> Allies { get; private set; }

        #endregion

        #region Campaign state
        /// <summary>
        /// True when this run was started from the campaign map (<c>campaign.unity</c>),
        /// as opposed to a standalone test run via <c>BattleTestStarter</c>'s inspector
        /// fallback. Lets <c>PostBattleFlow</c> tell the two apart — both look identical
        /// otherwise (a RunState with a non-empty deck).
        /// </summary>
        public bool IsCampaignRun { get; private set; }

        public int MinutesRemaining { get; private set; }
        public int ElapsedMinutes { get; private set; }
        public DistrictData CurrentDistrict { get; private set; }
        public CampaignTravelData Travel { get; private set; }
        private bool _travelConfigured;

        public int ClockMinute
        {
            get
            {
                int start =
                    Travel != null
                        ? Travel.DayStartMinute
                        : CampaignTravelData.DEFAULT_START_MINUTE;
                return start + ElapsedMinutes;
            }
        }

        public void ConfigureTravel(CampaignTravelData travel)
        {
            if (_travelConfigured)
            {
                return;
            }

            // A restored run keeps its saved clock; only the district needs the road network.
            if (_isRestored)
            {
                Travel = travel;
                CurrentDistrict =
                    Save.SaveContent.District(travel, _restoredDistrictName)
                    ?? (travel != null ? travel.Headquarters : null);
                _travelConfigured = true;
                return;
            }

            Travel = travel;
            CurrentDistrict = travel != null ? travel.Headquarters : null;
            _travelConfigured = true;
            MinutesRemaining = Mathf.Min(
                MaxHours * CampaignTravelData.MINUTES_PER_HOUR - ElapsedMinutes,
                CampaignTravelData.MINUTES_PER_DAY - ClockMinute
            );
        }

        public CampaignVisitPlan PlanVisit(EncounterData encounter)
        {
            return CampaignVisitPlan.Calculate(
                encounter,
                Travel,
                CurrentDistrict,
                ClockMinute,
                MinutesRemaining,
                Allies,
                RainyDistricts
            );
        }

        /// <summary>Today's rainy districts (empty on a dry day or with no travel network). Recomputed, never saved.</summary>
        public HashSet<DistrictData> RainyDistricts =>
            Travel != null ? Travel.RainyDistricts(Seed, Day) : new HashSet<DistrictData>();

        public bool TryVisit(EncounterData encounter)
        {
            if (encounter == null || !TodaysLocations.Contains(encounter))
            {
                return false;
            }

            var plan = PlanVisit(encounter);
            if (!plan.CanEnter || !TrySpendMinutes(plan.FinishMinute - ClockMinute))
            {
                return false;
            }

            if (encounter.District != null)
            {
                CurrentDistrict = encounter.District;
                NoteDistrictVisit(encounter.District);
            }

            if (encounter is EventEncounterData)
                RecordEventVisit((EventEncounterData)encounter);

            MarkVisited(encounter.ID);
            RemoveTodaysLocation(encounter);
            return true;
        }

        /// <summary>Whether today still has <paramref name="amount"/> minutes left.</summary>
        public bool CanSpendMinutes(int amount) =>
            amount >= 0
            && amount <= MinutesRemaining
            && amount <= CampaignTravelData.MINUTES_PER_DAY - ClockMinute;

        public bool TrySpendMinutes(int amount)
        {
            if (!CanSpendMinutes(amount))
            {
                return false;
            }

            MinutesRemaining -= amount;
            ElapsedMinutes += amount;
            if (amount > 0)
                EventBus.Publish(new RunHoursChangedEvent { MinutesRemaining = MinutesRemaining });
            return true;
        }

        /// <summary>Hours a fresh day refills to. Set once at <see cref="Create"/>.</summary>
        public int MaxHours { get; private set; }

        /// <summary>Current campaign day, starting at 1.</summary>
        public int Day { get; private set; } = 1;

        /// <summary>
        /// Seed for campaign generation. The same seed replays the same sequence of encounters,
        /// which is what makes a run shareable and a report reproducible. Set at
        /// <see cref="Create"/>; pass 0 there to get a random one.
        /// </summary>
        public int Seed { get; private set; }

        /// <summary>
        /// The run's campaign-level random stream, derived from <see cref="Seed"/>. Everything
        /// the seed is supposed to reproduce draws from here: reward offers, random-card
        /// outcomes, anything else decided on the map.
        ///
        /// <para>Each battle rolls on its own <c>BattleRandom</c> stream, seeded by one draw from
        /// here (<c>BattleSetup.seed</c>): however often combat rolls, the next campaign draw is
        /// unchanged, and a battle replays from the run seed.</para>
        ///
        /// Note the seed fixes the *map*; the stream still diverges if the player makes
        /// different choices, which is correct — identical play gives identical results.
        /// </summary>
        public Save.RunRng Rng { get; private set; }

        /// <summary>
        /// Content IDs unlocked for this run, taken from the profile when the run started.
        /// Reward pools read only this, so unlocks earned mid-run apply from the next run and a
        /// seeded run stays reproducible. Empty for test runs.
        /// </summary>
        public HashSet<string> UnlockedContent { get; private set; } = new HashSet<string>();

        /// <summary>
        /// The profile's lifetime counters when this run started, that start included. Requirements read
        /// only this, so a seeded run stays reproducible. Empty for test and bot runs.
        /// </summary>
        public Dictionary<string, int> CountersAtStart { get; private set; } =
            new Dictionary<string, int>();

        /// <summary>This run's counters (battles won, …), folded into the profile when it ends.</summary>
        public Dictionary<string, int> RunCounters { get; private set; } =
            new Dictionary<string, int>();

        /// <summary>Adds to one of this run's counters.</summary>
        public void AddToRunCounter(string key, int amount = 1)
        {
            if (string.IsNullOrEmpty(key))
                return;
            RunCounters.TryGetValue(key, out int current);
            RunCounters[key] = current + amount;
        }

        /// <summary>Lowers one of this run's best-ever counters where less is better; unset takes any value.</summary>
        public void LowerRunCounterTo(string key, int value)
        {
            if (!RunCounters.TryGetValue(key, out int best) || value < best)
                RunCounters[key] = value;
        }

        /// <summary>Meta currency accumulated this run (placeholder name — see metagame-campaign.md).</summary>
        public int Funds { get; private set; }

        /// <summary>
        /// Standing with the public, and the run's HP: event choices trade it against Funds, a
        /// lost battle costs some (<see cref="RecordBattleDefeat"/>), and at 0 the run is over.
        /// Battle itself reads Opinion, never this.
        /// </summary>
        public int Credibility { get; private set; }

        /// <summary>
        /// Charges a lost battle's Credibility cost (<see cref="OriginDatabase.DefeatCredibilityCost"/>).
        /// Returns true while the run survives it.
        /// </summary>
        public bool RecordBattleDefeat(int finalOpinion, int winLine, bool elite)
        {
            AddToRunCounter(Save.ProfileCounters.BattlesFought);
            int cost =
                OriginDatabase.Shared != null
                    ? OriginDatabase.Shared.DefeatCredibilityCost(finalOpinion, winLine, elite)
                    : Credibility;
            AdjustCredibility(-cost);
            return Credibility > 0;
        }

        /// <summary>
        /// The encounter chosen on the campaign map, waiting to be consumed by the battle
        /// scene. Set by <c>CampaignFlow</c> just before loading <c>main.unity</c>; the
        /// battle-scene starter must clear it via <see cref="ClearPendingBattle"/> right
        /// after reading it so a stray reload can't replay it.
        /// </summary>
        public BattleEncounterData PendingBattle { get; private set; }

        /// <summary>Stable ids of non-repeatable locations already resolved this run.</summary>
        public HashSet<string> VisitedLocationIds { get; private set; }

        /// <summary>
        /// Narrative flags set by event choices — "took the bribe", "met the Fixer's sister".
        /// The one thing <see cref="VisitedLocationIds"/> can't express: which *option* was
        /// picked, not merely which encounter was resolved.
        ///
        /// Free-form strings on purpose. An enum would need a code change per story beat, which
        /// is exactly the wrong friction for content authored over months.
        /// </summary>
        public HashSet<string> Flags { get; private set; }

        /// <summary>Sets a narrative flag. Idempotent; blank names ignored.</summary>
        public void SetFlag(string flag)
        {
            if (!string.IsNullOrWhiteSpace(flag))
                Flags.Add(flag.Trim());
        }

        /// <summary>Clears a narrative flag. No-op when unset.</summary>
        public void ClearFlag(string flag) => Flags.Remove(flag?.Trim());

        /// <summary>True when <paramref name="flag"/> has been set this run.</summary>
        public bool HasFlag(string flag) =>
            !string.IsNullOrWhiteSpace(flag) && Flags.Contains(flag.Trim());

        /// <summary>Set when this run plays the normal Day 1 instead of its class's scripted one (docs/ftue.md §7).</summary>
        public const string INTRO_SKIPPED_FLAG = "ftue_skipped";

        /// <summary>
        /// Reserved flag behind <see cref="Cheated"/>. A flag rather than a save field so it
        /// rides the existing save format.
        /// </summary>
        public const string CHEATED_FLAG = "debug.cheated";

        /// <summary>
        /// True once a cheat has been used in this run. Where cheats are enforced
        /// (<c>Cheats.Enforced</c>) such a run earns no profile progress when it ends.
        /// </summary>
        public bool Cheated => HasFlag(CHEATED_FLAG);

        /// <summary>Flags this run as cheated, for good.</summary>
        public void MarkCheated() => SetFlag(CHEATED_FLAG);

        /// <summary>
        /// The locations currently on offer, and the day they were drawn for.
        ///
        /// Lives here rather than on the map screen because it has to survive a scene load: a
        /// battle unloads the campaign scene, and re-drawing the day on return would produce a
        /// *different* offering — the just-visited location is now in
        /// <see cref="VisitedLocationIds"/>, which shifts the exclude set and cascades through
        /// the weighted rolls. The player would leave to fight one location and come back to a
        /// different map for the same day.
        /// </summary>
        public List<EncounterData> TodaysLocations { get; private set; } =
            new List<EncounterData>();

        /// <summary>Day <see cref="TodaysLocations"/> was drawn for; -1 when nothing is drawn.</summary>
        public int TodaysLocationsDay { get; private set; } = -1;

        /// <summary>Paid event visits made today, including replacement rolls.</summary>
        public int EventsVisitedToday { get; private set; }

        /// <summary>
        /// Stops drawn for today that aren't on the map yet, earliest opening first. Drawn with the morning, so
        /// how the player spends the day never changes what was coming.
        /// </summary>
        public List<EncounterData> LateStops { get; private set; } = new List<EncounterData>();

        /// <summary>Records a freshly drawn day's offering, and what will join it later in the day.</summary>
        public void SetTodaysLocations(
            int day,
            List<EncounterData> locations,
            List<EncounterData> lateStops = null
        )
        {
            if (TodaysLocationsDay != day)
                EventsVisitedToday = 0;
            TodaysLocationsDay = day;
            TodaysLocations = locations ?? new List<EncounterData>();
            LateStops = lateStops ?? new List<EncounterData>();
        }

        /// <summary>
        /// Puts late stops on the map once they open. When nothing on the map fits any more, the next one that still
        /// does appears early, so the day never ends with an unannounced stop the player saved the hours for.
        /// </summary>
        /// <param name="events">False once today's event visits are used up: event stops then stay away.</param>
        public void RevealLateStops(bool events)
        {
            foreach (var stop in LateStops.ToArray())
            {
                if (!events && stop is EventEncounterData)
                    continue;
                bool open = stop.OpeningMinute <= ClockMinute;
                if (!open && !(DayCanEnd() && PlanVisit(stop).CanEnter))
                    continue;
                LateStops.Remove(stop);
                AddTodaysLocation(stop);
                EventBus.Publish(new LateStopAppearedEvent { Encounter = stop });
            }
        }

        public void RecordEventVisit(EventEncounterData encounter)
        {
            if (encounter == null || encounter.EndsDay)
                return;
            EventsVisitedToday++;
        }

        /// <summary>Puts one more location on today's offering, once.</summary>
        public void AddTodaysLocation(EncounterData encounter)
        {
            if (encounter == null)
                return;
            if (!TodaysLocations.Contains(encounter))
                TodaysLocations.Add(encounter);
        }

        public void RemoveNonDayEndingEvents()
        {
            TodaysLocations.RemoveAll(encounter =>
                encounter is EventEncounterData { EndsDay: false }
            );
        }

        public void RestoreEventRollState(int eventsVisitedToday) =>
            EventsVisitedToday = Mathf.Max(0, eventsVisitedToday);

        /// <summary>The boss still on today's offering, or null once it's been entered.</summary>
        public EncounterData UnresolvedBoss =>
            TodaysLocationsDay == Day
                ? TodaysLocations.Find(l => l is BattleEncounterData { IsBoss: true })
                : null;

        /// <summary>
        /// Whether the day may end yet: true once no location left today, other than an HQ-like stop
        /// that itself ends the day, fits in the remaining time (metagame-campaign.md §1). Until then
        /// neither End Day nor HQ is offered, so the day can't be cut short for free. A visit's plan
        /// includes waiting for a location to open, so one that opens later still counts.
        /// </summary>
        public bool DayCanEnd() =>
            !TodaysLocations.Exists(l =>
                l != null && l is not EventEncounterData { EndsDay: true } && PlanVisit(l).CanEnter
            );

        /// <summary>Drops a location from the current offering once it's been resolved.</summary>
        public void RemoveTodaysLocation(EncounterData encounter) =>
            TodaysLocations.Remove(encounter);

        /// <summary>
        /// Applies a signed change to Funds, clamped at zero. Signed rather than gain-only
        /// because event choices need to be able to cost the player something — a choice layer
        /// where every option is a pure gain has no decision in it.
        /// </summary>
        public void AdjustFunds(int delta)
        {
            int before = Funds;
            Funds = Mathf.Max(0, Funds + delta);
            if (Funds == before)
                return;
            AddToRunCounter(
                Funds > before ? Save.ProfileCounters.FundsEarned : Save.ProfileCounters.FundsPaidOut,
                Mathf.Abs(Funds - before)
            );
            EventBus.Publish(new RunFundsChangedEvent { Previous = before, Current = Funds });
        }

        /// <summary>Pays <paramref name="price"/> for something bought, which counts as Funds spent.</summary>
        public void Pay(int price)
        {
            AdjustFunds(-price);
            AddToRunCounter(Save.ProfileCounters.FundsSpent, price);
        }

        /// <summary>
        /// The run's Credibility cap (its max HP): the origin's cap plus <see cref="MaxCredibilityBonus"/>,
        /// never below 1. The origin part is derived rather than saved, so retuning it in
        /// <see cref="OriginDatabase"/> applies to runs already in progress. 0 = no cap.
        /// </summary>
        public int MaxCredibility
        {
            get
            {
                int origin = OriginDatabase.Shared?.GetMaxCredibility(Origin) ?? 0;
                return origin > 0 ? Mathf.Max(1, origin + MaxCredibilityBonus) : 0;
            }
        }

        /// <summary>Signed change to the origin's Credibility cap this run, from event outcomes.</summary>
        public int MaxCredibilityBonus { get; private set; }

        /// <summary>
        /// Raises or lowers the Credibility cap. A raise heals by the same amount; a cut only
        /// clamps current Credibility to the new cap. The cap never drops below 1.
        /// </summary>
        public void AdjustMaxCredibility(int delta)
        {
            int before = Credibility,
                maxBefore = MaxCredibility;
            MaxCredibilityBonus += delta;
            int gained = MaxCredibility - maxBefore;
            SetCredibility(Credibility + (gained > 0 ? gained : 0), before, maxBefore);
        }

        /// <summary>Applies a signed change to Credibility, clamped between zero and <see cref="MaxCredibility"/>.</summary>
        public void AdjustCredibility(int delta) =>
            SetCredibility(Credibility + delta, Credibility, MaxCredibility);

        /// <summary>Clamps and sets Credibility, publishing one event if it or the cap moved.</summary>
        private void SetCredibility(int value, int before, int maxBefore)
        {
            int max = MaxCredibility;
            Credibility = Mathf.Clamp(value, 0, max > 0 ? max : int.MaxValue);
            if (Credibility != before || max != maxBefore)
                EventBus.Publish(
                    new RunCredibilityChangedEvent
                    {
                        Previous = before,
                        Current = Credibility,
                        Max = max,
                    }
                );
        }

        /// <summary>
        /// Refills Credibility to <see cref="MaxCredibility"/>: a boss win sends you into the next
        /// week at full strength. Does nothing for an origin with no cap.
        /// </summary>
        public void RestoreCredibility()
        {
            if (MaxCredibility > 0)
                SetCredibility(MaxCredibility, Credibility, MaxCredibility);
        }

        /// <summary>
        /// Ends the day: advances <see cref="Day"/> and refills <see cref="MinutesRemaining"/>. While today's
        /// boss is unresolved, ending the day is facing the boss instead: the boss becomes
        /// <see cref="NextEncounter"/> and the day stays. Every day-ender (the End Day button, an
        /// HQ option, any <c>AdvanceDayOutcome</c>) comes through here, so none can skip it.
        /// </summary>
        public void AdvanceDay()
        {
            var boss = UnresolvedBoss;
            if (boss != null)
            {
                SetNextEncounter(boss);
                return;
            }

            RunNight(OutreachConfig.Current);
            Day++;
            EndOldStories();
            EventsVisitedToday = 0;
            ElapsedMinutes = 0;
            MinutesRemaining = Mathf.Min(
                MaxHours * CampaignTravelData.MINUTES_PER_HOUR,
                CampaignTravelData.MINUTES_PER_DAY - ClockMinute
            );
            CurrentDistrict = Travel != null ? Travel.Headquarters : null;
            CallInAFavor(OutreachConfig.Current);
            EventBus.Publish(new DayStartedEvent { Day = Day });
            EventBus.Publish(new RunHoursChangedEvent { MinutesRemaining = MinutesRemaining });
        }

        /// <summary>
        /// Points the run at a chosen battle encounter: rebuilds the battle queue from its
        /// session and resets the queue index. Call before setting <see cref="PendingBattle"/>
        /// and loading <c>main.unity</c>.
        /// </summary>
        public void StartEncounter(List<List<EnemyData>> queue)
        {
            BattleQueue = queue;
            CurrentBattleIndex = 0;
        }

        /// <summary>
        /// The battle encounter being fought, kept through every round of it (unlike
        /// <see cref="PendingBattle"/>, which the battle scene clears on load). Its reward
        /// override sets the base reward tier. Null for a battle not started from the campaign.
        /// </summary>
        public BattleEncounterData CurrentEncounter { get; private set; }

        /// <summary>Sets the encounter the battle scene should consume on load.</summary>
        public void SetPendingBattle(BattleEncounterData data) =>
            PendingBattle = CurrentEncounter = data;

        /// <summary>Clears <see cref="PendingBattle"/> — call once it's been consumed.</summary>
        public void ClearPendingBattle() => PendingBattle = null;

        /// <summary>
        /// The encounter to resolve instead of returning to the map, when the one just finished
        /// chained forward, which only a chosen event option can do — via
        /// <c>GoToEncounterOutcome</c>. Encounters have no unconditional "and then" of their
        /// own: sequencing is a property of a choice, not of an encounter.
        ///
        /// Distinct from <see cref="PendingBattle"/>, which is specifically "the battle scene
        /// should load this on the next scene load". This one is a campaign-layer instruction:
        /// don't go back to roaming yet.
        /// </summary>
        public EncounterData NextEncounter { get; private set; }

        /// <summary>Queues the next encounter in a chain. Null clears it.</summary>
        public void SetNextEncounter(EncounterData encounter) => NextEncounter = encounter;

        /// <summary>Clears <see cref="NextEncounter"/> — call once it's been consumed.</summary>
        public void ClearNextEncounter() => NextEncounter = null;

        /// <summary>
        /// Hostility added to every enemy at the start of the next battle, on top of its own
        /// starting value. Event choices bank it; the next battle spends all of it.
        /// </summary>
        public int NextBattleHostility { get; private set; }

        /// <summary>Banks hostility for the next battle. Stacks with anything already banked.</summary>
        public void AddNextBattleHostility(int amount) => NextBattleHostility += amount;

        /// <summary>Returns the banked hostility and clears it, so only one battle feels it.</summary>
        public int ConsumeNextBattleHostility()
        {
            int amount = NextBattleHostility;
            NextBattleHostility = 0;
            return amount;
        }

        /// <summary>
        /// Non-rare cards offered since a reward offer last showed a rare: the rare pity timer
        /// <c>CardDatabase.GenerateRewardOffer</c> reads.
        /// </summary>
        public int CardsSinceRare { get; private set; }

        /// <summary>Advances the pity timer past <paramref name="offers"/>, or resets it if one is Rare or better.</summary>
        public void NoteRewardOffer(IReadOnlyCollection<CardData> offers)
        {
            if (offers == null)
                return;
            CardsSinceRare = offers.Any(c => c != null && c.Rarity >= CardRarity.Rare)
                ? 0
                : CardsSinceRare + offers.Count;
        }

        /// <summary>Marks a map location as resolved so a non-repeatable one won't re-offer.</summary>
        public void MarkVisited(string locationId)
        {
            if (!string.IsNullOrEmpty(locationId))
                VisitedLocationIds.Add(locationId);
        }

        /// <summary>True if <paramref name="locationId"/> has already been resolved.</summary>
        public bool IsVisited(string locationId) => VisitedLocationIds.Contains(locationId);

        #endregion

        #region Card choice
        /// <summary>What answering a <see cref="CardChoice"/> does with the picked card. Saved as an int.</summary>
        public enum CardChoiceKind
        {
            Upgrade = 0,
            Remove = 1,

            /// <summary>The candidates are new cards, not the deck's. The only kind the player may skip.</summary>
            Gain = 2,
        }

        /// <summary>
        /// A "pick a card" prompt raised by an outcome and drawn by the campaign screen. Plain data, so the run save
        /// keeps it across Save &amp; Quit (deck cards as deck indices, new ones by ID).
        /// </summary>
        public class CardChoice
        {
            public string Prompt;
            public List<CardData> Candidates;
            public CardChoiceKind Kind;
        }

        /// <summary>Non-null while the player owes a card pick. The screen draws it over everything.</summary>
        public CardChoice PendingCardChoice { get; private set; }

        /// <summary>
        /// Asks the player to pick one of <paramref name="candidates"/>. Ignored when the list is
        /// empty — an outcome with nothing to offer must no-op rather than open a picker with no
        /// answer, which the player could not get out of.
        /// </summary>
        public void RequestCardChoice(string prompt, List<CardData> candidates, CardChoiceKind kind)
        {
            if (candidates == null || candidates.Count == 0)
                return;

            PendingCardChoice = new CardChoice
            {
                Prompt = prompt,
                Candidates = candidates,
                Kind = kind,
            };
        }

        /// <summary>Answers the open choice; null skips it.</summary>
        public void ResolveCardChoice(CardData picked)
        {
            CardChoice choice = PendingCardChoice;
            if (choice == null)
                return;

            PendingCardChoice = null;

            if (picked == null)
                return;
            if (choice.Kind == CardChoiceKind.Upgrade)
                UpgradeCardInDeck(picked);
            else if (choice.Kind == CardChoiceKind.Gain)
                AddCardToDeck(picked);
            else
                RemoveCardFromDeck(picked);
        }

        #endregion

        #region Battle queue
        /// <summary>
        /// Ordered list of enemy groups — one per encounter.
        /// <c>null</c> when no session was defined (single-round mode).
        /// </summary>
        public List<List<EnemyData>> BattleQueue { get; private set; }

        /// <summary>Index of the current battle in <see cref="BattleQueue"/>.</summary>
        public int CurrentBattleIndex { get; private set; }

        /// <summary>True when there is at least one more battle after the current one.</summary>
        public bool HasNextBattle =>
            BattleQueue != null && CurrentBattleIndex + 1 < BattleQueue.Count;

        /// <summary>
        /// Enemy list for the current battle, or <c>null</c> if no queue is defined
        /// or the index is out of range.
        /// </summary>
        public List<EnemyData> CurrentBattleEnemies =>
            BattleQueue != null && CurrentBattleIndex < BattleQueue.Count
                ? BattleQueue[CurrentBattleIndex]
                : null;

        #endregion

        #region Construction
        private RunState() { }

        /// <summary>
        /// Creates a new run and stores it in <see cref="Current"/>.
        /// Call once from the run-start flow (origin selection / main menu).
        /// </summary>
        /// <param name="origin">The origin the player selected.</param>
        /// <param name="starterDeck">Initial deck cards (shallow copy is taken).</param>
        /// <param name="battleQueue">
        /// Optional ordered list of enemy groups (one per round).
        /// Pass <c>null</c> for a single-round session where <c>BattleTestStarter</c>
        /// handles enemy selection directly.
        /// </param>
        /// <param name="maxHours">
        /// Hours per day. Overridden by the origin's own <c>MaxHours</c> when that is non-zero,
        /// so day length can differ per archetype without every call site knowing.
        /// </param>
        /// <remarks>
        /// Starting Funds and Credibility come from <see cref="OriginDatabase"/> rather than
        /// parameters: they're tuned design data, and resolving them here means no run-creation
        /// path can silently start a player at zero by forgetting to pass them.
        /// </remarks>
        public static RunState Create(
            OriginType origin,
            List<CardData> starterDeck,
            List<List<EnemyData>> battleQueue = null,
            bool isCampaignRun = false,
            int maxHours = DEFAULT_MAX_HOURS,
            int seed = 0
        )
        {
            var start = OriginDatabase.Shared?.GetCampaignStart(origin) ?? (0, 0, 0);
            int hours = Mathf.Clamp(start.maxHours > 0 ? start.maxHours : maxHours, 0, 24);
            int resolvedSeed = seed != 0 ? seed : Environment.TickCount;

            Current = new RunState
            {
                // 0 means "give me a run I didn't choose" — the normal play path. Any other
                // value is someone deliberately replaying a specific campaign.
                Seed = resolvedSeed,
                // Offset so the reward stream doesn't mirror the encounter draws, which derive
                // from the same seed in EncounterPoolData.
                Rng = new Save.RunRng(unchecked(resolvedSeed * 31 + 17)),
                Funds = start.funds,
                Credibility = start.credibility,
                Origin = origin,
                Deck = starterDeck != null ? new List<CardData>(starterDeck) : new List<CardData>(),
                // The class's innate passive is its starting ally.
                Allies = StartingAllies(origin),
                CurrentBattleIndex = 0,
                BattleQueue = battleQueue,
                IsCampaignRun = isCampaignRun,
                MaxHours = hours,
                MinutesRemaining = Mathf.Min(
                    hours * CampaignTravelData.MINUTES_PER_HOUR,
                    CampaignTravelData.MINUTES_PER_DAY - CampaignTravelData.DEFAULT_START_MINUTE
                ),
                VisitedLocationIds = new HashSet<string>(),
                Flags = new HashSet<string>(),
            };
            return Current;
        }

        /// <summary>
        /// Clears <see cref="Current"/>, ending the run.
        /// The next call to <see cref="Create"/> will start a fresh run.
        /// </summary>
        public static void Clear() => Current = null;

        #endregion

        #region Mutation
        /// <summary>
        /// Appends <paramref name="card"/> to the deck.
        /// No-op if <paramref name="card"/> is <c>null</c>.
        /// </summary>
        public void AddCardToDeck(CardData card)
        {
            if (card == null)
                return;
            Deck.Add(card);
            EventBus.Publish(new RunDeckChangedEvent { Count = Deck.Count });
        }

        /// <summary>
        /// Removes <paramref name="card"/> from the deck, and the card tied to it (<see cref="TiedTo"/>).
        /// No-op if not found, <c>null</c>, or a story that has broken: those leave only when the story dies.
        /// </summary>
        public void RemoveCardFromDeck(CardData card)
        {
            if (card == null || card.IsBreaking || !Deck.Remove(card))
                return;
            var tied = Untie(card);
            if (tied != null)
                Deck.Remove(tied);
            EventBus.Publish(new RunDeckChangedEvent { Count = Deck.Count });
        }

        /// <summary>
        /// Swaps a deck card for its upgraded version, in place. No-op when the card isn't in the
        /// deck or has no upgrade authored (<see cref="CardData.CanUpgrade"/>).
        ///
        /// <para>The replacement is a runtime <c>Instantiate</c> clone, so the deck ends up holding
        /// an instance rather than the shared asset — deliberate, and the same thing the battle-side
        /// upgrade does. It lives as long as the run references it.</para>
        /// </summary>
        public void UpgradeCardInDeck(CardData card)
        {
            if (card == null || !card.CanUpgrade)
                return;

            int index = Deck.IndexOf(card);
            if (index < 0)
                return;

            Deck[index] = card.CreateUpgradedInstance();
            RetieUpgraded(card, Deck[index]);
        }

        /// <summary>Deck cards that can be removed, optionally of one type only: every one but a broken story.</summary>
        public List<CardData> GetRemovableCards(CardType? ofType = null) =>
            Deck.FindAll(card => card != null && !card.IsBreaking && (ofType == null || card.CardType == ofType));

        /// <summary>Deck cards that can still be upgraded, optionally of one type only.</summary>
        public List<CardData> GetUpgradeableCards(CardType? ofType = null)
        {
            var results = new List<CardData>();

            for (int i = 0; i < Deck.Count; i++)
            {
                CardData card = Deck[i];
                if (card == null || !card.CanUpgrade)
                    continue;
                if (ofType.HasValue && card.CardType != ofType.Value)
                    continue;

                results.Add(card);
            }

            return results;
        }

        /// <summary>
        /// The allies <paramref name="origin"/> starts with: its <c>OriginDatabase</c> starting
        /// ally, or none when the database or entry is missing.
        /// </summary>
        public static List<AllyData> StartingAllies(OriginType origin)
        {
            var allies = new List<AllyData>();
            var ally = OriginDatabase.Shared?.GetStartingAlly(origin);
            if (ally != null)
                allies.Add(ally);
            return allies;
        }

        /// <summary>
        /// Adds <paramref name="ally"/> to the run. Duplicates and <c>null</c> are ignored
        /// (allies are unique per run, StS-style).
        /// </summary>
        public void AddAlly(AllyData ally)
        {
            if (ally != null && !Allies.Contains(ally))
                Allies.Add(ally);
        }

        /// <summary>
        /// Recruits <paramref name="ally"/> as a reward and applies its on-recruit outcomes once.
        /// Gameplay grants go through here; <see cref="AddAlly"/> is the plain add a save load
        /// uses, so reloading never pays an outcome twice. A held ally is ignored.
        /// </summary>
        public void RecruitAlly(AllyData ally)
        {
            if (ally == null || Allies.Contains(ally))
                return;
            Allies.Add(ally);
            AddToRunCounter(Save.ProfileCounters.AlliesRecruited);
            EventBus.Publish(new AllyRecruitedEvent { Ally = ally });
            if (ally.OnRecruit != null)
                foreach (var outcome in ally.OnRecruit)
                    outcome?.Apply(this);
        }

        /// <summary>Removes <paramref name="ally"/> from the run; it rejoins its pool. False if not held.</summary>
        public bool RemoveAlly(AllyData ally)
        {
            if (ally == null || !Allies.Remove(ally))
                return false;
            EventBus.Publish(new AllyLostEvent { Ally = ally });
            return true;
        }

        /// <summary>
        /// Allies the player owes a pick from; empty when none. The campaign screen draws it
        /// over the map. Saved, so quitting before the pick doesn't lose the reward.
        /// </summary>
        public List<AllyData> PendingAllyOffer { get; private set; } = new List<AllyData>();

        /// <summary>What earned the open ally offer, for its screen; null when nothing needs saying. Saved.</summary>
        public string PendingAllyOfferReason { get; private set; }

        /// <summary>Asks the player to pick one of <paramref name="allies"/>. Null or empty offers nothing.</summary>
        public void OfferAllies(List<AllyData> allies) => PendingAllyOffer = allies ?? new List<AllyData>();

        /// <summary>
        /// The open shop's card stall, as rolled on entry. A null slot is a sold card, so the
        /// stall keeps its layout. Empty when no shop is open or it has no stall. Saved.
        /// </summary>
        public List<CardData> ShopCards { get; private set; } = new List<CardData>();

        /// <summary>The open shop's hireable allies, as rolled on entry; emptied by a hire. Saved.</summary>
        public List<AllyData> ShopAllies { get; private set; } = new List<AllyData>();

        /// <summary>Replaces the shop stock; null lists clear it.</summary>
        public void SetShopStock(List<CardData> cards, List<AllyData> allies)
        {
            ShopCards = cards ?? new List<CardData>();
            ShopAllies = allies ?? new List<AllyData>();
        }

        /// <summary>
        /// Draws a won encounter's ally reward (docs/allies.md §2): a boss offers a pick from the
        /// boss and elite pools (<paramref name="isPick"/> true; boss-pool allies are the boss-only
        /// ones), an elite grants random elite allies outright. Empty for other fights.
        /// </summary>
        public List<AllyData> DrawEncounterAllies(BattleEncounterData encounter, out bool isPick)
        {
            isPick = encounter != null && encounter.IsBoss;
            var roster = AllyDatabase.Shared;
            if (encounter == null || roster == null)
                return new List<AllyData>();
            if (encounter.IsBoss)
                return roster.Draw(Origin, roster.BossAllyChoices, Allies, Rng, AllyPool.Boss, AllyPool.Elite);
            if (encounter.IsElite)
                return roster.Draw(Origin, roster.EliteAllies, Allies, Rng, AllyPool.Elite);
            return new List<AllyData>();
        }

        /// <summary>
        /// Pays a won encounter's ally reward without a screen (the playtest bot): elite allies are
        /// recruited, a boss pick waits in <see cref="PendingAllyOffer"/>. The battle's reward screen
        /// uses <see cref="DrawEncounterAllies"/> instead.
        /// </summary>
        public void GrantEncounterAllies(BattleEncounterData encounter)
        {
            var allies = DrawEncounterAllies(encounter, out bool isPick);
            if (isPick)
                OfferAllies(allies);
            else
                foreach (var ally in allies)
                    RecruitAlly(ally);
        }

        /// <summary>Takes <paramref name="picked"/> from the open offer and closes it.</summary>
        public void ResolveAllyOffer(AllyData picked)
        {
            if (picked != null && PendingAllyOffer.Contains(picked))
                RecruitAlly(picked);
            PendingAllyOffer.Clear();
            PendingAllyOfferReason = null;
        }

        /// <summary>Records that the current battle was won (advances meta state).</summary>
        public void RecordBattleVictory()
        {
            AddToRunCounter(Save.ProfileCounters.BattlesFought);
            AddToRunCounter(Save.ProfileCounters.BattlesWon);
            // An encounter of several battles is beaten with its last one.
            if (CurrentEncounter == null || HasNextBattle)
                return;
            if (CurrentEncounter.IsElite)
                AddToRunCounter(Save.ProfileCounters.ElitesBeaten);
            if (CurrentEncounter.IsBoss)
            {
                AddToRunCounter(Save.ProfileCounters.BossesBeaten);
                AddToRunCounter(Save.ProfileCounters.BossesBeatenAs(Origin));
            }
        }

        /// <summary>
        /// Advances to the next battle in <see cref="BattleQueue"/>.
        /// Safe to call even when <see cref="HasNextBattle"/> is false (index clamps at Count).
        /// </summary>
        public void AdvanceToNextBattle()
        {
            if (BattleQueue != null)
                CurrentBattleIndex = Mathf.Min(CurrentBattleIndex + 1, BattleQueue.Count);
        }
        #endregion
    }
}
