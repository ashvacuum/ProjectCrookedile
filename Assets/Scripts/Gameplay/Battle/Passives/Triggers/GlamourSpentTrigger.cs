using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires when you spend Glamour on a card cost or a spend effect (Reruns).</summary>
    [Serializable]
    public class GlamourSpentTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<GlamourSpentEvent>();

        public override Type EventType => typeof(GlamourSpentEvent);

        public override string TriggerLabel => "When you spend Glamour";
    }
}
