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
    /// The building blocks that bring the overhaul's simplified cards up to spec: a passive's
    /// per-turn cap (Talk Is Cheap), a stack cap (Street Preacher), the most-hostile target
    /// (Church Mother) and discard-any with a per-card payoff (Clean House, Daddy's Money).
    /// </summary>
    public class SpecCapTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var deck = new List<CardData>();
            for (int i = 0; i < 8; i++)
                deck.Add(Card(_objects, "Filler " + i, CardType.Rhetoric, 0));
            var enemies = new List<EnemyData>();
            for (int i = 0; i < 2; i++)
            {
                var enemy = ScriptableObject.CreateInstance<EnemyData>();
                _objects.Add(enemy);
                Set(enemy, "_minHostility", -10);
                enemies.Add(enemy);
            }
            var host = new GameObject("Spec cap test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = enemies,
                    playerDeck = deck,
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            for (int i = 0; i < 120 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }

        [TearDown]
        public void TearDown()
        {
            _battle.CardChoicePrompt = null;
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator PassiveFiresAtMostItsPerTurnCap()
        {
            var policy = Policy(
                _objects,
                "Twice a turn",
                0,
                Make<BattlePassive>(
                    ("_trigger", Make<CardPlayedTrigger>()),
                    ("_maxPerTurn", 2),
                    ("_effects", new List<BattleEffect> { Make<GainSupportEffect>(("_amount", 1)) })
                )
            );
            Play(policy);
            int before = _battle.CurrentSupport;
            for (int i = 0; i < 3; i++)
                Play(Card(_objects, "Play " + i, CardType.Rhetoric, 0));
            Assert.AreEqual(before + 2, _battle.CurrentSupport, "fires twice, not three times");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StatusStacksStopAtTheCap()
        {
            Play(
                Card(
                    _objects,
                    "Five capped at three",
                    CardType.Rhetoric,
                    0,
                    Make<ApplyStatusBehaviorEffect>(
                        ("_target", TargetType.Self),
                        ("_behavior", new StrengthStatus()),
                        ("_stacks", 5),
                        ("_maxStacks", 3)
                    )
                )
            );
            Assert.AreEqual(3, _battle.PlayerStatusEffects.GetStacks<StrengthStatus>());
            yield return null;
        }

        [UnityTest]
        public IEnumerator MostHostileTargetsTheAngriestEnemy()
        {
            _battle.Enemies[0].Stats.SetHostility(2);
            _battle.Enemies[1].Stats.SetHostility(5);
            Play(
                Card(
                    _objects,
                    "Soothe the angriest",
                    CardType.Rhetoric,
                    0,
                    Make<ReduceHostilityEffect>(("_amount", 3), ("_target", TargetType.MostHostile))
                )
            );
            Assert.AreEqual(
                2,
                _battle.Enemies[0].Stats.CurrentHostility,
                "the calmer one is untouched"
            );
            Assert.AreEqual(
                2,
                _battle.Enemies[1].Stats.CurrentHostility,
                "the angriest is soothed"
            );
            yield return null;
        }

        [UnityTest]
        public IEnumerator DiscardAnyRunsItsPayoffOncePerCard()
        {
            CardChoiceRequest choice = null;
            _battle.CardChoicePrompt = e => choice = e;
            var deck = _battle.PlayerDeck;
            Play(
                Card(
                    _objects,
                    "Clean House",
                    CardType.Rhetoric,
                    0,
                    Make<DiscardAnyEffect>(
                        (
                            "_perCardDiscarded",
                            new List<BattleEffect>
                            {
                                Make<DrawCardsEffect>(("_amount", 1)),
                                Make<GainSupportEffect>(("_amount", 2)),
                            }
                        )
                    )
                )
            );
            Assert.IsNotNull(choice, "the player picks");
            Assert.IsTrue(choice.AllowFewer, "any number, zero included");
            var picked = deck.Hand.Take(2).ToList();
            int hand = deck.HandCount;
            int support = _battle.CurrentSupport;
            choice.OnConfirmed(picked);
            Assert.AreEqual(hand, deck.HandCount, "two discarded, two drawn");
            Assert.AreEqual(support + 4, _battle.CurrentSupport, "the payoff ran twice");
            Assert.IsTrue(picked.All(c => deck.DiscardPile.Contains(c)));
            yield return null;
        }

        private void Play(CardData card)
        {
            _battle.PlayerDeck.AddCardToHand(card);
            _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
        }
    }
}
