using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.EditorTools.Playtest;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>The playtest bots spend Funds at shops as a player would, so a run's numbers include what shops add.</summary>
    public class PlaytestShopTests : EncounterPoolTestBase
    {
        private CampaignRecord Play(ICampaignBot bot, params ShopBuyKind[] shopFor)
        {
            var shop = Stop<ShopEncounterData>("shop");
            Set(shop, "_cardStall", new CardStall());
            Set(shop, "_allyCounter", new AllyCounter());
            Set(shop, "_shredder", new Shredder());
            var pool = Pool(Row(shop, oncePerRun: false));
            Set(pool, "_shopChanceByDay", Enumerable.Repeat(1f, 7).ToList());

            var rec = new CampaignRecord();
            var run = CampaignHarness.Run(
                pool,
                CardDatabase.Shared,
                OriginType.NepoBaby,
                bot,
                seed: 3,
                locationsPerDay: 3,
                rec,
                new List<BattleRecord>(),
                shopFor: shopFor
            );
            while (run.MoveNext()) { }
            CollectionAssert.IsEmpty(rec.Errors);
            Assert.Greater(rec.ShopVisits.Count, 0);
            return rec;
        }

        [Test]
        public void Bot_PaysForWhatItBuys()
        {
            foreach (var bot in new ICampaignBot[] { new GreedyCampaignBot(), new RandomCampaignBot() })
            {
                var rec = Play(bot, ShopBuyKind.Card, ShopBuyKind.Ally, ShopBuyKind.Removal);

                Assert.Greater(rec.Bought.Count, 0, bot.Name);
                foreach (var visit in rec.ShopVisits)
                    Assert.AreEqual(
                        visit.fundsIn - visit.fundsOut,
                        rec.Bought.Where(b => b.day == visit.day).Sum(b => b.price),
                        $"{bot.Name}, day {visit.day}"
                    );
            }
        }

        [Test]
        public void Bot_LeavesShortOnlyWhenItRunsOutOfMoney()
        {
            var visits = Play(new GreedyCampaignBot(), ShopBuyKind.Ally).ShopVisits;

            // The starting Funds cover the first hire, not one on every day of the campaign.
            Assert.IsFalse(visits.First().leftShort);
            Assert.IsTrue(visits.Last().leftShort);
        }

        [Test]
        public void Bot_BuysOnlyTheKindsItIsAllowed()
        {
            CollectionAssert.IsEmpty(Play(new GreedyCampaignBot()).Bought);

            var hires = Play(new GreedyCampaignBot(), ShopBuyKind.Ally);
            Assert.IsTrue(hires.Bought.All(b => b.item == "Ally for hire"));
            Assert.IsTrue(hires.AlliesGained.Any(a => a.source == "shop / hired"));
        }

        [Test]
        public void GreedyBot_UpgradesItsBestCardAndRemovesAStarter()
        {
            var bot = new GreedyCampaignBot();
            var rng = new System.Random(1);
            var all = CardDatabase.Shared.GetAll().Where(c => c != null && !c.IsUpgraded).ToList();
            var best = all.Where(c => !c.IsStarterCard && c.CardType != CardType.Scandal)
                .OrderByDescending(BotMath.Value)
                .First();
            var starter = all.First(c => c.IsStarterCard);
            var deck = new List<CardData> { best, starter };

            Assert.AreEqual(starter, bot.ChooseFromDeck(deck, RunState.CardChoiceKind.Remove, rng));
            Assert.AreEqual(best, bot.ChooseFromDeck(deck, RunState.CardChoiceKind.Upgrade, rng));
        }
    }
}
