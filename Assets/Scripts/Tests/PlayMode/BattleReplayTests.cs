using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>
    /// Mid-battle resume: a battle replayed from its seed and recorded decisions ends up
    /// exactly where the original stood.
    /// </summary>
    public class BattleReplayTests
    {
        private const int Seed = 4242;
        private readonly List<Object> _objects = new();
        private CardData _push;
        private CardData _brace;
        private List<EnemyData> _enemies;

        [SetUp]
        public void SetUp()
        {
            _push = Card(_objects, "Push", CardType.Pressure, 1, Make<ApplyOpinionEffect>(("_amount", 3)));
            _brace = Card(_objects, "Brace", CardType.Rhetoric, 1, Make<GainSupportEffect>(("_amount", 2)));
            _enemies = new List<EnemyData>();
            for (int i = 0; i < 2; i++)
            {
                var enemy = ScriptableObject.CreateInstance<EnemyData>();
                _objects.Add(enemy);
                Set(enemy, "_minHostility", -10);
                _enemies.Add(enemy);
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        private BattleSetup Setup() =>
            new BattleSetup
            {
                enemies = _enemies,
                // Mixed so the seeded shuffle decides every hand.
                playerDeck = Enumerable.Repeat(_push, 6).Concat(Enumerable.Repeat(_brace, 6)).ToList(),
                startingOpinion = 50,
                maxTurns = 20,
                seed = Seed,
            };

        private BattleManager NewBattle(params AllyData[] allies)
        {
            var host = new GameObject("Replay test");
            _objects.Add(host);
            var battle = host.AddComponent<BattleManager>();
            battle.ConfigureForSimulation(allies);
            return battle;
        }

        private AllyData TurnStartAlly(params BattleEffect[] effects)
        {
            var ally = ScriptableObject.CreateInstance<AllyData>();
            _objects.Add(ally);
            var passive = Make<BattlePassive>(("_trigger", new TurnStartTrigger()), ("_effects", effects.ToList()));
            Set(ally, "_passives", new List<BattlePassive> { passive });
            return ally;
        }

        private static IEnumerator WaitForPlayerTurn(BattleManager battle)
        {
            for (
                int i = 0;
                i < 300
                    && !(battle.CurrentState == BattleState.PlayerTurn && !battle.IsCardResolving)
                    && battle.CurrentState != BattleState.BattleEnd;
                i++
            )
                yield return null;
        }

        private static string Snapshot(BattleManager battle) =>
            $"turn {battle.CurrentTurn}, opinion {battle.CurrentOpinion}, hand {Names(battle.PlayerDeck.Hand)}, "
            + $"draw pile {Names(battle.PlayerDeck.DrawPile)}, discard {Names(battle.PlayerDeck.DiscardPile)}";

        private static string Names(IEnumerable<CardData> cards) => string.Join(",", cards.Select(c => c.CardName));

        [UnityTest]
        public IEnumerator ReplayRebuildsTheSameBattle()
        {
            var original = NewBattle();
            original.StartBattle(Setup());
            yield return WaitForPlayerTurn(original);

            // Three turns of play: alternate targets so the focus is part of the record.
            for (int turn = 0; turn < 3 && original.CurrentState != BattleState.BattleEnd; turn++)
            {
                for (int play = 0; play < 2; play++)
                {
                    var hand = original.PlayerDeck.Hand;
                    int pick = -1;
                    for (int i = 0; i < hand.Count && pick < 0; i++)
                        if (original.CanPlayCard(hand[i]))
                            pick = i;
                    if (pick < 0)
                        break;
                    original.SetFocusedEnemy((turn + play) % 2);
                    original.RequestPlayCard(hand[pick], pick);
                    yield return WaitForPlayerTurn(original);
                }
                original.RequestEndTurn();
                yield return null;
                yield return WaitForPlayerTurn(original);
            }

            string expected = Snapshot(original);
            var inputs = new List<BattleInput>(original.InputLog.Inputs);
            Assert.Greater(inputs.Count, 3, "The original battle recorded its decisions.");
            Object.DestroyImmediate(original.gameObject);

            var replayed = NewBattle();
            yield return replayed.InputLog.StartBattleWithReplay(Setup(), inputs).ToCoroutine();
            yield return WaitForPlayerTurn(replayed);

            Assert.AreEqual(expected, Snapshot(replayed));
            Assert.AreEqual(inputs.Count, replayed.InputLog.Inputs.Count, "The replay re-recorded every decision.");
        }

        /// <summary>
        /// Passives that ask for a card at the same turn start: each is asked once the choice before it is
        /// answered, on the piles that answer left. So a resume, which answers at once, asks about the same
        /// cards, and a choice left open is asked again as it stood.
        /// </summary>
        [UnityTest]
        public IEnumerator ChoicesAtOneTurnStartWaitForEachOtherAndResume()
        {
            var setup = Setup();
            setup.playerDeck = Enumerable
                .Range(1, 15)
                .Select(i => Card(_objects, $"C{i}", CardType.Rhetoric, 1, Make<GainSupportEffect>(("_amount", 2))))
                .ToList();
            var allies = new[]
            {
                TurnStartAlly(Make<ScryEffect>(("_count", 1)), Make<DrawCardsEffect>(("_amount", 1))),
                TurnStartAlly(Make<ScryEffect>(("_count", 1))),
            };
            // Answers come later, as they do from the player.
            var asked = new Queue<CardChoiceRequest>();
            var original = NewBattle(allies);
            original.CardChoicePrompt = asked.Enqueue;

            void Answer(bool discard)
            {
                Assert.AreEqual(1, asked.Count, "One choice is open at a time.");
                var skim = asked.Dequeue();
                Assert.AreEqual(Names(original.PlayerDeck.PeekTop(1)), Names(skim.Choices), "It offers the top card.");
                skim.OnConfirmed(discard ? skim.Choices.ToList() : new List<CardData>());
            }

            original.StartBattle(setup);
            yield return WaitForPlayerTurn(original);
            int hand = original.PlayerDeck.HandCount;
            Answer(discard: true);
            Assert.AreEqual(hand + 1, original.PlayerDeck.HandCount, "The draw after the first skim waited for it.");
            Answer(discard: false);
            original.RequestPlayCard(original.PlayerDeck.Hand[0], 0);
            yield return WaitForPlayerTurn(original);
            original.RequestEndTurn();
            yield return null;
            yield return WaitForPlayerTurn(original);
            Answer(discard: true);

            // Quit with the second skim open.
            string expected = Snapshot(original);
            string open = Names(asked.Dequeue().Choices);
            var inputs = new List<BattleInput>(original.InputLog.Inputs);
            Object.DestroyImmediate(original.gameObject);

            var resumed = NewBattle(allies);
            resumed.CardChoicePrompt = asked.Enqueue;
            yield return resumed.InputLog.StartBattleWithReplay(setup, inputs).ToCoroutine();
            yield return WaitForPlayerTurn(resumed);

            Assert.AreEqual(expected, Snapshot(resumed));
            Assert.AreEqual(open, Names(asked.Dequeue().Choices), "The open skim is asked again.");
            Assert.AreEqual(inputs.Count, resumed.InputLog.Inputs.Count, "The replay answered the other three.");
        }

        [Test]
        public void BattleLogRoundTrips()
        {
            var log = new BattleLogData
            {
                EncounterId = "enc",
                BattleIndex = 2,
                Inputs =
                {
                    new BattleInput { Kind = BattleInputKind.PlayCard, HandIndex = 3, TargetIndex = 1, Picks = new List<int>() },
                    new BattleInput { Kind = BattleInputKind.CardChoice, Picks = new List<int> { 0, 2 } },
                    new BattleInput { Kind = BattleInputKind.EndTurn, Picks = new List<int>() },
                },
            };
            var read = BattleLogData.FromBytes(log.ToBytes());
            Assert.AreEqual("enc", read.EncounterId);
            Assert.AreEqual(2, read.BattleIndex);
            Assert.AreEqual(3, read.Inputs.Count);
            Assert.AreEqual(3, read.Inputs[0].HandIndex);
            Assert.AreEqual(1, read.Inputs[0].TargetIndex);
            CollectionAssert.AreEqual(new[] { 0, 2 }, read.Inputs[1].Picks);
            Assert.AreEqual(BattleInputKind.EndTurn, read.Inputs[2].Kind);
        }
    }
}
