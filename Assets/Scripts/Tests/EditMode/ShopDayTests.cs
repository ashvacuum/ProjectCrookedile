using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>
    /// Which days have a shop, who it hires out, and that each visit finds fresh stock (docs/campaign-encounters.md §3.3 and §5.4).
    /// </summary>
    public class ShopDayTests : EncounterPoolTestBase
    {
        [Test]
        public void Morning_AddsAtMostOneShopByTheDaysChance()
        {
            var pool = Pool(
                Row(Stop<EventEncounterData>("event")),
                Row(Stop<ShopEncounterData>("shop a")),
                Row(Stop<ShopEncounterData>("shop b"))
            );
            Set(pool, "_shopChanceByDay", new List<float> { 0f, 1f, 0.65f });
            double DaysWithAShop(int day)
            {
                var counts = Enumerable
                    .Range(1, 400)
                    .Select(seed => pool.DrawMorning(day, 6, seed * 37).Count(e => e is ShopEncounterData))
                    .ToList();
                Assert.LessOrEqual(counts.Max(), 1);
                return counts.Average();
            }

            Assert.AreEqual(0, DaysWithAShop(1));
            Assert.AreEqual(1, DaysWithAShop(2));
            Assert.AreEqual(0.65, DaysWithAShop(3), 0.08);
            Assert.AreEqual(0, DaysWithAShop(4), "past the end of the list");
        }

        [Test]
        public void Shop_NeverTakesAnotherLocationsPlace()
        {
            var rows = Enumerable.Range(0, 8).Select(i => Row(Stop<BattleEncounterData>($"fight {i}"))).ToList();
            var without = Pool(rows.ToArray());
            var shop = Stop<ShopEncounterData>("shop");
            var with = Pool(rows.Append(Row(shop, weight: 50f)).ToArray());
            Set(with, "_shopChanceByDay", new List<float> { 1f });

            for (int seed = 1; seed <= 20; seed++)
                CollectionAssert.AreEqual(
                    without.DrawMorning(1, 3, seed).Append(shop),
                    with.DrawMorning(1, 3, seed)
                );
        }

        [Test]
        public void AllyCounter_OffersGenericAlliesTheRunDoesNotHold()
        {
            var shop = Stop<ShopEncounterData>("shop");
            Set(shop, "_allyCounter", new AllyCounter());
            var run = Run(out var campaign, Pool(Row(shop, oncePerRun: false)));
            run.AdjustFunds(1_000_000);

            for (int visit = 0; visit < 5; visit++)
            {
                Assert.IsTrue(campaign.Enter(shop, chargeHours: false));
                var board = run.ShopAllies.ToList();
                Assert.AreEqual(3, board.Distinct().Count());
                Assert.IsTrue(board.All(ally => !ally.Origin.HasValue), "class allies stay with their class's rewards");
                CollectionAssert.IsEmpty(board.Intersect(run.Allies));

                Assert.IsTrue(campaign.HireAlly(board[0]));
                CollectionAssert.Contains(run.Allies, board[0]);
                CollectionAssert.IsEmpty(run.ShopAllies, "one hire a visit");
                campaign.CloseShop();
            }
        }

        [Test]
        public void ReturningShop_IsRestocked()
        {
            var shop = Stop<ShopEncounterData>("shop");
            var offer = new ShopOffer();
            Set(offer, "_id", "offer");
            Set(shop, "_offers", new List<ShopOffer> { offer });
            Set(shop, "_shredder", new Shredder());
            var run = Run(out var campaign, Pool(Row(shop, oncePerRun: false)));

            Assert.IsTrue(campaign.Enter(shop, chargeHours: false));
            run.SetFlag(shop.SoldFlag(offer));
            run.SetFlag(shop.ShreddedFlag);
            Assert.IsTrue(campaign.OfferSold(offer));
            Assert.IsFalse(campaign.CanShred);

            campaign.CloseShop();
            Assert.IsTrue(campaign.Enter(shop, chargeHours: false));
            Assert.IsFalse(campaign.OfferSold(offer));
            Assert.IsTrue(campaign.CanShred);
        }
    }
}
