using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>
    /// Crowd Murmurs sit on an enemy and cost the player 1 Opinion per stack as each enemy turn ends. Two enemies that
    /// do nothing by themselves, so the room is never an echo chamber.
    /// </summary>
    public class CrowdMurmursTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
            RunState.Clear();
        }

        [UnityTest]
        public IEnumerator EveryTurnEndCostsOneOpinionAStackPastSupport()
        {
            yield return Begin();
            var told = new List<int>();
            System.Action<CrowdMurmuredEvent> listen = evt =>
            {
                told.Add(evt.Amount);
                Assert.AreEqual(0, _battle.MurmurDamage, "nothing left to warn about once it lands");
            };
            EventBus.Subscribe(listen);
            try
            {
                Murmur(2);
                yield return LoseInATurn(2, "two stacks");
                _battle.GainSupport(50);
                yield return LoseInATurn(2, "they don't fade, and Support doesn't stop them");
                Murmur(3);
                yield return LoseInATurn(5, "stacks add up");
                CollectionAssert.AreEqual(new[] { 2, 2, 5 }, told);
            }
            finally
            {
                EventBus.Unsubscribe(listen);
            }
        }

        [UnityTest]
        public IEnumerator TheyStopWhileTheEnemyIsReceptive()
        {
            yield return Begin();
            Murmur(4);
            Assert.AreEqual(4, _battle.MurmurDamage);
            _battle.Enemies[0].Stats.SetHostility(-5);
            Assert.AreEqual(0, _battle.MurmurDamage);
            yield return LoseInATurn(0, "won over");
            _battle.Enemies[0].Stats.SetHostility(0);
            yield return LoseInATurn(4, "the stacks were still there");
        }

        [UnityTest]
        public IEnumerator AMoveBuildsThemOnItsOwnEnemy()
        {
            yield return Begin(
                Make<ApplyStatusBehaviorEffect>(
                    ("_target", TargetType.Self),
                    ("_behavior", new CrowdMurmursStatus()),
                    ("_stacks", 2),
                    ("_duration", StatusDurationType.Permanent)
                )
            );
            yield return LoseInATurn(2, "the turn he starts them");
            yield return LoseInATurn(4, "and louder the next");
            Assert.AreEqual(0, _battle.Enemies[1].StatusEffects.GetStacks<CrowdMurmursStatus>());
        }

        [UnityTest]
        public IEnumerator TheBarWarnsOfWhatTheEnemyTurnsEndWillDo()
        {
            yield return Begin();
            Murmur(3);
            _battle.PlayerStatusEffects.ApplyStatus(new GlamourStatus(), 5, StatusDurationType.Permanent);
            Assert.AreEqual(3, _battle.MurmurDamage);
            Assert.AreEqual(5, _battle.GlamourGain);
            yield return LoseInATurn(3 - 5, "and that is what it did");
        }

        [UnityTest]
        public IEnumerator TheLastTurnWarnsOfNothingBecauseJudgmentComesFirst()
        {
            yield return Begin(maxTurns: 2);
            Murmur(3);
            _battle.PlayerStatusEffects.ApplyStatus(new GlamourStatus(), 5, StatusDurationType.Permanent);
            Assert.AreEqual(3, _battle.MurmurDamage);
            yield return LoseInATurn(3 - 5, "the first turn's end");
            Assert.AreEqual(0, _battle.MurmurDamage);
            Assert.AreEqual(0, _battle.GlamourGain);

            int before = _battle.CurrentOpinion;
            _battle.RequestEndTurn();
            for (int i = 0; i < 240 && _battle.CurrentState != BattleState.BattleEnd; i++)
                yield return null;
            Assert.AreEqual(BattleState.BattleEnd, _battle.CurrentState);
            Assert.AreEqual(before, _battle.CurrentOpinion, "judged on what the bar showed");
        }

        private void Murmur(int stacks) =>
            _battle.Enemies[0].StatusEffects.ApplyStatus(new CrowdMurmursStatus(), stacks, StatusDurationType.Permanent);

        private IEnumerator LoseInATurn(int expected, string why)
        {
            int before = _battle.CurrentOpinion;
            _battle.RequestEndTurn();
            for (int i = 0; i < 240 && _battle.CurrentState == BattleState.PlayerTurn; i++)
                yield return null;
            yield return WaitForPlayerTurn();
            Assert.AreEqual(expected, before - _battle.CurrentOpinion, why);
        }

        private IEnumerator WaitForPlayerTurn()
        {
            for (int i = 0; i < 240 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }

        private IEnumerator Begin(BattleEffect firstEnemyDoes = null, int maxTurns = 20)
        {
            var filler = Card(_objects, "Filler", CardType.Rhetoric, 1);
            var host = new GameObject("Crowd murmurs test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { firstEnemyDoes != null ? Enemy(firstEnemyDoes) : Enemy(), Enemy() },
                    playerDeck = Enumerable.Repeat(filler, 30).ToList(),
                    startingOpinion = 50,
                    maxTurns = maxTurns,
                    seed = 1,
                }
            );
            yield return WaitForPlayerTurn();
        }

        private EnemyData Enemy(params BattleEffect[] does)
        {
            var move = ScriptableObject.CreateInstance<EnemyMoveData>();
            _objects.Add(move);
            Set(move, "_effects", does.ToList());
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_neutralMoves", new List<EnemyMoveData> { move });
            Set(enemy, "_receptiveMoves", new List<EnemyMoveData> { move });
            return enemy;
        }
    }
}
