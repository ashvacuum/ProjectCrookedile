using System;
using System.Collections.Generic;
using Crookedile.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Overpromise X: gain X Glamour now; X is owed back at the start of your next turn.</summary>
    [Serializable]
    public sealed class OverpromiseGlamourEffect : BattleEffect
    {
        [Tooltip("Glamour amount. Ignored when Amount Source is not Fixed.")]
        [MinValue(0)]
        [SerializeField]
        private int _amount = 2;

        [Tooltip("Where to read the amount from (Star Credit: CurrentGlamour x0.5).")]
        [SerializeField]
        private EffectContextValue _amountSource = EffectContextValue.FixedAmount;

        [SerializeField]
        private EffectContextValue _perXSource = EffectContextValue.None;

        [SerializeField]
        private float _multiplier = 1f;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            int amount = ResolveScaledAmount(
                ctx,
                amountOverride,
                _amount,
                _amountSource,
                _perXSource,
                _multiplier
            );
            if (amount <= 0)
                return;
            ctx.PlayerStatusEffects.ApplyStatus(
                StatusRegistry.Get<GlamourStatus>(),
                amount,
                StatusDurationType.Permanent
            );
            ctx.BattleManager.Celebrity.Overpromise(amount);
            Crookedile.Core.EventBus.Publish(new GlamourGainedEvent { Amount = amount });
        }

        public override string GetDescription() =>
            $"Overpromise {DescribeScaledAmount(_amount, _amountSource, _perXSource, _multiplier)}";
    }

    /// <summary>Owe Glamour without gaining any (NDA): repaid at the start of your next turn.</summary>
    [Serializable]
    public sealed class OweGlamourEffect : BattleEffect
    {
        [Tooltip("Glamour amount.")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 2;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.Owe(amountOverride ?? _amount);
        }

        public override string GetDescription() => $"Owe {_amount} Glamour";
    }

    /// <summary>Cancels owed Glamour, then runs its effects with the Glamour cancelled times the per-Glamour amount (Debt Consolidation: 3 Support each).</summary>
    [Serializable]
    public sealed class CancelOwedGlamourEffect : BattleEffect
    {
        [Tooltip("Most owed Glamour cancelled. 0 = all of it.")]
        [MinValue(0)]
        [SerializeField]
        private int _max = 0;

        [Tooltip("Optional: run with (Glamour cancelled x Amount Per Glamour) as the amount.")]
        [SerializeReference]
        private List<BattleEffect> _perCancelled = new List<BattleEffect>();

        [MinValue(0)]
        [SerializeField]
        private int _amountPerGlamour = 0;

        public override bool NeedsChosenEnemy => AnyNeedsChosenEnemy(_perCancelled);

        public override TargetType Reach => ReachOf(_perCancelled);

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            int cancelled = ctx.BattleManager.Celebrity.CancelOwed(_max);
            if (cancelled > 0 && _amountPerGlamour > 0)
                foreach (var effect in _perCancelled)
                    effect?.Execute(ctx, cancelled * _amountPerGlamour);
        }

        public override string GetDescription() =>
            (_max <= 0 ? "Cancel all Glamour debt" : $"Cancel {_max} Glamour debt")
            + (
                _amountPerGlamour > 0 && _perCancelled.Count > 0
                    ? $"; per Glamour cancelled: {_perCancelled[0]?.GetDescription()} ({_amountPerGlamour} each)"
                    : ""
            );
    }

    /// <summary>The repayment due next turn waits one turn longer (Payment Holiday, Empty Promise).</summary>
    [Serializable]
    public sealed class DelayRepaymentEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.DelayRepayment();
        }

        public override string GetDescription() => "Repay a turn later";
    }

    /// <summary>Too Big to Fail: the next missed repayment costs no Opinion.</summary>
    [Serializable]
    public sealed class ForgiveNextShortfallEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.NextShortfallFree = true;
        }

        public override string GetDescription() => "Your next shortfall costs nothing";
    }

    /// <summary>Lose a share of your Glamour, rounded down (Backhanded Thanks loses half). Not a spend.</summary>
    [Serializable]
    public sealed class LoseGlamourFractionEffect : BattleEffect
    {
        [Tooltip("Share of current Glamour lost (0.5 = half, rounded down).")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _fraction = 0.5f;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            int lose = Mathf.FloorToInt(ctx.BattleManager.Celebrity.CurrentGlamour * _fraction);
            if (lose > 0)
                ctx.PlayerStatusEffects.RemoveStacksNotify<GlamourStatus>(lose);
        }

        public override string GetDescription() =>
            _fraction >= 1f
                ? "Lose all your Glamour"
                : (
                    Mathf.Approximately(_fraction, 0.5f)
                        ? "Lose half your Glamour"
                        : $"Lose {_fraction:P0} of your Glamour"
                );
    }

    /// <summary>Enemy pushes take no Glamour for the rest of the battle (Household Name).</summary>
    [Serializable]
    public sealed class KeepGlamourOnHitEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.GlamourKeptOnHit = true;
        }

        public override string GetDescription() => "Enemy pushes no longer take your Glamour";
    }

    /// <summary>Enemy pushes take no Glamour until the next player turn starts (Airbrushed).</summary>
    [Serializable]
    public sealed class KeepGlamourUntilNextTurnEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.GlamourKeptThisTurn = true;
        }

        public override string GetDescription() =>
            "Enemy pushes don't take your Glamour until your next turn";
    }

    /// <summary>Glamour no longer ticks into the meter for the rest of the battle (Under Contract).</summary>
    [Serializable]
    public sealed class StopGlamourTickEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.GlamourNoTick = true;
        }

        public override string GetDescription() => "Glamour no longer ticks";
    }

    /// <summary>Each enemy push that lowers Opinion takes more Glamour for the rest of the battle (Manager's cost).</summary>
    [Serializable]
    public sealed class ExtraGlamourPerHitEffect : BattleEffect
    {
        [Tooltip("Extra Glamour lost to each enemy push that lowers Opinion.")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.ExtraGlamourPerHit += amountOverride ?? _amount;
        }

        public override string GetDescription() => $"Enemy pushes take {_amount} more Glamour";
    }

    /// <summary>At or above a Glamour threshold, Glamour ticks more (Entourage).</summary>
    [Serializable]
    public sealed class GlamourTickBonusEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _threshold = 10;

        [MinValue(1)]
        [SerializeField]
        private int _bonus = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.TickBonusThreshold = _threshold;
            ctx.BattleManager.Celebrity.TickBonus += _bonus;
        }

        public override string GetDescription() =>
            $"While you have {_threshold}+ Glamour, it ticks {_bonus} more";
    }

    /// <summary>The first card each turn that costs Glamour costs less Glamour (Talent Agent).</summary>
    [Serializable]
    public sealed class GlamourCostDiscountEffect : BattleEffect
    {
        [Tooltip("Glamour amount.")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.FirstGlamourCostDiscount += amountOverride ?? _amount;
        }

        public override string GetDescription() =>
            $"The first card each turn that costs Glamour costs {_amount} less Glamour";
    }

    /// <summary>Missed repayments read lower on the shortfall curve (Loan Officer).</summary>
    [Serializable]
    public sealed class ShortfallStepReductionEffect : BattleEffect
    {
        [Tooltip("Glamour amount.")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.ShortfallStepReduction += amountOverride ?? _amount;
        }

        public override string GetDescription() =>
            "Missed repayments cost one step less on the curve";
    }

    /// <summary>Rehearsed: Reruns returns the line you choose instead of a random one.</summary>
    [Serializable]
    public sealed class RehearsedEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.IsPlayerCard && ctx.BattleManager != null)
                ctx.BattleManager.Celebrity.RerunsChoose = true;
        }

        public override string GetDescription() => "Reruns returns the line you choose";
    }

    /// <summary>Shock Value: Signature Lines deal more Sway and Aggravate their target (read via the SignatureLine values).</summary>
    [Serializable]
    public sealed class SignatureLineBoostEffect : BattleEffect
    {
        [Tooltip("Extra Sway on every Signature Line this battle.")]
        [MinValue(0)]
        [SerializeField]
        private int _sway = 4;

        [Tooltip("Hostility every Signature Line adds to its target this battle.")]
        [MinValue(0)]
        [SerializeField]
        private int _aggravate = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.BattleManager == null)
                return;
            ctx.BattleManager.Celebrity.SignatureLineSway += _sway;
            ctx.BattleManager.Celebrity.SignatureLineAggravate += _aggravate;
        }

        public override string GetDescription() =>
            $"Signature Lines deal +{_sway} Sway and Aggravate {_aggravate}";
    }

    /// <summary>Quotable: lines deal more Sway and Soothe more (read via the LineBonus value).</summary>
    [Serializable]
    public sealed class LineBonusEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.IsPlayerCard && ctx.BattleManager != null)
                ctx.BattleManager.Celebrity.LineBonus += amountOverride ?? _amount;
        }

        public override string GetDescription() =>
            $"Lines deal +{_amount} Sway and Soothe +{_amount}";
    }
}
