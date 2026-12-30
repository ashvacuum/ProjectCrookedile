using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using UnityEngine;
using EventBus = Crookedile.Core.EventBus;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Allowance (Nepo Baby): the points each copy of an Allowance card has left this battle. A play uses one, a Top Up
    /// refills them.
    /// </summary>
    public class CardAllowance
    {
        // Only copies whose points have changed; any other copy still has its printed amount.
        private readonly Dictionary<CardData, int> _left = new Dictionary<CardData, int>();
        private bool _freeUseSpent;

        /// <summary>Extra points every card can hold (Trustee).</summary>
        public int CapBonus { get; set; }

        /// <summary>Points never drop below this (Family Fortune).</summary>
        public int Floor { get; set; }

        /// <summary>The first Allowance card each turn keeps its point (Old Money Talks).</summary>
        public bool FirstUseFreeEachTurn { get; set; }

        /// <summary>No card holds more than this.</summary>
        public int Cap => NepoBabyConfig.Current.AllowanceCap + CapBonus;

        /// <summary>What a Top Up refills this copy to; 0 for a card without Allowance.</summary>
        public int Full(CardData card) =>
            card == null || card.BaseAllowance <= 0 ? 0 : Mathf.Min(card.BaseAllowance + CapBonus, Cap);

        /// <summary>Points left on this copy; 0 for a card without Allowance.</summary>
        public int Left(CardData card)
        {
            if (card == null || card.BaseAllowance <= 0)
                return 0;
            return _left.TryGetValue(card, out int left) ? left : Mathf.Min(card.BaseAllowance, Cap);
        }

        /// <summary>Uses one point after a play. Publishes <see cref="AllowanceRanOutEvent"/> at 0.</summary>
        public void Use(CardData card)
        {
            int left = Left(card);
            if (left <= 0)
                return;
            if (FirstUseFreeEachTurn && !_freeUseSpent)
            {
                _freeUseSpent = true;
                return;
            }
            int next = Mathf.Max(left - 1, Floor);
            Set(card, next);
            if (next == 0)
                EventBus.Publish(new AllowanceRanOutEvent { Card = card });
        }

        /// <summary>Refills this copy. Returns the points added.</summary>
        public int TopUp(CardData card)
        {
            int added = Full(card) - Left(card);
            if (added <= 0)
                return 0;
            Set(card, Full(card));
            return added;
        }

        /// <summary>Takes every point off this copy (Splurge). Returns the points removed.</summary>
        public int Empty(CardData card)
        {
            int left = Left(card);
            if (left > 0)
                Set(card, 0);
            return left;
        }

        public void StartTurn() => _freeUseSpent = false;

        private void Set(CardData card, int points)
        {
            int before = Left(card);
            _left[card] = points;
            if (points != before)
                EventBus.Publish(new AllowanceChangedEvent { Card = card, Allowance = points });
        }
    }
}
