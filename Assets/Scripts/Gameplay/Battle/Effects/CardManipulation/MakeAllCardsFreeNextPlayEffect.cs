using System;
using Crookedile.Core;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Every card in hand costs nothing until the player plays one. Then each card's cost goes back to what it was,
    /// earlier reductions included.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class MakeAllCardsFreeNextPlayEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck == null || ctx.Deck.HandCount == 0)
            {
                GameLogger.LogInfo<MakeAllCardsFreeNextPlayEffect>("Hand is empty — no-op");
                return;
            }

            CardCostOverrides costs = ctx.Deck.Costs;
            costs.Snapshot();
            foreach (var card in ctx.Deck.Hand)
                costs.MakeFree(card);

            GameLogger.LogInfo<MakeAllCardsFreeNextPlayEffect>(
                $"Made {ctx.Deck.HandCount} card(s) free — will revert after the next card played"
            );

            void OnNextCardPlayed(CardPlayedEvent e)
            {
                if (!e.IsPlayer)
                    return;
                EventBus.Unsubscribe<CardPlayedEvent>(OnNextCardPlayed);
                costs.RestoreSnapshot();
                GameLogger.LogInfo<MakeAllCardsFreeNextPlayEffect>(
                    "Next-play revert fired — cost reductions restored to pre-effect state"
                );
            }
            EventBus.Subscribe<CardPlayedEvent>(OnNextCardPlayed);
        }

        public override string GetDescription() =>
            "All cards in hand cost 0 Energy. Reverts after the next card you play.";
    }
}
