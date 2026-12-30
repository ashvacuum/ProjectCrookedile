using System.Collections.Generic;
using Crookedile.Data.Cards;

namespace Crookedile.Data.Campaign
{
    /// <summary>What changed between two states of a run's deck: the cards it gained, lost and upgraded.</summary>
    public sealed class DeckDiff
    {
        public readonly List<CardData> Added = new List<CardData>();
        public readonly List<CardData> Removed = new List<CardData>();
        public readonly List<(CardData before, CardData after)> Upgraded = new List<(CardData, CardData)>();

        public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && Upgraded.Count == 0;

        /// <summary>
        /// Compares two decks card by card, copies included. An upgrade swaps a card for an upgraded instance of the
        /// same name, so a new upgraded card is paired with the plain copy that left; a broken story is paired with the
        /// Scandal it was.
        /// </summary>
        public static DeckDiff Between(IReadOnlyList<CardData> before, IReadOnlyList<CardData> after)
        {
            var diff = new DeckDiff();
            var left = new List<CardData>(before);
            var arrived = new List<CardData>();
            foreach (var card in after)
                if (!left.Remove(card) && card != null)
                    arrived.Add(card);
            foreach (var card in arrived)
            {
                var plain =
                    card.IsBreaking ? left.Find(old => old == card.BrokeFrom)
                    : card.IsUpgraded
                        ? left.Find(old => old != null && !old.IsUpgraded && old.CardName == card.CardName)
                    : null;
                if (plain != null)
                {
                    left.Remove(plain);
                    diff.Upgraded.Add((plain, card));
                }
                else
                    diff.Added.Add(card);
            }
            diff.Removed.AddRange(left.FindAll(card => card != null));
            return diff;
        }
    }
}
