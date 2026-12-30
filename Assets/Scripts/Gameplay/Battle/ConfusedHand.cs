using System.Collections.Generic;
using Crookedile.Data.Cards;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Confused: the random amounts this turn's hand resolves with, one per effect, by the card's place in hand. Cards
    /// drawn later keep their printed amounts.
    /// </summary>
    public class ConfusedHand
    {
        private const int MaxAmount = 3;

        private readonly List<int[]> _amounts = new List<int[]>();

        /// <summary>Rolls amounts for every card in <paramref name="hand"/>.</summary>
        public void Roll(IReadOnlyList<CardData> hand)
        {
            _amounts.Clear();
            foreach (var card in hand)
            {
                int effects = card.Effects?.Count ?? 0;
                var amounts = effects > 0 ? new int[effects] : null;
                for (int i = 0; i < effects; i++)
                    amounts[i] = BattleRandom.Range(0, MaxAmount + 1);
                _amounts.Add(amounts);
            }
        }

        public void Clear() => _amounts.Clear();

        /// <summary>The rolled amounts for the card at this place in hand; null = its printed amounts.</summary>
        public int[] AmountsAt(int handIndex) => handIndex < _amounts.Count ? _amounts[handIndex] : null;

        /// <summary>The card at this place was played, so the cards behind it move up one.</summary>
        public void OnPlayedFrom(int handIndex)
        {
            if (handIndex < _amounts.Count)
                _amounts.RemoveAt(handIndex);
        }
    }
}
