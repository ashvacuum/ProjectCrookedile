using System;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// One printed cost of a card: what it is paid with, and how much. Everything that changes a
    /// price during battle is applied by <c>CardPlayController.GetEffectiveCardCost</c>.
    /// </summary>
    [Serializable]
    public class CardCost
    {
        [Tooltip("Type of cost (None or ActionPoints)")]
        [SerializeField]
        private CostType _costType;

        [Tooltip("Base amount of Action Points required (0 = free)")]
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

        /// <summary>
        /// Type of cost (None or ActionPoints).
        /// </summary>
        public CostType CostType => _costType;

        /// <summary>
        /// Amount required, before any discount or status.
        /// </summary>
        public int BaseAmount => _baseAmount;

        /// <summary>
        /// <see cref="BaseAmount"/> kept within this cost's minimum and maximum.
        /// </summary>
        public int CurrentAmount => Mathf.Clamp(_baseAmount, _minimumCost, _maximumCost);

        /// <summary>
        /// Is this an X cost card (costs all remaining AP)?
        /// </summary>
        public bool IsXCost => _isXCost;

        /// <summary>
        /// Default constructor for serialization.
        /// </summary>
        public CardCost() { }

        /// <summary>
        /// Creates a new card cost.
        /// </summary>
        /// <param name="costType">Type of cost</param>
        /// <param name="amount">Base amount required</param>
        /// <param name="isXCost">If true, costs all remaining AP</param>
        public CardCost(CostType costType, int amount, bool isXCost = false)
        {
            _costType = costType;
            _baseAmount = amount;
            _isXCost = isXCost;
        }
    }
}
