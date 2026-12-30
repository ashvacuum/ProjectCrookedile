using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>In a battle every copy of a card is its own object, however it got there.</summary>
    public class CardCopyTests
    {
        private CardData _card;
        private CardData _other;
        private DeckManager _deck;

        [SetUp]
        public void SetUp()
        {
            _card = Card("copy-card");
            _other = Card("copy-other");
            _deck = new DeckManager(new List<CardData> { _card, _card, _card });
            _deck.StartBattle(2);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var card in _deck.AllCards.Append(_card).Append(_other).Distinct().ToList())
                Object.DestroyImmediate(card);
        }

        [Test]
        public void CopiesInTheDeckAreSeparate() => AssertSeparate(3);

        [Test]
        public void CopiesMadeInBattleAreSeparate()
        {
            _deck.AddCardsToHand(_other, 2);
            _deck.AddCardsToDeck(_other, 2);
            _deck.AddCardsToDiscard(_other, 2);
            _deck.AddCardToHand(_card);
            AssertSeparate(10);
        }

        [Test]
        public void ReplacedTokensAreSeparate()
        {
            _deck.InstallTokenReplacement(_card, _other);
            _deck.AddCardsToHand(_card, 2);
            AssertSeparate(5);
            Assert.IsTrue(_deck.AllCards.All(card => card.ID == _other.ID), "every one is the new token");
        }

        [Test]
        public void ACostChangeStaysOnItsCopy()
        {
            _deck.Costs.ApplyReduction(_deck.Hand[1], 1);
            Assert.AreEqual(1, _deck.Costs.GetReduction(_deck.Hand[1]));
            Assert.AreEqual(0, _deck.Costs.GetReduction(_deck.Hand[0]));
        }

        private void AssertSeparate(int count)
        {
            Assert.AreEqual(count, _deck.AllCards.Count);
            CollectionAssert.AllItemsAreUnique(_deck.AllCards);
        }

        private static CardData Card(string id)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            using var serialized = new SerializedObject(card);
            serialized.FindProperty("_id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }
    }
}
