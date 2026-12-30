using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Golden Parachute / Prenup: the next time the meter would hit the loss line, it stops short.</summary>
    [Serializable]
    public sealed class LossGuardEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.BattleManager?.Opinion != null)
                ctx.BattleManager.Opinion.LossGuards++;
        }

        public override string GetDescription() => "The first time the meter would hit the loss line, it stops short";
    }

    /// <summary>Bailout: Golden Parachute's save, but only until the next player turn starts.</summary>
    [Serializable]
    public sealed class LossGuardUntilNextTurnEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.BattleManager?.Opinion != null)
                ctx.BattleManager.Opinion.LossGuardsThisTurn++;
        }

        public override string GetDescription() =>
            "The next time the meter would hit the loss line before your next turn, it stops short";
    }

    /// <summary>Entitled: Owed cards play upgraded for the rest of the battle.</summary>
    [Serializable]
    public sealed class OwedPlaysUpgradedEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.BattleManager?.CardPlay != null)
                ctx.BattleManager.CardPlay.OwedPlaysUpgraded = true;
        }

        public override string GetDescription() => "Owed cards play upgraded";
    }

    /// <summary>Old Money Talks: the first Allowance card you play each turn doesn't use up a point.</summary>
    [Serializable]
    public sealed class FirstAllowanceFreeEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck != null)
                ctx.Deck.Allowance.FirstUseFreeEachTurn = true;
        }

        public override string GetDescription() => "Your first Allowance card each turn uses no Allowance";
    }

    /// <summary>Trustee: cards hold more Allowance for the rest of the battle.</summary>
    [Serializable]
    public sealed class AllowanceCapBonusEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck != null)
                ctx.Deck.Allowance.CapBonus += amountOverride ?? _amount;
        }

        public override string GetDescription() => $"Cards hold up to {_amount} more Allowance";
    }

    /// <summary>Family Fortune: Allowance never drops below this.</summary>
    [Serializable]
    public sealed class AllowanceFloorEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _amount = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck != null)
                ctx.Deck.Allowance.Floor = Mathf.Max(ctx.Deck.Allowance.Floor, amountOverride ?? _amount);
        }

        public override string GetDescription() => $"Allowance never drops below {_amount}";
    }

    /// <summary>Debt Collector: Owed cards also play when discarded at the end of your turn.</summary>
    [Serializable]
    public sealed class OwedOnEndTurnDiscardEffect : BattleEffect
    {
        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck != null)
                ctx.Deck.OwedOnEndTurnDiscard = true;
        }

        public override string GetDescription() => "Owed cards also play when discarded at end of turn";
    }
}
