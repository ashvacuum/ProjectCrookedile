using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;
using Crookedile.Gameplay.Campaign;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// The gate behind each class's scripted Day 1 (docs/ftue.md §7): per-class run counts, the skip flag,
    /// and the pool rows that take over the day while the gate holds.
    /// </summary>
    public class ScriptedDayOneTests
    {
        private readonly List<ScriptableObject> _made = new List<ScriptableObject>();
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "crookedile-dayone-" + Guid.NewGuid().ToString("N"));
            SaveSystem.UseRoot(_root);
            RunState.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            RunState.Clear();
            SaveSystem.UseRoot(null);
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
            foreach (var made in _made)
                UnityEngine.Object.DestroyImmediate(made);
            _made.Clear();
        }

        [Test]
        public void StartingARun_CountsForItsClassOnly()
        {
            Assert.IsFalse(SaveSystem.IsIntroDue(OriginType.NepoBaby), "only one class teaches the basics");

            SaveSystem.StartNewRun(OriginType.NepoBaby, seed: 1);
            Assert.IsTrue(SaveSystem.IsIntroDue(OriginType.FaithLeader));

            SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1);
            Assert.IsFalse(SaveSystem.IsIntroDue(OriginType.FaithLeader));
            CollectionAssert.Contains(
                ProfileCounters.All(),
                ProfileCounters.RunsStartedAs(OriginType.NepoBaby)
            );
        }

        [Test]
        public void FirstRunRequirement_HoldsForEachClassesFirstRunOnly()
        {
            var firstRun = FirstRunAsThisClass();

            Assert.IsTrue(firstRun.IsMet(SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1)));
            Assert.IsFalse(firstRun.IsMet(SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 2)));
            Assert.IsTrue(firstRun.IsMet(SaveSystem.StartNewRun(OriginType.Actor, seed: 3)));
        }

        [Test]
        public void SkipAndRunCount_SurviveSaveAndQuit()
        {
            SaveSystem.StartNewRun(OriginType.Actor, seed: 1);
            SaveSystem.StartNewRun(OriginType.Actor, seed: 2, skipIntro: true);

            RunState.Clear();
            SaveSystem.UseRoot(_root);
            var run = SaveSystem.ContinueRun(null, out _);

            Assert.IsTrue(run.HasFlag(RunState.INTRO_SKIPPED_FLAG));
            Assert.AreEqual(2, run.CountersAtStart[ProfileCounters.RunsStartedAs(OriginType.Actor)]);
        }

        [Test]
        public void RunSavedBeforeTheScriptedDay_PlaysTheNormalOne()
        {
            var data = SaveSystem.StartNewRun(OriginType.Actor, seed: 1).ToSaveData();
            data.Version = 11;

            var run = RunState.Restore(data, SaveContent.Load(null), out _, out _);

            Assert.IsTrue(run.HasFlag(RunState.INTRO_SKIPPED_FLAG));
        }

        [Test]
        public void ExclusiveRows_TakeOverTheDayWhileTheirGateHolds()
        {
            var normal = Encounter("normal");
            var scripted = Encounter("scripted");
            var pool = Pool(Row(normal), Row(scripted, guaranteed: true, exclusive: true, FirstRunAsThisClass(), NotSkipped()));

            var first = SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1);
            CollectionAssert.AreEqual(new[] { scripted }, pool.DrawForDay(1, 3, 1, null, first));

            var skipped = SaveSystem.StartNewRun(OriginType.Actor, seed: 1, skipIntro: true);
            CollectionAssert.AreEqual(new[] { normal }, pool.DrawForDay(1, 3, 1, null, skipped));

            var second = SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1);
            CollectionAssert.AreEqual(new[] { normal }, pool.DrawForDay(1, 3, 1, null, second));

            CollectionAssert.AreEqual(new[] { normal }, pool.DrawForDay(1, 3, 1), "tooling previews a normal day");
        }

        [TestCase(OriginType.FaithLeader, "Morning Briefing", null)]
        [TestCase(OriginType.NepoBaby, "The Clubhouse Lunch", "The Mall Show")]
        [TestCase(OriginType.Actor, "The Mall Show", "The Clubhouse Lunch")]
        public void TheShippedFirstDay_TeachesTheBasicsOnceAndEachClassItsOwn(OriginType origin, string stop, string other)
        {
            var pool = AssetDatabase.LoadAssetAtPath<EncounterPoolData>("Assets/Data/Game Encounter Pool.asset");
            List<string> FirstDay() =>
                pool.DrawMorning(1, 6, 1, null, SaveSystem.StartNewRun(origin, seed: 1)).ConvertAll(e => e.name);

            var first = FirstDay();
            CollectionAssert.Contains(first, stop);
            CollectionAssert.DoesNotContain(first, other);
            if (origin == OriginDatabase.TeachingClass)
                Assert.IsTrue(first.All(name => name is "Morning Briefing" or "End of Day One"), "nothing else competes");
            else
            {
                CollectionAssert.DoesNotContain(first, "Morning Briefing");
                Assert.Greater(first.Count, 1, "the rest of the day is a normal one");
            }

            CollectionAssert.DoesNotContain(FirstDay(), stop, "a second run plays the normal day");
        }

        [Test]
        public void GuaranteedRow_AppearsOnceItsRequirementComesTrueMidDay()
        {
            var first = Encounter("first");
            var second = Encounter("second");
            var visitedFirst = new HasVisitedEncounter();
            Set(visitedFirst, "_encounter", first);
            var pool = Pool(Row(first, guaranteed: true), Row(second, guaranteed: true, exclusive: false, visitedFirst));
            var run = RunState.Create(OriginType.FaithLeader, null, isCampaignRun: true, seed: 1);
            var campaign = new CampaignController(pool, 3, _ => { }, saves: false);

            campaign.DrawToday();
            CollectionAssert.AreEqual(new[] { first }, run.TodaysLocations);

            run.MarkVisited(first.ID);
            run.RemoveTodaysLocation(first);
            campaign.DrawToday();
            campaign.DrawToday();
            CollectionAssert.AreEqual(new[] { second }, run.TodaysLocations, "offered once");

            run.MarkVisited(second.ID);
            run.RemoveTodaysLocation(second);
            campaign.DrawToday();
            CollectionAssert.IsEmpty(run.TodaysLocations, "a visited stop doesn't come back");
        }

        private static ProfileCounterRequirement FirstRunAsThisClass()
        {
            var requirement = new ProfileCounterRequirement();
            Set(requirement, "_counter", ProfileCounters.RunsStarted);
            Set(requirement, "_forThisClass", true);
            Set(requirement, "_comparison", ComparisonType.AtMost);
            Set(requirement, "_value", 1);
            return requirement;
        }

        private static HasFlag NotSkipped()
        {
            var requirement = new HasFlag();
            Set(requirement, "_flag", RunState.INTRO_SKIPPED_FLAG);
            Set(requirement, "_negate", true);
            return requirement;
        }

        private BattleEncounterData Encounter(string id)
        {
            var encounter = ScriptableObject.CreateInstance<BattleEncounterData>();
            _made.Add(encounter);
            encounter.name = id;
            Set(encounter, "_id", id);
            return encounter;
        }

        private EncounterPoolData Pool(params EncounterPoolEntry[] rows)
        {
            var pool = ScriptableObject.CreateInstance<EncounterPoolData>();
            _made.Add(pool);
            Set(pool, "_entries", rows.ToList());
            return pool;
        }

        private static EncounterPoolEntry Row(
            EncounterData encounter,
            bool guaranteed = false,
            bool exclusive = false,
            params RunRequirement[] requirements
        )
        {
            var row = new EncounterPoolEntry();
            Set(row, "_encounter", encounter);
            Set(row, "_guaranteed", guaranteed);
            Set(row, "_exclusive", exclusive);
            Set(row, "_requirements", requirements.ToList());
            return row;
        }

        private static void Set(object target, string field, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var info = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
                if (info == null)
                    continue;
                info.SetValue(target, value);
                return;
            }
            Assert.Fail($"{target.GetType().Name} has no field {field}.");
        }
    }
}
