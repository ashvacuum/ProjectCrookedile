using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>An extra Glamour tick, now, in the player's action phase.</summary>
    [Serializable]
    public sealed class TriggerGlamourTickEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.IsPlayerCard)
                ctx.BattleManager?.Celebrity.TickGlamour();
        }

        public override string GetDescription() => "Your Glamour ticks now";
    }
}
