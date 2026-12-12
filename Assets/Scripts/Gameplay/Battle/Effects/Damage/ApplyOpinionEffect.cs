using System;
using Crookedile.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Shifts the shared Opinion Meter by a fixed or context-sourced amount.
    /// Player cards raise opinion (routed through Denial); enemy cards lower opinion (routed through Support).
    /// Direction is determined by <see cref="EffectExecutionContext.IsPlayerCard"/> — no target field needed.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(
        true,
        "Crookedile.Gameplay.Battle",
        null,
        "ApplyPressureEffect"
    )]
    public class ApplyOpinionEffect : BattleEffect
    {
        [Tooltip("Base Opinion amount. Ignored when Amount Source is not Fixed.")]
        [ShowIf("@_amountSource == EffectContextValue.FixedAmount")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 5;

        [Tooltip(
            "Where to read the Opinion amount from at runtime.\n"
                + "FixedAmount = use the authored Amount field.\n"
                + "Other options read accumulated values from the effect context (e.g. LastDamageDealt for chaining)."
        )]
        [SerializeField]
        private EffectContextValue _amountSource = EffectContextValue.FixedAmount;

        [Tooltip(
            "Optional scaling: multiply the amount by this context value "
                + "(e.g. HostileEnemyCount = 'per hostile enemy'). None = no scaling."
        )]
        [SerializeField]
        private EffectContextValue _perXSource = EffectContextValue.None;

        [Tooltip("Optional flat multiplier applied last. Values <= 0 are treated as 1.")]
        [SerializeField]
        private float _multiplier = 1f;

        [Tooltip(
            "Which part of the crowd this shift addresses (player cards). Opponent = the focused "
                + "enemy; Adjacent = focused + neighbours; AllHostile / AllReceptive / AllOpponents = "
                + "the matching group. Amount is applied per target. Enemy cards always shift the player's Opinion."
        )]
        [SerializeField]
        private TargetType _target = TargetType.Opponent;

        [Tooltip(
            "Enemy moves only: the loss skips the player's Support entirely (a Smear). "
                + "Flat — hostility doesn't scale it. Ignored on player cards."
        )]
        [SerializeField]
        private bool _bypassSupport;

        [Tooltip("Caps the amount per target after scaling. 0 = no cap.")]
        [MinValue(0)]
        [SerializeField]
        private int _maxAmount = 0;

        /// <summary>Exposes the chosen pattern so single-target (Opponent) cards still bump hostility.</summary>
        public override TargetType Target => _target;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            int baseDamage = ResolveScaledAmount(
                ctx,
                amountOverride,
                _amount,
                _amountSource,
                _perXSource,
                _multiplier
            );
            if (_maxAmount > 0)
                baseDamage = Mathf.Min(baseDamage, _maxAmount);

            if (ctx.IsPlayerCard)
            {
                // Address the chosen part of the crowd — the shift applies per target.
                foreach (var (targetStats, _) in ctx.GetTargets(_target))
                    ApplyOpinion(targetStats, ctx.Caster, baseDamage, ctx);
            }
            else if (_bypassSupport)
            {
                // Smear: straight off the meter, no Support absorption.
                if (baseDamage > 0)
                    ctx.BattleManager?.Opinion?.DecayOpinion(baseDamage);
            }
            else
            {
                // Enemy cards always shift the player's Opinion.
                ApplyOpinion(ctx.PlayerStats, ctx.Caster, baseDamage, ctx);
            }
        }

        public override DamagePreview? GetDamagePreview() =>
            _amountSource == EffectContextValue.FixedAmount
                ? new DamagePreview { Type = DamagePreviewType.Fixed, Amount = _amount }
                : null;

        public override string GetDescription()
        {
            string amountStr = DescribeScaledAmount(_amount, _amountSource, _perXSource, _multiplier);
            string targetStr = _target switch
            {
                TargetType.Opponent => "",
                TargetType.Adjacent => " to the target and its neighbours",
                TargetType.AllHostile => " to all hostile enemies",
                TargetType.AllReceptive => " to all receptive enemies",
                TargetType.AllOpponents => " to all enemies",
                _ => $" ({EffectText.Target(_target)})",
            };
            string bypass = _bypassSupport ? " (ignores Support)" : "";
            string cap = _maxAmount > 0 ? $" (max {_maxAmount})" : "";
            return $"Shift Opinion by {amountStr}{cap}{targetStr}{bypass}";
        }
    }
}
