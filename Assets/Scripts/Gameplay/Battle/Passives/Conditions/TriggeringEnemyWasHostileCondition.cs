using System;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Passes when the enemy the event happened to was Hostile at some point this player turn
    /// (Prodigal Return: an enemy turns receptive after being hostile this turn).
    /// </summary>
    [Serializable]
    public class TriggeringEnemyWasHostileCondition : PassiveConditionBase
    {
        public override bool Evaluate(PassiveEvaluationContext ctx)
        {
            int index = PassiveResolver.ExtractEnemyIndex(ctx.EventCtx);
            return index >= 0 && (ctx.BattleManager?.EnemyWasHostileThisTurn(index) ?? false);
        }

        public override string ConditionLabel => "it was hostile this turn";
    }
}
