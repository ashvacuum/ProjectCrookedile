using Crookedile.Core;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Turn End State — cleanup effects, Judgment turn-limit check, victory check, advance.</summary>
    internal class TurnEndState : BattleStateBase
    {
        public TurnEndState(BattleManager manager)
            : base(manager) { }

        public override void OnEnter()
        {
            _manager.EndTurn();
            if (_manager.CurrentState == BattleState.BattleEnd)
                return;
            GameLogger.LogInfo<BattleManager>("Ending turn");

            EventBus.Publish(
                new TurnEndedEvent
                {
                    TurnNumber = _manager.CurrentTurn,
                    WasPlayerTurn = _manager.IsPlayerTurn,
                }
            );

            // Track player turns and check the Judgment turn limit.
            if (_manager.IsPlayerTurn)
            {
                _manager.IncrementPlayerTurnsElapsed();

                int remaining =
                    _manager.MaxTurns > 0
                        ? Mathf.Max(0, _manager.MaxTurns - _manager.PlayerTurnsElapsed)
                        : 0;

                EventBus.Publish(
                    new TurnLimitUpdatedEvent
                    {
                        PlayerTurnsElapsed = _manager.PlayerTurnsElapsed,
                        MaxTurns = _manager.MaxTurns,
                        TurnsRemaining = remaining,
                    }
                );
            }

            bool judgmentPhase =
                _manager.Boss != null ? !_manager.IsPlayerTurn : _manager.IsPlayerTurn;
            if (
                judgmentPhase
                && _manager.MaxTurns > 0
                && _manager.PlayerTurnsElapsed >= _manager.MaxTurns
            )
            {
                // Judgment — the player needs the win line (a tunable share of the meter)
                var ledger = _manager.Opinion;
                int threshold = _manager.JudgmentWinLine;
                bool isVictory = ledger.CurrentOpinion >= threshold;

                _manager.SetBattleResult(
                    new BattleResult
                    {
                        isVictory = isVictory,
                        turnsToWin = _manager.CurrentTurn,
                        finalPlayerSupport = ledger.CurrentSupport,
                        finalPlayerHostility = _manager.PlayerStats.CurrentHostility,
                        finalOpinion = ledger.CurrentOpinion,
                        wasJudgmentVictory = isVictory,
                        winLine = threshold,
                    }
                );

                EventBus.Publish(
                    new JudgmentEvent
                    {
                        FinalOpinion = ledger.CurrentOpinion,
                        Threshold = threshold,
                        IsVictory = isVictory,
                    }
                );

                GameLogger.LogInfo<BattleManager>(
                    $"Judgment! Opinion {ledger.CurrentOpinion}/{ledger.MaxOpinion} — {(isVictory ? "VICTORY" : "DEFEAT")}"
                );

                _manager.TransitionToState(BattleState.BattleEnd);
                return;
            }

            if (_manager.CheckVictoryConditions())
                _manager.TransitionToState(BattleState.BattleEnd);
            else if (_manager.TurnEndBeat <= 0f)
                _manager.TransitionToState(BattleState.TurnStart);
            else
                StartAfterBeat(_manager.TurnEndBeat, _manager.GetCancellationTokenOnDestroy()).Forget();
        }

        // A beat between turns, so what the turn's end did (the Glamour push, statuses ticking) is seen before the
        // next turn deals or acts.
        private async UniTaskVoid StartAfterBeat(float seconds, System.Threading.CancellationToken ct)
        {
            await UniTask.WaitForSeconds(seconds, cancellationToken: ct);
            if (_manager.CurrentState == BattleState.TurnEnd)
                _manager.TransitionToState(BattleState.TurnStart);
        }
    }
}
