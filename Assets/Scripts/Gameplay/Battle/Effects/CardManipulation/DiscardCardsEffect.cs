using System;
using System.Linq;
using Crookedile.Core;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Randomly discards the given number of cards from the player's hand.</summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class DiscardCardsEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck == null)
                return;
            int amount = amountOverride ?? _amount;
            int discarded = 0;
            for (int i = 0; i < amount; i++)
            {
                // Never the card doing it: a Scandal that discards when drawn would clear itself for free.
                var others = ctx.Deck.Hand.Where(card => card != ctx.OwnerCard).ToList();
                if (others.Count == 0)
                    break;
                if (ctx.Deck.DiscardCard(others[BattleRandom.Range(0, others.Count)]))
                    discarded++;
            }
            GameLogger.LogInfo<DiscardCardsEffect>($"Discarded {discarded} cards");
        }

        public override string GetDescription() =>
            _amount == 1 ? "Discard a random card" : $"Discard {_amount} random cards";
    }
}
