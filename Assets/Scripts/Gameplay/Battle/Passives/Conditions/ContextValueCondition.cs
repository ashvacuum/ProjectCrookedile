using System;
using Crookedile.Data;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Passes while a battle value compares against a threshold (Second Chance: while Behind;
    /// Full Pews: while the echo chamber is active; Business Manager: while you owe Glamour).
    /// </summary>
    [Serializable]
    public class ContextValueCondition : PassiveConditionBase
    {
        [Tooltip("The battle value to read.")]
        [SerializeField]
        private EffectContextValue _value = EffectContextValue.PlayerBehind;

        [SerializeField]
        private ComparisonType _comparison = ComparisonType.AtLeast;

        [SerializeField]
        private int _threshold = 1;

        public override bool Evaluate(PassiveEvaluationContext ctx)
        {
            var resolver = ctx.BattleManager?.Resolver;
            if (resolver == null)
                return false;
            int v = resolver.CreateContext(isPlayerCard: true).GetValue(_value);
            return _comparison switch
            {
                ComparisonType.AtLeast => v >= _threshold,
                ComparisonType.AtMost => v <= _threshold,
                ComparisonType.Equals => v == _threshold,
                _ => true,
            };
        }

        public override string ConditionLabel =>
            _value switch
            {
                EffectContextValue.PlayerBehind => "you are Behind",
                EffectContextValue.RoomFullyReceptive => "every enemy is receptive",
                EffectContextValue.GlamourOwed => "you owe Glamour",
                _ => $"{_value} {_comparison} {_threshold}",
            };
    }
}
