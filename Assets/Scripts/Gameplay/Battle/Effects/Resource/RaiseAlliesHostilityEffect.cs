using System;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Raises the Hostility of every other living enemy in the room (excludes the caster by default).
    /// Intended for "RileOthers" enemy moves that agitate allies without affecting themselves.
    ///
    /// Uses <see cref="TargetType.AllAllies"/> which, for an enemy caster, resolves to all living
    /// enemies. The caster is then optionally filtered out via <see cref="_includeSelf"/>.
    /// No-op when used on a player card (players have no allies).
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class RaiseAlliesHostilityEffect : BattleEffect
    {
        [MinValue(1)]
        [Tooltip("Amount of Hostility to add to each ally.")]
        [SerializeField]
        private int _amount = 2;

        [Tooltip("If true, the casting enemy also rouses itself in addition to its allies.")]
        [SerializeField]
        private bool _includeSelf = false;

        [Tooltip("Only enemies in this stance are aggravated (the brake aims at the calmed ones).")]
        [SerializeField]
        private StanceFilter _stance = StanceFilter.Any;

        [Tooltip("Every matching enemy, or one random matching enemy (Heckler's Cue).")]
        [SerializeField]
        private AlliesPick _pick = AlliesPick.All;

        public enum StanceFilter
        {
            Any,
            Receptive,
            Neutral,
            Hostile,
        }

        public enum AlliesPick
        {
            All,
            RandomOne,
        }

        private bool Matches(BattleStats s) =>
            _stance switch
            {
                StanceFilter.Receptive => s.IsReceptive,
                StanceFilter.Neutral => !s.IsReceptive && !s.IsHostile,
                StanceFilter.Hostile => s.IsHostile,
                _ => true,
            };

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            int amount = amountOverride ?? _amount;
            var picks = new System.Collections.Generic.List<BattleStats>();
            foreach (var (stats, _) in ctx.GetTargets(TargetType.AllAllies))
                if ((_includeSelf || stats != ctx.Caster) && Matches(stats))
                    picks.Add(stats);
            if (_pick == AlliesPick.RandomOne && picks.Count > 1)
            {
                var one = picks[BattleRandom.Range(0, picks.Count)];
                picks.Clear();
                picks.Add(one);
            }

            int count = 0;
            foreach (var stats in picks)
            {
                ctx.LastHostilityGained += stats.GainHostility(amount);
                count++;
            }

            GameLogger.LogInfo<RaiseAlliesHostilityEffect>(
                $"Riled {count} ally(ies) by {amount} Hostility"
            );
        }

        public override string GetDescription()
        {
            string who = _stance == StanceFilter.Any ? "" : $" {_stance.ToString().ToLowerInvariant()}";
            if (_pick == AlliesPick.RandomOne)
                return $"Aggravate {_amount} (a random other{who} enemy)";
            return _includeSelf
                ? $"Aggravate {_amount} (all{who} enemies)"
                : $"Aggravate {_amount} (other{who} enemies)";
        }
    }
}
