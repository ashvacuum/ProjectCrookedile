using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires when an Overpromise repayment comes up short (Comeback Tour, Bail Bondsman).</summary>
    [Serializable]
    public class RepaymentMissedTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<RepaymentMissedEvent>();

        public override Type EventType => typeof(RepaymentMissedEvent);

        public override string TriggerLabel => "When you miss a repayment";
    }
}
