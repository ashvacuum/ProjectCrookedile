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
    /// The Hail Mary ally: a drop that leaves Opinion at 10% or less, even 0, raises it by 10, then the
    /// ally leaves the run. Built in code with the same blocks as Data/Allies/Hail Mary.asset, so retuning
    /// the asset never breaks this.
    /// </summary>
    public class HailMaryTests
    {
        private readonly List<Object> _objects = new();
        private AllyData _ally;
        private BattleManager _battle;

        private AllyData Ally()
        {
            var ally = ScriptableObject.CreateInstance<AllyData>();
            _objects.Add(ally);
            var passive = Make<BattlePassive>(
                ("_trigger", new OpinionLostTrigger()),
                (
                    "_conditions",
                    new List<PassiveConditionBase> { Make<OpinionBelowCondition>(("_percentThreshold", 10)) }
                ),
                ("_oneShot", true),
                (
                    "_effects",
                    new List<BattleEffect>
                    {
                        Make<RaiseOpinionEffect>(("_amount", 10)),
                        Make<LoseAllyEffect>(("_ally", ally)),
                    }
                )
            );
            Set(ally, "_passives", new List<BattlePassive> { passive });
            return ally;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _ally = Ally();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            var host = new GameObject("Hail Mary test");
            _objects.AddRange(new Object[] { enemy, host });
            var run = RunState.Create(OriginType.FaithLeader, starterDeck: null);
            run.Allies.Clear();
            run.AddAlly(_ally);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(standaloneAllies: null);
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
            RunState.Clear();
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [Test]
        public void AnswersTheFirstDropToTenPercentAndNoOther()
        {
            Push(39);
            Assert.AreEqual(11, _battle.CurrentOpinion, "11% is not low enough");
            Push(1);
            Assert.AreEqual(20, _battle.CurrentOpinion, "at 10%, raised by 10");
            Push(15);
            Assert.AreEqual(5, _battle.CurrentOpinion, "one charge");
        }

        [Test]
        public void SavesTheBattleAtZeroOnce()
        {
            Push(50);
            Assert.AreEqual(10, _battle.CurrentOpinion, "answered before the loss");
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
            Push(10);
            Assert.AreEqual(0, _battle.CurrentOpinion);
            Assert.AreEqual(BattleState.BattleEnd, _battle.CurrentState);
        }

        [Test]
        public void AnswersALossThatSkipsSupport()
        {
            _battle.Opinion.GainSupport(5);
            _battle.Opinion.DecayOpinion(45);
            Assert.AreEqual(15, _battle.CurrentOpinion);
        }

        [Test]
        public void LeavesTheRunOnlyOnceUsed()
        {
            Push(39);
            CollectionAssert.Contains(RunState.Current.Allies, _ally);
            Push(1);
            CollectionAssert.DoesNotContain(RunState.Current.Allies, _ally);
        }

        private void Push(int amount) =>
            _battle.Opinion.ApplyOpinionShift(amount, toPlayer: true, "Enemy", 0, -1);
    }
}
