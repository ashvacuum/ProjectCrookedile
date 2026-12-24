using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.Campaign;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>
    /// What presses the player for time on a campaign day: the morning's fight minimum, and the stops that only
    /// appear later (docs/campaign-encounters.md §5.4).
    /// </summary>
    public class LateStopTests : EncounterPoolTestBase
    {
        private const int Morning = CampaignTravelData.DEFAULT_START_MINUTE;

        [Test]
        public void LateStop_StaysOffTheMapUntilItOpens()
        {
            var allDay = Stop<BattleEncounterData>("all day");
            var late = Stop<BattleEncounterData>("late", opens: Morning + 120, closes: Morning + 240);
            var run = Run(out var campaign, Pool(Row(allDay), Row(late, late: true)));
            var announced = new List<EncounterData>();
            void Hear(LateStopAppearedEvent e) => announced.Add(e.Encounter);
            EventBus.Subscribe<LateStopAppearedEvent>(Hear);
            try
            {
                campaign.DrawToday();
                CollectionAssert.AreEqual(new[] { allDay }, run.TodaysLocations);
                CollectionAssert.AreEqual(new[] { late }, run.LateStops);

                run.TrySpendMinutes(119);
                campaign.DrawToday();
                CollectionAssert.IsEmpty(announced);

                run.TrySpendMinutes(1);
                campaign.DrawToday();
                campaign.DrawToday();
                CollectionAssert.AreEquivalent(new[] { allDay, late }, run.TodaysLocations);
                CollectionAssert.AreEqual(new[] { late }, announced, "announced once");
            }
            finally
            {
                EventBus.Unsubscribe<LateStopAppearedEvent>(Hear);
            }
        }

        [Test]
        public void MissedLateStop_StillShowsSoThePlayerSeesWhatTheHoursCost()
        {
            var late = Stop<BattleEncounterData>("late", opens: Morning + 60, closes: Morning + 120);
            var run = Run(out var campaign, Pool(Row(Stop<BattleEncounterData>("all day")), Row(late, late: true)));
            campaign.DrawToday();

            run.TrySpendMinutes(180);
            campaign.DrawToday();

            CollectionAssert.Contains(run.TodaysLocations, late);
            Assert.IsFalse(run.PlanVisit(late).CanEnter);
        }

        [Test]
        public void WhenNothingElseFits_TheNextLateStopAppearsEarlyAndHoldsTheDayOpen()
        {
            var first = Stop<BattleEncounterData>("first", opens: Morning + 120, closes: Morning + 240);
            var second = Stop<BattleEncounterData>("second", opens: Morning + 180, closes: Morning + 300);
            var pool = Pool(Row(second, late: true, guaranteed: true), Row(first, late: true, guaranteed: true));
            var run = Run(out var campaign, pool);

            campaign.DrawToday();

            CollectionAssert.AreEqual(new[] { first }, run.TodaysLocations, "only the next one");
            Assert.IsFalse(run.DayCanEnd());
            Assert.AreEqual(120, run.PlanVisit(first).WaitMinutes);
        }

        [Test]
        public void UsedUpEventVisits_KeepLateEventsAwayButNotLateFights()
        {
            var lateEvent = Stop<EventEncounterData>("late event", opens: Morning + 60, closes: Morning + 600);
            var lateFight = Stop<BattleEncounterData>("late fight", opens: Morning + 60, closes: Morning + 600);
            var pool = Pool(
                Row(lateEvent, late: true, guaranteed: true),
                Row(lateFight, late: true, guaranteed: true)
            );
            var run = Run(out var campaign, pool, eventsPerDay: 1);
            campaign.DrawToday();
            run.RecordEventVisit(Stop<EventEncounterData>("visited"));

            run.TrySpendMinutes(60);
            campaign.DrawToday();

            CollectionAssert.AreEqual(new[] { lateFight }, run.TodaysLocations);
        }

        [Test]
        public void LateRows_NeverShiftOrFillAMorning()
        {
            var rows = Enumerable.Range(0, 8).Select(i => Row(Stop<EventEncounterData>($"event {i}"))).ToList();
            var before = Pool(rows.ToArray());
            var late = Stop<EventEncounterData>("late", opens: Morning + 60);
            var after = Pool(rows.Append(Row(late, late: true)).ToArray());

            for (int seed = 1; seed <= 20; seed++)
            {
                CollectionAssert.AreEqual(before.DrawMorning(2, 3, seed), after.DrawMorning(2, 3, seed));
                CollectionAssert.AreEqual(new[] { late }, after.DrawLateStops(2, seed));
                Assert.AreNotEqual(late, after.RollEventForDay(2, seed), "not a replacement event either");
            }
        }

        [Test]
        public void LateStops_RollOneToTheDailyCapAndSkipVisitedOnes()
        {
            var stops = Enumerable
                .Range(0, 5)
                .Select(i => Stop<BattleEncounterData>($"late {i}", opens: Morning + 60))
                .ToList();
            var pool = Pool(stops.Select(stop => Row(stop, late: true)).ToArray());

            var counts = Enumerable.Range(1, 40).Select(seed => pool.DrawLateStops(2, seed).Count).Distinct();
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, counts);
            CollectionAssert.AreEqual(pool.DrawLateStops(2, 7), pool.DrawLateStops(2, 7), "same seed, same stops");

            var visited = stops.Take(4).Select(stop => stop.ID).ToList();
            CollectionAssert.AreEqual(new[] { stops[4] }, pool.DrawLateStops(2, 7, visited));
        }

        [Test]
        public void Morning_OffersItsFightMinimumOnTopOfTheSameSlate()
        {
            var events = Enumerable.Range(0, 8).Select(i => Row(Stop<EventEncounterData>($"event {i}"), weight: 50f));
            var fights = Enumerable.Range(0, 5).Select(i => Row(Stop<BattleEncounterData>($"fight {i}")));
            var pool = Pool(events.Concat(fights).ToArray());

            for (int seed = 1; seed <= 20; seed++)
            {
                Set(pool, "_battlesOfferedByDay", new List<int>());
                var slate = pool.DrawMorning(2, 6, seed);
                Set(pool, "_battlesOfferedByDay", new List<int> { 0, 3 });
                var pressed = pool.DrawMorning(2, 6, seed);

                Assert.GreaterOrEqual(pressed.Count(e => e is BattleEncounterData), 3);
                CollectionAssert.AreEqual(slate, pressed.Take(slate.Count), "only added to");
                CollectionAssert.AllItemsAreUnique(pressed);
                Assert.AreEqual(0, pool.BattlesOfferedOn(3), "past the end of the list");
            }
        }

        [Test]
        public void LateStops_AreSavedWithTheDay()
        {
            var late = Stop<BattleEncounterData>("late", opens: Morning + 120);
            var run = Run(out var campaign, Pool(Row(Stop<BattleEncounterData>("all day")), Row(late, late: true)));
            campaign.DrawToday();

            CollectionAssert.AreEqual(new[] { late.ID }, run.ToSaveData().LateStopIds);
        }
    }
}
