using System;
using System.IO;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Data.Unlocks;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>
    /// The Faith Leader is open from the start and teaches the basics; a run as him opens Nepo Baby on Day 3 and
    /// Celebrity on Day 6 (docs/ftue.md). Reads the shipped conditions.
    /// </summary>
    public class ClassUnlockTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "crookedile-classes-" + Guid.NewGuid().ToString("N"));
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
        }

        [Test]
        public void ANewProfileHasOnlyTheClassThatTeachesTheBasics()
        {
            Assert.IsTrue(SaveSystem.IsUnlocked(OriginDatabase.TeachingClass));
            Assert.IsFalse(SaveSystem.IsUnlocked(OriginType.NepoBaby));
            Assert.IsFalse(SaveSystem.IsUnlocked(OriginType.Actor));
            Assert.AreEqual("Reach Day 3 as the Faith Leader", UnlockRules.HowToUnlock(OriginType.NepoBaby));
            Assert.AreEqual("Reach Day 6 as the Faith Leader", UnlockRules.HowToUnlock(OriginType.Actor));
        }

        [Test]
        public void ReachingItsDayOpensAClassThatMorningAndIsToldOnce()
        {
            SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1);
            ReachDay(2);
            Assert.IsFalse(SaveSystem.IsUnlocked(OriginType.NepoBaby));

            ReachDay(3);
            Assert.IsTrue(SaveSystem.IsUnlocked(OriginType.NepoBaby));
            Assert.IsFalse(SaveSystem.IsUnlocked(OriginType.Actor));
            CollectionAssert.AreEqual(new[] { OriginType.NepoBaby }, SaveSystem.NewClasses());
            SaveSystem.MarkUnlocksSeen(new[] { UnlockRules.SeenId(OriginType.NepoBaby) });
            CollectionAssert.IsEmpty(SaveSystem.NewClasses());

            ReachDay(6);
            CollectionAssert.AreEqual(new[] { OriginType.Actor }, SaveSystem.NewClasses());

            SaveSystem.AbandonRun();
            SaveSystem.UseRoot(_root); // read back from disk
            Assert.IsTrue(SaveSystem.IsUnlocked(OriginType.Actor), "the run needn't be won, or finished");
        }

        [Test]
        public void OnlyTheFaithLeadersDaysCount()
        {
            SaveSystem.StartNewRun(OriginType.NepoBaby, seed: 1);
            ReachDay(7);
            Assert.IsFalse(SaveSystem.IsUnlocked(OriginType.Actor));
        }

        [Test]
        public void AClassAlreadyPlayedStaysOpenAndIsNoNews()
        {
            SaveSystem.StartNewRun(OriginType.Actor, seed: 1);
            Assert.IsTrue(SaveSystem.IsUnlocked(OriginType.Actor));

            SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 1);
            ReachDay(6);
            CollectionAssert.AreEqual(new[] { OriginType.NepoBaby }, SaveSystem.NewClasses());
        }

        private static void ReachDay(int day)
        {
            while (RunState.Current.Day < day)
                RunState.Current.AdvanceDay();
            SaveSystem.Checkpoint();
        }
    }
}
