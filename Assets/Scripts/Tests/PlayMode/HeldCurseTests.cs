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
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>
    /// Scandal curses bite only while held (<see cref="ThisCardInHandCondition"/>), a card's own passive can
    /// exhaust it, and "when you draw this" fires for that card alone (<see cref="TriggeringCardIsThisCondition"/>).
    /// Each curse gains 5 Support when it fires, a number easy to read off the meter.
    /// </summary>
    public class HeldCurseTests
    {
        private readonly List<Object> _objects = new();
        private BattleManager _battle;
        private CardData _heldCurse;
        private CardData _drawCurse;
        private CardData _discardCurse;
        private CardData _filler;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            BattleEffect Gain5() => Make<GainSupportEffect>(("_amount", 5));
            _heldCurse = Card(_objects, "Held Curse", CardType.Scandal, 0);
            Set(
                _heldCurse,
                "_passives",
                new List<BattlePassive>
                {
                    Make<BattlePassive>(
                        ("_trigger", new TurnEndTrigger()),
                        ("_conditions", new List<PassiveConditionBase> { new ThisCardInHandCondition() }),
                        ("_effects", new List<BattleEffect> { Gain5(), new ExhaustThisCardEffect() })
                    ),
                }
            );
            _drawCurse = Card(_objects, "Draw Curse", CardType.Scandal, 0);
            Set(
                _drawCurse,
                "_passives",
                new List<BattlePassive>
                {
                    Make<BattlePassive>(
                        ("_trigger", new CardDrawnTrigger()),
                        ("_conditions", new List<PassiveConditionBase> { new TriggeringCardIsThisCondition() }),
                        ("_effects", new List<BattleEffect> { Gain5() })
                    ),
                }
            );
            _discardCurse = Card(_objects, "Discard Curse", CardType.Scandal, 0);
            Set(
                _discardCurse,
                "_passives",
                new List<BattlePassive>
                {
                    Make<BattlePassive>(
                        ("_trigger", new CardDrawnTrigger()),
                        ("_conditions", new List<PassiveConditionBase> { new TriggeringCardIsThisCondition() }),
                        ("_effects", new List<BattleEffect> { Make<DiscardCardsEffect>(("_amount", 1)) })
                    ),
                }
            );

            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            _filler = Card(_objects, "Filler", CardType.Rhetoric, 1);
            var host = new GameObject("Held curse test");
            _objects.Add(host);
            _battle = host.AddComponent<BattleManager>();
            _battle.ConfigureForSimulation(new AllyData[0]);
            var deck = Enumerable.Repeat(_filler, 15).ToList();
            deck.Add(_heldCurse);
            deck.Add(_drawCurse);
            deck.Add(_drawCurse); // its twin has a passive of its own
            deck.Add(_discardCurse);
            _battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = deck,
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
        public IEnumerator AHeldCurseBitesOnlyFromHandThenExhausts()
        {
            var deck = _battle.PlayerDeck;
            deck.RepositionCard(_heldCurse, DeckManager.CardDestination.BottomOfDrawPile);
            if (deck.IsCardInHand(_heldCurse))
                deck.MoveFromHandToTopOfDrawPile(_heldCurse);
            Assume.That(deck.IsCardInHand(_heldCurse), Is.False);

            int support = _battle.CurrentSupport;
            EventBus.Publish(new TurnEndedEvent { WasPlayerTurn = true });
            Assert.AreEqual(support, _battle.CurrentSupport, "out of hand, the curse does nothing");

            deck.RepositionCard(_heldCurse, DeckManager.CardDestination.Hand);
            Assume.That(deck.IsCardInHand(_heldCurse), Is.True);
            EventBus.Publish(new TurnEndedEvent { WasPlayerTurn = true });
            Assert.AreEqual(support + 5, _battle.CurrentSupport, "held at turn end, it fires");
            Assert.IsFalse(deck.IsCardInHand(_heldCurse), "then it leaves the hand");
            Assert.IsTrue(deck.ExhaustPile.Contains(_heldCurse), "exhausted, not discarded");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ACurseThatDiscardsWhenDrawnNeverDiscardsItself()
        {
            var deck = _battle.PlayerDeck;
            foreach (var card in deck.Hand.ToList())
                deck.DiscardCard(card);
            deck.RepositionCard(_discardCurse, DeckManager.CardDestination.Hand);
            Assume.That(deck.Hand.ToArray(), Is.EqualTo(new[] { _discardCurse }));

            EventBus.Publish(new CardDrawnEvent { Card = _discardCurse, IsPlayer = true });
            Assert.IsTrue(deck.IsCardInHand(_discardCurse), "nothing else to discard");

            deck.AddCardToHand(_filler);
            EventBus.Publish(new CardDrawnEvent { Card = _discardCurse, IsPlayer = true });
            CollectionAssert.AreEqual(new[] { _discardCurse }, deck.Hand, "the other card went");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ADrawCurseFiresOnlyWhenItIsTheCardDrawn()
        {
            int support = _battle.CurrentSupport;
            EventBus.Publish(new CardDrawnEvent { Card = _filler, IsPlayer = true });
            Assert.AreEqual(support, _battle.CurrentSupport, "drawing another card does nothing");

            EventBus.Publish(new CardDrawnEvent { Card = _drawCurse, IsPlayer = true });
            Assert.AreEqual(support + 5, _battle.CurrentSupport, "drawing this card fires it, not its twin");
            yield return null;
        }
    }
}
