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

namespace Crookedile.Tests
{
    /// <summary>
    /// Passives set each other off, so a chain of them has to end by itself. One test builds the known
    /// self-feeding pair in code; the other plays several copies of every card with a passive a class can
    /// own, beside all its allies, and shakes the room. A logged error fails either test.
    /// </summary>
    public class PassiveLoopTests
    {
        private const int EnemyCount = 5;

        /// <summary>Copies of each passive. Some pairs only feed themselves from the second copy.</summary>
        private const int Copies = 3;

        /// <summary>Events one push on the room may publish before it counts as runaway.</summary>
        private const int MaxEventsPerPush = 10000;

        private readonly List<Object> _objects = new();
        private BattleManager _battle;

        /// <summary>A long chain logs thousands of lines from deep in the stack; their traces would take minutes.</summary>
        [SetUp]
        public void SetUp() => Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

        [TearDown]
        public void TearDown()
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.ScriptOnly);
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        /// <summary>
        /// Converting moves Hostility twice (to neutral, then to a Fanatic's maximum receptive), so two passives that
        /// turn each move into Guilt pay for the next conversion.
        /// </summary>
        [UnityTest]
        public IEnumerator AConversionThatRefuelsItselfConvertsEachEnemyOnce()
        {
            yield return StartBattle(OriginType.FaithLeader, System.Array.Empty<AllyData>());
            for (int i = 0; i < 2; i++)
                Play(TestContent.Policy(_objects, "Shame", 0, GuiltWheneverHostilityMoves()));
            Play(TestContent.Policy(_objects, "Gospel", 0, ConvertAllWheneverAStatusLands()));

            foreach (var enemy in _battle.Enemies)
                enemy.StatusEffects.ApplyStatus(
                    StatusRegistry.Get<GuiltStatus>(),
                    FaithLeaderConfig.Current.ConversionThreshold,
                    StatusDurationType.Permanent
                );
            AnnounceGuilt(_battle.Enemies[0], 1);

            Assert.AreEqual(EnemyCount, _battle.ConversionsThisBattle);
            foreach (var enemy in _battle.Enemies)
                Assert.IsTrue(enemy.StatusEffects.HasStatus<FanaticStatus>(), "every enemy follows you");
        }

        [UnityTest]
        public IEnumerator EveryPassiveOfAClassTogetherSettles(
            [Values] OriginType origin,
            [Values] bool upgraded
        )
        {
            string tag = origin.ToString().ToLower();
            var allies = AllyDatabase
                .Shared.GetAll()
                .Where(ally => ally != null && (!ally.Origin.HasValue || ally.Origin == origin))
                .ToList();
            var cards = CardDatabase
                .Shared.GetAll()
                .Where(card => card != null && (card.Tags.Count == 0 || card.HasTag(tag)))
                .Select(card => upgraded && card.CanUpgrade ? card.CreateUpgradedInstance() : card)
                .SelectMany(card => Enumerable.Range(0, Copies).Select(_ => Object.Instantiate(card)))
                .ToList();
            _objects.AddRange(cards);
            // Anything but a Policy has its passives on from the start of a battle whose deck holds it.
            var held = cards.Where(card => !card.IsActivatedPassive && card.GetPassives()?.Count > 0).ToList();
            yield return StartBattle(origin, allies, held);

            foreach (var card in cards)
                if (card.IsActivatedPassive || card.GetNewEffects().Any(effect => effect is GrantTurnPassiveEffect))
                    Play(card);

            int loops = EventBus.LoopsBroken;
            foreach (var enemy in _battle.Enemies.ToList())
            {
                Push("raise Hostility", () => enemy.Stats.GainHostility(3));
                Push("Guilt", () => ApplyGuilt(enemy));
                Push("lower Hostility", () => enemy.Stats.ReduceHostility(20));
                Push("Guilt again", () => ApplyGuilt(enemy));
                Push("turn on you", () => enemy.Stats.SetHostility(enemy.Stats.MaxHostility));
            }
            Assert.AreEqual(loops, EventBus.LoopsBroken, "The event bus broke an event loop.");
        }

        private void ApplyGuilt(EnemyController enemy)
        {
            enemy.StatusEffects.ApplyStatus(StatusRegistry.Get<GuiltStatus>(), 5, StatusDurationType.Permanent);
            AnnounceGuilt(enemy, 5);
        }

        private static void AnnounceGuilt(EnemyController enemy, int stacks) =>
            EventBus.Publish(
                new StatusEffectAppliedEvent
                {
                    Behavior = StatusRegistry.Get<GuiltStatus>(),
                    Stacks = stacks,
                    EnemyIndex = enemy.Stats.OwnerEnemyIndex,
                }
            );

        private static void Push(string name, System.Action push)
        {
            int events = 0;
            void Count() => events++;
            EventBus.AnyEventPublished += Count;
            try
            {
                push();
            }
            finally
            {
                EventBus.AnyEventPublished -= Count;
            }
            Assert.LessOrEqual(events, MaxEventsPerPush, $"Runaway events from one push ({name}).");
        }

        private void Play(CardData card)
        {
            var deck = _battle.PlayerDeck;
            while (deck.IsHandFull)
                deck.ExhaustCard(deck.Hand[0]);
            deck.AddCardToHand(card);
            _battle.PlayerStats.GainActionPoints(_battle.CardPlay.GetEffectiveCardCost(card));
            _battle.RequestPlayCard(card, deck.Hand.ToList().LastIndexOf(card));
            Assert.IsFalse(deck.IsCardInHand(card), $"{card.CardName} was not played.");
        }

        private static BattlePassive GuiltWheneverHostilityMoves() =>
            TestContent.Make<BattlePassive>(
                ("_trigger", new HostilityChangedTrigger()),
                (
                    "_effects",
                    new List<BattleEffect>
                    {
                        TestContent.Make<ApplyStatusBehaviorEffect>(
                            ("_target", TargetType.TriggeringEnemy),
                            ("_behavior", new GuiltStatus())
                        ),
                    }
                )
            );

        private static BattlePassive ConvertAllWheneverAStatusLands() =>
            TestContent.Make<BattlePassive>(
                ("_trigger", new StatusAppliedToEnemyTrigger()),
                (
                    "_effects",
                    new List<BattleEffect>
                    {
                        TestContent.Make<ConvertPacifiedEffect>(
                            ("_target", TargetType.AllOpponents),
                            (
                                "_awards",
                                new List<ConvertPacifiedEffect.AwardEntry>
                                {
                                    new()
                                    {
                                        Behavior = new FanaticStatus(),
                                        Stacks = 2,
                                        Duration = StatusDurationType.DecreasePerTurn,
                                    },
                                }
                            )
                        ),
                    }
                )
            );

        private IEnumerator StartBattle(
            OriginType origin,
            IReadOnlyList<AllyData> allies,
            IEnumerable<CardData> held = null
        )
        {
            var enemies = new List<EnemyData>();
            for (int i = 0; i < EnemyCount; i++)
            {
                var enemy = ScriptableObject.CreateInstance<EnemyData>();
                _objects.Add(enemy);
                TestContent.Set(enemy, "_minHostility", -10);
                enemies.Add(enemy);
            }
            var filler = TestContent.Card(
                _objects,
                "Support 1",
                CardType.Rhetoric,
                1,
                TestContent.Make<GainSupportEffect>(("_amount", 1))
            );
            var host = new GameObject("Passive loop test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(allies);
            _battle.CardChoicePrompt = choice => choice.OnConfirmed?.Invoke(new List<CardData>());
            _battle.StartBattle(
                new BattleSetup
                {
                    playerOrigin = origin,
                    enemies = enemies,
                    playerDeck = Enumerable.Repeat(filler, 12).Concat(held ?? Enumerable.Empty<CardData>()).ToList(),
                    maxOpinion = 1000000, // no push ends the battle
                    maxTurns = 20,
                }
            );
            for (int i = 0; i < 120 && _battle.CurrentState != BattleState.PlayerTurn; i++)
                yield return null;
            Assert.AreEqual(BattleState.PlayerTurn, _battle.CurrentState);
            foreach (var enemy in _battle.Enemies)
                enemy.Stats.SetHostility(0);
            _battle.PlayerStatusEffects.ApplyStatus(StatusRegistry.Get<GlamourStatus>(), 500, StatusDurationType.Permanent);
        }
    }
}
