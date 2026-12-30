using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Empties the Allowance of every card in hand, then runs its effects with the points
    /// spent as the amount (Splurge: 4 Sway per point).
    /// </summary>
    [Serializable]
    public class EmptyAllowanceInHandEffect : BattleEffect
    {
        [Tooltip("Run once with the points spent as the amount override (scale with a multiplier there).")]
        [SerializeReference]
        private List<BattleEffect> _perPoint = new List<BattleEffect>();

        [Tooltip("Amount each effect gets per point spent.")]
        [MinValue(1)]
        [SerializeField]
        private int _amountPerPoint = 4;

        public override TargetType Target =>
            _perPoint.Exists(e => e != null && e.Target == TargetType.Opponent)
                ? TargetType.Opponent
                : TargetType.Self;

        public override bool NeedsChosenEnemy => AnyNeedsChosenEnemy(_perPoint);

        public override TargetType Reach => ReachOf(_perPoint);

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck == null)
                return;
            int points = 0;
            foreach (var card in new List<CardData>(ctx.Deck.Hand))
                points += ctx.Deck.Allowance.Empty(card);
            if (points <= 0)
                return;
            foreach (var effect in _perPoint)
                effect?.Execute(ctx, points * _amountPerPoint);
        }

        public override string GetDescription()
        {
            var parts = new List<string>();
            foreach (var e in _perPoint)
                if (e != null)
                    parts.Add(e.GetDescription());
            return $"Empty the Allowance of every card in hand. Per point: {string.Join(", ", parts)} ({_amountPerPoint} each)";
        }
    }
}
