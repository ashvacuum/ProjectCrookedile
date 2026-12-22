using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Fires each time Opinion drops, whatever the source: a push that gets past Support, or a loss
    /// that skips it (smears, turncoats, echo chamber decay). At 0 it fires before the battle is lost.
    /// </summary>
    [Serializable]
    public class OpinionLostTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<OpinionLostEvent>();

        public override Type EventType => typeof(OpinionLostEvent);

        public override string TriggerLabel => "When you lose Opinion";
    }
}
