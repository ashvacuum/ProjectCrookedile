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
    /// An Agreeable enemy adds to every card that pushes the meter, a Disagreeable one takes some back. Two enemies who
    /// do nothing by themselves; the first carries the status and starts receptive, the second stays neutral.
    /// </summary>
    public class EnemyAnswerTests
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
        public IEnumerator AnAgreeableEnemyAddsToEachCardThatPushesTheMeter()
        {
            yield return Begin();
            Give(new AgreeableStatus(), 1);
            Assert.AreEqual(5 + 1, Play(Push(5)));
            Assert.AreEqual(5 + 5 + 1, Play(Push(5, TargetType.AllOpponents)), "once a card, not once an enemy");
            Assert.AreEqual(0, Play(Make<GainSupportEffect>(("_amount", 4))), "nothing was said to the meter");
        }

        [UnityTest]
        public IEnumerator AnAgreeableEnemyNeedsToBeReceptiveOutsideAnEchoChamber()
        {
            yield return Begin();
            Give(new AgreeableStatus(), 1);
            First.Stats.SetHostility(0);
            Assert.AreEqual(8, Play(Push(8)), "not receptive");
            First.Stats.SetHostility(-3);
            _battle.Enemies[1].Stats.SetHostility(-3);
            Assert.IsTrue(_battle.IsEchoChamber);
            Assert.AreEqual(_battle.Opinion.GainAfterCut(8), Play(Push(8)), "an echo chamber only cuts the gain");
        }

        [UnityTest]
        public IEnumerator ADisagreeableEnemyTakesSomeBackThroughSupport()
        {
            yield return Begin();
            First.Stats.SetHostility(3);
            Give(new DisagreeableStatus(), 2);
            _battle.PlayerStatusEffects.ApplyStatus(new GlamourStatus(), 5, StatusDurationType.Permanent);
            Assert.AreEqual(5 - 2, Play(Push(5)));
            Assert.AreEqual(5 + 5 - 2, Play(Push(5, TargetType.AllOpponents)), "once a card, not once an enemy");
            Assert.AreEqual(5, _battle.PlayerStatusEffects.GetStacks<GlamourStatus>(), "talking back is not a hit");

            _battle.GainSupport(3);
            Assert.AreEqual(5, Play(Push(5)));
            Assert.AreEqual(1, _battle.CurrentSupport, "Support took it");

            First.Stats.SetHostility(-3);
            Assert.AreEqual(5, Play(Push(5)), "won over");
        }

        [UnityTest]
        public IEnumerator BothAreToldBeforeTheyLand()
        {
            yield return Begin();
            Give(new AgreeableStatus(), 1);
            _battle.Enemies[1].StatusEffects.ApplyStatus(new DisagreeableStatus(), 2, StatusDurationType.Permanent);
            var told = new List<(int, int)>();
            System.Action<EnemyAnsweredEvent> listen = evt => told.Add((evt.EnemyIndex, evt.Amount));
            EventBus.Subscribe(listen);
            try
            {
                Assert.AreEqual(5 + 1 - 2, Play(Push(5)));
                CollectionAssert.AreEqual(new[] { (0, 1), (1, -2) }, told);
            }
            finally
            {
                EventBus.Unsubscribe(listen);
            }
        }

        [UnityTest]
        public IEnumerator AWinningCardIsNotTakenBack()
        {
            yield return Begin();
            First.Stats.SetHostility(3);
            Give(new DisagreeableStatus(), 2);
            Play(Push(_battle.MaxOpinion));
            Assert.AreEqual(BattleState.BattleEnd, _battle.CurrentState);
            Assert.AreEqual(_battle.MaxOpinion, _battle.CurrentOpinion);
            Assert.IsTrue(_battle.GetBattleResult().isVictory);
        }

        [UnityTest]
        public IEnumerator AMoveUsedAgainKeepsItsSize()
        {
            yield return Begin(
                Make<ApplyStatusBehaviorEffect>(
                    ("_target", TargetType.Self),
                    ("_behavior", new AgreeableStatus()),
                    ("_stacks", 1),
                    ("_duration", StatusDurationType.Permanent)
                )
            );
            for (int turn = 1; turn <= 2; turn++)
            {
                yield return EndTurn();
                Assert.AreEqual(5 + 1, Play(Push(5)), $"after {turn} uses");
            }
        }

        [UnityTest]
        public IEnumerator ConvictionFromAQuestionLastsYourNextTurnOnly()
        {
            yield return Begin(
                Make<ApplyStatusBehaviorEffect>(
                    ("_target", TargetType.Opponent),
                    ("_behavior", new StrengthStatus()),
                    ("_stacks", 2),
                    ("_duration", StatusDurationType.RemoveEndOfTurn)
                )
            );
            // Nobody receptive, so nobody holds back.
            First.Stats.SetHostility(0);
            _battle.PlayerStatusEffects.ApplyStatus(new StrengthStatus(), 1, StatusDurationType.Permanent);
            for (int turn = 1; turn <= 2; turn++)
            {
                yield return EndTurn();
                Assert.AreEqual(5 + 1 + 2, Play(Push(5)), $"the question of turn {turn} on top of the lasting 1");
            }
        }

        private EnemyController First => _battle.Enemies[0];

        private void Give(StatusBehavior status, int stacks) =>
            First.StatusEffects.ApplyStatus(status, stacks, StatusDurationType.Permanent);

        private static ApplyOpinionEffect Push(int amount, TargetType target = TargetType.Opponent) =>
            Make<ApplyOpinionEffect>(("_amount", amount), ("_target", target));

        /// <summary>Plays a free card with this effect and returns how far the meter moved.</summary>
        private int Play(BattleEffect effect)
        {
            var card = Card(_objects, "Line", CardType.Rhetoric, 0, effect);
            _battle.PlayerDeck.AddCardToHand(card);
            int before = _battle.CurrentOpinion;
            PlayHeld(_battle, card);
            return _battle.CurrentOpinion - before;
        }

        private IEnumerator EndTurn()
        {
            _battle.RequestEndTurn();
            for (int i = 0; i < 240 && _battle.CurrentState == BattleState.PlayerTurn; i++)
                yield return null;
            yield return WaitForPlayerTurn();
        }

        private IEnumerator WaitForPlayerTurn()
        {
            for (int i = 0; i < 240 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }

        private IEnumerator Begin(BattleEffect firstEnemyDoes = null)
        {
            var filler = Card(_objects, "Filler", CardType.Rhetoric, 1);
            var host = new GameObject("Enemy answer test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { firstEnemyDoes != null ? Enemy(firstEnemyDoes) : Enemy(), Enemy() },
                    playerDeck = Enumerable.Repeat(filler, 30).ToList(),
                    startingOpinion = 30,
                    maxTurns = 20,
                    seed = 1,
                }
            );
            yield return WaitForPlayerTurn();
            First.Stats.SetHostility(-3);
            _battle.Enemies[1].Stats.SetHostility(0);
            // Turning receptive paid Support, which would block a disagreement.
            _battle.Opinion.SpendSupport(_battle.CurrentSupport);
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
