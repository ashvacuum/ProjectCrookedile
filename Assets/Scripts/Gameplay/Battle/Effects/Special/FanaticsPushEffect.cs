using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Command card "attack now": every following Fanatic pushes the meter as if you had played an
    /// attack, whatever else the card did (FaithLeaderConfig follow amount + over-stacking).
    /// </summary>
    [Serializable]
    public class FanaticsPushEffect : BattleEffect
    {
        [Tooltip("How many times every Fanatic pushes (Mass Rally: 2).")]
        [MinValue(1)]
        [SerializeField]
        private int _times = 1;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            for (int i = 0; i < Mathf.Max(1, _times); i++)
                ctx.BattleManager?.CommandFanatics(attack: true, defend: false);
        }

        public override string GetDescription() =>
            _times > 1 ? $"Fanatics push the meter {_times} times" : "Fanatics push the meter";
    }
}
