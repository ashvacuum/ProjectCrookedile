using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// Enemies latch onto the Scandals the player still holds when their turn ends: every hit of that enemy turn lands
    /// harder. One discarded or played during the turn costs nothing. The enemy hits twice for 3.
    /// </summary>
    public class ScandalLatchTests
    {
        private const int Latch = 2;

        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _scandal;

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
            RunState.Clear();
        }

        [UnityTest]
        public IEnumerator AScandalHeldAtTurnEndMakesEveryHitOfThatEnemyTurnHarder()
        {
            yield return Begin(bypassSupport: false);
            Hold();
            Assert.AreEqual(Latch, _battle.EnemyLatch, "it shows while in hand");
            yield return LoseInAnEnemyTurn(2 * (3 + Latch), "held at turn end");

            Bury();
            Assert.AreEqual(0, _battle.EnemyLatch);
            yield return LoseInAnEnemyTurn(2 * 3, "it lasted one enemy turn");
        }

        [UnityTest]
        public IEnumerator AScandalDiscardedDuringTheTurnDoesNothing()
        {
            yield return Begin(bypassSupport: false);
            Hold();
            Assume.That(_battle.PlayerDeck.DiscardCard(_scandal));
            Assert.AreEqual(0, _battle.EnemyLatch, "gone from hand, gone from their hits");
            yield return LoseInAnEnemyTurn(2 * 3, "discarded in time");
        }

        [UnityTest]
        public IEnumerator AHitThatSkipsSupportIsHarderToo()
        {
            yield return Begin(bypassSupport: true);
            Hold();
            yield return LoseInAnEnemyTurn(2 * (3 + Latch), "a Smear latches on as well");
        }

        [UnityTest]
        public IEnumerator TheTurnEndPriceIsPaidOnlyForAScandalStillInHand()
        {
            yield return Begin(bypassSupport: false, turnEndPrice: 5);
            Hold();
            yield return LoseInAnEnemyTurn((2 * (3 + Latch)) + 5, "discarded at turn end");

            Bury();
            Hold();
            Assume.That(_battle.PlayerDeck.DiscardCard(_scandal));
            yield return LoseInAnEnemyTurn(2 * 3, "discarded during the turn");
        }

        [UnityTest]
        public IEnumerator AScandalWithAnEnergyCostCanBePlayedAndThenCostsNothing()
        {
            yield return Begin(bypassSupport: false, turnEndPrice: 5, energy: 1);
            Hold();
            Assert.IsTrue(_battle.CanPlayCard(_scandal));
            _battle.RequestPlayCard(_scandal, _battle.PlayerDeck.Hand.ToList().IndexOf(_scandal));
            for (int i = 0; i < 240 && _battle.PlayerDeck.IsCardInHand(_scandal); i++)
                yield return null;
            Assert.AreEqual(0, _battle.EnemyLatch, "out of hand, out of reach");
            CollectionAssert.Contains(_battle.PlayerDeck.DiscardPile, _scandal, "it stays in the deck");
            yield return LoseInAnEnemyTurn(2 * 3, "played in time");
        }

        [UnityTest]
        public IEnumerator AStoryThatBrokeOnTheMapIsInTheOpeningHandOnce()
        {
            var heckle = Card(_objects, "Heckle", CardType.Heckle, 0);
            var run = RunState.Create(OriginType.FaithLeader, null);
            run.AddNextBattleCard(heckle);
            yield return Begin(bypassSupport: false);
            Assert.IsTrue(_battle.PlayerDeck.Hand.Any(card => card.CardName == heckle.CardName));
            CollectionAssert.IsEmpty(run.NextBattleCards, "the next battle only");
        }

        private void Hold()
        {
            _battle.PlayerDeck.RepositionCard(_scandal, DeckManager.CardDestination.Hand);
            Assume.That(_battle.PlayerDeck.IsCardInHand(_scandal));
        }

        // Out of reach of the next draw.
        private void Bury()
        {
            _battle.PlayerDeck.RepositionCard(_scandal, DeckManager.CardDestination.BottomOfDrawPile);
            Assume.That(_battle.PlayerDeck.IsCardInHand(_scandal), Is.False);
        }

        private IEnumerator LoseInAnEnemyTurn(int expected, string why)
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

        private IEnumerator Begin(bool bypassSupport, int turnEndPrice = 0, int energy = 0)
        {
            BattleEffect Hit() => Make<ApplyOpinionEffect>(("_amount", 3), ("_bypassSupport", bypassSupport));
            var move = ScriptableObject.CreateInstance<EnemyMoveData>();
            _objects.Add(move);
            Set(move, "_effects", new List<BattleEffect> { Hit(), Hit() });
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_neutralMoves", new List<EnemyMoveData> { move });

            _scandal = Card(_objects, "Scandal", CardType.Scandal, energy);
            Set(_scandal, "_latch", Latch);
            if (turnEndPrice > 0)
                Set(
                    _scandal,
                    "_passives",
                    new List<BattlePassive>
                    {
                        Make<BattlePassive>(
                            ("_trigger", new TurnEndTrigger()),
                            ("_conditions", new List<PassiveConditionBase> { new ThisCardInHandCondition() }),
                            ("_effects", new List<BattleEffect> { Make<ChangeOpinionEffect>(("_amount", -turnEndPrice)) })
                        ),
                    }
                );
            var filler = Card(_objects, "Filler", CardType.Rhetoric, 1);
            var host = new GameObject("Scandal latch test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = Enumerable.Repeat(filler, 30).Append(_scandal).ToList(),
                    startingOpinion = 50,
                    maxTurns = 20,
                    seed = 1,
                }
            );
            yield return WaitForPlayerTurn();
        }
    }
}
