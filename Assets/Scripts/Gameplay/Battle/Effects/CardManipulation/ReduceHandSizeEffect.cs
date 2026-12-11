using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>For the rest of the battle your hand holds fewer cards (Talk Show Host's cost).</summary>
    [Serializable]
    public class ReduceHandSizeEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null) =>
            ctx.Deck?.ReduceMaxHandSize(amountOverride ?? _amount);

        public override string GetDescription() => $"Your hand holds {_amount} card{(_amount == 1 ? "" : "s")} fewer";
    }
}
