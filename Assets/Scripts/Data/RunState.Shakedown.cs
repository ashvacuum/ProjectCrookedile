using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Localization;

namespace Crookedile.Data
{
    /// <summary>
    /// People who take advantage of a candidate with Scandals: they stop the player on the way into a visit, at most
    /// once a day, and want money, a favor or time to keep quiet.
    /// </summary>
    public partial class RunState
    {
        private int _lastShakedownDay;

        /// <summary>The visit a blackmailer is holding up, already paid for and counted; null when none is. Saved.</summary>
        public EncounterData HeldUpVisit { get; private set; }

        /// <summary>Whether the held-up visit is a debate the player chose to skip with a fix.</summary>
        public bool HeldUpVisitSkips { get; private set; }

        /// <summary>The ally doing the blackmailing, while their event is open; null otherwise. Saved.</summary>
        public AllyData BlackmailingAlly { get; private set; }

        /// <summary>
        /// The Scandal the blackmailer has the story on, while their event is open; null otherwise. It keeps naming the
        /// hidden card after the story breaks. Saved.
        /// </summary>
        public CardData StoryHeld { get; private set; }

        /// <summary>How many times the player has paid someone to keep quiet. Each payment raises the next price.</summary>
        public int HushMoneyPaid { get; private set; }

        /// <summary>
        /// Rolls for a blackmailer on the way into <paramref name="stop"/>: the event to open first, or null. Bosses
        /// are never held up. Draws from the run's stream only when someone could be waiting, so a run without
        /// hidden Scandals plays out the same.
        /// </summary>
        public EventEncounterData RollShakedown(EncounterData stop)
        {
            var config = OutreachConfig.Current;
            if (Rng == null || stop == null || stop is BattleEncounterData { IsBoss: true } || _lastShakedownDay == Day)
                return null;
            float chance = config.ShakedownChance(HiddenScandalCount);
            if (chance <= 0f)
                return null;

            var allies = BlackmailingAllies();
            var open = config
                .Shakedowns.Where(s =>
                    s?.Event != null
                    && s.Event != stop
                    && (!s.OncePerRun || !VisitedLocationIds.Contains(s.Event.ID))
                    && (!s.ByAlly || allies.Count > 0)
                )
                .ToList();
            var waiting = open.Where(s => s.WaitsAt(stop)).ToList();
            if (waiting.Count == 0)
                waiting = open.Where(s => s.WaitsIn(stop.District)).ToList();
            if (waiting.Count == 0 || Rng.NextDouble() >= chance)
                return null;

            var shakedown = waiting[Rng.Next(waiting.Count)];
            _lastShakedownDay = Day;
            BlackmailingAlly = shakedown.ByAlly ? allies[Rng.Next(allies.Count)] : null;
            var stories = Deck.Where(card => card != null && card.IsHiddenScandal).ToList();
            StoryHeld = stories[Rng.Next(stories.Count)];
            MarkVisited(shakedown.Event.ID);
            return shakedown.Event;
        }

        /// <summary>Recruited allies only: the one a class starts with stays loyal.</summary>
        private List<AllyData> BlackmailingAllies()
        {
            var starting = StartingAllies(Origin);
            return Allies.Where(ally => ally != null && !starting.Contains(ally)).ToList();
        }

        /// <summary>Puts a visit on hold until the blackmailer in front of it is answered.</summary>
        public void HoldUp(EncounterData visit, bool skips)
        {
            HeldUpVisit = visit;
            HeldUpVisitSkips = skips;
        }

        /// <summary>Lets the held-up visit go ahead: returns it and clears the hold. Null when nothing is held up.</summary>
        public EncounterData ReleaseHeldUpVisit(out bool skips)
        {
            var visit = HeldUpVisit;
            skips = HeldUpVisitSkips;
            HeldUpVisit = null;
            HeldUpVisitSkips = false;
            BlackmailingAlly = null;
            StoryHeld = null;
            return visit;
        }

        /// <summary>The blackmailer's story runs. Returns the card its Scandal became, or null when nothing broke.</summary>
        public CardData BreakStory() => BreakScandal(StoryHeld);

        /// <summary>
        /// The news breaks a Scandal: the deck's copy becomes the card it <see cref="CardData.BreaksInto"/>, and its tie
        /// ends with the other card left in the deck. Returns the new card, or null when the deck has no such Scandal or
        /// its story never breaks.
        /// </summary>
        public CardData BreakScandal(CardData scandal)
        {
            int index = scandal != null && scandal.BreaksInto != null ? Deck.IndexOf(scandal) : -1;
            if (index < 0)
                return null;
            Untie(scandal);
            Deck[index] = scandal.BreaksInto;
            EventBus.Publish(new RunDeckChangedEvent { Count = Deck.Count });
            return scandal.BreaksInto;
        }

        /// <summary>
        /// An event's scene text with <c>{scandal}</c> naming the story the blackmailer has. Reads "Scandal" when there
        /// is none, as in an event opened from a tool.
        /// </summary>
        public string NameTheStory(string text) =>
            text?.Replace("{scandal}", StoryHeld != null ? StoryHeld.LocalizedName : Loc.Get("kw.scandal.name"));

        /// <summary>Pays someone to keep quiet.</summary>
        public void PayHushMoney(int price)
        {
            Pay(price);
            HushMoneyPaid++;
        }

        /// <summary>The blackmailing ally walks out. Nothing happens when no ally is doing the asking.</summary>
        public void LoseBlackmailingAlly()
        {
            RemoveAlly(BlackmailingAlly);
            BlackmailingAlly = null;
        }

        /// <summary>A story that runs in every paper: each district turns on the player.</summary>
        public void LosePollRatingEverywhere(int amount)
        {
            foreach (var district in PollDistricts())
                LosePollRating(district, amount);
        }

        private readonly List<CardData> _nextBattleCards = new List<CardData>();

        /// <summary>Cards that join the opening hand of the next battle, for that battle only. Saved.</summary>
        public IReadOnlyList<CardData> NextBattleCards => _nextBattleCards;

        public void AddNextBattleCard(CardData card)
        {
            if (card != null)
                _nextBattleCards.Add(card);
        }

        /// <summary>Returns the banked cards and clears them, so only one battle feels them.</summary>
        public List<CardData> ConsumeNextBattleCards()
        {
            var cards = new List<CardData>(_nextBattleCards);
            _nextBattleCards.Clear();
            return cards;
        }
    }
}
