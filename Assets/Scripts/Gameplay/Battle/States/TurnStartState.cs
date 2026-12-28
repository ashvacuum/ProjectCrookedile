using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data.Enemy;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Turn Start State — draws cards for the player and, on player turns,
    /// has the enemy declare their intent (Slay the Spire timing: player sees
    /// the threat BEFORE deciding which cards to play).
    /// </summary>
    internal class TurnStartState : BattleStateBase
    {
        public TurnStartState(BattleManager manager)
            : base(manager) { }

        public override void OnEnter()
        {
            BeginTurn(_manager.GetCancellationTokenOnDestroy()).Forget();
        }

        private async UniTaskVoid BeginTurn(System.Threading.CancellationToken ct)
        {
            _manager.NextTurn();
            _manager.StartTurn();

            if (_manager.CurrentState == BattleState.BattleEnd)
                return;

            GameLogger.LogInfo<BattleManager>($"Starting turn {_manager.CurrentTurn}");

            if (_manager.IsPlayerTurn)
            {
                // Track the player's personal turn count and fire per-player-turn passives
                _manager.FirePlayerTurnStartPassives();

                if (_manager.CurrentState == BattleState.BattleEnd)
                    return;

                // Find who turned hostile BEFORE snapshotting (BecameHostileThisTurn reflects last turn's
                // escalations), whoever riled them: the player's cards or another enemy's move. Only the
                // flip pays; staying hostile earns nothing.
                var turnedHostile = new List<int>();
                for (int i = 0; i < _manager.Enemies.Count; i++)
                {
                    var enemy = _manager.Enemies[i];
                    enemy.CheckBecameHostile();
                    if (!enemy.IsDefeated && enemy.BecameHostileThisTurn)
                        turnedHostile.Add(i);
                }

                // Snapshot hostility for the new turn (resets BecameHostileThisTurn on all enemies)
                foreach (var enemy in _manager.Enemies)
                    enemy.SnapshotHostilityForTurn();

                // Draw the normal hand first, then the bonus for each enemy that turned hostile, one enemy at a
                // time, so the UI can show who paid for which card.
                // The first player turn draws nothing: the opening hand dealt in InitializeState
                // IS this turn's hand, so a turn-1 draw would stack on top (5 + 5 = 10).
                bool draws = _manager.PlayerTurnNumber > 1;
                _manager.PlayerDeck.StartTurn(draws ? _manager.CardsPerTurn : 0);
                if (draws && _manager.DrawsOnBecomingHostile > 0)
                    foreach (int i in turnedHostile)
                    {
                        EventBus.Publish(
                            new HostilityDrawEvent { EnemyIndex = i, Count = _manager.DrawsOnBecomingHostile }
                        );
                        _manager.PlayerDeck.DrawCards(_manager.DrawsOnBecomingHostile);
                        GameLogger.LogInfo<BattleManager>(
                            $"Enemy [{i}] turned hostile: drew +{_manager.DrawsOnBecomingHostile} card(s)"
                        );
                    }

                // Every living enemy declares their intent (Slay the Spire timing)
                for (int i = 0; i < _manager.Enemies.Count; i++)
                {
                    var enemy = _manager.Enemies[i];
                    if (enemy.IsDefeated)
                        continue;
                    EnemyMoveData intent = enemy.SelectNextMove(_manager.Enemies);
                    if (intent != null)
                    {
                        EventBus.Publish(
                            new EnemyIntentDeclaredEvent { Move = intent, EnemyIndex = i }
                        );
                        GameLogger.LogInfo<BattleManager>(
                            $"Enemy [{i}] {enemy.EnemyData.EnemyName} declares: {intent.MoveName}"
                        );
                    }
                }
                if (_manager.BossBrain != null)
                    await _manager.BossBrain.DeclarePlan(ct);
            }
            // Enemy turn: no card draw; intent was already declared during the previous player turn

            if (_manager.CurrentState == BattleState.BattleEnd)
                return;

            EventBus.Publish(
                new TurnStartedEvent
                {
                    TurnNumber = _manager.CurrentTurn,
                    IsPlayerTurn = _manager.IsPlayerTurn,
                }
            );

            _manager.TransitionToState(
                _manager.IsPlayerTurn ? BattleState.PlayerTurn : BattleState.OpponentTurn
            );
        }
    }
}
