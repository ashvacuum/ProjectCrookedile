using System.Collections;
using System.Collections.Generic;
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
    /// Owed Glamour and Allowance announce every change, so a HUD read-out can repaint on them.
    /// </summary>
    public class ClassResourceEventTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _allowanceCard;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _allowanceCard = Card(
                _objects,
                "Allowance card",
                CardType.Rhetoric,
                0,
                Make<ApplyOpinionEffect>(("_amount", 1))
            );
            Set(_allowanceCard, "_allowance", 2);

            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            var host = new GameObject("Class resource event test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = new List<CardData> { _allowanceCard },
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
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator OverpromiseAnnouncesTheOwedGlamour()
        {
            var seen = new List<OwedGlamourChangedEvent>();
            System.Action<OwedGlamourChangedEvent> record = seen.Add;
            EventBus.Subscribe(record);
            try
            {
                _battle.Celebrity.Overpromise(3);
                _battle.Celebrity.DelayRepayment();
            }
            finally
            {
                EventBus.Unsubscribe(record);
            }

            Assert.AreEqual(2, seen.Count);
            Assert.AreEqual((3, 0), (seen[0].Owed, seen[0].OwedLater), "owed after Overpromise");
            Assert.AreEqual((0, 3), (seen[1].Owed, seen[1].OwedLater), "owed after the delay");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TopUpAnnouncesTheRefilledAllowance()
        {
            _battle.PlayerDeck.Allowance.Use(_allowanceCard);
            var seen = new List<AllowanceChangedEvent>();
            System.Action<AllowanceChangedEvent> record = seen.Add;
            EventBus.Subscribe(record);
            try
            {
                _battle.PlayerDeck.Allowance.TopUp(_allowanceCard);
            }
            finally
            {
                EventBus.Unsubscribe(record);
            }

            Assert.AreEqual(1, seen.Count);
            Assert.AreEqual(_allowanceCard, seen[0].Card);
            Assert.AreEqual(_battle.PlayerDeck.Allowance.Full(_allowanceCard), seen[0].Allowance);
            yield return null;
        }
    }
}
