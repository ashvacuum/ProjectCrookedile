using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// The focused enemy's status skips its next end-of-turn decay (Penitence: Guilt doesn't
    /// drain next turn).
    /// </summary>
    [Serializable]
    public class HoldStatusDecayEffect : BattleEffect
    {
        [Tooltip("The status whose next decay is skipped (e.g. Guilt).")]
        [SerializeReference]
        private StatusBehavior _behavior;

        public override TargetType Target => TargetType.Opponent;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (_behavior == null)
                return;
            ctx.TargetStatusEffects?.HoldNextDecay(_behavior);
        }

        public override string GetDescription() =>
            _behavior == null
                ? "Hold a status (none assigned)"
                : $"The target's {_behavior.DisplayName} does not drain next turn";
    }
}
