using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Upgraded Gospel: for the rest of the battle a Fanatic that runs out gains no Jaded.</summary>
    [Serializable]
    public class FanaticsLapseWithoutJadedEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            var fanatics = ctx.BattleManager?.Fanatics;
            if (fanatics != null)
                fanatics.LapseWithoutJaded = true;
        }

        public override string GetDescription() => "Fanatics that run out gain no Jaded";
    }
}
