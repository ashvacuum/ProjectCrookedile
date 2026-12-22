using System.Collections;
using System.Collections.Generic;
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
    /// The Hail Mary ally: once per battle, a push that gets past Support and leaves Opinion at 10% or
    /// less raises it by 10. Built in code with the same blocks as Data/Allies/Hail Mary.asset, so
    /// retuning the asset never breaks this.
    /// </summary>
    public class HailMaryTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        private static AllyData Ally()
        {
            var ally = ScriptableObject.CreateInstance<AllyData>();
            var passive = Make<BattlePassive>(
                ("_trigger", new DamageGotThroughTrigger()),
                (
                    "_conditions",
                    new List<PassiveConditionBase> { Make<OpinionBelowCondition>(("_percentThreshold", 10)) }
                ),
                ("_oneShot", true),
                ("_effects", new List<BattleEffect> { Make<RaiseOpinionEffect>(("_amount", 10)) })
            );
            Set(ally, "_passives", new List<BattlePassive> { passive });
            return ally;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var ally = Ally();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            var host = new GameObject("Hail Mary test");
            _objects.AddRange(new Object[] { ally, enemy, host });
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(new[] { ally });
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = new List<CardData> { Card(_objects, "Filler", CardType.Rhetoric, 0) },
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            for (int i = 0; i < 120 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
            _battle.Enemies[0].Stats.SetHostility(0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [Test]
        public void AnswersTheFirstPushToTenPercentAndNoOther()
        {
            Push(39);
            Assert.AreEqual(11, _battle.CurrentOpinion, "11% is not low enough");
            Push(1);
            Assert.AreEqual(20, _battle.CurrentOpinion, "at 10%, raised by 10");
            Push(15);
            Assert.AreEqual(5, _battle.CurrentOpinion, "once per battle");
        }

        [Test]
        public void APushThatSupportStopsDoesNotUseItUp()
        {
            _battle.Opinion.DecayOpinion(42);
            _battle.Opinion.GainSupport(5);
            Push(5);
            Assert.AreEqual(8, _battle.CurrentOpinion, "Support took it all");
            Push(1);
            Assert.AreEqual(17, _battle.CurrentOpinion);
        }

        [Test]
        public void ALosingPushStaysLost()
        {
            Push(50);
            Assert.AreEqual(BattleState.BattleEnd, _battle.CurrentState);
            Assert.AreEqual(0, _battle.CurrentOpinion);
        }

        private void Push(int amount) =>
            _battle.Opinion.ApplyOpinionShift(amount, toPlayer: true, "Enemy", 0, -1);
    }
}
