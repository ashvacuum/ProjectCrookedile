using System;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>District Poll Rating, Familiarity and the Favor ledger hold their rules and survive a save.</summary>
    public class RunOutreachTests
    {
        private RunState _run;
        private DistrictData _civic;
        private DistrictData _market;

        [SetUp]
        public void SetUp()
        {
            _run = RunState.Create(OriginType.FaithLeader, null);
            _civic = District("Civic Center");
            _market = District("Public Market and Plaza");
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_civic);
            UnityEngine.Object.DestroyImmediate(_market);
            RunState.Clear();
        }

        private static DistrictData District(string name)
        {
            var district = ScriptableObject.CreateInstance<DistrictData>();
            district.name = name;
            return district;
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
        public void PollRatingAddsEarnedAndBoughtAndNeverGoesNegative()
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

        /// <summary>Bytes v9 appends when no district or Favor is held: two empty counts.</summary>
        private const int V9Tail = sizeof(int) + sizeof(int);

        [Test]
        public void Version8SaveLoadsWithNoOutreach()
        {
            byte[] v9 = SaveEnvelope.Unwrap(new RunSaveData { Funds = 7 }.ToBytes(), SaveKind.Run, out _);
            byte[] v8 = new byte[v9.Length - V9Tail];
            Array.Copy(v9, v8, v8.Length);

            var back = RunSaveData.FromBytes(SaveEnvelope.Wrap(SaveKind.Run, 8, v8));

            Assert.AreEqual(7, back.Funds);
            Assert.AreEqual(0, back.Districts.Count);
            Assert.AreEqual(0, back.Favors.Count);
        }
    }
}
