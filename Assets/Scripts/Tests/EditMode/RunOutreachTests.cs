using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>District Poll Rating, Familiarity and the Favor ledger hold their rules and survive a save.</summary>
    public class RunOutreachTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        private RunState _run;
        private DistrictData _hq;
        private DistrictData _civic;
        private DistrictData _market;
        private CampaignTravelData _network;
        private OutreachConfig _config;

        [SetUp]
        public void SetUp()
        {
            _run = RunState.Create(OriginType.FaithLeader, null);
            _hq = District("Campaign Headquarters");
            _civic = District("Civic Center");
            _market = District("Public Market and Plaza");

            _network = Make<CampaignTravelData>();
            Set(_network, "_travelCostMultiplier", 1f);
            Set(_network, "_headquarters", _hq);
            Set(_network, "_roads", new List<CampaignTravelData.Road> { Road(_hq, _civic), Road(_hq, _market) });

            _config = Make<OutreachConfig>();
            UseConfig(_config);
        }

        [TearDown]
        public void TearDown()
        {
            UseConfig(null);
            foreach (var asset in _created)
                UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
            RunState.Clear();
        }

        private T Make<T>()
            where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private DistrictData District(string name)
        {
            var district = Make<DistrictData>();
            district.name = name;
            return district;
        }

        private static CampaignTravelData.Road Road(DistrictData from, DistrictData to)
        {
            var road = new CampaignTravelData.Road();
            Set(road, "_from", from);
            Set(road, "_to", to);
            Set(road, "_baseMinutes", 10);
            return road;
        }

        // OutreachConfig.Current answers the cached asset first; null lets it load the project's asset again.
        private static void UseConfig(OutreachConfig config) =>
            typeof(OutreachConfig)
                .GetField("_cached", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, config);

        private static void Set(object target, string field, object value)
        {
            var type = target.GetType();
            while (type != null)
            {
                var info = type.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
                if (info != null)
                {
                    info.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
            throw new InvalidOperationException($"Missing field {field}.");
        }

        private void VisitCivicCenter()
        {
            var meeting = Make<EventEncounterData>();
            Set(meeting, "_id", "civic-meeting");
            Set(meeting, "_district", _civic);
            Set(meeting, "_hourCost", 0);
            Set(meeting, "_extraMinutes", 30);
            _run.SetTodaysLocations(_run.Day, new List<EncounterData> { meeting });
            Assume.That(_run.TryVisit(meeting));
        }

        private static RunState Reload(RunState run)
        {
            var bytes = run.ToSaveData().ToBytes();
            return RunState.Restore(RunSaveData.FromBytes(bytes), SaveContent.Load(null), out _, out _);
        }

        [Test]
        public void UntouchedDistrictIsColdAndUnknown()
        {
            var standing = _run.StandingIn(_civic);

            Assert.AreEqual(0, standing.PollRating);
            Assert.AreEqual(Familiarity.Unknown, standing.Familiarity);
        }

        [Test]
        public void PollRatingAddsEarnedAndBoughtAndBoughtStopsAtZero()
        {
            _run.AdjustEarnedPollRating(_civic, 4);
            _run.AdjustBoughtPollRating(_civic, 6);
            _run.AdjustBoughtPollRating(_civic, -10);

            Assert.AreEqual(4, _run.StandingIn(_civic).PollRating);
            Assert.AreEqual(0, _run.StandingIn(_civic).BoughtPollRating);
            Assert.AreEqual(0, _run.StandingIn(_market).PollRating);
        }

        [Test]
        public void FamiliarityRisesByTiersAndStopsAtTrusted()
        {
            _run.RaiseFamiliarity(_civic);
            Assert.AreEqual(Familiarity.Acquainted, _run.StandingIn(_civic).Familiarity);

            _run.RaiseFamiliarity(_civic, 5);
            Assert.AreEqual(Familiarity.Trusted, _run.StandingIn(_civic).Familiarity);
        }

        [Test]
        public void StandingAndFavorsSurviveASave()
        {
            _run.AdjustEarnedPollRating(_civic, 3);
            _run.AdjustBoughtPollRating(_civic, 8);
            _run.RaiseFamiliarity(_civic, 2);
            _run.AdjustEarnedPollRating(_market, 1);
            _run.AddFavor(new Favor("Padrino", _civic.name, FavorWeight.Big));
            _run.AddFavor(new Favor("Ninang", _market.name, FavorWeight.Small));

            var back = Reload(_run);

            var civic = back.StandingIn(_civic);
            Assert.AreEqual(3, civic.EarnedPollRating);
            Assert.AreEqual(8, civic.BoughtPollRating);
            Assert.AreEqual(Familiarity.Established, civic.Familiarity);
            Assert.AreEqual(1, back.StandingIn(_market).PollRating);
            Assert.AreEqual(2, back.Favors.Count);
            Assert.AreEqual("Padrino", back.Favors[0].Patron);
            Assert.AreEqual("Civic Center", back.Favors[0].DistrictName);
            Assert.AreEqual(FavorWeight.Big, back.Favors[0].Weight);
            Assert.AreEqual(FavorWeight.Small, back.Favors[1].Weight);
        }

        [Test]
        public void RemovedFavorLeavesTheLedger()
        {
            var favor = new Favor("Padrino", _civic.name, FavorWeight.Family);
            _run.AddFavor(favor);

            Assert.IsTrue(_run.RemoveFavor(favor));
            Assert.AreEqual(0, _run.Favors.Count);
            Assert.IsFalse(_run.RemoveFavor(favor));
        }

        [Test]
        public void MachineTakesPollRatingBackOnlyWhereThePlayerStayedAway()
        {
            Set(_civic, "_machinePresence", 2);
            Set(_market, "_machinePresence", 2);
            _run.ConfigureTravel(_network);
            _run.AdjustEarnedPollRating(_civic, 5);
            _run.AdjustEarnedPollRating(_market, 5);
            VisitCivicCenter();

            _run.AdvanceDay();

            Assert.AreEqual(5, _run.StandingIn(_civic).PollRating);
            Assert.AreEqual(3, _run.StandingIn(_market).PollRating);
            Assert.IsFalse(_run.VisitedToday(_civic), "A new day starts with no district visited.");
        }

        [Test]
        public void MachineTakesBoughtPollRatingBeforeEarned()
        {
            Set(_market, "_machinePresence", 4);
            _run.ConfigureTravel(_network);
            _run.AdjustEarnedPollRating(_market, 5);
            _run.AdjustBoughtPollRating(_market, 3);

            _run.AdvanceDay();

            Assert.AreEqual(0, _run.StandingIn(_market).BoughtPollRating);
            Assert.AreEqual(4, _run.StandingIn(_market).EarnedPollRating);
        }

        [Test]
        public void BoughtPollRatingDecaysEachNightAndEarnedStays()
        {
            Set(_config, "_boughtPollRatingDecayPerNight", 3);
            _run.AdjustEarnedPollRating(_civic, 2);
            _run.AdjustBoughtPollRating(_civic, 5);

            _run.AdvanceDay();
            Assert.AreEqual(2, _run.StandingIn(_civic).BoughtPollRating);

            _run.AdvanceDay();
            Assert.AreEqual(0, _run.StandingIn(_civic).BoughtPollRating);
            Assert.AreEqual(2, _run.StandingIn(_civic).EarnedPollRating);
        }

        [Test]
        public void UpkeepComesOutOfFundsEachNightAndStopsAtZero()
        {
            _run.AdjustFunds(10 - _run.Funds);
            Set(_config, "_dailyUpkeep", 6);

            _run.AdvanceDay();
            Assert.AreEqual(4, _run.Funds);

            _run.AdvanceDay();
            Assert.AreEqual(0, _run.Funds);
        }

        [Test]
        public void TodaysVisitsSurviveASave()
        {
            _run.ConfigureTravel(_network);
            VisitCivicCenter();

            var back = Reload(_run);

            Assert.IsTrue(back.VisitedToday(_civic));
            Assert.IsFalse(back.VisitedToday(_market));
        }

        private BattleEncounterData Debate(DistrictData district, bool elite = false)
        {
            var debate = Make<BattleEncounterData>();
            Set(debate, "_district", district);
            Set(debate, "_isElite", elite);
            return debate;
        }

        [Test]
        public void ColdDistrictStartsAtTheAuthoredOpinion()
        {
            Assert.AreEqual(50, _run.StartingOpinion(Debate(_civic), 50, 100));
        }

        [Test]
        public void PollRatingRaisesStartingOpinionUpToTheTierCap()
        {
            Set(_config, "_startingOpinionCap", new OutreachConfig.ByTier { Standard = 15, Elite = 8, Boss = 5 });
            var standard = Debate(_civic);
            var elite = Debate(_civic, elite: true);

            _run.AdjustEarnedPollRating(_civic, 6);
            Assert.AreEqual(59, _run.StartingOpinion(standard, 50, 100), "1.5 a point.");

            _run.AdjustBoughtPollRating(_civic, 40);
            Assert.AreEqual(65, _run.StartingOpinion(standard, 50, 100), "Standard cap is 15.");
            Assert.AreEqual(58, _run.StartingOpinion(elite, 50, 100), "Elite cap is 8.");
            Assert.AreEqual(50, _run.StartingOpinion(Debate(_market), 50, 100), "Only the fight's own district counts.");
        }

        [Test]
        public void ALostDebateTurnsADistrictAgainstThePlayerAndFightsThereStartBehind()
        {
            _run.SettleDebate(Debate(_civic), won: false);

            Assert.AreEqual(-3, _run.StandingIn(_civic).PollRating);
            Assert.AreEqual(46, _run.StartingOpinion(Debate(_civic), 50, 100), "4.5 rounds toward 0.");

            for (int i = 0; i < 5; i++)
                _run.SettleDebate(Debate(_civic), won: false);

            Assert.AreEqual(-10, _run.StandingIn(_civic).PollRating, "The lowest a district goes.");
            Assert.AreEqual(-10, _run.PollChangesOn(1, _civic)[0].Amount, "Only what really moved is reported.");
            Assert.AreEqual(35, _run.StartingOpinion(Debate(_civic), 50, 100), "The lowest rating takes the full 15.");
            Assert.AreEqual(35, _run.StartingOpinion(Debate(_civic, elite: true), 50, 100));

            _run.SettleDebate(Debate(_civic), won: true);
            Assert.AreEqual(-7, _run.StandingIn(_civic).PollRating, "A win earns it back.");
        }

        [Test]
        public void StayingAwayNeverTakesADistrictBelowZero()
        {
            Set(_civic, "_machinePresence", 2);
            Set(_market, "_machinePresence", 2);
            _run.ConfigureTravel(_network);
            _run.AdjustEarnedPollRating(_civic, 1);
            _run.SettleDebate(Debate(_market), won: false);

            Assert.AreEqual(1, _run.PollLossTonight(_civic).NotVisited);
            Assert.AreEqual(0, _run.PollLossTonight(_market).NotVisited);
            _run.AdvanceDay();

            Assert.AreEqual(0, _run.StandingIn(_civic).PollRating);
            Assert.AreEqual(-3, _run.StandingIn(_market).PollRating);
        }

        [Test]
        public void StartingOpinionStaysShortOfTheWinLine()
        {
            _run.AdjustEarnedPollRating(_civic, 40);

            Assert.AreEqual(99, _run.StartingOpinion(Debate(_civic), 95, 100));
        }

        [Test]
        public void DebateResultsMoveTheirDistrictsPollRating()
        {
            _run.AdjustBoughtPollRating(_market, 2);
            _run.AdjustEarnedPollRating(_market, 4);

            _run.SettleDebate(Debate(_civic, elite: true), won: true);
            _run.SettleDebate(Debate(_market), won: false);

            Assert.AreEqual(5, _run.StandingIn(_civic).EarnedPollRating, "An elite win adds 5 earned.");
            Assert.AreEqual(0, _run.StandingIn(_market).BoughtPollRating, "A loss takes bought first.");
            Assert.AreEqual(3, _run.StandingIn(_market).EarnedPollRating);
        }

        private static T Block<T>(params (string field, object value)[] fields)
            where T : new()
        {
            var block = new T();
            foreach (var (field, value) in fields)
                Set(block, field, value);
            return block;
        }

        [Test]
        public void OutreachOutcomesActOnTheDistrictThePlayerIsIn()
        {
            _run.ConfigureTravel(_network);
            VisitCivicCenter();
            var trusted = Block<FamiliarityAtLeast>(("_tier", Familiarity.Established));
            Assume.That(trusted.IsMet(_run), Is.False);

            Block<RaiseFamiliarityOutcome>(("_tiers", 2)).Apply(_run);
            Block<GainEarnedPollRatingOutcome>(("_amount", 2)).Apply(_run);
            Block<GainBoughtPollRatingOutcome>(("_amount", 5)).Apply(_run);
            Block<AddFavorOutcome>(("_patron", "Padrino"), ("_weight", FavorWeight.Big)).Apply(_run);

            var civic = _run.StandingIn(_civic);
            Assert.AreEqual(Familiarity.Established, civic.Familiarity);
            Assert.AreEqual(2, civic.EarnedPollRating);
            Assert.AreEqual(5, civic.BoughtPollRating);
            Assert.AreEqual(0, _run.StandingIn(_market).PollRating);
            Assert.AreEqual("Civic Center", _run.Favors[0].DistrictName);
            Assert.IsTrue(trusted.IsMet(_run));
        }

        [Test]
        public void CleanUpNeedsAScandalInTheDeck()
        {
            var scandal = Make<CardData>();
            Set(scandal, "_cardType", CardType.Scandal);
            var hasScandal = Block<HasCardOfType>(("_type", CardType.Scandal));
            Assume.That(hasScandal.IsMet(_run), Is.False);

            _run.AddCardToDeck(scandal);

            Assert.IsTrue(hasScandal.IsMet(_run));
        }

        private EventEncounterData CallIn(string id)
        {
            var callIn = Make<EventEncounterData>();
            Set(callIn, "_id", id);
            return callIn;
        }

        [Test]
        public void MorningCallsInTheWeightiestFavorWithACallIn()
        {
            Set(_config, "_favorCallInChance", 1f);
            var small = CallIn("small-call");
            var big = CallIn("big-call");
            _run.AddFavor(new Favor("Kumpare", _market.name, FavorWeight.Small, small));
            _run.AddFavor(new Favor("Daddy", _market.name, FavorWeight.Family)); // never collects
            _run.AddFavor(new Favor("Padrino", _civic.name, FavorWeight.Big, big));

            _run.AdvanceDay();

            Assert.AreSame(big, _run.NextEncounter);
            Assert.AreEqual("Padrino", _run.CalledFavor.Patron);
        }

        [Test]
        public void NoCallInWhenTheRollFails()
        {
            Set(_config, "_favorCallInChance", 0f);
            _run.AddFavor(new Favor("Padrino", _civic.name, FavorWeight.Big, CallIn("call")));

            _run.AdvanceDay();

            Assert.IsNull(_run.NextEncounter);
            Assert.IsNull(_run.CalledFavor);
        }

        [Test]
        public void PayingClearsTheFavorAndRefusingCostsThePatronsDistrict()
        {
            Set(_config, "_favorCallInChance", 1f);
            _run.AdjustEarnedPollRating(_civic, 10);
            _run.AdjustEarnedPollRating(_market, 10);
            _run.AddFavor(new Favor("Padrino", _civic.name, FavorWeight.Big, CallIn("padrino")));
            _run.AddFavor(new Favor("Kumpare", _market.name, FavorWeight.Small, CallIn("kumpare")));

            _run.AdvanceDay();
            Assume.That(_run.CalledFavor.Patron, Is.EqualTo("Padrino"));
            _run.RefuseCalledFavor();

            Assert.AreEqual(2, _run.StandingIn(_civic).PollRating, "A refused big favor takes 8.");
            Assert.AreEqual(1, _run.Favors.Count);
            Assert.IsNull(_run.CalledFavor);

            _run.ClearNextEncounter();
            _run.AdvanceDay();
            Assume.That(_run.CalledFavor.Patron, Is.EqualTo("Kumpare"));
            _run.PayCalledFavor();

            Assert.AreEqual(10, _run.StandingIn(_market).PollRating);
            Assert.AreEqual(0, _run.Favors.Count);
        }

        [Test]
        public void TheCalledFavorSurvivesASave()
        {
            Set(_config, "_favorCallInChance", 1f);
            _run.AddFavor(new Favor("Padrino", _civic.name, FavorWeight.Big, CallIn("padrino-call")));
            _run.AdvanceDay();

            var back = RunSaveData.FromBytes(_run.ToSaveData().ToBytes());

            Assert.AreEqual(0, back.CalledFavorIndex);
            Assert.AreEqual("padrino-call", back.Favors[0].CallInId);
        }

        // A Day 1 with one of everything: a debate and an event in Civic Center, and a Public Market left alone.
        private void PlayDayOne()
        {
            Set(_civic, "_machinePresence", 2);
            Set(_market, "_machinePresence", 2);
            _run.ConfigureTravel(_network);
            _run.AdjustBoughtPollRating(_market, 5);
            VisitCivicCenter();
            _run.SettleDebate(Debate(_civic), won: true);
            _run.AdjustEarnedPollRating(_civic, 1);
            _run.AdjustEarnedPollRating(_civic, 1);
        }

        [Test]
        public void TheMorningReportSaysWhatMovedYesterdayAndWhy()
        {
            PlayDayOne();
            int won = _config.PollRatingForWin.Standard;

            _run.AdvanceDay();

            CollectionAssert.AreEqual(
                new[] { (PollChangeReason.Debate, won), (PollChangeReason.Event, 2) },
                _run.PollChangesOn(1, _civic)
            );
            CollectionAssert.AreEqual(
                new[]
                {
                    (PollChangeReason.Event, 5),
                    (PollChangeReason.NotVisited, -2),
                    (PollChangeReason.Fade, -2),
                },
                _run.PollChangesOn(1, _market)
            );
            Assert.AreEqual(0, _run.PollChangesOn(2, _civic).Count, "Today starts clean.");
        }

        [Test]
        public void ChangesThatCancelOutAreNotReported()
        {
            _run.AdjustEarnedPollRating(_civic, 3);
            _run.LosePollRating(_civic, 3);

            Assert.AreEqual(0, _run.PollChangesOn(1, _civic).Count);
        }

        [Test]
        public void TonightsForecastIsWhatTheNightTakes()
        {
            PlayDayOne();
            _run.AdjustBoughtPollRating(_market, -2); // 3 bought: the machine takes 2, so only 1 is left to fade
            var (notVisited, fade) = _run.PollLossTonight(_market);
            Assert.AreEqual((0, 0), _run.PollLossTonight(_civic), "Visited, and nothing bought.");
            int before = _run.StandingIn(_market).PollRating;

            _run.AdvanceDay();

            Assert.AreEqual((2, 1), (notVisited, fade));
            Assert.AreEqual(before - notVisited - fade, _run.StandingIn(_market).PollRating);
        }

        [Test]
        public void TheMorningReportIsDueOnceADayFromTheSecond()
        {
            _run.ConfigureTravel(_network);
            Assert.IsFalse(_run.PollReportDue, "Day 1 has no yesterday.");

            _run.AdvanceDay();
            Assert.IsTrue(_run.PollReportDue);

            _run.MarkPollReportRead();
            Assert.IsFalse(_run.PollReportDue);

            _run.AdvanceDay();
            Assert.IsTrue(_run.PollReportDue);
        }

        [Test]
        public void AnAdRaisesBoughtPollRatingFromAnywhereAndTheNextOneThereCostsMoreThatDay()
        {
            _run.ConfigureTravel(_network);
            int first = _run.AdPrice(_civic);
            _run.AdjustFunds(first * 5 - _run.Funds);

            Assert.IsTrue(_run.TryRunAd(_civic));

            Assert.AreEqual(_config.AdPollRating, _run.StandingIn(_civic).BoughtPollRating);
            Assert.AreEqual(first * 4, _run.Funds);
            Assert.AreEqual(first + _config.AdPriceStep, _run.AdPrice(_civic));
            Assert.AreEqual(first, _run.AdPrice(_market));

            _run.AdvanceDay();
            Assert.AreEqual(first, _run.AdPrice(_civic));
        }

        [Test]
        public void AnAdNeedsTheFundsAndADistrictWithVoters()
        {
            _run.ConfigureTravel(_network);
            _run.AdjustFunds(_config.AdPrice - 1 - _run.Funds);
            Assert.IsFalse(_run.TryRunAd(_civic));

            _run.AdjustFunds(1);
            Assert.IsFalse(_run.TryRunAd(_hq));
            Assert.IsFalse(_run.TryRunAd(null));
            Assert.AreEqual(_config.AdPrice, _run.Funds);
            Assert.IsTrue(_run.TryRunAd(_civic));
        }

        [Test]
        public void TheDearerNextAdSurvivesASave()
        {
            _run.ConfigureTravel(_network);
            _run.AdjustFunds(_config.AdPrice);
            Assume.That(_run.TryRunAd(_civic));

            var loaded = Reload(_run);

            Assert.AreEqual(_config.AdPrice + _config.AdPriceStep, loaded.AdPrice(_civic));
        }

        [Test]
        public void CommunityWorkSpendsHoursForEarnedPollRatingWhereThePlayerIs()
        {
            _run.ConfigureTravel(_network);
            Assert.IsFalse(_run.TryCommunityWork(), "Headquarters has no voters");
            VisitCivicCenter();
            int minutes = _run.MinutesRemaining;

            Assert.IsTrue(_run.TryCommunityWork());

            Assert.AreEqual(_config.CommunityWorkPollRating, _run.StandingIn(_civic).EarnedPollRating);
            Assert.AreEqual(minutes - _config.CommunityWorkMinutes, _run.MinutesRemaining);
        }

        [Test]
        public void CommunityWorkNeedsEnoughOfTheDayLeft()
        {
            _run.ConfigureTravel(_network);
            VisitCivicCenter();
            Assume.That(_run.TrySpendMinutes(_run.MinutesRemaining - _config.CommunityWorkMinutes + 1));

            Assert.IsFalse(_run.TryCommunityWork());
            Assert.AreEqual(0, _run.StandingIn(_civic).PollRating);
        }

        // Wins a debate in a district, then sleeps: one day's investment there.
        private void InvestADayIn(DistrictData district)
        {
            Assume.That(_run.CanInvestIn(district));
            _run.SettleDebate(Debate(district), won: true);
            _run.AdvanceDay();
        }

        [Test]
        public void TheDaysFirstCommunityWorkOrWonDebateInvestsInThatDistrictAlone()
        {
            _run.ConfigureTravel(_network);
            VisitCivicCenter();

            Assume.That(_run.TryCommunityWork() && _run.TryCommunityWork());
            _run.SettleDebate(Debate(_civic), won: true);
            _run.SettleDebate(Debate(_market), won: true);
            Assert.AreEqual(Familiarity.Acquainted, _run.StandingIn(_civic).Familiarity);
            Assert.AreEqual(1, _run.StandingIn(_civic).Investments);
            Assert.AreEqual(Familiarity.Unknown, _run.StandingIn(_market).Familiarity, "one community a day");
            Assert.AreEqual(_config.PollRatingForWin.Standard, _run.StandingIn(_market).PollRating, "a win still moves the rating");

            _run.AdvanceDay();
            _run.SettleDebate(Debate(_market), won: true);
            VisitCivicCenter();
            Assume.That(_run.TryCommunityWork());
            Assert.AreEqual(Familiarity.Acquainted, _run.StandingIn(_market).Familiarity);
            Assert.AreEqual(Familiarity.Acquainted, _run.StandingIn(_civic).Familiarity);
        }

        [Test]
        public void ALostDebateLowersTheRatingAndLeavesTheDaysInvestment()
        {
            _run.ConfigureTravel(_network);

            _run.SettleDebate(Debate(_civic), won: false);

            Assert.AreEqual(-_config.PollRatingForLoss.Standard, _run.StandingIn(_civic).PollRating);
            Assert.AreEqual(Familiarity.Unknown, _run.StandingIn(_civic).Familiarity);
            Assert.IsTrue(_run.CanInvestIn(_civic));
        }

        [Test]
        public void DebateWinsCanBeSetNotToInvest()
        {
            _run.ConfigureTravel(_network);
            Set(_config, "_debateWinsInvest", false);

            _run.SettleDebate(Debate(_civic), won: true);

            Assert.AreEqual(0, _run.StandingIn(_civic).Investments);
            Assert.IsTrue(_run.CanInvestIn(_civic));
        }

        [Test]
        public void ADistrictWithNothingLeftToGiveDoesNotTakeTheDay()
        {
            _run.ConfigureTravel(_network);
            for (int day = 0; day < _config.CommunityRewards.Count; day++)
                InvestADayIn(_civic);

            _run.SettleDebate(Debate(_civic), won: true);

            Assert.IsFalse(_run.InvestedToday);
            Assert.IsFalse(_run.CanInvestIn(_civic));
            Assert.IsTrue(_run.CanInvestIn(_market));
            Assert.IsFalse(_run.CanInvestIn(_hq));
        }

        [Test]
        public void EventsRaiseFamiliarityWithoutARewardAndCostNone()
        {
            _run.ConfigureTravel(_network);
            _run.RaiseFamiliarity(_civic, 3);
            Assert.IsFalse(_run.OfferCommunityReward());

            InvestADayIn(_civic);

            Assert.IsTrue(_run.OfferCommunityReward(), "a Trusted district still pays for investing in it");
            Assert.IsTrue(_run.PendingCardChoice.Candidates.TrueForAll(card => card.Rarity == CardRarity.Enhanced));
        }

        [Test]
        public void EachInvestmentPaysTheNextRewardOnePickAtATime()
        {
            _run.ConfigureTravel(_network);
            int cards = _run.Deck.Count,
                allies = _run.Allies.Count;
            Assert.IsFalse(_run.OfferCommunityReward(), "nothing earned yet");
            for (int day = 0; day < 3; day++)
                InvestADayIn(_civic);

            Assert.IsTrue(_run.OfferCommunityReward());
            var first = _run.PendingCardChoice;
            Assert.AreEqual(RunState.CardChoiceKind.Gain, first.Kind);
            Assert.IsTrue(first.Candidates.TrueForAll(card => card.Rarity == CardRarity.Enhanced));
            CollectionAssert.AllItemsAreUnique(first.Candidates);
            StringAssert.Contains(_civic.DisplayName, first.Prompt);
            Assert.IsTrue(_run.OfferCommunityReward());
            Assert.AreSame(first, _run.PendingCardChoice, "an open pick is not replaced");
            _run.ResolveCardChoice(first.Candidates[0]);
            Assert.AreEqual(cards + 1, _run.Deck.Count);

            Assert.IsTrue(_run.OfferCommunityReward());
            Assert.IsTrue(_run.PendingCardChoice.Candidates.TrueForAll(card => card.Rarity == CardRarity.Rare));
            _run.ResolveCardChoice(null);
            Assert.AreEqual(cards + 1, _run.Deck.Count, "a new card can be skipped");

            Assert.IsTrue(_run.OfferCommunityReward());
            Assert.IsNull(_run.PendingCardChoice);
            StringAssert.Contains(_civic.DisplayName, _run.PendingAllyOfferReason);
            _run.ResolveAllyOffer(_run.PendingAllyOffer[0]);
            Assert.AreEqual(allies + 1, _run.Allies.Count);

            Assert.IsFalse(_run.OfferCommunityReward(), "every reward is paid");
        }

        [Test]
        public void CommunityRewardsSurviveASave()
        {
            _run.ConfigureTravel(_network);
            InvestADayIn(_civic);
            InvestADayIn(_civic);
            _run.SettleDebate(Debate(_civic), won: true);
            Assume.That(_run.OfferCommunityReward());
            var offered = _run.PendingCardChoice;

            var back = Reload(_run);
            back.ConfigureTravel(_network);
            Assert.IsTrue(back.InvestedToday);
            CollectionAssert.AreEqual(offered.Candidates, back.PendingCardChoice.Candidates);
            Assert.AreEqual(offered.Prompt, back.PendingCardChoice.Prompt);
            Assert.AreEqual(RunState.CardChoiceKind.Gain, back.PendingCardChoice.Kind);

            back.ResolveCardChoice(null);
            back.OfferCommunityReward();
            back.ResolveCardChoice(null);
            back.OfferCommunityReward();
            var again = Reload(back);
            again.ConfigureTravel(_network);
            CollectionAssert.AreEqual(back.PendingAllyOffer, again.PendingAllyOffer);
            Assert.AreEqual(back.PendingAllyOfferReason, again.PendingAllyOfferReason);

            again.ResolveAllyOffer(again.PendingAllyOffer[0]);
            Assert.IsFalse(again.OfferCommunityReward(), "a paid reward is not paid again");
        }

        [Test]
        public void AnEmptyRewardGivesNothing()
        {
            _run.ConfigureTravel(_network);
            Set(_config, "_communityRewards", new List<RunOutcome> { null });
            InvestADayIn(_civic);

            Assert.IsFalse(_run.OfferCommunityReward());
        }

        [Test]
        public void TheShippedConfigGivesAnEnhancedCardThenARareThenAnAlly()
        {
            var rewards = Resources.Load<OutreachConfig>("OutreachConfig").CommunityRewards;

            Assert.AreEqual(3, rewards.Count);
            Assert.IsInstanceOf<OfferCardsOutcome>(rewards[0]);
            Assert.IsInstanceOf<OfferCardsOutcome>(rewards[1]);
            Assert.IsInstanceOf<OfferAlliesOutcome>(rewards[2]);
        }

        // A stand-in Scandal, and one dirty move of each kind the game ships.
        private CardData UseDirtyMoves()
        {
            var scandal = Make<CardData>();
            Set(scandal, "_cardType", CardType.Scandal);
            Set(
                _config,
                "_dirtyMoves",
                new List<DirtyMove>
                {
                    new DirtyMove("Shake down", 0, new AdjustFundsOutcome(500), new GainCardOutcome(scandal)),
                    new DirtyMove("Trolls", 100, new StartTrollFarmOutcome(2), new GainCardOutcome(scandal)),
                    new DirtyMove(
                        "Votes",
                        200,
                        new GainBoughtPollRatingOutcome(8, PollChangeReason.VoteBuying),
                        new GainCardOutcome(scandal)
                    ),
                }
            );
            Set(_config, "_trollFarmPollRating", 3);
            _run.ConfigureTravel(_network);
            return scandal;
        }

        [Test]
        public void ADirtyMovePaysAtOnceLeavesAScandalAndWorksOnceADay()
        {
            UseDirtyMoves();
            var shakeDown = _config.DirtyMoves[0];
            VisitCivicCenter();
            int funds = _run.Funds,
                cards = _run.Deck.Count;

            Assert.IsTrue(_run.TryPlayDirty(shakeDown));
            Assert.AreEqual(funds + 500, _run.Funds);
            Assert.AreEqual(cards + 1, _run.Deck.Count);
            Assert.AreEqual(1, _run.ScandalCount);

            Assert.IsFalse(_run.TryPlayDirty(shakeDown), "once a day");
            Assert.AreEqual(1, _run.ScandalCount);
            Assert.IsTrue(_run.CanPlayDirty(_config.DirtyMoves[1]), "the other moves are still open");

            _run.AdvanceDay();
            VisitCivicCenter();
            Assert.IsTrue(_run.CanPlayDirty(shakeDown), "a new day");
        }

        [Test]
        public void ADirtyMoveNeedsVotersAndItsPrice()
        {
            UseDirtyMoves();
            var votes = _config.DirtyMoves[2];
            Assert.IsFalse(_run.CanPlayDirty(votes), "nobody to buy at HQ");

            VisitCivicCenter();
            _run.AdjustFunds(votes.Price - 1 - _run.Funds);
            Assert.IsFalse(_run.TryPlayDirty(votes));

            _run.AdjustFunds(1);
            Assert.IsTrue(_run.TryPlayDirty(votes));
            Assert.AreEqual(0, _run.Funds);
            CollectionAssert.AreEqual(new[] { (PollChangeReason.VoteBuying, 8) }, _run.PollChangesOn(_run.Day, _civic));
        }

        [Test]
        public void ATrollFarmRaisesTheRatingEachMorningUntilItRunsOut()
        {
            UseDirtyMoves();
            Set(_config, "_boughtPollRatingDecayPerNight", 1);
            VisitCivicCenter();
            Assume.That(_run.TryPlayDirty(_config.DirtyMoves[1]));
            Assert.AreEqual(0, _run.StandingIn(_civic).PollRating, "nothing until morning");

            _run.AdvanceDay();
            Assert.AreEqual(3, _run.StandingIn(_civic).BoughtPollRating);
            CollectionAssert.AreEqual(new[] { (PollChangeReason.TrollFarm, 3) }, _run.PollChangesOn(1, _civic));
            Assert.AreEqual(0, _run.StandingIn(_market).PollRating, "only where it was started");

            _run.AdvanceDay();
            Assert.AreEqual(5, _run.StandingIn(_civic).BoughtPollRating, "one fades, three arrive");

            _run.AdvanceDay();
            Assert.AreEqual(4, _run.StandingIn(_civic).BoughtPollRating, "it ran out");
        }

        [Test]
        public void DirtyMovesSurviveASave()
        {
            UseDirtyMoves();
            VisitCivicCenter();
            Assume.That(_run.TryPlayDirty(_config.DirtyMoves[1]));

            var back = Reload(_run);
            back.ConfigureTravel(_network);

            Assert.AreEqual(2, back.StandingIn(_civic).TrollFarmMornings);
            Assert.IsTrue(back.PlayedDirtyToday(_config.DirtyMoves[1]));
            Assert.IsFalse(back.PlayedDirtyToday(_config.DirtyMoves[0]));
        }

        [Test]
        public void EveryShippedDirtyMoveLeavesAScandalEnemiesLatchOnto()
        {
            var moves = Resources.Load<OutreachConfig>("OutreachConfig").DirtyMoves;

            Assert.Greater(moves.Count, 0);
            CollectionAssert.AllItemsAreUnique(moves.Select(move => move.Name));
            foreach (var move in moves)
            {
                var scandal = move
                    .Outcomes.Select(o => o is GainTiedScandalOutcome tied ? tied.Scandal : (o as GainCardOutcome)?.Card)
                    .Single(card => card != null);
                Assert.IsTrue(
                    move.Outcomes.Any(o => o is OfferKeyCardsOutcome or OfferKeyAlliesOutcome or FixDebateOutcome),
                    $"{move.Name} pays with something the build is made of"
                );
                Assert.AreEqual(CardType.Scandal, scandal.CardType, move.Name);
                Assert.Greater(scandal.Latch, 0, move.Name);
                Assert.IsNotEmpty(move.Result, move.Name);
            }
        }

        [Test]
        public void AdsAndCommunityWorkAreNamedInTheMorningReport()
        {
            _run.ConfigureTravel(_network);
            _run.AdjustFunds(_config.AdPrice);
            VisitCivicCenter();
            Assume.That(_run.TryRunAd(_civic) && _run.TryCommunityWork());

            CollectionAssert.AreEqual(
                new[]
                {
                    (PollChangeReason.Ads, _config.AdPollRating),
                    (PollChangeReason.CommunityWork, _config.CommunityWorkPollRating),
                },
                _run.PollChangesOn(_run.Day, _civic)
            );
        }

        [Test]
        public void HeadquartersHasNoPollRating()
        {
            _run.ConfigureTravel(_network);

            CollectionAssert.AreEqual(new[] { _civic, _market }, _run.PollDistricts());
        }

        [Test]
        public void TheMorningReportSurvivesASave()
        {
            PlayDayOne();
            _run.AdvanceDay();
            _run.MarkPollReportRead();

            var back = Reload(_run);

            CollectionAssert.AreEqual(_run.PollChangesOn(1, _market), back.PollChangesOn(1, _market));
            Assert.AreEqual(_run.ToSaveData().PollReportReadDay, back.ToSaveData().PollReportReadDay);
        }

        [Test]
        public void AnOlderSaveHasNoMorningReportWaiting()
        {
            byte[] now = SaveEnvelope.Unwrap(new RunSaveData { Day = 4 }.ToBytes(), SaveKind.Run, out _);

            var back = RunSaveData.FromBytes(SaveEnvelope.Wrap(SaveKind.Run, 14, now));

            Assert.AreEqual(4, back.PollReportReadDay, "It recorded no changes, so it has nothing to report.");
        }

        /// <summary>Bytes v9 to v11 append when no outreach is held: three empty counts and no called Favor.</summary>
        private const int OutreachTail = 4 * sizeof(int);

        [Test]
        public void Version8SaveLoadsWithNoOutreach()
        {
            byte[] v10 = SaveEnvelope.Unwrap(new RunSaveData { Funds = 7 }.ToBytes(), SaveKind.Run, out _);
            byte[] v8 = new byte[v10.Length - OutreachTail];
            Array.Copy(v10, v8, v8.Length);

            var back = RunSaveData.FromBytes(SaveEnvelope.Wrap(SaveKind.Run, 8, v8));

            Assert.AreEqual(7_000, back.Funds, "v8 is older than pesos");
            Assert.AreEqual(0, back.Districts.Count);
            Assert.AreEqual(0, back.Favors.Count);
            Assert.AreEqual(0, back.DistrictsVisitedToday.Count);
        }
    }
}
