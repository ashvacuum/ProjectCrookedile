using System;
using Crookedile.Data;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Trades future Glamour ticks for one immediate pressure hit, subject to the usual shields and modifiers.</summary>
    [Serializable]
    public sealed class ConsumeGlamourForOpinionEffect : BattleEffect
    {
        [Tooltip(
            "Sway per Glamour consumed. All current Glamour is spent before the hit resolves."
        )]
        [Min(1)]
        [SerializeField]
        private int _swayPerGlamour = 2;

        [Tooltip("Most Glamour spent. 0 = all of it (Iconic Line); Pity Party spends up to 2.")]
        [Min(0)]
        [SerializeField]
        private int _maxSpend = 0;

        public override TargetType Target => TargetType.Opponent;

        public override bool NeedsChosenEnemy => false; // only Sways

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (!ctx.IsPlayerCard || ctx.PlayerStatusEffects == null)
                return;

            int glamour = ctx.PlayerStatusEffects.GetStacks<GlamourStatus>();
            if (_maxSpend > 0)
                glamour = Mathf.Min(glamour, _maxSpend);
            if (glamour <= 0)
                return;

            int spent = ctx.BattleManager != null
                ? ctx.BattleManager.Celebrity.SpendGlamour(glamour)
                : glamour;
            ApplyOpinion(ctx.Target, ctx.Caster, spent * _swayPerGlamour, ctx);
        }

        public override string GetDescription() =>
            _maxSpend > 0
                ? $"Spend up to {_maxSpend} Glamour. Sway {_swayPerGlamour} each"
                : $"Spend all Glamour. Sway {_swayPerGlamour} each";
    }
}
