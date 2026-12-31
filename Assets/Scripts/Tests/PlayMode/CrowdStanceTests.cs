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
    /// What each stance does to the room, played through real enemy turns: a receptive enemy's question riles the others,
    /// an enemy that turns hostile pays a card, and a guard keeps its neighbours from being won over. Enemies and moves are
    /// built in code, so retuning an asset never breaks these.
    /// </summary>
    public class CrowdStanceTests
    {
        private const int DrawPerTurn = 5;

        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator AQuestionCalmsTheAskerAndRilesEveryoneButSupporters()
        {
            var question = Move(
                EnemyMoveType.RileOthers,
                Make<ShiftHostilityEffect>(("_amount", -1), ("_target", TargetType.Self)),
                Make<RaiseAlliesHostilityEffect>(
                    ("_amount", 2),
                    ("_stance", RaiseAlliesHostilityEffect.StanceFilter.NotReceptive)
                )
            );
            // However receptive an enemy is, it takes its turn.
            yield return Begin(Enemy(-7, receptive: question), Enemy(0), Enemy(-3), Enemy(1));

            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();

            CollectionAssert.AreEqual(new[] { -8, 2, -3, 3 }, _battle.Enemies.Select(e => e.Stats.CurrentHostility));
        }

        [UnityTest]
        public IEnumerator AnOffPuttingSupporterHardensSomeoneNotWonOverEachTurn()
        {
            yield return Begin(Enemy(-3), Enemy(0), Enemy(-3));
            var supporter = _battle.Enemies[0];
            supporter.StatusEffects.ApplyStatus(new OffPuttingStatus(), 1, StatusDurationType.Permanent);
            for (int turn = 1; turn <= 2; turn++)
            {
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
                CollectionAssert.AreEqual(new[] { false, true, false }, Hardened(), $"turn {turn}");
            }

            supporter.Stats.SetHostility(0);
            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            CollectionAssert.AreEqual(new[] { false, false, false }, Hardened(), "no longer receptive");
        }

        private IEnumerable<bool> Hardened() => _battle.Enemies.Select(e => e.Stats.IsHardened);

        [UnityTest]
        public IEnumerator AnEnemyThatTurnsHostilePaysItsCardAfterTheNormalDraw()
        {
            yield return Begin(Enemy(0), Enemy(0));
            var order = new List<string>();
            void OnDrawn(CardDrawnEvent _) => order.Add("card");
            void OnPaid(HostilityDrawEvent evt) => order.Add("enemy " + evt.EnemyIndex);
            EventBus.Subscribe<CardDrawnEvent>(OnDrawn);
            EventBus.Subscribe<HostilityDrawEvent>(OnPaid);
            try
            {
                _battle.Enemies[1].Stats.GainHostility(3);
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
                var expected = Enumerable.Repeat("card", DrawPerTurn).Append("enemy 1").Append("card").ToList();
                CollectionAssert.AreEqual(expected, order, "the normal hand, then who paid, then its card");

                order.Clear();
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
                CollectionAssert.AreEqual(Enumerable.Repeat("card", DrawPerTurn), order, "staying hostile pays nothing");
            }
            finally
            {
                EventBus.Unsubscribe<CardDrawnEvent>(OnDrawn);
                EventBus.Unsubscribe<HostilityDrawEvent>(OnPaid);
            }
        }

        [UnityTest]
        public IEnumerator AGuardKeepsItsNeighboursFromBeingWonOverForOneTurn()
        {
            var guard = Move(
                EnemyMoveType.Ward,
                Make<ApplyStatusBehaviorEffect>(
                    ("_target", TargetType.AdjacentAllies),
                    ("_behavior", new HardenedStatus()),
                    ("_stacks", 2),
                    ("_duration", StatusDurationType.DecreasePerTurn)
                )
            );
            var guardData = Enemy(0, neutral: guard);
            Set(guardData, "_neutralMoves", new List<EnemyMoveData> { guard, Move(EnemyMoveType.Idle) });
            yield return Begin(Enemy(0), guardData, Enemy(0), Enemy(0));

            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            foreach (int i in new[] { 0, 2, 3 })
                _battle.Enemies[i].Stats.ReduceHostility(2);
            CollectionAssert.AreEqual(
                new[] { 0, 0, 0, -2 },
                _battle.Enemies.Select(e => e.Stats.CurrentHostility),
                "both neighbours hold; the far end can be won over"
            );

            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            _battle.Enemies[0].Stats.ReduceHostility(2);
            Assert.AreEqual(-2, _battle.Enemies[0].Stats.CurrentHostility, "the hold lasts one of your turns");
        }

        private EnemyMoveData Move(EnemyMoveType type, params BattleEffect[] effects)
        {
            var move = ScriptableObject.CreateInstance<EnemyMoveData>();
            _objects.Add(move);
            Set(move, "_moveType", type);
            Set(move, "_effects", effects.ToList());
            return move;
        }

        private EnemyData Enemy(int hostility, EnemyMoveData neutral = null, EnemyMoveData receptive = null)
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            Set(enemy, "_maxHostility", 10);
            Set(enemy, "_startingHostility", hostility);
            if (neutral != null)
                Set(enemy, "_neutralMoves", new List<EnemyMoveData> { neutral });
            if (receptive != null)
                Set(enemy, "_receptiveMoves", new List<EnemyMoveData> { receptive });
            return enemy;
        }

        private IEnumerator Begin(params EnemyData[] enemies)
        {
            var filler = Card(_objects, "Filler", CardType.Rhetoric, 1);
            var host = new GameObject("Crowd stance test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            Set(_battle, "_cardsPerTurn", DrawPerTurn);
            Set(_battle, "_drawsOnBecomingHostile", 1);
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = enemies.ToList(),
                    playerDeck = Enumerable.Repeat(filler, 30).ToList(),
                    startingOpinion = 50,
                    maxTurns = 20,
                    seed = 1,
                }
            );
            yield return WaitForPlayerTurn();
        }

        private IEnumerator WaitForPlayerTurn()
        {
            for (int i = 0; i < 120 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
        }
    }
}
