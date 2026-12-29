using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Each Fanatic pushes this much harder, for the battle (Fervor) or this turn (Holy Wrath).</summary>
    [Serializable]
    public class FanaticPushFlatBonusEffect : BattleEffect
    {
        [Tooltip("Extra Sway on every Fanatic's push.")]
        [MinValue(1)]
        [SerializeField]
        private int _amount = 2;

        [Tooltip("Ends at the start of your next turn instead of lasting the battle.")]
        [SerializeField]
        private bool _thisTurnOnly;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            var fanatics = ctx.BattleManager?.Fanatics;
            if (fanatics == null)
                return;
            int amount = amountOverride ?? _amount;
            if (_thisTurnOnly)
                fanatics.PushBonusThisTurn += amount;
            else
                fanatics.PushBonus += amount;
        }

        public override string GetDescription() =>
            _thisTurnOnly ? $"This turn, Fanatics push {_amount} harder" : $"Fanatics push {_amount} harder";
    }
}
