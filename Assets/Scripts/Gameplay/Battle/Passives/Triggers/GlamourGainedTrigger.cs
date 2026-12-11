using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Fires when an effect gains you Glamour, at least the set amount at once (Paparazzi: 3+).</summary>
    [Serializable]
    public class GlamourGainedTrigger : PassiveTriggerBase
    {
        [Tooltip("Fires only for gains of at least this much at once.")]
        [MinValue(1)]
        [SerializeField]
        private int _minAmount = 1;

        public override bool Matches(PassiveEventContext ctx) =>
            ctx.Is<GlamourGainedEvent>() && ctx.As<GlamourGainedEvent>().Amount >= _minAmount;

        public override Type EventType => typeof(GlamourGainedEvent);

        public override string TriggerLabel =>
            _minAmount > 1 ? $"When you gain {_minAmount}+ Glamour at once" : "When you gain Glamour";
    }
}
