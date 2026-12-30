using System.Collections.Generic;
using Crookedile.Data.Cards;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Tracks retain marks for cards in hand.
    ///
    /// Marks are COUNTED per CardData, not set-membership: duplicate copies of one card
    /// asset share the same CardData reference, so a set would retain every copy when one
    /// was marked. A count of N protects exactly N copies at end-of-turn discard.
    ///
    /// A copy holds one mark at most, so the marks of both scopes together never outnumber the
    /// copies in hand, and a copy that leaves takes everything it held with it.
    ///
    /// Two scopes: turn marks expire when <see cref="ClearTurnMarks"/> runs after the
    /// end-of-turn discard; battle marks persist until the copy is played, exhausted or
    /// force-discarded (consuming its mark).
    /// </summary>
    public class RetainTracker
    {
        private readonly Dictionary<CardData, int> _turnMarks = new Dictionary<CardData, int>();
        private readonly Dictionary<CardData, int> _battleMarks = new Dictionary<CardData, int>();

        /// <summary>
        /// Marks a copy of the card that has no mark yet. When every copy in hand has one, a
        /// battle-long mark takes the place of a one-turn mark, and anything else returns false:
        /// retaining a copy twice must not bank a phantom mark for a copy drawn later.
        /// </summary>
        public bool TryMark(CardData card, int copiesInHand, bool untilEndOfBattle)
        {
            bool allMarked = Count(_turnMarks, card) + Count(_battleMarks, card) >= copiesInHand;
            if (allMarked && !(untilEndOfBattle && TryConsume(_turnMarks, card)))
                return false;
            Add(untilEndOfBattle ? _battleMarks : _turnMarks, card);
            return true;
        }

        /// <summary>
        /// Spends a mark when a copy leaves the hand by being played, exhausted, force-discarded
        /// or put back on the draw pile, so the mark can't transfer to another copy of the same
        /// card. Turn marks spend first.
        /// </summary>
        public void ConsumeMark(CardData card)
        {
            if (!TryConsume(_turnMarks, card))
                TryConsume(_battleMarks, card);
        }

        /// <summary>
        /// Moves a copy's mark to the card that takes its place in hand (an upgrade or a token
        /// replacement). Turn marks move first.
        /// </summary>
        public void TransferMark(CardData from, CardData to)
        {
            if (TryConsume(_turnMarks, from))
                Add(_turnMarks, to);
            else if (TryConsume(_battleMarks, from))
                Add(_battleMarks, to);
        }

        /// <summary>
        /// Starts an end-of-turn discard pass over local allowance copies, so each mark
        /// protects exactly one copy this pass. Battle-long marks are consumed locally
        /// only — the master counts persist.
        /// </summary>
        public DiscardPass BeginDiscardPass() => new DiscardPass(_turnMarks, _battleMarks);

        /// <summary>One-turn retains expire after the end-of-turn discard; battle marks persist.</summary>
        public void ClearTurnMarks() => _turnMarks.Clear();

        private static int Count(Dictionary<CardData, int> marks, CardData card) =>
            marks.TryGetValue(card, out int count) ? count : 0;

        private static void Add(Dictionary<CardData, int> marks, CardData card) =>
            marks[card] = Count(marks, card) + 1;

        private static bool TryConsume(Dictionary<CardData, int> marks, CardData card)
        {
            if (!marks.TryGetValue(card, out int count) || count <= 0)
                return false;
            if (count == 1)
                marks.Remove(card);
            else
                marks[card] = count - 1;
            return true;
        }

        /// <summary>Per-pass allowances for one end-of-turn discard sweep.</summary>
        public class DiscardPass
        {
            private readonly Dictionary<CardData, int> _turnLeft;
            private readonly Dictionary<CardData, int> _battleLeft;

            internal DiscardPass(
                Dictionary<CardData, int> turnMarks,
                Dictionary<CardData, int> battleMarks
            )
            {
                _turnLeft = new Dictionary<CardData, int>(turnMarks);
                _battleLeft = new Dictionary<CardData, int>(battleMarks);
            }

            /// <summary>True when the card had an unspent allowance this pass (now consumed).</summary>
            public bool TryRetain(CardData card) =>
                TryConsume(_turnLeft, card) || TryConsume(_battleLeft, card);
        }
    }
}
