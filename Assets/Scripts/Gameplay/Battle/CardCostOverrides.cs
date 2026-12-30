using System.Collections.Generic;
using Crookedile.Data.Cards;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// What card effects have done to each card's energy cost: reductions that last the battle, and increases or a free
    /// play that last the turn. <see cref="CardPrices"/> turns them into a price.
    /// ponytail: keyed by CardData, so copies of one card share a change. Fine while copies are rare in the pool; key by
    /// instance if that changes.
    /// </summary>
    public class CardCostOverrides
    {
        /// <summary>The <see cref="GetReduction"/> of a card made free for the battle.</summary>
        public const int FreeSentinel = int.MaxValue;

        private readonly Dictionary<CardData, int> _reductions = new Dictionary<CardData, int>();

        // Set only while every card in hand is free until the next play (MakeAllCardsFreeNextPlayEffect).
        private Dictionary<CardData, int> _snapshot;

        // Until the turn ends. Apart from the battle-long reductions, so a snapshot never touches them.
        private readonly Dictionary<CardData, int> _increasesThisTurn =
            new Dictionary<CardData, int>();
        private readonly HashSet<CardData> _freeThisTurn = new HashSet<CardData>();

        /// <summary>The card costs this much more until the turn ends (stacks).</summary>
        public void IncreaseThisTurn(CardData card, int increase)
        {
            if (increase > 0)
                _increasesThisTurn[card] = GetIncreaseThisTurn(card) + increase;
        }

        /// <summary>
        /// The card's next play this turn is free, whatever its increases. Playing it uses that up
        /// (<see cref="ConsumeFreeThisTurn"/>), so a card that returns to hand can't loop for free.
        /// </summary>
        public void MakeFreeThisTurn(CardData card) => _freeThisTurn.Add(card);

        public void ConsumeFreeThisTurn(CardData card) => _freeThisTurn.Remove(card);

        public int GetIncreaseThisTurn(CardData card) =>
            _increasesThisTurn.TryGetValue(card, out int i) ? i : 0;

        /// <summary>True if the card was made free, for its next play this turn or for the battle.</summary>
        public bool IsFree(CardData card) =>
            _freeThisTurn.Contains(card) || GetReduction(card) == FreeSentinel;

        /// <summary>Call at the start of each turn.</summary>
        public void ClearTurnModifiers()
        {
            _increasesThisTurn.Clear();
            _freeThisTurn.Clear();
        }

        /// <summary>The card costs this much less for the battle (stacks). A negative amount raises its cost.</summary>
        public void ApplyReduction(CardData card, int reduction) =>
            _reductions[card] = GetReduction(card) + reduction;

        /// <summary>The card costs nothing for the battle.</summary>
        public void MakeFree(CardData card) => _reductions[card] = FreeSentinel;

        /// <summary>The card's battle-long reduction, or <see cref="FreeSentinel"/>.</summary>
        public int GetReduction(CardData card) => _reductions.TryGetValue(card, out int r) ? r : 0;

        /// <summary>Remembers the battle-long reductions, replacing any earlier snapshot.</summary>
        public void Snapshot() => _snapshot = new Dictionary<CardData, int>(_reductions);

        /// <summary>Puts the reductions back as <see cref="Snapshot"/> found them. Does nothing without one.</summary>
        public void RestoreSnapshot()
        {
            if (_snapshot == null)
                return;
            _reductions.Clear();
            foreach (var kvp in _snapshot)
                _reductions[kvp.Key] = kvp.Value;
            _snapshot = null;
        }
    }
}
