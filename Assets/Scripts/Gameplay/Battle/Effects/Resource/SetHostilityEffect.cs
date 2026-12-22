using System;
using Crookedile.Data;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Sets the target(s)' Hostility to a value (Absolve Sins: -1, so the target turns receptive
    /// and fires the Faith Leader relic). Lowering respects Hardened; raising respects Fanatic.
    /// </summary>
    [Serializable]
    public class SetHostilityEffect : BattleEffect
    {
        [Tooltip("Which enemies. Opponent = the focused enemy; AllHostile = every hostile enemy.")]
        [SerializeField]
        private TargetType _target = TargetType.Opponent;

        [Tooltip("The Hostility they end on (-1 = just receptive).")]
        [SerializeField]
        private int _value = -1;

        [Tooltip("Only ever lowers Hostility (an enemy already below the value is left alone).")]
        [SerializeField]
        private bool _onlyLower = true;

        public override TargetType Target => _target;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            foreach (var (stats, _) in ctx.GetTargets(_target))
            {
                int delta = _value - stats.CurrentHostility;
                if (delta < 0)
                {
                    bool wasReceptive = stats.IsReceptive;
                    ctx.LastHostilityLost += stats.ReduceHostility(-delta);
                    if (!wasReceptive && stats.IsReceptive)
                        ctx.TurnedReceptive++;
                }
                else if (delta > 0 && !_onlyLower)
                    ctx.GainHostilityCounted(stats, delta);
            }
        }

        public override string GetDescription()
        {
            string who = _target switch
            {
                TargetType.Opponent => "",
                TargetType.AllHostile => "all Hostile enemies'",
                TargetType.AllOpponents => "all enemies'",
                _ => $"{EffectText.Target(_target)}'s",
            };
            return $"Set {(who.Length > 0 ? who + " " : "")}Hostility to {_value}";
        }
    }
}
