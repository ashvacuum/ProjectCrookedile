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
    /// The 2026-12-11 overhaul's shared rules, each built from effects in code: Allowance and Top
    /// Up (Nepo Baby), Overpromise repayment and Reruns (Celebrity), and Behind (Nepo Baby).
    /// Owed has its own fixture (OwedPlayTests).
    /// </summary>
    public class OverhaulRuleTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var filler = Card(_objects, "Filler", CardType.Rhetoric, 0);
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            var host = new GameObject("Overhaul rule test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = new List<CardData> { filler },
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            yield return WaitForPlayerTurn();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator AllowanceFadesPerPlayAndTopUpRefillsIt()
        {
            var allowance = Card(
                _objects,
                "Allowance 2",
                CardType.Rhetoric,
                0,
                Make<ApplyOpinionEffect>(("_amount", 1))
            );
            Set(allowance, "_allowance", 2);
            var deck = _battle.PlayerDeck;
            int start = deck.Allowance.Left(allowance);
            Assert.AreEqual(Mathf.Min(2, deck.Allowance.Cap), start, "starts at its printed amount");

            int ranOut = 0;
            System.Action<AllowanceRanOutEvent> count = e =>
            {
                if (e.Card == allowance)
                    ranOut++;
            };
            EventBus.Subscribe(count);
            try
            {
                for (int play = 1; play <= start; play++)
                {
                    // Its points are this copy's own, so the same one comes back for every play.
                    if (play == 1)
                        deck.AddCardToHand(allowance);
                    else
                        Assert.IsTrue(deck.MoveFromDiscardToHand(allowance));
                    PlayHeld(_battle, allowance);
                    Assert.AreEqual(
                        start - play,
                        deck.Allowance.Left(allowance),
                        $"after play {play}"
                    );
                }
            }
            finally
            {
                EventBus.Unsubscribe(count);
            }
            Assert.AreEqual(1, ranOut, "runs out once, at 0");

            Play(
                Card(
                    _objects,
                    "Top Up",
                    CardType.Rhetoric,
                    0,
                    Make<TopUpEffect>(("_scope", TopUpEffect.TopUpScope.AllOwned))
                )
            );
            Assert.AreEqual(
                2,
                deck.Allowance.Left(allowance),
                "refilled to its printed Allowance, not the cap"
            );
            yield return null;
        }

        [UnityTest]
        public IEnumerator OverpromiseShortfallCostsOpinionOnTheCurve()
        {
            Assert.AreEqual(0, _battle.Celebrity.CurrentGlamour);
            _battle.Celebrity.Overpromise(3);

            var missed = new List<RepaymentMissedEvent>();
            System.Action<RepaymentMissedEvent> record = missed.Add;
            EventBus.Subscribe(record);
            try
            {
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
            }
            finally
            {
                EventBus.Unsubscribe(record);
            }

            Assert.AreEqual(1, missed.Count, "one shortfall at the next turn's start");
            Assert.AreEqual(3, missed[0].Missed);
            Assert.AreEqual(CelebrityConfig.Current.ShortfallCost(3), missed[0].OpinionLost);
            Assert.AreEqual(
                0,
                _battle.Celebrity.GlamourOwedTotal,
                "the debt is settled either way"
            );
        }

        [UnityTest]
        public IEnumerator OverpromiseRepaidFromGlamourMissesNothing()
        {
            Glamour(10);
            _battle.Celebrity.Overpromise(3);

            var missed = new List<RepaymentMissedEvent>();
            System.Action<RepaymentMissedEvent> record = missed.Add;
            EventBus.Subscribe(record);
            try
            {
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
            }
            finally
            {
                EventBus.Unsubscribe(record);
            }

            Assert.IsEmpty(missed);
            Assert.AreEqual(0, _battle.Celebrity.GlamourOwedTotal);
            Assert.LessOrEqual(
                _battle.Celebrity.CurrentGlamour,
                7,
                "the 3 owed came out of the pile"
            );
        }

        [UnityTest]
        public IEnumerator RepayingInFullPaysOffAndFallingShortDoesNot()
        {
            int energy = _battle.PlayerStats.CurrentActionPoints;
            Play(
                Policy(
                    _objects,
                    "Promise Kept",
                    0,
                    Make<BattlePassive>(
                        ("_trigger", new RepaymentKeptTrigger()),
                        ("_effects", new List<BattleEffect> { Make<GainActionPointsEffect>(("_amount", 1)) })
                    )
                )
            );
            Glamour(10);
            _battle.Celebrity.Overpromise(3);
            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            Assert.AreEqual(energy + 1, _battle.PlayerStats.CurrentActionPoints, "repaid in full");

            _battle.Celebrity.Overpromise(_battle.Celebrity.CurrentGlamour + 2);
            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            Assert.AreEqual(energy, _battle.PlayerStats.CurrentActionPoints, "fell short");
        }

        [UnityTest]
        public IEnumerator RerunsReturnsALineWhenGlamourIsSpent()
        {
            var reruns = Policy(
                _objects,
                "Reruns",
                0,
                Make<BattlePassive>(
                    ("_trigger", new GlamourSpentTrigger()),
                    (
                        "_effects",
                        new List<BattleEffect> { Make<ReturnPlayedLinesEffect>(("_count", 1)) }
                    )
                )
            );
            Play(reruns);

            var line = Card(_objects, "A line", CardType.Pressure, 0);
            line.Tags.Add(ReturnPlayedLinesEffect.LineTag);
            _battle.PlayerDeck.AddCardToHand(line);
            Assert.IsTrue(_battle.PlayerDeck.ExhaustCard(line));
            Assert.IsFalse(_battle.PlayerDeck.Hand.Contains(line));

            Glamour(3);
            Assert.AreEqual(1, _battle.Celebrity.SpendGlamour(1));
            Assert.IsTrue(
                _battle.PlayerDeck.Hand.Contains(line),
                "spending Glamour returned the line"
            );
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThePlayerIsBehindUntilTheWinLine()
        {
            var ifBehind = Card(
                _objects,
                "If behind",
                CardType.Rhetoric,
                0,
                Make<IfContextValueEffect>(
                    ("_value", EffectContextValue.PlayerBehind),
                    ("_comparison", ComparisonType.AtLeast),
                    ("_threshold", 1),
                    ("_then", new List<BattleEffect> { Make<GainSupportEffect>(("_amount", 3)) })
                )
            );
            Assert.IsTrue(_battle.IsPlayerBehind, $"a fight starts Behind, at {_battle.CurrentOpinion}");
            int support = _battle.CurrentSupport;
            Play(ifBehind);
            Assert.AreEqual(support + 3, _battle.CurrentSupport, "payoff while Behind");

            _battle.Opinion.RaiseDirect(_battle.JudgmentWinLine - _battle.CurrentOpinion);
            Assert.IsFalse(_battle.IsPlayerBehind, $"not Behind on the line, at {_battle.CurrentOpinion}");
            Play(ifBehind);
            Assert.AreEqual(support + 3, _battle.CurrentSupport, "no payoff once there");

            _battle.Opinion.DecayOpinion(1);
            Assert.IsTrue(_battle.IsPlayerBehind, $"Behind again at {_battle.CurrentOpinion}");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnEchoChamberCostsOpinionAtTurnEndSplitBetweenTheHeckles()
        {
            int[] hits = null;
            System.Action<EchoChamberHeckledEvent> listen = e => hits = e.Hits;
            EventBus.Subscribe(listen);
            try
            {
                _battle.Enemies[0].Stats.SetHostility(0);
                int opinion = _battle.CurrentOpinion;
                _battle.EndTurn();
                Assert.AreEqual(opinion, _battle.CurrentOpinion, "a neutral enemy keeps the room mixed");
                Assert.IsNull(hits);

                _battle.Enemies[0].Stats.SetHostility(-8);
                Assert.IsTrue(_battle.IsEchoChamber);
                int damage = _battle.HeckleDamage;
                _battle.EndTurn();
                Assert.AreEqual(opinion - damage, _battle.CurrentOpinion);
                Assert.AreEqual(3, hits.Length, "one share for each heckle");
                Assert.AreEqual(damage, hits.Sum(), "the shares add up to the whole loss");
                Assert.IsTrue(hits.All(hit => hit >= 1));
                CollectionAssert.AreEqual(new[] { 1, 1 }, CrowdReactions.Split(2, 3), "no empty heckles");
            }
            finally
            {
                EventBus.Unsubscribe(listen);
            }
            yield return null;
        }

        [Test]
        public void HecklesGrowEachTurnTheEchoChamberStandsAndStartOverWhenItBreaks()
        {
            var enemy = _battle.Enemies[0];
            var opinion = new OpinionLedger(100, 100, null);
            var crowd = new CrowdReactions(new[] { enemy }, 5, 1.5f, 1, 1, 1, 2);
            crowd.AttachLedger(opinion);
            enemy.Stats.SetHostility(-8);
            crowd.RefreshEchoChamberState();
            foreach (int expected in new[] { 95, 87, 76, 59 })
            {
                crowd.ApplyTurnEndDecay();
                Assert.AreEqual(expected, opinion.CurrentOpinion, "5, then 8, 11 and 17");
            }

            enemy.Stats.SetHostility(0);
            crowd.RefreshEchoChamberState();
            crowd.ApplyTurnEndDecay();
            Assert.AreEqual(59, opinion.CurrentOpinion, "a broken chamber costs nothing");

            enemy.Stats.SetHostility(-8);
            crowd.RefreshEchoChamberState();
            Assert.AreEqual(5, crowd.HeckleDamage, "a new chamber starts over");
        }

        [Test]
        public void AnEchoChamberCutsEveryGainToTheNearestPoint()
        {
            bool echo = true;
            var opinion = new OpinionLedger(100, 10, null, isEchoChamber: () => echo, echoChamberGainCut: 25);
            foreach ((int gain, int total) in new[] { (20, 25), (5, 29), (1, 30) })
            {
                opinion.RaiseDirect(gain);
                Assert.AreEqual(total, opinion.CurrentOpinion, $"a gain of {gain}");
            }

            echo = false;
            opinion.RaiseDirect(20);
            Assert.AreEqual(50, opinion.CurrentOpinion, "a broken chamber cuts nothing");
        }

        private void Play(CardData card)
        {
            _battle.PlayerDeck.AddCardToHand(card);
            PlayHeld(_battle, card);
        }

        private void Glamour(int amount) =>
            _battle.PlayerStatusEffects.ApplyStatus(
                StatusRegistry.Get<GlamourStatus>(),
                amount,
                StatusDurationType.Permanent
            );

        private IEnumerator WaitForPlayerTurn()
        {
            for (int i = 0; i < 120 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }
    }
}
