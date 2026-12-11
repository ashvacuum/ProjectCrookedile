using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires when one of your cards uses its last Allowance point (Cut Off).</summary>
    [Serializable]
    public class AllowanceRanOutTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<AllowanceRanOutEvent>();

        public override Type EventType => typeof(AllowanceRanOutEvent);

        public override string TriggerLabel => "When a card's Allowance runs out";
    }
}
