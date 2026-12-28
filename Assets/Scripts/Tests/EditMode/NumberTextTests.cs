using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.UI.Battle;
using Crookedile.Utilities;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>How amounts read on screen, and that text and saves agree on what a number is.</summary>
    public class NumberTextTests
    {
        [TestCase(0, "0")]
        [TestCase(950, "950")]
        [TestCase(1_000, "1,000")]
        [TestCase(150_000, "150,000")]
        [TestCase(999_999, "999,999")]
        [TestCase(1_000_000, "1M")]
        [TestCase(1_250_000, "1.25M")]
        [TestCase(1_999_999, "1.99M", Description = "cut, not rounded up to 2M")]
        [TestCase(1_250_000_000, "1,250M")]
        [TestCase(-20_000, "-20,000")]
        [TestCase(-1_500_000, "-1.5M")]
        public void Short_UsesCommasThenMillions(int value, string expected) =>
            Assert.AreEqual(expected, NumberText.Short(value));

        [TestCase(150_000, "₱150,000")]
        [TestCase(-20_000, "-₱20,000")]
        public void Pesos_PutsTheSignFirst(int value, string expected) =>
            Assert.AreEqual(expected, NumberText.Pesos(value));

        [TestCase(50, "10 more to win")]
        [TestCase(60, "40 more to landslide", Description = "the win line itself already wins")]
        [TestCase(99, "1 more to landslide")]
        [TestCase(100, "Landslide!")]
        public void MeterGoal_CountsToTheWinLineThenToAFullMeter(int opinion, string expected) =>
            Assert.AreEqual(expected, OpinionMeterUI.GoalText(opinion, 60, 100));

        [Test]
        public void FillNumbers_ReadsAFormattedAmountAsOneNumber()
        {
            Assert.AreEqual(
                "Take 100,000 now, 10 later",
                EffectText.FillNumbers("Take {0} now, {1} later", "Gain 100,000 Funds. Lose 10 max Credibility")
            );
            Assert.AreEqual("1.25M or 1.5", EffectText.FillNumbers("{0} or {1}", "Gain 1.25M Funds, 1.5 times"));
            Assert.AreEqual("3 then 4", EffectText.FillNumbers("{0} then {1}", "Deal 3, 4 times"));
        }

        [Test]
        public void RunSave_BeforePesosIsConverted()
        {
            var old = new RunSaveData { Funds = 150 };
            old.RunCounters[ProfileCounters.FundsSpent] = 80;
            old.RunCounters[ProfileCounters.BattlesWon] = 3;
            old.CountersAtStart[ProfileCounters.FundsSpent] = 200;
            byte[] payload = SaveEnvelope.Unwrap(old.ToBytes(), SaveKind.Run, out _);

            var back = RunSaveData.FromBytes(SaveEnvelope.Wrap(SaveKind.Run, 13, payload));

            Assert.AreEqual(150_000, back.Funds);
            Assert.AreEqual(80_000, back.RunCounters[ProfileCounters.FundsSpent]);
            Assert.AreEqual(3, back.RunCounters[ProfileCounters.BattlesWon]);
            Assert.AreEqual(200_000, back.CountersAtStart[ProfileCounters.FundsSpent]);
            Assert.AreEqual(150, RunSaveData.FromBytes(old.ToBytes()).Funds, "a current save is left alone");
        }

        [Test]
        public void Profile_BeforePesosIsConverted()
        {
            var old = new ProfileData();
            old.Counters[ProfileCounters.FundsSpent] = 340;
            byte[] payload = SaveEnvelope.Unwrap(old.ToBytes(), SaveKind.Profile, out _);

            var back = ProfileData.FromBytes(SaveEnvelope.Wrap(SaveKind.Profile, 2, payload));

            Assert.AreEqual(340_000, back.GetCounter(ProfileCounters.FundsSpent));
            Assert.AreEqual(340, ProfileData.FromBytes(old.ToBytes()).GetCounter(ProfileCounters.FundsSpent));
        }
    }
}
