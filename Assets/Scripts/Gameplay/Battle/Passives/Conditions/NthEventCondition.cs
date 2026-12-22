using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Passes only on every N-th time this passive's trigger fires.
    /// Example: N=3 means the passive fires on the 3rd, 6th, 9th trigger event, etc.
    /// The fire count is tracked per passive (not globally).
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class NthEventCondition : PassiveConditionBase
    {
        [Tooltip("The passive fires every N-th trigger event.")]
        [MinValue(2)]
        [SerializeField]
        private int _n = 3;

        public override bool Evaluate(PassiveEvaluationContext ctx) =>
            _n >= 2 && ctx.TriggerFireCount % _n == 0;

        public override string ConditionLabel => $"every {Ordinal} time";

        // "Every 3rd turn" rather than "At turn start if every 3rd time".
        public override string MergedLabel(PassiveTriggerBase trigger) =>
            trigger is TurnStartTrigger ? $"Every {Ordinal} turn" : null;

        private string Ordinal =>
            (_n % 100) is >= 11 and <= 13
                ? $"{_n}th"
                : (_n % 10) switch
                {
                    1 => $"{_n}st",
                    2 => $"{_n}nd",
                    3 => $"{_n}rd",
                    _ => $"{_n}th",
                };
    }
}
