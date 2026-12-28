using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    /// Celebrity mechanics (Glamour, Overpromise, Dumbfounded), each checked through the effect
    /// that implements it. Cards are built in code with the numbers each test states, so retuning a
    /// card asset never breaks these; CardSmokeTests covers the assets themselves.
    /// </summary>
    public class CelebrityCardTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        // Shared cards whose identity matters (deck contents, token swaps, Bailout's card).
        private CardData _pressure; // costs 1, Sway 6
        private CardData _soundbite; // free, Sway 2, exhausts
        private CardData _movieQuote; // free, 1 Glamour, exhausts

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _pressure = Card(
                _objects,
                "Pressure",
                CardType.Pressure,
                1,
                Make<ApplyOpinionEffect>(("_amount", 6))
            );
            _soundbite = Card(
                _objects,
                "Soundbite",
                CardType.Rhetoric,
                0,
                Make<ApplyOpinionEffect>(("_amount", 2)),
                new ExhaustThisCardEffect()
            );
            _movieQuote = Card(
                _objects,
                "Movie Quote",
                CardType.Rhetoric,
                0,
                Make<GainGlamourEffect>(("_amount", 1)),
                new ExhaustThisCardEffect()
            );

            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            Set(enemy, "_minHostility", -10);
            var host = new GameObject("Celebrity card test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = Enumerable.Repeat(_pressure, 12).ToList(),
                    startingOpinion = 50,
                    maxTurns = 20,
                }
            );
            yield return WaitForPlayerTurn();
            _battle.Enemies[0].Stats.SetHostility(0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator DedicatedNepoEffectsApplyAndConsumeTheirTurnSetups()
        {
            _battle.Opinion.DecayOpinion(30);
            var context = Resolver.CreateContext(true);
            var card = _pressure;
            int cost = _battle.CardPlay.GetEffectiveCardCost(card);
            Assert.Greater(cost, 0);
            new GrantFreePlaysEffect().Execute(context, 2);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(0, _battle.CardPlay.GetEffectiveCardCost(card));
                _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
            }
            Assert.AreEqual(cost, _battle.CardPlay.GetEffectiveCardCost(card));
            new DiscountNextCardEffect().Execute(context, cost);
            Assert.AreEqual(0, _battle.CardPlay.GetEffectiveCardCost(card));
            _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
            Assert.AreEqual(cost, _battle.CardPlay.GetEffectiveCardCost(card));
            int replays = 0;
            void OnReplay(CardReplayedEvent e) => replays++;
            EventBus.Subscribe<CardReplayedEvent>(OnReplay);
            try
            {
                new ReplayNextCardEffect().Execute(context, 1);
                _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
                Assert.AreEqual(1, replays);
                Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
                _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
                Assert.AreEqual(1, replays);
            }
            finally
            {
                EventBus.Unsubscribe<CardReplayedEvent>(OnReplay);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryEnemyHitThatLowersOpinionTakesOneGlamour()
        {
            int perHit = CelebrityConfig.Current.GlamourLostPerHit;
            var ledger = _battle.Opinion;
            ledger.SpendSupport(ledger.CurrentSupport);
            SetGlamour(5);

            ledger.ApplyOpinionShift(3, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5 - perHit, _battle.Celebrity.CurrentGlamour, "A hit on Opinion.");
            ledger.ApplyOpinionShift(3, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5 - 2 * perHit, _battle.Celebrity.CurrentGlamour, "A second hit the same turn.");
            ledger.ApplyHitPastSupport(1);
            Assert.AreEqual(5 - 3 * perHit, _battle.Celebrity.CurrentGlamour, "A hit that ignores Support.");

            SetGlamour(5);
            ledger.GainSupport(4);
            ledger.ApplyOpinionShift(3, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5, _battle.Celebrity.CurrentGlamour, "Support blocked all of it.");
            ledger.ApplyOpinionShift(3, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5 - perHit, _battle.Celebrity.CurrentGlamour, "Support blocked only part of it.");

            SetGlamour(5);
            ledger.ApplyOpinionShift(3, toPlayer: true, "Self", -1, -1);
            ledger.DecayOpinion(3);
            Assert.AreEqual(5, _battle.Celebrity.CurrentGlamour, "The player's own costs are not hits.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheTickKeepsThePileAndCardsChangeWhatAHitTakes()
        {
            int perHit = CelebrityConfig.Current.GlamourLostPerHit;
            var ledger = _battle.Opinion;
            var context = Resolver.CreateContext(true);
            ledger.SpendSupport(ledger.CurrentSupport);
            SetGlamour(8);

            int before = ledger.CurrentOpinion;
            new TriggerGlamourTickEffect().Execute(context);
            Assert.AreEqual(before + 8, ledger.CurrentOpinion, "The tick raises Opinion by the pile.");
            Assert.AreEqual(8, _battle.Celebrity.CurrentGlamour, "The tick takes nothing.");

            Make<ExtraGlamourPerHitEffect>(("_amount", 1)).Execute(context);
            ledger.ApplyOpinionShift(1, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(8 - perHit - 1, _battle.Celebrity.CurrentGlamour, "Manager: a push takes 1 more.");

            SetGlamour(8);
            new KeepGlamourOnHitEffect().Execute(context);
            ledger.ApplyOpinionShift(1, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(8, _battle.Celebrity.CurrentGlamour, "Household Name: a push takes none.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AirbrushedKeepsThePileOnlyUntilTheNextTurn()
        {
            int perHit = CelebrityConfig.Current.GlamourLostPerHit;
            var ledger = _battle.Opinion;
            ledger.SpendSupport(ledger.CurrentSupport);
            SetGlamour(5);

            new KeepGlamourUntilNextTurnEffect().Execute(Resolver.CreateContext(true));
            ledger.ApplyOpinionShift(1, toPlayer: true, "Enemy", 0, -1);
            ledger.ApplyOpinionShift(1, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5, _battle.Celebrity.CurrentGlamour, "Every push until the next turn is covered.");

            _battle.Celebrity.ResetTurn();
            ledger.ApplyOpinionShift(1, toPlayer: true, "Enemy", 0, -1);
            Assert.AreEqual(5 - perHit, _battle.Celebrity.CurrentGlamour, "The cover ends as the next turn starts.");
            yield return null;
        }

        private void SetGlamour(int amount)
        {
            var statuses = _battle.PlayerStatusEffects;
            statuses.RemoveStacks<GlamourStatus>(_battle.Celebrity.CurrentGlamour);
            new GainGlamourEffect().Execute(Resolver.CreateContext(true), amount);
            Assert.AreEqual(amount, _battle.Celebrity.CurrentGlamour);
        }

        // Costs 1 Glamour, so at 5 it pays 1 and Sways 2 x 4.
        [UnityTest]
        public IEnumerator ACardInHandShowsTheAmountItWillSway()
        {
            var card = Card(
                _objects,
                "Scaled",
                CardType.Pressure,
                0,
                Make<ApplyOpinionEffect>(("_amountSource", EffectContextValue.CurrentGlamour), ("_multiplier", 2f))
            );
            Set(card, "_costs", new List<CardCost> { new(CostType.Glamour, 1) });
            Glamour(5);
            Assert.AreEqual("Sway 8", KeywordGlossary.Strip(_battle.DescribeCardNow(card)));
            StringAssert.Contains("Glamour", card.Description);

            Set(card, "_description", "Sway {=0 {0}× your Glamour}");
            Assert.AreEqual("Sway 8", _battle.DescribeCardNow(card));
            Assert.AreEqual("Sway 2× your Glamour", card.Description);

            _battle.PlayerDeck.AddCardToHand(card);
            int before = _battle.CurrentOpinion;
            _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
            Assert.AreEqual(8, _battle.CurrentOpinion - before);
            yield return null;
        }

        [UnityTest]
        public IEnumerator GlamourThresholdsGateGainsAndCashOutConsumesAll()
        {
            var gainFiveAtSix = IfGlamour(ComparisonType.AtLeast, 6, GainGlamour(5));
            Glamour(5);
            Play(gainFiveAtSix);
            Assert.AreEqual(5, _battle.Celebrity.CurrentGlamour);
            Glamour(1);
            Play(gainFiveAtSix);
            Assert.AreEqual(11, _battle.Celebrity.CurrentGlamour);
            _battle.PlayerStatusEffects.RemoveStacksNotify<GlamourStatus>(int.MaxValue);
            Play(IfGlamour(ComparisonType.AtMost, 2, GainGlamour(2)));
            Assert.AreEqual(2, _battle.Celebrity.CurrentGlamour);
            Glamour(4);
            _battle.GainDenial(4);
            int before = _battle.Opinion.CurrentOpinion;
            Play(Make<ConsumeGlamourForOpinionEffect>(("_swayPerGlamour", 2)));
            Assert.AreEqual(0, _battle.Celebrity.CurrentGlamour);
            Assert.AreEqual(before + 8, _battle.Opinion.CurrentOpinion);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpentThisTurnPaysTheCashOutAndTheRefund()
        {
            Glamour(5);
            Play(Make<ConsumeGlamourForOpinionEffect>(("_swayPerGlamour", 3), ("_maxSpend", 3)));
            Assert.AreEqual(3, _battle.Celebrity.SpentThisTurn);

            int before = _battle.Opinion.CurrentOpinion;
            Play(
                Make<ApplyOpinionEffect>(
                    ("_amountSource", EffectContextValue.GlamourSpentThisTurn),
                    ("_multiplier", 3f),
                    ("_target", TargetType.Opponent)
                )
            );
            Assert.AreEqual(
                before + 9,
                _battle.Opinion.CurrentOpinion,
                "Last Impressions: 3 per Glamour spent"
            );

            Play(
                Make<GainGlamourEffect>(
                    ("_amountSource", EffectContextValue.GlamourSpentThisTurnPer2)
                )
            );
            Assert.AreEqual(
                3,
                _battle.Celebrity.CurrentGlamour,
                "Afterglow: 2 left + 3 spent / 2 rounded down"
            );
            Assert.AreEqual(3, _battle.Celebrity.SpentThisTurn, "gaining is not spending");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovieQuotesReplaceCurrentAndFutureTokens()
        {
            _battle.PlayerDeck.AddCardToHand(_soundbite);
            _battle.PlayerDeck.AddCardToDiscard(_soundbite);
            _battle.PlayerDeck.AddCardToDeck(_soundbite);
            Play(
                Make<SignatureCatchphraseEffect>(
                    ("_soundbite", _soundbite),
                    ("_movieQuote", _movieQuote)
                )
            );
            Assert.IsFalse(_battle.PlayerDeck.AllCards.Contains(_soundbite));
            Assert.AreEqual(3, _battle.PlayerDeck.AllCards.Count(c => c == _movieQuote));
            _battle.PlayerDeck.AddCardToHand(_soundbite);
            Assert.AreEqual(2, _battle.PlayerDeck.Hand.Count(c => c == _movieQuote));
            var result = Play(_movieQuote);
            Assert.AreEqual(1, _battle.Celebrity.CurrentGlamour);
            Assert.IsTrue(result.ShouldExhaust);
            Assert.AreEqual(2, Play(_soundbite).LastDamageDealt);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OverpromiseTriplesTheNextSwayCardOnly()
        {
            var overpromise = new BattleEffect[]
            {
                Make<OverpromiseEffect>(("_swayMultiplier", 3)),
            };
            Play(overpromise);
            Play(GainGlamour(1)); // no Sway: leaves the triple armed
            Assert.AreEqual(6, Play(_soundbite).LastDamageDealt);
            Assert.AreEqual(2, Play(_soundbite).LastDamageDealt);
            Play(overpromise);
            _battle.Celebrity.ResetTurn();
            Assert.AreEqual(2, Play(_soundbite).LastDamageDealt);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisarmingCharmSpendsGlamourWithoutChangingHostility()
        {
            var charm = Make<DisarmingCharmEffect>(("_glamourCost", 2), ("_weakenedStacks", 3));
            Glamour(4);
            _battle.Enemies[0].Stats.SetHostility(5);
            Play(charm);
            Assert.AreEqual(5, _battle.Enemies[0].Stats.CurrentHostility);
            Assert.AreEqual(3, _battle.Enemies[0].StatusEffects.GetStacks<WeakenedStatus>());
            Assert.AreEqual(2, _battle.Celebrity.CurrentGlamour);
            _battle.Enemies[0].Stats.SetHostility(-5);
            Play(charm);
            Assert.AreEqual(2, _battle.Celebrity.CurrentGlamour);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DumbfoundedPaysOffOnceFromAnotherCardsHostilityChange()
        {
            var enemy = _battle.Enemies[0];
            enemy.Stats.SetHostility(-5);
            Play(Dumbfounded(3));
            Assert.AreEqual(3, enemy.StatusEffects.GetStacks<StarstruckStatus>());
            int before = _battle.Opinion.CurrentOpinion;
            enemy.Stats.GainHostility(6);
            // Crossing straight from receptive to hostile also pays the normal 3-Opinion betrayal cost.
            Assert.AreEqual(before + 7, _battle.Opinion.CurrentOpinion);
            Assert.AreEqual(0, enemy.StatusEffects.GetStacks<StarstruckStatus>());
            enemy.Stats.GainHostility(1);
            Assert.AreEqual(before + 7, _battle.Opinion.CurrentOpinion);
            yield return null;
        }

        [UnityTest]
        public IEnumerator DumbfoundedRefreshesOnReapplyAndSkipsHostileTargets()
        {
            var enemy = _battle.Enemies[0];
            enemy.Stats.SetHostility(-10);
            Play(Dumbfounded(3));
            enemy.StatusEffects.RemoveStacksNotify<StarstruckStatus>(1);
            Play(Dumbfounded(3));
            Assert.AreEqual(3, enemy.StatusEffects.GetStacks<StarstruckStatus>());
            enemy.StatusEffects.RemoveStacksNotify<StarstruckStatus>(int.MaxValue);
            enemy.Stats.SetHostility(10);
            Play(Dumbfounded(3));
            Assert.AreEqual(0, enemy.StatusEffects.GetStacks<StarstruckStatus>());
            yield return null;
        }

        [UnityTest]
        public IEnumerator IfHasStatusBranchesOnTheTargetsStacks()
        {
            _battle.Enemies[0].Stats.SetHostility(-5);
            var ifThreeTurns = Make<IfHasStatusEffect>(
                ("_check", StatusHolder.Target),
                ("_status", new StarstruckStatus()),
                ("_minStacks", 3),
                ("_then", new List<BattleEffect> { GainGlamour(5) }),
                ("_else", new List<BattleEffect> { GainGlamour(1) })
            );

            Play(ifThreeTurns);
            Assert.AreEqual(1, _battle.Celebrity.CurrentGlamour, "No Dumbfounded: Else runs.");

            // A status applied earlier on the same card counts.
            Play(Dumbfounded(3), ifThreeTurns);
            Assert.AreEqual(
                6,
                _battle.Celebrity.CurrentGlamour,
                "3 Dumbfounded meets 3+: Then runs."
            );

            _battle.Enemies[0].StatusEffects.RemoveStacksNotify<StarstruckStatus>(1);
            Play(ifThreeTurns);
            Assert.AreEqual(
                7,
                _battle.Celebrity.CurrentGlamour,
                "2 Dumbfounded misses 3+: Else runs."
            );
            yield return null;
        }

        [UnityTest]
        public IEnumerator IfHasStatusBranchesOnYourOwnStacks()
        {
            var ifTwoGlamour = Make<IfHasStatusEffect>(
                ("_check", StatusHolder.You),
                ("_status", new GlamourStatus()),
                ("_minStacks", 2),
                ("_then", new List<BattleEffect> { Make<GainSupportEffect>(("_amount", 5)) })
            );

            int support = _battle.CurrentSupport;
            Glamour(1);
            Play(ifTwoGlamour);
            Assert.AreEqual(support, _battle.CurrentSupport, "1 Glamour misses 2+.");

            // The enemy's statuses don't count for You.
            _battle
                .Enemies[0]
                .StatusEffects.ApplyStatus(new GlamourStatus(), 5, StatusDurationType.Permanent);
            Play(ifTwoGlamour);
            Assert.AreEqual(support, _battle.CurrentSupport, "The target's Glamour is not yours.");

            Glamour(1);
            Play(ifTwoGlamour);
            Assert.AreEqual(support + 5, _battle.CurrentSupport, "2 Glamour meets 2+: Then runs.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EmptyPromiseSoothesNowAndAggravatesNextTurn()
        {
            var enemy = _battle.Enemies[0];
            enemy.Stats.SetHostility(0);
            Play(
                Make<ReduceHostilityEffect>(("_amount", 4)),
                Make<DelayedEffect>(
                    ("_turnsDelay", 1),
                    (
                        "_effects",
                        new List<BattleEffect>
                        {
                            Make<RaiseAllOpponentsHostilityEffect>(("_amount", 2)),
                        }
                    )
                )
            );
            Assert.AreEqual(-4, enemy.Stats.CurrentHostility);
            _battle.RequestEndTurn();
            yield return WaitForPlayerTurn();
            Assert.AreEqual(-2, enemy.Stats.CurrentHostility);
        }

        [UnityTest]
        public IEnumerator DumbfoundedTicksThreeEnemyTurnsThenExpires()
        {
            var enemy = _battle.Enemies[0];
            enemy.Stats.SetHostility(-10);
            Play(Dumbfounded(3));
            for (int turn = 1; turn <= 3; turn++)
            {
                _battle.RequestEndTurn();
                yield return WaitForPlayerTurn();
                Assert.AreEqual(-10 + turn * 2, enemy.Stats.CurrentHostility);
                Assert.AreEqual(3 - turn, enemy.StatusEffects.GetStacks<StarstruckStatus>());
            }
        }

        [UnityTest]
        public IEnumerator PhotoOpRewardsOnlyFirstPressureAndPersecutionBypassesComposure()
        {
            _battle.PlayerStats.GainActionPoints(20);
            var photo = Policy(
                _objects,
                "Glamour on first Pressure",
                1,
                Make<BattlePassive>(
                    (
                        "_trigger",
                        Make<CardPlayedTrigger>(
                            ("_filterByType", true),
                            ("_filterType", CardType.Pressure)
                        )
                    ),
                    ("_oncePerTurn", true),
                    ("_effects", new List<BattleEffect> { GainGlamour(1) })
                )
            );
            _battle.PlayerDeck.AddCardToHand(photo);
            _battle.RequestPlayCard(photo, _battle.PlayerDeck.Hand.ToList().IndexOf(photo));
            _battle.RequestPlayCard(_pressure, _battle.PlayerDeck.Hand.ToList().IndexOf(_pressure));
            Assert.AreEqual(1, _battle.Celebrity.CurrentGlamour);
            _battle.RequestPlayCard(_pressure, _battle.PlayerDeck.Hand.ToList().IndexOf(_pressure));
            Assert.AreEqual(1, _battle.Celebrity.CurrentGlamour);
            Glamour(4);
            _battle.GainSupport(20);
            int before = _battle.Opinion.CurrentOpinion;
            Play(
                Make<LowerOwnOpinionEffect>(("_amount", 5), ("_bypassSupport", true)),
                Make<GainGlamourEffect>(
                    ("_amount", 0),
                    ("_amountSource", EffectContextValue.CurrentGlamour)
                )
            );
            Assert.AreEqual(before - 5, _battle.Opinion.CurrentOpinion);
            Assert.AreEqual(20, _battle.CurrentSupport);
            Assert.AreEqual(10, _battle.Celebrity.CurrentGlamour);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CharmOffensiveSpendsAllEnergyAndScalesThreeEffects()
        {
            var card = Card(
                _objects,
                "Charm Offensive",
                CardType.Pressure,
                -1,
                Make<CharmOffensiveEffect>(("_swayAndComposurePerEnergy", 2))
            );
            _battle.PlayerDeck.AddCardToHand(card);
            _battle.Enemies[0].Stats.SetHostility(5);
            _battle.PlayerStats.SpendActionPoints(_battle.PlayerStats.CurrentActionPoints);
            _battle.PlayerStats.GainActionPoints(3);
            _battle.RequestPlayCard(card, _battle.PlayerDeck.Hand.ToList().IndexOf(card));
            Assert.AreEqual(0, _battle.PlayerStats.CurrentActionPoints);
            Assert.AreEqual(3, _battle.CardPlay.LastEnergyPaid);
            Assert.AreEqual(6, _battle.CurrentSupport);
            // The card's -3 is the only Hostility change: playing a card shifts none by itself.
            Assert.AreEqual(2, _battle.Enemies[0].Stats.CurrentHostility);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SignatureLineBoostAddsSwayAndAnger()
        {
            var line = Card(
                _objects,
                "Boosted line",
                CardType.Pressure,
                0,
                Make<ApplyOpinionEffect>(
                    ("_amount", 1),
                    ("_perXSource", EffectContextValue.SignatureLineSway),
                    ("_target", TargetType.Opponent)
                ),
                Make<RaiseTargetHostilityEffect>(
                    ("_amount", 1),
                    ("_perXSource", EffectContextValue.SignatureLineAggravate),
                    ("_target", TargetType.Opponent)
                )
            );
            int opinion = _battle.Opinion.CurrentOpinion;
            int hostility = _battle.Enemies[0].Stats.CurrentHostility;
            Play(line);
            Assert.AreEqual(opinion, _battle.Opinion.CurrentOpinion, "nothing before the boost");
            Assert.AreEqual(hostility, _battle.Enemies[0].Stats.CurrentHostility);

            Play(Make<SignatureLineBoostEffect>(("_sway", 4), ("_aggravate", 1)));
            Play(line);
            Assert.AreEqual(opinion + 4, _battle.Opinion.CurrentOpinion);
            Assert.AreEqual(hostility + 1, _battle.Enemies[0].Stats.CurrentHostility);
            yield return null;
        }

        private EffectResolver Resolver =>
            (EffectResolver)
                typeof(BattleManager)
                    .GetField("_effectResolver", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(_battle);

        /// <summary>Resolves a card's effects as a player play, without paying or moving it.</summary>
        private EffectExecutionContext Play(CardData card) =>
            Resolver.ResolveCardEffects(card, true).GetAwaiter().GetResult();

        /// <summary>Resolves the given effects as one free player card.</summary>
        private EffectExecutionContext Play(params BattleEffect[] effects) =>
            Play(Card(_objects, "Test card", CardType.Rhetoric, 0, effects));

        private static GainGlamourEffect GainGlamour(int amount) =>
            Make<GainGlamourEffect>(("_amount", amount));

        private static IfContextValueEffect IfGlamour(
            ComparisonType comparison,
            int threshold,
            params BattleEffect[] then
        ) =>
            Make<IfContextValueEffect>(
                ("_value", EffectContextValue.CurrentGlamour),
                ("_comparison", comparison),
                ("_threshold", threshold),
                ("_then", then.ToList())
            );

        private static ApplyStatusBehaviorEffect Dumbfounded(int turns) =>
            Make<ApplyStatusBehaviorEffect>(
                ("_target", TargetType.Opponent),
                (
                    "_behavior",
                    Make<StarstruckStatus>(("_hostilityPerTurn", 2), ("_swayOnHostile", 10))
                ),
                ("_stacks", turns),
                ("_duration", StatusDurationType.DecreasePerTurn)
            );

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
