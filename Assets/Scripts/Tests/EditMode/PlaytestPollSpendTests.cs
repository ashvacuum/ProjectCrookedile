using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.EditorTools.Playtest;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>The playtest bots raise Poll Ratings as a careful player would, so a run's numbers include it.</summary>
    public class PlaytestPollSpendTests : EncounterPoolTestBase
    {
        private static readonly List<PollSpend> Both = new List<PollSpend> { PollSpend.Ads, PollSpend.CommunityWork };

        private DistrictData _civic;
        private CampaignTravelData _network;

        [SetUp]
        public void MakeTown()
        {
            var hq = Make<DistrictData>("HQ");
            _civic = Make<DistrictData>("Civic Center");
            var road = new CampaignTravelData.Road();
            Set(road, "_from", hq);
            Set(road, "_to", _civic);
            Set(road, "_baseMinutes", 10);
            _network = Make<CampaignTravelData>("Network");
            Set(_network, "_travelCostMultiplier", 1f);
            Set(_network, "_headquarters", hq);
            Set(_network, "_roads", new List<CampaignTravelData.Road> { road });
        }

        // A run standing in the Civic Center, with money to spare.
        private RunState InTheCivicCenter()
        {
            var run = Run(out _, Pool());
            run.ConfigureTravel(_network);
            run.AdjustFunds(1000000);
            var visit = Stop<EventEncounterData>("meeting");
            Set(visit, "_district", _civic);
            run.SetTodaysLocations(run.Day, new List<EncounterData> { visit });
            Assume.That(run.TryVisit(visit));
            return run;
        }

        private static PollSpend? Ask(RunState run, EncounterData next) =>
            new GreedyCampaignBot().ChoosePollSpend(run, next, Both, new System.Random(1));

        [Test]
        public void CarefulBot_BuysAdsForItsNextFightUntilTheyStopHelping()
        {
            var run = InTheCivicCenter();
            var fight = Stop<BattleEncounterData>("fight");
            Set(fight, "_district", _civic);

            Assert.AreEqual(PollSpend.Ads, Ask(run, fight));

            run.AdjustEarnedPollRating(_civic, 100);
            Assert.IsNull(Ask(run, fight));
        }

        [Test]
        public void CarefulBot_KeepsMoneyForShops()
        {
            var run = InTheCivicCenter();
            var fight = Stop<BattleEncounterData>("fight");
            Set(fight, "_district", _civic);
            run.AdjustFunds(run.AdPrice(_civic) - run.Funds);

            Assert.IsNull(Ask(run, fight));
        }

        [Test]
        public void ThriftyBot_StopsAtTheDaysFirstAdInADistrict()
        {
            var run = InTheCivicCenter();
            var fight = Stop<BattleEncounterData>("fight");
            Set(fight, "_district", _civic);
            var bot = new GreedyCampaignBot(new PollPlan { MostPerAd = OutreachConfig.Current.AdPrice });

            Assert.AreEqual(PollSpend.Ads, bot.ChoosePollSpend(run, fight, Both, new System.Random(1)));

            Assume.That(run.TryRunAd(_civic));
            Assert.IsNull(bot.ChoosePollSpend(run, fight, Both, new System.Random(1)));
            Assert.AreEqual(PollSpend.Ads, Ask(run, fight));
        }

        [Test]
        public void CarefulBot_DoesCommunityWorkOnlyWhenTheDayIsOtherwiseDone()
        {
            var run = InTheCivicCenter();

            Assert.AreEqual(PollSpend.CommunityWork, Ask(run, null));
            Assert.IsNull(Ask(run, Stop<EventEncounterData>("event")));
        }

        [Test]
        public void InvestingBot_DoesCommunityWorkFirstUntilItHasInvestedToday()
        {
            var run = InTheCivicCenter();
            var bot = new GreedyCampaignBot(new PollPlan { InvestFirst = true });
            var visit = Stop<EventEncounterData>("event");

            Assert.AreEqual(PollSpend.CommunityWork, bot.ChoosePollSpend(run, visit, Both, new System.Random(1)));

            Assume.That(run.TryCommunityWork());
            Assert.IsNull(bot.ChoosePollSpend(run, visit, Both, new System.Random(1)));
        }

        [Test]
        public void OnlyABotThatPlaysDirtyTakesScandalsAndItStopsAtItsLimit()
        {
            var run = InTheCivicCenter();
            var open = OutreachConfig.Current.DirtyMoves.Where(run.CanPlayDirty).ToList();
            Assume.That(open.Exists(move => move.Price == 0));

            Assert.IsNull(new GreedyCampaignBot().ChooseDirtyMove(run, open, new System.Random(1)));

            var dirty = new GreedyCampaignBot(new PollPlan { PlayDirty = true, MostScandals = 1 });
            var move = dirty.ChooseDirtyMove(run, open, new System.Random(1));
            Assert.AreEqual(0, move.Price, "free money first");

            Assume.That(run.TryPlayDirty(move));
            Assert.IsNull(dirty.ChooseDirtyMove(run, open, new System.Random(1)));
        }

        [Test]
        public void ARunRecordsWhatItSpentAndOnlyTheWaysItIsAllowed()
        {
            var rec = Play();
            Assert.Greater(rec.CommunityWork.Count, 0);
            Assert.IsTrue(rec.CommunityWork.All(work => work.district == "Civic Center"));
            Assert.AreEqual(rec.CommunityWork.Select(work => work.day).Distinct().Take(3).Count(), rec.CommunityRewards);

            CollectionAssert.IsEmpty(Play(PollSpend.Ads).CommunityWork);
        }

        private CampaignRecord Play(params PollSpend[] ways)
        {
            var stop = Stop<ShopEncounterData>("shop");
            Set(stop, "_district", _civic);
            var pool = Pool(Row(stop, oncePerRun: false));
            Set(pool, "_shopChanceByDay", Enumerable.Repeat(1f, 7).ToList());
            Set(pool, "_travel", _network);

            var rec = new CampaignRecord();
            var run = CampaignHarness.Run(
                pool,
                CardDatabase.Shared,
                OriginType.NepoBaby,
                new GreedyCampaignBot(),
                seed: 3,
                locationsPerDay: 3,
                rec,
                new List<BattleRecord>(),
                pollSpends: ways.Length > 0 ? ways : null
            );
            while (run.MoveNext()) { }
            CollectionAssert.IsEmpty(rec.Errors);
            return rec;
        }
    }
}
