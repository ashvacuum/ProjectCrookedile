using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Passes while the card this passive lives on is in the player's hand: "while held" penalties, so a curse
    /// in the draw pile or discard does nothing. Never passes for origin, ally or enemy passives.
    /// </summary>
    [Serializable]
    public class ThisCardInHandCondition : PassiveConditionBase
    {
        public override bool Evaluate(PassiveEvaluationContext ctx) =>
            ctx.OwnerCard != null && ctx.Deck != null && ctx.Deck.IsCardInHand(ctx.OwnerCard);

        public override string ConditionLabel => "this is in your hand";
    }
}
