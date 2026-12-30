using System;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// One printed cost of a card: what it is paid with, and how much. <c>CardPrices</c> works out what the card costs
    /// in battle.
    /// </summary>
    [Serializable]
    public class CardCost
    {
        [Tooltip("What it is paid with: Energy (ActionPoints) or Glamour")]
        [SerializeField]
        private CostType _costType;

        [Tooltip("Amount required, before discounts and statuses (0 = free)")]
        [SerializeField]
        private int _baseAmount;

        [Tooltip("If true, this card costs all remaining Action Points (X cost)")]
        [SerializeField]
        private bool _isXCost;

        [Tooltip("Minimum cost (can't go below this, even with reductions)")]
        [SerializeField]
        private int _minimumCost = 0;

        [Tooltip("Maximum cost (can't go above this, even with increases)")]
        [SerializeField]
        private int _maximumCost = 99;

        public CostType CostType => _costType;

        /// <summary>Amount required, before any discount or status.</summary>
        public int BaseAmount => _baseAmount;

        /// <summary><see cref="BaseAmount"/> kept within this cost's minimum and maximum.</summary>
        public int CurrentAmount => Mathf.Clamp(_baseAmount, _minimumCost, _maximumCost);

        /// <summary>Costs all the energy the player has left.</summary>
        public bool IsXCost => _isXCost;

        public CardCost() { }

        public CardCost(CostType costType, int amount, bool isXCost = false)
        {
            _costType = costType;
            _baseAmount = amount;
            _isXCost = isXCost;
        }
    }
}
