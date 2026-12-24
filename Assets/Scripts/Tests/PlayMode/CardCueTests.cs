using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>Which cards in hand light up: green when a condition on them is met, red when it is not.</summary>
    public class CardCueTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private BattleStats _first;
        private BattleStats _second;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var filler = Card(_objects, "Filler", CardType.Pressure, 1, Make<ApplyOpinionEffect>(("_amount", 1)));
            var enemies = new List<EnemyData>();
            for (int i = 0; i < 2; i++)
            {
                var enemy = ScriptableObject.CreateInstance<EnemyData>();
                _objects.Add(enemy);
                Set(enemy, "_minHostility", -10);
                enemies.Add(enemy);
            }
            var host = new GameObject("Card cue test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = enemies,
                    playerDeck = Enumerable.Repeat(filler, 12).ToList(),
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            float until = Time.realtimeSinceStartup + 10f;
            while (!_battle.IsPlayerTurn && Time.realtimeSinceStartup < until)
                yield return null;
            Assert.IsTrue(_battle.IsPlayerTurn);
            _first = _battle.Enemies[0].Stats;
            _second = _battle.Enemies[1].Stats;
            _first.SetHostility(0);
            _second.SetHostility(0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [Test]
        public void AnUnconditionalCardNeverLights() =>
            Assert.AreEqual(CardCue.None, Cue(Make<ReduceHostilityEffect>(("_amount", 3))));

        [Test]
        public void ACardLightsWhileAnyEnemyItCouldBePlayedOnMeetsItsCondition()
        {
            var card = Conditional(Guard(HostilityCondition.TargetIsReceptive));
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card));

            _second.SetHostility(-10); // not the focused enemy
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card, _battle.Enemies[0]), "aimed at the other one");
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card, _battle.Enemies[1]));
        }

        [Test]
        public void ACardThatAimsAtNobodyReadsTheWholeRoom()
        {
            var card = Conditional(Guard(HostilityCondition.MoreHostileThanReceptive));
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card));
            _second.SetHostility(_second.MaxHostility);
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
        }

        [Test]
        public void AnUpgradedCardReadsItsUpgradedEffects()
        {
            var card = Conditional(Make<GainGlamourEffect>());
            Set(card, "_upgradedEffects", new List<BattleEffect> { Guard(HostilityCondition.TargetIsNeutral) });
            Assert.AreEqual(CardCue.None, _battle.GetCardCue(card));
            Set(card, "_isUpgraded", true);
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
        }

        [Test]
        public void IfItTurnsReceptiveLightsOnlyWhenTheSootheReachesFarEnough()
        {
            _second.SetHostility(_second.MaxHostility); // out of reach, so only the first enemy decides
            var card = Conditional(
                Make<ReduceHostilityEffect>(("_amount", 3)),
                If(EffectContextValue.TurnedReceptiveByThisCard)
            );

            _first.SetHostility(3 - _first.NeutralZone); // lands on the last Neutral value
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card));

            int close = 2 - _first.NeutralZone;
            _first.SetHostility(close);
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
            Assert.AreEqual(close, _first.CurrentHostility, "Looking ahead moves nothing.");

            _battle.Enemies[0].StatusEffects.ApplyStatus(
                StatusRegistry.Get<WardedStatus>(),
                1,
                StatusDurationType.Permanent
            );
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card), "Warded blocks it.");
            Assert.AreEqual(1, _battle.Enemies[0].StatusEffects.GetStacks(StatusRegistry.Get<WardedStatus>()));

            _first.SetHostility(-10);
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card), "Already Receptive, so it can't turn.");
        }

        [Test]
        public void IfItTurnsHostileLightsOnlyWhenTheAggravateReachesFarEnough()
        {
            _second.SetHostility(-10);
            var card = Conditional(
                Make<RaiseTargetHostilityEffect>(("_amount", 3)),
                If(EffectContextValue.TurnedHostileByThisCard)
            );
            _first.SetHostility(_first.NeutralZone - 3);
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card));
            _first.SetHostility(_first.NeutralZone - 2);
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
        }

        [Test]
        public void OneMetConditionIsEnough()
        {
            var card = Conditional(Guard(HostilityCondition.AnyEnemyReceptive), Guard(HostilityCondition.AnyEnemyHostile));
            Assert.AreEqual(CardCue.Unmet, _battle.GetCardCue(card));
            _second.SetHostility(_second.MaxHostility);
            Assert.AreEqual(CardCue.Met, _battle.GetCardCue(card));
        }

        [Test]
        public void AnUnlessHasNoSpecialEffectToMiss()
        {
            var unless = Make<IfContextValueEffect>(
                ("_value", EffectContextValue.TargetIsHostile),
                ("_else", Bonus())
            );
            Assert.AreEqual(CardCue.None, Cue(unless));
        }

        private CardCue Cue(params BattleEffect[] effects) => _battle.GetCardCue(Conditional(effects));

        private CardData Conditional(params BattleEffect[] effects) =>
            Card(_objects, "Test card", CardType.Rhetoric, 1, effects);

        private static HostilityGuardEffect Guard(HostilityCondition condition) =>
            Make<HostilityGuardEffect>(("_condition", condition), ("_effects", Bonus()));

        private static IfContextValueEffect If(EffectContextValue value) =>
            Make<IfContextValueEffect>(("_value", value), ("_then", Bonus()));

        private static List<BattleEffect> Bonus() => new() { Make<GainGlamourEffect>() };
    }
}
