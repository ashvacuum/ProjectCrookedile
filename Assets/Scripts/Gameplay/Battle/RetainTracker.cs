using System.Collections.Generic;
using Crookedile.Data.Cards;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Which cards stay in hand through the end-of-turn discard. Every copy in a battle is its own CardData
    /// (<see cref="DeckManager"/>), so a mark keeps one copy.
    ///
    /// A card holds one mark at most: for this turn, gone when <see cref="ClearTurnMarks"/> runs after the end-of-turn
    /// discard, or for the battle, gone when the card leaves the hand.
    /// </summary>
    public class RetainTracker
    {
        private readonly HashSet<CardData> _turnMarks = new HashSet<CardData>();
        private readonly HashSet<CardData> _battleMarks = new HashSet<CardData>();

        public bool IsMarked(CardData card) => _turnMarks.Contains(card) || _battleMarks.Contains(card);

        /// <summary>
        /// Marks a card in hand. A battle-long mark takes the place of a one-turn mark. Returns false when the card is
        /// already marked for that long.
        /// </summary>
        public bool TryMark(CardData card, bool untilEndOfBattle)
        {
            if (_battleMarks.Contains(card))
                return false;
            if (!untilEndOfBattle)
                return _turnMarks.Add(card);
            _turnMarks.Remove(card);
            return _battleMarks.Add(card);
        }

        /// <summary>Call when a card leaves the hand, so it isn't still marked if it comes back.</summary>
        public void Unmark(CardData card)
        {
            _turnMarks.Remove(card);
            _battleMarks.Remove(card);
        }

        /// <summary>
        /// Moves a card's mark to the one that takes its place in hand (an upgrade or a token replacement).
        /// </summary>
        public void TransferMark(CardData from, CardData to)
        {
            if (_turnMarks.Remove(from))
                _turnMarks.Add(to);
            if (_battleMarks.Remove(from))
                _battleMarks.Add(to);
        }

        public void ClearTurnMarks() => _turnMarks.Clear();
    }
}
