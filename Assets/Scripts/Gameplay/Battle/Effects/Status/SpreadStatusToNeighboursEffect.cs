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
    /// Each living enemy that has a status gives some to its row neighbours (Whispers in the Pews
    /// spreads Guilt). The carriers can be picked by another status (Spread the Word: Fanatics give Guilt). Reads who has it before applying, so a spread never chains.
    /// </summary>
    [Serializable]
    public class SpreadStatusToNeighboursEffect : BattleEffect
    {
        [Tooltip("The status to spread (e.g. Guilt).")]
        [SerializeReference]
        private StatusBehavior _behavior;

        [Tooltip("Who gives it: enemies with this status. Empty = enemies with the status being spread.")]
        [SerializeReference]
        private StatusBehavior _carrier;

        [Tooltip("Stacks each carrier gives to each neighbour.")]
        [MinValue(1)]
        [SerializeField]
        private int _stacks = 1;

        public override TargetType Target => TargetType.AllOpponents;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (_behavior == null || ctx.AllEnemies == null)
                return;
            int stacks = amountOverride ?? _stacks;
            var enemies = ctx.AllEnemies;
            var carrier = _carrier ?? _behavior;
            var carriers = new List<int>();
            for (int i = 0; i < enemies.Count; i++)
                if (!enemies[i].IsDefeated && enemies[i].StatusEffects.GetStacks(carrier) > 0)
                    carriers.Add(i);

            foreach (int i in carriers)
                foreach (int n in new[] { i - 1, i + 1 })
                {
                    if (n < 0 || n >= enemies.Count || enemies[n].IsDefeated)
                        continue;
                    enemies[n].StatusEffects.ApplyStatus(_behavior, stacks);
                    EventBus.Publish(
                        new StatusEffectAppliedEvent
                        {
                            Behavior = _behavior,
                            Stacks = stacks,
                            IsToPlayer = false,
                            EnemyIndex = n,
                        }
                    );
                }
        }

        public override string GetDescription() =>
            _behavior == null
                ? "Spread a status (none assigned)"
                : $"Each {(_carrier ?? _behavior).DisplayName} enemy gives {_stacks} {_behavior.DisplayName} to neighbours";
    }
}
