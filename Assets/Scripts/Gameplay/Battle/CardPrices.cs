using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// What a card costs the player right now, and paying for it. The one place a price is worked out: the printed cost
    /// with every status, card effect and discount that changes it.
    /// </summary>
    [Debuggable("CardPlay", LogLevel.Info)]
    public class CardPrices
    {
        private readonly BattleStats _player;
        private readonly EffectResolver _resolver;
        private readonly CardCostOverrides _overrides;
        private readonly CelebrityState _celebrity;

        // For the next cards played this turn, whatever they are.
        private int _freePlays;
        private int _nextCardDiscount;

        public CardPrices(
            BattleStats player,
            EffectResolver resolver,
            CardCostOverrides overrides,
            CelebrityState celebrity
        )
        {
            _player = player;
            _resolver = resolver;
            _overrides = overrides;
            _celebrity = celebrity;
        }

        public void StartTurn()
        {
            _freePlays = 0;
            _nextCardDiscount = 0;
        }

        /// <summary>The next <paramref name="count"/> cards played this turn cost no energy.</summary>
        public void GrantFreePlays(int count)
        {
            if (count > 0)
                _freePlays += count;
        }

        /// <summary>The next card played this turn costs <paramref name="amount"/> less energy (stacks).</summary>
        public void DiscountNextCard(int amount)
        {
            if (amount > 0)
                _nextCardDiscount += amount;
        }

        /// <summary>Energy the card costs now, never below 0. An X cost is all the energy the player has.</summary>
        public int EnergyCost(CardData card)
        {
            var cost = Find(card, CostType.ActionPoints);
            if (cost == null)
                return 0;
            if (cost.IsXCost)
                return _player.CurrentActionPoints;
            if (_freePlays > 0 || _overrides.IsFree(card) || LiveValue(card, card.FreeWhile) >= 1)
                return 0;

            return Mathf.Max(
                0,
                _resolver.PlayerStatusEffects.ModifyCardCost(cost.CurrentAmount)
                    - _overrides.GetReduction(card)
                    + _overrides.GetIncreaseThisTurn(card)
                    - Mathf.Max(0, LiveValue(card, card.CostReductionPerX))
                    - _nextCardDiscount
            );
        }

        /// <summary>Glamour the card costs now, less Talent Agent's discount on the first such card each turn.</summary>
        public int GlamourCost(CardData card)
        {
            int amount = Find(card, CostType.Glamour)?.CurrentAmount ?? 0;
            return amount > 0 && !_celebrity.GlamourDiscountUsedThisTurn
                ? Mathf.Max(0, amount - _celebrity.FirstGlamourCostDiscount)
                : amount;
        }

        public bool CanAfford(CardData card) =>
            _player.CurrentActionPoints >= EnergyCost(card) && _celebrity.CurrentGlamour >= GlamourCost(card);

        /// <summary>Pays for a card about to be played, and uses up the discounts it was played with.</summary>
        public void Pay(CardData card)
        {
            if (Find(card, CostType.ActionPoints) != null)
            {
                int energy = EnergyCost(card);
                _player.SpendActionPoints(energy);
                GameLogger.LogInfo<CardPrices>($"Paid {energy} AP for {card.CardName}");
            }
            _overrides.ConsumeFreeThisTurn(card);

            if (Find(card, CostType.Glamour) != null)
            {
                int glamour = GlamourCost(card);
                _celebrity.GlamourDiscountUsedThisTurn = true;
                if (glamour > 0)
                    _celebrity.SpendGlamour(glamour);
            }

            if (_freePlays > 0)
                _freePlays--;
            else
                _nextCardDiscount = 0;
        }

        /// <summary>The card's printed cost of this type, upgraded or not; null if it has none.</summary>
        private static CardCost Find(CardData card, CostType type) =>
            card?.GetCosts()?.Find(cost => cost != null && cost.CostType == type);

        /// <summary>A number read off the battle as it stands, for costs printed as "1 less per X" or "free while X".</summary>
        // ponytail: a fresh context per query, a few per hand per repaint. Pool it if profiling ever cares.
        private int LiveValue(CardData card, EffectContextValue value)
        {
            // An asset saved before the field existed reads FixedAmount (0), which means None here too.
            if (value == EffectContextValue.None || value == EffectContextValue.FixedAmount)
                return 0;
            var ctx = _resolver.CreateContext(isPlayerCard: true);
            ctx.OwnerCard = card;
            return ctx.GetValue(value);
        }
    }
}
