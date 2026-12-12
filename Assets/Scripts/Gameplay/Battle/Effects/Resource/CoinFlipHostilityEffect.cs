using System;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Flips a coin on <see cref="BattleRandom"/>: either Aggravates or Soothes the target(s) by the
    /// same amount, never both. Aggravate respects Fanatic, Soothe respects Hardened, as in
    /// <see cref="ShiftHostilityEffect"/>.
    /// </summary>
    [Serializable]
    public class CoinFlipHostilityEffect : BattleEffect
    {
        [Tooltip("Hostility moved either way.")]
        [Min(1)]
        [SerializeField]
        private int _amount = 2;

        [Tooltip("Chance (1-100) that the flip Aggravates; otherwise it Soothes.")]
        [Range(1, 99)]
        [SerializeField]
        private int _aggravateChancePercent = 50;

        [Tooltip("Which enemies the flip moves. One flip covers every target.")]
        [SerializeField]
        private TargetType _target = TargetType.Opponent;

        public override TargetType Target => _target;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            int amount = amountOverride ?? _amount;
            if (amount <= 0)
                return;

            bool aggravate = BattleRandom.Chance(_aggravateChancePercent / 100f);
            foreach (var (stats, _) in ctx.GetTargets(_target))
            {
                if (aggravate)
                    ctx.GainHostilityCounted(stats, amount);
                else
                    ctx.LastHostilityLost += stats.ReduceHostility(amount);
            }

            GameLogger.LogInfo<CoinFlipHostilityEffect>(
                $"Coin flip {(aggravate ? "Aggravated" : "Soothed")} {amount} ({_target})"
            );
        }

        public override string GetDescription()
        {
            string where = _target == TargetType.Opponent ? "" : $" ({EffectText.Target(_target)})";
            return $"Aggravate or Soothe {_amount} at random{where}";
        }
    }
}
