using System;
using Crookedile.Data;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Martyrdom: for the rest of the battle each Fanatic's push gains this much per hostile enemy.</summary>
    [Serializable]
    public class FanaticPushBonusEffect : BattleEffect
    {
        [MinValue(1)]
        [SerializeField]
        private int _perHostileEnemy = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            var fanatics = ctx.BattleManager?.Fanatics;
            if (fanatics != null)
                fanatics.PushBonusPerHostile += amountOverride ?? _perHostileEnemy;
        }

        public override string GetDescription() =>
            $"Each Fanatic's push gains {_perHostileEnemy} per hostile enemy";
    }
}
