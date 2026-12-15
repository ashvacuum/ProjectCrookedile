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
    /// An Owed card plays itself in the middle of the effect that discarded it. The outer card's
    /// effects after the discard still read the outer card's own play state.
    /// </summary>
    public class OwedPlayTests
    {
        /// <summary>Records the energy paid for the current play when it resolves.</summary>
        private class EnergyPaidProbe : BattleEffect
        {
            public int Seen = -1;

            public override void Execute(EffectExecutionContext ctx, int? amountOverride = null) =>
                Seen = ctx.BattleManager.CardPlay.LastEnergyPaid;

            public override string GetDescription() => "Probe energy paid";
        }

        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _owed;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _owed = Card(
                _objects,
                "Owed",
                CardType.Pressure,
                0,
                Make<ApplyOpinionEffect>(("_amount", 1))
            );
            Set(_owed, "_owed", true);

            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            var host = new GameObject("Owed play test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    // The only card drawn, so the outer card's random discard must take it.
                    playerDeck = new List<CardData> { _owed },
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
        public IEnumerator OuterCardStillSeesItsOwnEnergyPaidAfterAnOwedPlay()
        {
            Assert.AreEqual(new[] { _owed }, _battle.PlayerDeck.Hand.ToArray(), "hand is the Owed card");
            var probe = new EnergyPaidProbe();
            var outer = Card(
                _objects,
                "Discard then read",
                CardType.Rhetoric,
                2,
                Make<DiscardCardsEffect>(("_amount", 1)),
                probe
            );
            _battle.PlayerStats.GainActionPoints(5);
            _battle.PlayerDeck.AddCardToHand(outer);
            int opinionBefore = _battle.CurrentOpinion;

            _battle.RequestPlayCard(outer, _battle.PlayerDeck.Hand.ToList().IndexOf(outer));

            Assert.Greater(_battle.CurrentOpinion, opinionBefore, "the Owed card played");
            Assert.AreEqual(2, probe.Seen, "outer effect after the discard reads its own energy");
            Assert.AreEqual(2, _battle.CardPlay.LastEnergyPaid, "outer play state restored");
            yield return null;
        }
    }
}
