using System.Collections.Generic;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>Which cards the map shows entering, leaving and upgrading in the deck.</summary>
    public class DeckDiffTests
    {
        private readonly List<Object> _owned = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _owned)
                Object.DestroyImmediate(item);
            _owned.Clear();
        }

        [Test]
        public void TheSameDeckHasNothingToShow()
        {
            var card = Card("Speech");
            Assert.IsTrue(DeckDiff.Between(new[] { card, card }, new[] { card, card }).IsEmpty);
        }

        [Test]
        public void CopiesAreCountedOneByOne()
        {
            var card = Card("Speech");
            var other = Card("Rumour");
            var diff = DeckDiff.Between(new[] { card, other }, new[] { card, card });
            CollectionAssert.AreEqual(new[] { card }, diff.Added);
            CollectionAssert.AreEqual(new[] { other }, diff.Removed);
            Assert.IsEmpty(diff.Upgraded);
        }

        [Test]
        public void AnUpgradeIsNeitherAGainNorALoss()
        {
            var card = Card("Speech");
            var upgraded = Upgraded(card);
            var diff = DeckDiff.Between(new[] { card, card }, new[] { upgraded, card });
            Assert.IsEmpty(diff.Added);
            Assert.IsEmpty(diff.Removed);
            CollectionAssert.AreEqual(new[] { (card, upgraded) }, diff.Upgraded);
        }

        [Test]
        public void AnUpgradedCardFromElsewhereIsAGain()
        {
            var card = Card("Speech");
            var upgraded = Upgraded(card);
            var diff = DeckDiff.Between(new[] { card }, new[] { card, upgraded });
            CollectionAssert.AreEqual(new[] { upgraded }, diff.Added);
            Assert.IsEmpty(diff.Upgraded);
        }

        [Test]
        public void ABrokenStoryIsShownAsTheScandalTurningIntoIt()
        {
            var scandal = Card("Ghost Project");
            var breaking = Card("Breaking Ghost Project");
            var so = new SerializedObject(breaking);
            so.FindProperty("_brokeFrom").objectReferenceValue = scandal;
            so.ApplyModifiedPropertiesWithoutUndo();

            var diff = DeckDiff.Between(new[] { scandal }, new[] { breaking });

            CollectionAssert.AreEqual(new[] { (scandal, breaking) }, diff.Upgraded);
            Assert.IsEmpty(diff.Added);
            Assert.IsEmpty(diff.Removed);
        }

        private CardData Card(string name)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            var so = new SerializedObject(card);
            so.FindProperty("_cardName").stringValue = name;
            so.ApplyModifiedPropertiesWithoutUndo();
            _owned.Add(card);
            return card;
        }

        private CardData Upgraded(CardData card)
        {
            var upgraded = card.CreateUpgradedInstance();
            _owned.Add(upgraded);
            return upgraded;
        }
    }
}
