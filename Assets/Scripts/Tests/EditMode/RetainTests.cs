using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// Retain keeps the copy it was given to and no other copy of that card. It goes when that copy leaves the hand, and
    /// stays with it through an upgrade or a token replacement.
    /// </summary>
    public class RetainTests
    {
        public enum Leaving
        {
            Played,
            Discarded,
            Exhausted,
            PutBack,
        }

        private CardData _card;
        private CardData _upgraded;
        private DeckManager _deck;

        /// <summary>Two copies of one card, both in hand.</summary>
        [SetUp]
        public void SetUp()
        {
            _card = ScriptableObject.CreateInstance<CardData>();
            _upgraded = ScriptableObject.CreateInstance<CardData>();
            SetId(_card, "retain-card");
            SetId(_upgraded, "retain-upgraded");
            _deck = new DeckManager(new List<CardData> { _card, _card });
            _deck.StartBattle(2);
            Assume.That(_deck.HandCount, Is.EqualTo(2));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var card in _deck.AllCards.Append(_card).Append(_upgraded).Distinct().ToList())
                Object.DestroyImmediate(card);
        }

        [Test]
        public void OnlyTheKeptCopyStaysInHand([Values(0, 1)] int kept, [Values] bool untilEndOfBattle)
        {
            CardData keptCopy = _deck.Hand[kept];
            Assert.IsTrue(_deck.RetainCard(keptCopy, untilEndOfBattle));
            _deck.EndTurn();
            AssertHandIs(keptCopy);
        }

        [Test]
        public void TheKeptCopyStaysWhenTheOtherLeaves([Values(0, 1)] int kept, [Values] Leaving way)
        {
            CardData keptCopy = _deck.Hand[kept];
            Assert.IsTrue(_deck.RetainCard(keptCopy));
            Leave(1 - kept, way);
            _deck.EndTurn();
            AssertHandIs(keptCopy);
        }

        [Test]
        public void TheOtherCopyIsDiscardedWhenTheKeptOneLeaves(
            [Values(0, 1)] int kept,
            [Values] Leaving way,
            [Values] bool untilEndOfBattle
        )
        {
            Assert.IsTrue(_deck.RetainCard(_deck.Hand[kept], untilEndOfBattle));
            Leave(kept, way);
            _deck.EndTurn();
            AssertHandIs();
        }

        [Test]
        public void ACopyThatComesBackIsNoLongerKept([Values] bool untilEndOfBattle)
        {
            CardData copy = _deck.Hand[0];
            Assert.IsTrue(_deck.RetainCard(copy, untilEndOfBattle));
            Assert.IsTrue(_deck.DiscardCard(copy));
            Assert.IsTrue(_deck.MoveFromDiscardToHand(copy));
            _deck.EndTurn();
            AssertHandIs();
        }

        [Test]
        public void OneKeptBothWaysStaysEveryTurn([Values] bool battleLongFirst)
        {
            CardData kept = KeepBothWays(battleLongFirst);
            _deck.EndTurn();
            _deck.EndTurn();
            AssertHandIs(kept);
        }

        [Test]
        public void OneKeptBothWaysLeavesNothingBehind([Values] bool battleLongFirst)
        {
            CardData kept = KeepBothWays(battleLongFirst);
            Assert.IsTrue(_deck.DiscardCard(kept));
            Assert.IsTrue(_deck.MoveFromDiscardToHand(kept));
            _deck.EndTurn();
            AssertHandIs();
        }

        [Test]
        public void UpgradingTheKeptCopyKeepsTheUpgradedCardOnly([Values(0, 1)] int kept, [Values] bool untilEndOfBattle)
        {
            Assert.IsTrue(_deck.RetainCard(_deck.Hand[kept], untilEndOfBattle));
            Assert.IsTrue(_deck.SwapCardInHand(_deck.Hand[kept], _upgraded));
            Assert.AreSame(_upgraded, _deck.Hand[kept], "the upgrade takes that copy's place");
            _deck.EndTurn();
            AssertHandIs(_upgraded);
        }

        [Test]
        public void UpgradingTheOtherCopyKeepsTheKeptOneOnly([Values(0, 1)] int kept)
        {
            CardData keptCopy = _deck.Hand[kept];
            Assert.IsTrue(_deck.RetainCard(keptCopy));
            Assert.IsTrue(_deck.SwapCardInHand(_deck.Hand[1 - kept], _upgraded));
            _deck.EndTurn();
            AssertHandIs(keptCopy);
        }

        [Test]
        public void ReplacingTheTokenKeepsOnlyTheKeptCopy([Values(0, 1)] int kept, [Values] bool untilEndOfBattle)
        {
            Assert.IsTrue(_deck.RetainCard(_deck.Hand[kept], untilEndOfBattle));
            _deck.InstallTokenReplacement(_card, _upgraded);
            CardData keptToken = _deck.Hand[kept];
            Assert.AreEqual(_upgraded.ID, keptToken.ID);
            _deck.EndTurn();
            AssertHandIs(keptToken);
        }

        private CardData KeepBothWays(bool battleLongFirst)
        {
            CardData kept = _deck.Hand[1];
            Assert.IsTrue(_deck.RetainCard(kept, battleLongFirst));
            _deck.RetainCard(kept, !battleLongFirst);
            return kept;
        }

        private void Leave(int index, Leaving way)
        {
            CardData card = _deck.Hand[index];
            Assert.IsTrue(
                way switch
                {
                    Leaving.Played => _deck.PlayCardAtIndex(index),
                    Leaving.Discarded => _deck.DiscardCard(card),
                    Leaving.Exhausted => _deck.ExhaustCard(card),
                    _ => _deck.MoveFromHandToTopOfDrawPile(card),
                }
            );
        }

        // By reference: copies of a card look the same in every other way.
        private void AssertHandIs(params CardData[] expected)
        {
            Assert.AreEqual(expected.Length, _deck.HandCount, "cards left in hand");
            for (int i = 0; i < expected.Length; i++)
                Assert.AreSame(expected[i], _deck.Hand[i]);
        }

        private static void SetId(CardData card, string id)
        {
            using var serialized = new SerializedObject(card);
            serialized.FindProperty("_id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
