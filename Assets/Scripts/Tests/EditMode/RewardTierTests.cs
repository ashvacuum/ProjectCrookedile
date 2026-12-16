using Crookedile.Data;
using Crookedile.Data.Cards;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>
    /// Which reward tier a win earns, and that a maxed-meter win guarantees a Rare even from a pool
    /// that never rolls one.
    /// </summary>
    public class RewardTierTests
    {
        [Test]
        public void GuaranteeRareAddsOneWhenTheDrawHasNone()
        {
            var cards = CardDatabase.Shared; // real database from Resources
            Assume.That(cards?.DefeatRewards, Is.Not.Null);
            Assume.That(cards.DefeatRewards.RareWeight, Is.EqualTo(0f));

            var offer = cards.GenerateRewardOffer(
                OriginType.NepoBaby,
                rng: new System.Random(7),
                config: cards.DefeatRewards,
                guaranteeRare: true
            );

            Assert.IsTrue(offer.Exists(c => c.Rarity == CardRarity.Rare));
        }

        [Test]
        public void RandomCardGainsNeverRollJunkAndScandalsOnlyWhenAsked()
        {
            var cards = CardDatabase.Shared;
            Assume.That(cards, Is.Not.Null);

            foreach (var rarity in new CardRarity?[] { null, CardRarity.Basic, CardRarity.Enhanced, CardRarity.Rare })
                Assert.IsFalse(
                    cards.GetAcquirable(rarity: rarity).Exists(c => c.IsJunk),
                    $"an open draw ({rarity?.ToString() ?? "any rarity"}) offered a Heckle or Scandal"
                );
            foreach (OriginType origin in System.Enum.GetValues(typeof(OriginType)))
                for (int seed = 0; seed < 50; seed++)
                    Assert.IsFalse(cards.GetRandomForOrigin(origin, rarity: CardRarity.Basic, rng: new System.Random(seed))?.IsJunk ?? false);

            Assert.IsEmpty(cards.GetAcquirable(CardType.Heckle), "Heckles exist only inside a battle");
            Assume.That(cards.GetByType(CardType.Scandal), Is.Not.Empty);
            Assert.IsNotEmpty(cards.GetAcquirable(CardType.Scandal), "asking for a Scandal by type still finds one");
        }

        [Test]
        public void ExtraChoicesAllyWidensTheOffer()
        {
            var cards = CardDatabase.Shared;
            Assume.That(cards?.Rewards, Is.Not.Null);
            var ally = UnityEngine.ScriptableObject.CreateInstance<AllyData>();
            try
            {
                var passive = new Crookedile.Data.Campaign.ExtraCardRewardChoicesPassive();
                SetField(passive, "_extraChoices", 1);
                SetField(
                    ally,
                    "_overworldPassives",
                    new System.Collections.Generic.List<Crookedile.Data.Campaign.OverworldPassive> { passive }
                );
                int extra = Crookedile.Data.Campaign.ExtraCardRewardChoicesPassive.Total(new[] { ally });

                var offer = cards.GenerateRewardOffer(
                    OriginType.FaithLeader,
                    rng: new System.Random(7),
                    extraChoices: extra
                );

                Assert.AreEqual(1, extra);
                Assert.AreEqual(cards.Rewards.DefaultOfferCount + 1, offer.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ally);
            }
        }

        [Test]
        public void ConversionsRaiseRareOddsAndHostilesLowerThem()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<RewardConfig>();
            try
            {
                SetField(config, "_rareWeightPerConvert", 3f);
                SetField(config, "_rareWeightPerHostileLeft", 2f);
                SetField(config, "_bonusChoiceAtConverts", 2);

                Assert.AreEqual(6f, config.RareBonusForCrowd(converted: 2, hostilesRemaining: 0));
                Assert.AreEqual(-4f, config.RareBonusForCrowd(converted: 0, hostilesRemaining: 2));
                Assert.AreEqual(0, config.BonusChoicesForCrowd(1));
                Assert.AreEqual(1, config.BonusChoicesForCrowd(2));

                // A tier that never rolls a Rare does once the crowd bonus is big enough...
                var cards = CardDatabase.Shared;
                Assume.That(cards?.DefeatRewards, Is.Not.Null);
                Assume.That(cards.DefeatRewards.RareWeight, Is.EqualTo(0f));
                var rich = cards.GenerateRewardOffer(OriginType.NepoBaby, rng: new System.Random(3), config: cards.DefeatRewards, rareBonus: 10000f);
                Assert.IsTrue(rich.TrueForAll(c => c.Rarity == CardRarity.Rare));
                // ...and a negative bonus floors at 0 instead of breaking the draw.
                var poor = cards.GenerateRewardOffer(OriginType.NepoBaby, rng: new System.Random(3), config: cards.DefeatRewards, rareBonus: -50f);
                Assert.IsNotEmpty(poor);
                Assert.IsFalse(poor.Exists(c => c.Rarity == CardRarity.Rare));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void SetField(object target, string field, object value) =>
            target
                .GetType()
                .GetField(
                    field,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                )
                .SetValue(target, value);

        [Test]
        public void EncounterOverrideIsTheBaseTierButAStrongWinStillBeatsIt()
        {
            var cards = CardDatabase.Shared;
            Assume.That(cards, Is.Not.Null);
            var encounterTier = UnityEngine.ScriptableObject.CreateInstance<RewardConfig>();
            try
            {
                Assert.AreSame(cards.Rewards, cards.RewardsForWin(10, 100));
                Assert.AreSame(encounterTier, cards.RewardsForWin(10, 100, encounterOverride: encounterTier));

                var strong = cards.RewardsForWin(100, 100);
                Assume.That(strong, Is.Not.SameAs(cards.Rewards), "no strong-win tier assigned");
                Assert.AreSame(strong, cards.RewardsForWin(100, 100, encounterOverride: encounterTier));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(encounterTier);
            }
        }
    }
}
