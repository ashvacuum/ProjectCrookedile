using System;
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
using Object = UnityEngine.Object;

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

        // Choices the battle asked for. Tests answer them later, as the player does.
        private readonly Queue<CardChoiceRequest> _asked = new();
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
            _asked.Clear();
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        // Mixed so the seeded shuffle decides every hand.
        private BattleSetup Setup() => Setup(Enumerable.Repeat(_push, 6).Concat(Enumerable.Repeat(_brace, 6)));

        private BattleSetup Setup(IEnumerable<CardData> deck) =>
            new BattleSetup
            {
                enemies = _enemies,
                playerDeck = deck.ToList(),
                startingOpinion = 50,
                maxTurns = 20,
                seed = Seed,
            };

        /// <summary>Cards C1 to Cn, so a test can tell every card apart.</summary>
        private IEnumerable<CardData> Numbered(int count, int energy, Func<BattleEffect[]> effects) =>
            Enumerable.Range(1, count).Select(i => Card(_objects, $"C{i}", CardType.Rhetoric, energy, effects()));

        private BattleEffect[] Support() => new BattleEffect[] { Make<GainSupportEffect>(("_amount", 2)) };

        private BattleManager NewBattle(params AllyData[] allies)
        {
            var host = new GameObject("Replay test");
            _objects.Add(host);
            var battle = host.AddComponent<BattleManager>();
            battle.ConfigureForSimulation(allies);
            battle.CardChoicePrompt = _asked.Enqueue;
            return battle;
        }

        private AllyData Ally(PassiveTriggerBase trigger, params BattleEffect[] effects)
        {
            var ally = ScriptableObject.CreateInstance<AllyData>();
            _objects.Add(ally);
            var passive = Make<BattlePassive>(("_trigger", trigger), ("_effects", effects.ToList()));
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
            + $"draw pile {Names(battle.PlayerDeck.DrawPile)}, discard {Names(battle.PlayerDeck.DiscardPile)}, "
            + $"last played {battle.CardPlay.LastNonPolicyPlayed?.CardName}";

        private static string Names(IEnumerable<CardData> cards) => string.Join(",", cards.Select(c => c.CardName));

        /// <summary>Plays the named card from hand and waits until the player may act again.</summary>
        private static IEnumerator Play(BattleManager battle, string card)
        {
            int index = battle.PlayerDeck.Hand.ToList().FindIndex(c => c.CardName == card);
            battle.RequestPlayCard(battle.PlayerDeck.Hand[index], index);
            yield return WaitForPlayerTurn(battle);
        }

        /// <summary>Quits the battle, resumes it from its decisions, and expects to stand in the same spot.</summary>
        private IEnumerator ResumesTheSame(BattleManager played, BattleSetup setup, params AllyData[] allies)
        {
            string expected = Snapshot(played);
            string open = string.Join(" ", _asked.Select(choice => Names(choice.Choices)));
            _asked.Clear();
            var inputs = new List<BattleInput>(played.InputLog.Inputs);
            Object.DestroyImmediate(played.gameObject);

            var resumed = NewBattle(allies);
            yield return resumed.InputLog.StartBattleWithReplay(setup, inputs).ToCoroutine();
            yield return WaitForPlayerTurn(resumed);

            Assert.AreEqual(expected, Snapshot(resumed));
            Assert.AreEqual(inputs.Count, resumed.InputLog.Inputs.Count, "The replay re-recorded every decision.");
            Assert.AreEqual(
                open,
                string.Join(" ", _asked.Select(choice => Names(choice.Choices))),
                "Only a choice left open is asked again, as it stood."
            );
        }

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

            Assert.Greater(original.InputLog.Inputs.Count, 3, "The original battle recorded its decisions.");
            yield return ResumesTheSame(original, Setup());
        }

        /// <summary>
        /// Passives that ask for a card at the same turn start: each is asked once the choice before it is
        /// answered, on the piles that answer left.
        /// </summary>
        [UnityTest]
        public IEnumerator ChoicesAtOneTurnStartWaitForEachOtherAndResume()
        {
            var setup = Setup(Numbered(15, 1, Support));
            var allies = new[]
            {
                Ally(new TurnStartTrigger(), Make<ScryEffect>(("_count", 1)), Make<DrawCardsEffect>(("_amount", 1))),
                Ally(new TurnStartTrigger(), Make<ScryEffect>(("_count", 1))),
            };
            var original = NewBattle(allies);

            void Answer(bool discard)
            {
                Assert.AreEqual(1, _asked.Count, "One choice is open at a time.");
                var skim = _asked.Dequeue();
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

            Assert.AreEqual(1, _asked.Count, "Quit with the second skim open.");
            yield return ResumesTheSame(original, setup, allies);
        }

        /// <summary>
        /// A choice asked at the battle's start is answered before anything else starts: a draw doesn't take the
        /// cards it offers, and the first turn hasn't begun.
        /// </summary>
        [UnityTest]
        public IEnumerator TheBattlesStartWaitsForItsChoiceAndResumes()
        {
            var setup = Setup(Numbered(15, 1, Support));
            var allies = new[]
            {
                Ally(new BattleStartTrigger(), Make<ScryEffect>(("_count", 3))),
                Ally(new BattleStartTrigger(), Make<DrawCardsEffect>(("_amount", 2))),
            };
            var battle = NewBattle(allies);
            battle.StartBattle(setup);
            yield return null;
            Assert.AreEqual(0, battle.CurrentTurn, "The first turn waits for the answer.");
            int hand = battle.PlayerDeck.HandCount;
            var skim = _asked.Dequeue();
            var discarded = skim.Choices.Take(2).ToList();
            skim.OnConfirmed(discarded);
            yield return WaitForPlayerTurn(battle);

            Assert.AreEqual(Names(discarded), Names(battle.PlayerDeck.DiscardPile));
            Assert.AreEqual(hand + 2, battle.PlayerDeck.HandCount);
            yield return ResumesTheSame(battle, setup, allies);
        }

        /// <summary>
        /// What a card does after its own choice waits for the answer, on the card itself or inside another effect
        /// (Blame the Help), and a resume waits too. Six cards, five in hand: each draw reshuffles, so it shows
        /// whether the discard came before it.
        /// </summary>
        [UnityTest]
        public IEnumerator ACardThatDrawsAfterItsChoiceWaitsForItAndResumes([Values] bool nested)
        {
            BattleEffect[] DiscardThenDraw()
            {
                var effects = new BattleEffect[]
                {
                    Make<ChooseToDiscardEffect>(),
                    Make<DrawCardsEffect>(("_amount", 2)),
                };
                return nested
                    ? new BattleEffect[]
                    {
                        Make<IfContextValueEffect>(("_threshold", 0), ("_then", effects.ToList())),
                    }
                    : effects;
            }
            var setup = Setup(Numbered(6, 0, DiscardThenDraw));
            var battle = NewBattle();
            battle.StartBattle(setup);
            yield return WaitForPlayerTurn(battle);
            for (int play = 0; play < 3; play++)
            {
                int hand = battle.PlayerDeck.HandCount;
                battle.RequestPlayCard(battle.PlayerDeck.Hand[0], 0);
                yield return null;
                Assert.AreEqual(hand - 1, battle.PlayerDeck.HandCount, "The draw waits for the discard.");
                Assert.IsTrue(battle.IsCardResolving, "The card is still being played.");
                var choice = _asked.Dequeue();
                choice.OnConfirmed(choice.Choices.Take(1).ToList());
                yield return WaitForPlayerTurn(battle);
                Assert.AreEqual(hand, battle.PlayerDeck.HandCount, "Played one, discarded one, drew two.");
            }
            yield return ResumesTheSame(battle, setup);
        }

        /// <summary>A card played twice asks again once its first choice is answered, on the hand that left.</summary>
        [UnityTest]
        public IEnumerator ACardPlayedTwiceAsksAgainAfterTheAnswerAndResumes()
        {
            var twice = Card(_objects, "Twice", CardType.Rhetoric, 0, Make<ReplayNextCardEffect>());
            var pick = Card(_objects, "Pick", CardType.Rhetoric, 0, Make<ChooseToDiscardEffect>());
            var setup = Setup(Numbered(3, 1, Support).Append(twice).Append(pick)); // all in the opening hand
            var battle = NewBattle();
            battle.StartBattle(setup);
            yield return WaitForPlayerTurn(battle);
            yield return Play(battle, "Twice");
            yield return Play(battle, "Pick");
            for (int answer = 0; answer < 2; answer++)
            {
                Assert.AreEqual(1, _asked.Count, "One choice is open at a time.");
                var choice = _asked.Dequeue();
                Assert.AreEqual(Names(battle.PlayerDeck.Hand), Names(choice.Choices), "It offers the hand.");
                choice.OnConfirmed(choice.Choices.Take(1).ToList());
            }
            Assert.AreEqual(1, battle.PlayerDeck.HandCount);
            yield return ResumesTheSame(battle, setup);
        }

        /// <summary>
        /// A card the answer plays (Owed) is played after the card that asked, whether the player answers while
        /// that one is still on screen or later.
        /// </summary>
        [UnityTest]
        public IEnumerator ACardTheAnswerPlaysIsTheLastPlayedAndResumes([Values] bool whileOnScreen)
        {
            var owed = Card(_objects, "Owed", CardType.Rhetoric, 0, Support());
            Set(owed, "_owed", true);
            var pick = Card(_objects, "Pick", CardType.Rhetoric, 0, Make<ChooseToDiscardEffect>());
            var setup = Setup(new[] { owed, pick });
            var battle = NewBattle();
            battle.CardPlayFeedback = new LingeringCards();
            battle.StartBattle(setup);
            yield return WaitForPlayerTurn(battle);
            var play = Play(battle, "Pick");
            play.MoveNext();
            Assert.IsTrue(battle.IsCardResolving, "The card is on screen while the choice opens.");
            if (!whileOnScreen)
                yield return WaitForPlayerTurn(battle);
            _asked.Dequeue().OnConfirmed(new List<CardData> { owed });
            yield return WaitForPlayerTurn(battle);

            Assert.AreEqual("Owed", battle.CardPlay.LastNonPolicyPlayed.CardName);
            yield return ResumesTheSame(battle, setup);
        }

        /// <summary>Lands a card's effects at once and keeps the card on screen for a few frames, as the battle UI does.</summary>
        private sealed class LingeringCards : ICardPlayFeedback
        {
            public async UniTask PlayCardVFX(CardData card, Action onApplyEffects)
            {
                onApplyEffects();
                await UniTask.DelayFrame(5);
            }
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
