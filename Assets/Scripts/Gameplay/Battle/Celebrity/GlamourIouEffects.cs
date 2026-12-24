using System;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Gains Glamour (player-side stacking status). Read it with EffectContextValue.CurrentGlamour.</summary>
    [Serializable]
    public class GainGlamourEffect : BattleEffect
    {
        [Tooltip("Base Glamour to gain. Ignored when Amount Source is not Fixed.")]
        [ShowIf("@_amountSource == EffectContextValue.FixedAmount")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        [Tooltip(
            "Where to read the amount from at runtime (e.g. CurrentGlamour doubles it; CurrentSupport with x0.5 halves Support)."
        )]
        [SerializeField]
        private EffectContextValue _amountSource = EffectContextValue.FixedAmount;

        [Tooltip("Optional scaling: multiply the amount by this context value. None = no scaling.")]
        [SerializeField]
        private EffectContextValue _perXSource = EffectContextValue.None;

        [Tooltip("Optional flat multiplier applied last. Values <= 0 are treated as 1.")]
        [SerializeField]
        private float _multiplier = 1f;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.PlayerStatusEffects == null)
                return;
            int amount = ResolveScaledAmount(
                ctx,
                amountOverride,
                _amount,
                _amountSource,
                _perXSource,
                _multiplier
            );
            if (amount > 0)
            {
                ctx.PlayerStatusEffects.ApplyStatus(
                    StatusRegistry.Get<GlamourStatus>(),
                    amount,
                    StatusDurationType.Permanent
                );
                Crookedile.Core.EventBus.Publish(new GlamourGainedEvent { Amount = amount });
            }
        }

        public override string GetDescription() =>
            $"Gain {DescribeQuantity(_amount, _amountSource, _perXSource, _multiplier, "glamour")}";
    }

    /// <summary>Draws extra cards only while Glamour is at or above a threshold (Fan Mail).</summary>
    [Serializable]
    public class DrawIfGlamourEffect : BattleEffect
    {
        [SerializeField]
        private int _threshold = 5;

        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (
                ctx.Deck != null
                && (ctx.BattleManager?.Celebrity.CurrentGlamour ?? 0) >= _threshold
            )
                ctx.Deck.DrawCards(amountOverride ?? _amount);
        }

        public override bool? IsConditionMet(EffectExecutionContext ctx) =>
            (ctx.BattleManager?.Celebrity.CurrentGlamour ?? 0) >= _threshold;

        public override string GetDescription() =>
            $"If Glamour is {_threshold}+, draw {_amount} more";
    }

}
