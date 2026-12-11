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
    /// Moves every stack of a status from all other living enemies onto the focused enemy
    /// (Original Sin gathers the room's Guilt onto one target).
    /// </summary>
    [Serializable]
    public class GatherStatusEffect : BattleEffect
    {
        [Tooltip("The status to gather (e.g. Guilt).")]
        [SerializeReference]
        private StatusBehavior _behavior;

        public override TargetType Target => TargetType.Opponent;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (_behavior == null || ctx.Target == null || ctx.AllEnemies == null)
                return;
            var targetMgr = ctx.TargetStatusEffects;
            if (targetMgr == null)
                return;

            int gathered = 0;
            foreach (var enemy in ctx.AllEnemies)
            {
                if (enemy.IsDefeated || enemy.Stats == ctx.Target)
                    continue;
                int stacks = enemy.StatusEffects.GetStacks(_behavior);
                if (stacks <= 0)
                    continue;
                enemy.StatusEffects.RemoveStacksNotify(_behavior, stacks);
                gathered += stacks;
            }
            if (gathered <= 0)
                return;

            targetMgr.ApplyStatus(_behavior, gathered);
            EventBus.Publish(
                new StatusEffectAppliedEvent
                {
                    Behavior = _behavior,
                    Stacks = gathered,
                    IsToPlayer = false,
                    EnemyIndex = ctx.Target.OwnerEnemyIndex,
                }
            );
            GameLogger.LogInfo<GatherStatusEffect>($"Gathered {gathered} {_behavior.DisplayName} onto the target");
        }

        public override string GetDescription() =>
            _behavior == null
                ? "Gather a status (none assigned)"
                : $"Move all {_behavior.DisplayName} on every enemy onto the target";
    }
}
