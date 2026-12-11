using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>For the rest of the battle, every Soothe you play is lower (Archbishop's cost).</summary>
    [Serializable]
    public class SootheReductionEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.BattleManager != null)
                ctx.BattleManager.SootheReduction += amountOverride ?? _amount;
        }

        public override string GetDescription() => $"Your Soothe amounts are {_amount} lower";
    }
}
