using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// A Retain mark belongs to the copy in hand, which holds one at most. It goes when that copy leaves the hand, and
    /// stays with it through an upgrade or a token replacement.
    /// </summary>
    public class RetainTests
    {
        private CardData _card;
        private CardData _upgraded;
        private DeckManager _deck;

        [SetUp]
        public void SetUp()
        {
            _card = ScriptableObject.CreateInstance<CardData>();
            _upgraded = ScriptableObject.CreateInstance<CardData>();
            _deck = new DeckManager(new List<CardData> { _card, _card });
            _deck.StartBattle(1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_card);
            Object.DestroyImmediate(_upgraded);
        }

        [Test]
        public void RetainedCardStaysInHand()
        {
            Retain();
            _deck.EndTurn();
            Assert.AreEqual(1, _deck.HandCount);
        }

        [Test]
        public void PlayingItDoesNotKeepTheNextCopy()
        {
            Retain();
            Assert.IsTrue(_deck.PlayCardAtIndex(0));
            AssertNextCopyIsDiscarded();
        }

        [Test]
        public void DiscardingItDoesNotKeepTheNextCopy()
        {
            Retain();
            Assert.IsTrue(_deck.DiscardCard(_card));
            AssertNextCopyIsDiscarded();
        }

        [Test]
        public void ExhaustingItDoesNotKeepTheNextCopy()
        {
            Retain();
            Assert.IsTrue(_deck.ExhaustCard(_card));
            AssertNextCopyIsDiscarded();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UpgradingItKeepsTheUpgradedCardOnly(bool untilEndOfBattle)
        {
            Retain(untilEndOfBattle);
            Assert.IsTrue(_deck.SwapCardInHand(_card, _upgraded));
            Assert.AreEqual(1, _deck.DrawCards(1), "the other copy of the old card");
            _deck.EndTurn();
            CollectionAssert.AreEqual(new[] { _upgraded }, _deck.Hand);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PlayingOneKeptBothWaysDoesNotKeepTheNextCopy(bool battleLongFirst)
        {
            Retain(battleLongFirst);
            _deck.RetainCard(_card, !battleLongFirst);
            Assert.IsTrue(_deck.PlayCardAtIndex(0));
            AssertNextCopyIsDiscarded();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneKeptBothWaysStaysEveryTurn(bool battleLongFirst)
        {
            Retain(battleLongFirst);
            _deck.RetainCard(_card, !battleLongFirst);
            _deck.EndTurn();
            _deck.EndTurn();
            Assert.AreEqual(1, _deck.HandCount);
        }

        [Test]
        public void UpgradingOneOfTwoKeptCopiesKeepsBoth()
        {
            Assert.AreEqual(1, _deck.DrawCards(1));
            Retain(untilEndOfBattle: false);
            Retain(untilEndOfBattle: true);
            Assert.IsTrue(_deck.SwapCardInHand(_card, _upgraded));
            _deck.EndTurn();
            CollectionAssert.AreEquivalent(new[] { _card, _upgraded }, _deck.Hand);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReplacingTheTokenKeepsOnlyTheKeptCopy(bool untilEndOfBattle)
        {
            SetId(_card, "retain-old-token");
            SetId(_upgraded, "retain-new-token");
            Retain(untilEndOfBattle);
            _deck.InstallTokenReplacement(_card, _upgraded);
            Assert.AreEqual(1, _deck.DrawCards(1), "the other copy, replaced in the draw pile");
            _deck.EndTurn();
            CollectionAssert.AreEqual(new[] { _upgraded }, _deck.Hand);
        }

        private static void SetId(CardData card, string id)
        {
            var serialized = new SerializedObject(card);
            serialized.FindProperty("_id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Retain(bool untilEndOfBattle = true) =>
            Assert.IsTrue(_deck.RetainCard(_card, untilEndOfBattle));

        private void AssertNextCopyIsDiscarded()
        {
            Assert.AreEqual(1, _deck.DrawCards(1));
            _deck.EndTurn();
            Assert.AreEqual(0, _deck.HandCount);
        }
    }
}
