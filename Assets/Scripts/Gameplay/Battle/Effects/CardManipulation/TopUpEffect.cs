using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Top Up (Trust Fund): refills Allowance cards to the cap. Scope picks which cards.
    /// </summary>
    [Serializable]
    public class TopUpEffect : BattleEffect
    {
        public enum TopUpScope
        {
            RandomInHand, // one random Allowance card in hand below the cap
            AllInHand,
            AllOwned, // hand, draw pile and discard pile (Inheritance)
        }

        [Tooltip("Which Allowance cards are refilled.")]
        [SerializeField]
        private TopUpScope _scope = TopUpScope.AllInHand;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            var deck = ctx.Deck;
            if (deck == null)
                return;
            var pool = new List<CardData>(deck.Hand);
            if (_scope == TopUpScope.AllOwned)
            {
                pool.AddRange(deck.DrawPile);
                pool.AddRange(deck.DiscardPile);
            }
            pool.RemoveAll(c =>
                c == null || c.BaseAllowance <= 0 || deck.Allowance.Left(c) >= deck.Allowance.Full(c)
            );
            if (pool.Count == 0)
                return;
            if (_scope == TopUpScope.RandomInHand)
            {
                var one = pool[BattleRandom.Range(0, pool.Count)];
                pool.Clear();
                pool.Add(one);
            }
            int added = 0;
            foreach (var card in pool)
                added += deck.Allowance.TopUp(card);
            GameLogger.LogInfo<TopUpEffect>($"Topped up {pool.Count} card(s), +{added} Allowance");
        }

        public override string GetDescription() =>
            _scope switch
            {
                TopUpScope.RandomInHand => "[top_up:Top Up] a card in hand",
                TopUpScope.AllInHand => "[top_up:Top Up] your hand",
                _ => "[top_up:Top Up] every card you own",
            };
    }
}
