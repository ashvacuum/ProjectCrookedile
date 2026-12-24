using System;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Localization;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Reduces Hostility (de-escalates) on the chosen target(s). With Adjacent / AllHostile this
    /// calms a group; Hardened enemies ignore the reduction.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class ReduceHostilityEffect : BattleEffect
    {
        [Tooltip("Base Hostility to remove. Ignored when Amount Source is not Fixed.")]
        [ShowIf("@_amountSource == EffectContextValue.FixedAmount")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 2;

        [Tooltip("Where to read the amount from at runtime.")]
        [SerializeField]
        private EffectContextValue _amountSource = EffectContextValue.FixedAmount;

        [Tooltip("Optional scaling: multiply the amount by this context value. None = no scaling.")]
        [SerializeField]
        private EffectContextValue _perXSource = EffectContextValue.None;

        [Tooltip("Optional flat multiplier applied last. Values <= 0 are treated as 1.")]
        [SerializeField]
        private float _multiplier = 1f;

        [Tooltip(
            "Which enemies to de-escalate. Opponent = the focused enemy; Adjacent / AllHostile / "
                + "AllOpponents calm groups."
        )]
        [SerializeField]
        private TargetType _target = TargetType.Opponent;

        [Tooltip(
            "Calm only to Neutral: never pushes an enemy into Receptive (Nepo Baby's Calm lane). "
                + "An enemy already Receptive is left alone."
        )]
        [SerializeField]
        private bool _stopAtNeutral = false;

        public override TargetType Target => _target;

        public override bool CanSelectBossTarget(BattleStats target) =>
            !target.IsHardened
            && target.CurrentHostility
                > (_stopAtNeutral ? -target.NeutralZone : target.MinHostility);

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            int amount = AmountIn(ctx, amountOverride);
            if (amount <= 0)
                return;
            int total = 0;
            foreach (var (stats, statuses) in ctx.GetTargets(_target))
            {
                int reduce = AmountOn(ctx, stats, statuses, amount);
                if (reduce <= 0)
                    continue;
                bool wasReceptive = stats.IsReceptive;
                total += stats.ReduceHostility(reduce);
                if (!wasReceptive && stats.IsReceptive)
                    ctx.TurnedReceptive++;
            }
            ctx.LastHostilityLost += total;
            GameLogger.LogInfo<ReduceHostilityEffect>($"Reduced {total} Hostility ({_target})");
        }

        public override void Foresee(EffectExecutionContext ctx)
        {
            int amount = _target == TargetType.Opponent ? AmountIn(ctx, null) : 0;
            if (amount <= 0)
                return;
            foreach (var (stats, statuses) in ctx.GetTargets(_target))
                if (
                    !stats.IsReceptive
                    && (statuses?.GetStacks(StatusRegistry.Get<WardedStatus>()) ?? 0) == 0
                    && stats.HostilityAfterReduce(AmountOn(ctx, stats, statuses, amount)) < -stats.NeutralZone
                )
                    ctx.TurnedReceptive++;
        }

        private int AmountIn(EffectExecutionContext ctx, int? amountOverride)
        {
            int amount = ResolveScaledAmount(
                ctx,
                amountOverride,
                _amount,
                _amountSource,
                _perXSource,
                _multiplier
            );
            if (ctx.IsPlayerCard && ctx.BattleManager != null)
                amount -= ctx.BattleManager.SootheReduction;
            return amount;
        }

        // What one enemy loses, through its statuses and the stop at Neutral.
        private int AmountOn(
            EffectExecutionContext ctx,
            BattleStats stats,
            StatusEffectManager statuses,
            int amount
        )
        {
            // Receptive starts past -NeutralZone, so -NeutralZone is the lowest Neutral value.
            if (_stopAtNeutral)
                return Mathf.Min(amount, Mathf.Max(0, stats.CurrentHostility + stats.NeutralZone));
            return ctx.IsPlayerCard && statuses != null
                ? statuses.ModifySootheReceived(amount)
                : amount;
        }

        public override string GetDescription()
        {
            string amountStr = DescribeScaledAmount(
                _amount,
                _amountSource,
                _perXSource,
                _multiplier
            );
            string text = _target switch
            {
                TargetType.Opponent => Loc.Get("fx.soothe.opponent", ("amount", amountStr)),
                TargetType.AllOpponents => Loc.Get("fx.soothe.all_opponents", ("amount", amountStr)),
                TargetType.TriggeringEnemy => Loc.Get("fx.soothe.triggering_enemy", ("amount", amountStr)),
                _ => Loc.Get("fx.soothe.other", ("amount", amountStr), ("target", EffectText.Target(_target))),
            };
            return _stopAtNeutral ? Loc.Get("fx.soothe.not_below_neutral", ("effect", text)) : text;
        }
    }
}
