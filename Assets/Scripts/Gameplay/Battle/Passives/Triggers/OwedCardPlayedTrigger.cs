using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires after an Owed card plays itself on an effect discard (Silver Spoon, Expense It).</summary>
    [Serializable]
    public class OwedCardPlayedTrigger : PassiveTriggerBase
    {
        public override bool Matches(PassiveEventContext ctx) => ctx.Is<OwedCardPlayedEvent>();

        public override Type EventType => typeof(OwedCardPlayedEvent);

        public override string TriggerLabel => "When an Owed card plays itself";
    }
}
