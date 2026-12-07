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
    /// <summary>The Party Machine boss ally asset: +1 energy each turn, one random enemy starts at +2 Hostility.</summary>
    public class PartyMachineTests
    {
        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        private IEnumerator Battle(AllyData[] allies, System.Action<BattleManager> check)
        {
            var card = Card(_objects, "C", CardType.Pressure, 1, Make<ApplyOpinionEffect>(("_amount", 1)));
            var enemies = new List<EnemyData>();
            for (int i = 0; i < 2; i++)
            {
                var enemy = ScriptableObject.CreateInstance<EnemyData>();
                _objects.Add(enemy);
                Set(enemy, "_minHostility", -10);
                enemies.Add(enemy);
            }
            var host = new GameObject("Party Machine test");
            _objects.Add(host);
            var battle = host.AddComponent<BattleManager>();
            battle.ConfigureForSimulation(allies);
            battle.StartBattle(
                new BattleSetup
                {
                    enemies = enemies,
                    playerOrigin = OriginType.FaithLeader,
                    playerDeck = Enumerable.Repeat(card, 12).ToList(),
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            for (int i = 0; i < 300 && battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, battle.CurrentState);
            check(battle);
        }

        [UnityTest]
        public IEnumerator GivesAnEnergyAndRilesOneEnemy()
        {
            var ally = AllyDatabase.Shared.Allies.FirstOrDefault(a => a.AllyName == "Party Machine");
            Assume.That(ally, Is.Not.Null, "Party Machine missing from the AllyDatabase.");

            int baseAp = 0;
            int[] baseHostility = null;
            yield return Battle(
                System.Array.Empty<AllyData>(),
                b =>
                {
                    baseAp = b.PlayerStats.CurrentActionPoints;
                    baseHostility = b.Enemies.Select(e => e.Stats.CurrentHostility).ToArray();
                }
            );
            yield return Battle(
                new[] { ally },
                b =>
                {
                    Assert.AreEqual(baseAp + 1, b.PlayerStats.CurrentActionPoints);
                    var raised = b.Enemies.Select((e, i) => e.Stats.CurrentHostility - baseHostility[i]).ToArray();
                    CollectionAssert.AreEquivalent(new[] { 2, 0 }, raised);
                }
            );
        }
    }
}
