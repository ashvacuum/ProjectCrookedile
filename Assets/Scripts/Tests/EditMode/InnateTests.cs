using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>An Innate card goes to the top of the deck, so the opening draw takes it as one of its cards.</summary>
    public class InnateTests
    {
        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _objects)
                Object.DestroyImmediate(o);
            _objects.Clear();
        }

        [Test]
        public void InnateCardIsInTheOpeningHand()
        {
            var filler = NewCard();
            var innate = NewCard();
            Set(innate, "_innate", true);
            var deck = Enumerable.Repeat(filler, 20).Append(innate).ToList();

            for (int attempt = 0; attempt < 10; attempt++) // the deck is shuffled each time
            {
                var decks = new DeckManager(deck);
                decks.StartBattle(5);
                Assert.AreEqual(5, decks.Hand.Count, "Innate takes one of the five, not a sixth");
                Assert.Contains(innate, decks.Hand.ToList());
            }
        }

        [Test]
        public void UpgradedInnateReadsTheUpgradedFlag()
        {
            var card = NewCard();
            Set(card, "_upgradedInnate", true);
            Assert.IsFalse(card.GetInnate(), "base copy");
            Set(card, "_isUpgraded", true);
            Assert.IsTrue(card.GetInnate(), "upgraded copy");
        }

        private CardData NewCard()
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            _objects.Add(card);
            return card;
        }

        private static void Set(object target, string field, object value) =>
            typeof(CardData)
                .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
    }
}
