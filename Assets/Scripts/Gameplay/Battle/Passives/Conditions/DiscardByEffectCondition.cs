using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>For discard triggers: passes only when an effect discarded the card, not the end-of-turn sweep (Sexton).</summary>
    [Serializable]
    public class DiscardByEffectCondition : PassiveConditionBase
    {
        public override bool Evaluate(PassiveEvaluationContext ctx) =>
            ctx.EventCtx.Is<CardDiscardedEvent>() && ctx.EventCtx.As<CardDiscardedEvent>().ByEffect;

        public override string ConditionLabel => "an effect discarded it";
    }
}
