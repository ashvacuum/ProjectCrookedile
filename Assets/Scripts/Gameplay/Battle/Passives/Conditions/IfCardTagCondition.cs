using System;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// For card-event triggers: passes only if the triggering card carries a tag (e.g. "line" for
    /// Signature Lines and Movie Quotes).
    /// </summary>
    [Serializable]
    public class IfCardTagCondition : PassiveConditionBase
    {
        [Tooltip("The tag the triggering card must carry.")]
        [SerializeField]
        private string _tag = "line";

        public override bool Evaluate(PassiveEvaluationContext ctx)
        {
            var card = ctx.EventCtx.GetCard();
            return card != null && card.HasTag(_tag);
        }

        public override string ConditionLabel => _tag == "line" ? "it's a line" : $"the card is tagged {_tag}";

        public override string MergedLabel(PassiveTriggerBase trigger) =>
            _tag == "line" && trigger is CardPlayedTrigger { FiltersByType: false } ? "When you play a [line:line]" : null;
    }
}
