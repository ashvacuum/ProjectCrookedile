using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Passes when the card the event names (the card drawn, played, discarded) is the card this passive lives
    /// on: "when you draw this". Never passes for origin, ally or enemy passives.
    /// ponytail: compares card assets, so two copies of one card both answer to either copy's event; track
    /// card instances if a deck ever holds duplicates of a card with this condition.
    /// </summary>
    [Serializable]
    public class TriggeringCardIsThisCondition : PassiveConditionBase
    {
        public override bool Evaluate(PassiveEvaluationContext ctx) =>
            ctx.OwnerCard != null && ctx.EventCtx.GetCard() == ctx.OwnerCard;

        public override string ConditionLabel => "it's this card";

        public override string MergedLabel(PassiveTriggerBase trigger) =>
            trigger is CardDrawnTrigger ? "When drawn" : null;
    }
}
