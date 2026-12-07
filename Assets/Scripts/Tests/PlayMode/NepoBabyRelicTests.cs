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
    /// Nepo Baby's starting relic (the origin's real StartingAlly): Scry 1 at the start of each turn,
    /// after that turn's draw, so it sets up the next draw.
    /// </summary>
    public class NepoBabyRelicTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _scried;
        private bool _discard;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var relic = OriginDatabase.Shared.GetStartingAlly(OriginType.NepoBaby);
            Assume.That(relic, Is.Not.Null, "Nepo Baby has no starting ally.");
            var deck = Enumerable
                .Range(0, 15)
                .Select(i => Card(_objects, $"C{i}", CardType.Pressure, 1, Make<ApplyOpinionEffect>(("_amount", 1))))
                .ToList();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            var host = new GameObject("Nepo Baby relic test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(new[] { relic });
            _battle.CardChoicePrompt = request =>
            {
                _scried = request.Choices.Single();
                request.OnConfirmed(_discard ? new List<CardData> { _scried } : new List<CardData>());
            };
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerOrigin = OriginType.NepoBaby,
                    playerDeck = deck,
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            yield return WaitForPlayerTurn(_battle);
        }

        private static IEnumerator WaitForPlayerTurn(BattleManager battle)
        {
            for (int i = 0; i < 300 && (battle.CurrentState != BattleState.PlayerTurn || battle.IsCardResolving); i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, battle.CurrentState);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        private IEnumerator NextTurn(bool discard)
        {
            _discard = discard;
            _scried = null;
            _battle.RequestEndTurn();
            for (int i = 0; i < 120 && _battle.CurrentState == BattleState.PlayerTurn; i++)
                yield return null;
            yield return WaitForPlayerTurn(_battle);
            Assert.IsNotNull(_scried, "No Scry 1 at the start of the turn.");
        }

        [UnityTest]
        public IEnumerator KeptCardStaysOnTop()
        {
            yield return NextTurn(discard: false);
            Assert.AreSame(_scried, _battle.PlayerDeck.DrawPile[0]);
        }

        [UnityTest]
        public IEnumerator DiscardedCardLeavesTheDrawPile()
        {
            yield return NextTurn(discard: true);
            CollectionAssert.DoesNotContain(_battle.PlayerDeck.DrawPile, _scried);
            CollectionAssert.Contains(_battle.PlayerDeck.DiscardPile, _scried);
        }
    }
}
