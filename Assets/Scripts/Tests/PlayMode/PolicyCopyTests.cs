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
    /// Two copies of one once-per-turn Policy in play each fire once per turn: the deck is the
    /// same Policy asset twice, and each copy must keep its own once-per-turn state.
    /// </summary>
    public class PolicyCopyTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _policy;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _policy = Policy(
                _objects,
                "Glamour on Pressure",
                0,
                Make<BattlePassive>(
                    (
                        "_trigger",
                        Make<CardPlayedTrigger>(
                            ("_filterByType", true),
                            ("_filterType", CardType.Pressure)
                        )
                    ),
                    ("_oncePerTurn", true),
                    ("_effects", new List<BattleEffect> { Make<GainGlamourEffect>(("_amount", 1)) })
                )
            );

            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            var host = new GameObject("Policy copy test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = new List<CardData> { _policy, _policy },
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
        public IEnumerator EachCopyOfAOncePerTurnPolicyFiresEveryTurn()
        {
            _battle.PlayerStats.GainActionPoints(20);
            for (int copy = 0; copy < 2; copy++)
            {
                var hand = _battle.PlayerDeck.Hand.ToList();
                int index = hand.FindIndex(c => c.CardName == _policy.CardName);
                Assert.GreaterOrEqual(index, 0, $"copy {copy + 1} of the Policy is in hand");
                _battle.RequestPlayCard(hand[index], index);
            }

            var pressure = Card(
                _objects,
                "Pressure",
                CardType.Pressure,
                0,
                Make<ApplyOpinionEffect>(("_amount", 1))
            );
            int before = _battle.Celebrity.CurrentGlamour;
            for (int play = 0; play < 2; play++)
            {
                _battle.PlayerDeck.AddCardToHand(pressure);
                _battle.RequestPlayCard(pressure, _battle.PlayerDeck.Hand.ToList().IndexOf(pressure));
            }

            Assert.AreEqual(
                before + 2,
                _battle.Celebrity.CurrentGlamour,
                "each copy fires once this turn"
            );
            yield return null;
        }
    }
}
