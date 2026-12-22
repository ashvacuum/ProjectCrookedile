using System;
using System.Collections.Generic;
using Crookedile.Data;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Takes an ally out of the run from inside a battle. An ally that names itself has one charge:
    /// it fires, then it's gone. Its passives stay registered until the battle ends, so keep One Shot
    /// on. No-op without a run (standalone test battles).
    /// </summary>
    [Serializable]
    public class LoseAllyEffect : BattleEffect
    {
        [Tooltip("The ally who leaves. Nothing happens if the run doesn't have them.")]
        [SerializeField]
        private AllyData _ally;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null) =>
            RunState.Current?.RemoveAlly(_ally);

#if UNITY_EDITOR
        public override IEnumerable<string> GetConfigurationIssues()
        {
            if (_ally == null)
                yield return "No ally picked — nobody leaves.";
        }
#endif

        public override string GetDescription() =>
            $"{(_ally != null ? _ally.AllyName : "(no ally)")} leaves";
    }
}
