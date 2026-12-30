using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// A Retain mark belongs to the copy in hand. When that copy leaves the hand, the mark goes with it.
    /// </summary>
    public class RetainTests
    {
        private CardData _card;
        private DeckManager _deck;

        [SetUp]
        public void SetUp()
        {
            _card = ScriptableObject.CreateInstance<CardData>();
            _deck = new DeckManager(new List<CardData> { _card, _card });
            _deck.StartBattle(1);
            Assert.IsTrue(_deck.RetainCard(_card, untilEndOfBattle: true));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_card);

        [Test]
        public void RetainedCardStaysInHand()
        {
            _deck.EndTurn();
            Assert.AreEqual(1, _deck.HandCount);
        }

        [Test]
        public void PlayingItDoesNotKeepTheNextCopy()
        {
            Assert.IsTrue(_deck.PlayCardAtIndex(0));
            AssertNextCopyIsDiscarded();
        }

        [Test]
        public void DiscardingItDoesNotKeepTheNextCopy()
        {
            Assert.IsTrue(_deck.DiscardCard(_card));
            AssertNextCopyIsDiscarded();
        }

        [Test]
        public void ExhaustingItDoesNotKeepTheNextCopy()
        {
            Assert.IsTrue(_deck.ExhaustCard(_card));
            AssertNextCopyIsDiscarded();
        }

        private void AssertNextCopyIsDiscarded()
        {
            Assert.AreEqual(1, _deck.DrawCards(1));
            _deck.EndTurn();
            Assert.AreEqual(0, _deck.HandCount);
        }
    }
}
