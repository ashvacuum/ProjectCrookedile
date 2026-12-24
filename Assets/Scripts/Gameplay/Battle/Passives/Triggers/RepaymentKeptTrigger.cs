using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires when an Overpromise repayment is paid in full (Promise Kept).</summary>
    [Serializable]
    public class RepaymentKeptTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<RepaymentKeptEvent>();

        public override Type EventType => typeof(RepaymentKeptEvent);

        public override string TriggerLabel => "When you repay all you owe";
    }
}
