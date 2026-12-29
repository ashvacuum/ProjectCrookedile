using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Cards;

namespace Crookedile.Data
{
    /// <summary>
    /// Ties between a Scandal and the card it is about (Invalid SALN: wealth the player never declared). Losing either
    /// card for good loses both, so the Scandal can't be cleared for free by giving up the tie first.
    /// </summary>
    // ponytail: ties name cards, not copies, so with two copies of a tied card losing either one counts. Track card
    // instances if the deck ever does.
    public partial class RunState
    {
        private readonly List<(CardData Scandal, CardData Card)> _ties = new List<(CardData, CardData)>();

        /// <summary>The card tied to <paramref name="card"/>, whichever side of the tie it is on; null for none.</summary>
        public CardData TiedTo(CardData card)
        {
            foreach (var (scandal, tied) in _ties)
            {
                if (scandal == card)
                    return tied;
                if (tied == card)
                    return scandal;
            }
            return null;
        }

        /// <summary>
        /// Adds a Scandal tied to a random card of the best rarity in the deck. Starters, junk and cards already tied
        /// don't count; with nothing left to tie, it is added on its own.
        /// </summary>
        public void AddTiedScandal(CardData scandal)
        {
            if (scandal == null)
                return;
            var open = Deck.Where(card => card != null && !card.IsJunk && !card.IsStarterCard && TiedTo(card) == null).ToList();
            AddCardToDeck(scandal);
            if (open.Count == 0)
                return;
            var best = open.Max(card => card.Rarity);
            open.RemoveAll(card => card.Rarity != best);
            _ties.Add((scandal, open[Rng.Next(open.Count)]));
        }

        // Breaks a card's tie and returns what was on the other end, or null.
        private CardData Untie(CardData card)
        {
            var other = TiedTo(card);
            if (other != null)
                _ties.RemoveAll(tie => tie.Scandal == card || tie.Card == card);
            return other;
        }

        // An upgrade swaps the deck's card for a new instance; its tie follows.
        private void RetieUpgraded(CardData before, CardData after)
        {
            for (int i = 0; i < _ties.Count; i++)
                if (_ties[i].Card == before)
                    _ties[i] = (_ties[i].Scandal, after);
        }
    }
}
