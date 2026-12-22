using System;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Applies a polymorphic <see cref="StatusBehavior"/> (picked via the inspector's
    /// [SerializeReference] type dropdown) to the chosen targets.
    ///
    /// To author: add this effect, then in the "Behavior" field pick a status class (GuiltStatus,
    /// WeakenedStatus, …). The Faith Leader pacify check reads <see cref="StatusBehavior.CountsTowardPacify"/>.
    /// </summary>
    [Serializable]
    public class ApplyStatusBehaviorEffect : BattleEffect
    {
        [Tooltip("Who receives the status.")]
        [SerializeField]
        private TargetType _target = TargetType.Opponent;

        public override TargetType Target => _target;

        [Tooltip("The status to apply — pick a StatusBehavior subclass from the type dropdown.")]
        [SerializeReference]
        private StatusBehavior _behavior;

        /// <summary>The status this effect applies.</summary>
        public StatusBehavior Behavior => _behavior;

        [Tooltip("Base number of stacks to apply. Ignored when Stacks Source is not Fixed.")]
        [ShowIf("@_stacksSource == EffectContextValue.FixedAmount")]
        [SerializeField]
        private int _stacks = 1;

        [Tooltip("Where to read the stack count from at runtime (e.g. HostileEnemyCount).")]
        [SerializeField]
        private EffectContextValue _stacksSource = EffectContextValue.FixedAmount;

        [Tooltip(
            "Optional scaling: multiply the stacks by this context value "
                + "(e.g. base 1 × HostileEnemyCount = 1 stack per hostile enemy). None = no scaling."
        )]
        [SerializeField]
        private EffectContextValue _perXSource = EffectContextValue.None;

        [Tooltip("Optional flat multiplier applied last. Values <= 0 are treated as 1.")]
        [SerializeField]
        private float _multiplier = 1f;

        [Tooltip("Most stacks applied at once, after scaling (Street Preacher: 3). 0 = no cap.")]
        [MinValue(0)]
        [SerializeField]
        private int _maxStacks;

        [Tooltip("How the status duration is tracked.")]
        [SerializeField]
        private StatusDurationType _duration = StatusDurationType.DecreasePerTurn;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (_behavior == null)
            {
                GameLogger.LogWarning<ApplyStatusBehaviorEffect>(
                    "No status behavior assigned — no-op"
                );
                return;
            }

            int stacks = ResolveScaledAmount(
                ctx,
                amountOverride,
                _stacks,
                _stacksSource,
                _perXSource,
                _multiplier
            );
            if (_maxStacks > 0)
                stacks = Mathf.Min(stacks, _maxStacks);
            if (stacks == 0)
                return;

            foreach (var (targetStats, statusMgr) in ctx.GetTargets(_target))
            {
                if (statusMgr == null)
                    continue;

                statusMgr.ApplyStatus(_behavior, stacks, _duration);
                GameLogger.LogInfo<ApplyStatusBehaviorEffect>(
                    $"Applied {stacks} {_behavior.DisplayName} ({_duration}) to "
                        + $"{(targetStats == ctx.PlayerStats ? "Player" : "Enemy")}"
                );

                // Notify the UI/passives.
                EventBus.Publish(
                    new StatusEffectAppliedEvent
                    {
                        Behavior = _behavior,
                        Stacks = stacks,
                        IsToPlayer = targetStats == ctx.PlayerStats,
                        EnemyIndex = targetStats.OwnerEnemyIndex,
                    }
                );
            }
        }

        public override string GetDescription()
        {
            if (_behavior == null)
                return "Apply a status (none assigned)";
            bool self = _target == TargetType.Self;
            string targetStr = self || _target == TargetType.Opponent ? "" : $" to {EffectText.Target(_target)}";
            string amount = DescribeScaledAmount(_stacks, _stacksSource, _perXSource, _multiplier);
            // Keyword-short: the status name is a hoverable keyword (KeywordGlossary tooltip
            // carries the full explanation) — no inline "— what it does" suffix.
            string cap = _maxStacks > 0 ? $", up to {_maxStacks}" : "";
            return $"{(self ? "Gain" : "Apply")} {amount} {_behavior.DisplayName}{targetStr}{cap}";
        }
    }
}
