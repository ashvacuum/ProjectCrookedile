using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data.Cards;

namespace Crookedile.Data
{
    /// <summary>
    /// Scandals that went public. A hidden one stays until it is buried; a story that breaks turns its Scandal into the
    /// Breaking News card, which leaves the deck by itself once the story dies.
    /// </summary>
    public partial class RunState
    {
        // One entry per broken story, so two copies of a card each die on their own day. A story stays listed through
        // the day it dies, for the morning report.
        private readonly List<(CardData Card, int DiesOn)> _stories = new List<(CardData, int)>();

        /// <summary>Breaking News cards that left the deck this morning.</summary>
        public IEnumerable<CardData> StoriesDeadToday => _stories.Where(story => story.DiesOn == Day).Select(story => story.Card);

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
            int days = OutreachConfig.Current.StoryDays;
            if (days > 0)
                _stories.Add((scandal.BreaksInto, Day + days));
            EventBus.Publish(new RunDeckChangedEvent { Count = Deck.Count });
            return scandal.BreaksInto;
        }

        /// <summary>
        /// Days a Breaking News card has left in the deck, today included; the soonest to go when there are several
        /// copies. 0 for any other card, and for a story that never dies.
        /// </summary>
        public int StoryDaysLeft(CardData card) =>
            card == null
                ? 0
                : _stories
                    .Where(story => story.Card.ID == card.ID && story.DiesOn > Day)
                    .Select(story => story.DiesOn - Day)
                    .DefaultIfEmpty(0)
                    .Min();

        // A new morning: stories whose time is up are old news, and their cards leave the deck.
        private void EndOldStories()
        {
            _stories.RemoveAll(story => story.DiesOn < Day);
            var dead = StoriesDeadToday.ToList();
            foreach (var card in dead)
                Deck.Remove(card);
            if (dead.Count > 0)
                EventBus.Publish(new RunDeckChangedEvent { Count = Deck.Count });
        }
    }
}
