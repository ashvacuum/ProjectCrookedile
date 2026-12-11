using Crookedile.EditorTools.Playtest;
using NUnit.Framework;

namespace Crookedile.Tests
{
    public class PlaytestReportTests
    {
        [Test]
        public void Wilson_SmallPerfectSampleStaysWide()
        {
            var (lo, hi) = PlaytestReport.Wilson(3, 3);

            Assert.AreEqual(0.44f, lo, 0.01f);
            Assert.AreEqual(1f, hi, 1e-6f);
        }

        [Test]
        public void Wilson_LargeSampleNarrowsAroundTheRate()
        {
            var (lo, hi) = PlaytestReport.Wilson(600, 1000);

            Assert.AreEqual(0.57f, lo, 0.01f);
            Assert.AreEqual(0.63f, hi, 0.01f);
        }

        [Test]
        public void Wilson_NoSamplesIsTotallyUncertain()
        {
            Assert.AreEqual((0f, 1f), PlaytestReport.Wilson(0, 0));
        }

        [Test]
        public void GlamourIsWrittenToTheCsvsAndTheReport()
        {
            var battle = new BattleRecord
            {
                Bot = "Greedy",
                Origin = "Actor",
                Encounter = "Test",
                Win = true,
                GlamourTickOpinion = 3,
            };
            battle.Snapshots.Add(new TurnSnapshot { Turn = 1, MaxOpinion = 100, Glamour = 3 });
            battle.Plays.Add(
                new CardPlaySample
                {
                    Card = "Pity Party",
                    Cost = 1,
                    Turn = 1,
                    OpinionDelta = 6,
                    Glamour = 3,
                    GlamourDelta = -2,
                }
            );
            string folder = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "crookedile-report-test-" + System.Guid.NewGuid().ToString("N")
            );
            try
            {
                string md = System.IO.File.ReadAllText(
                    PlaytestReport.Write(
                        folder,
                        new System.Collections.Generic.List<BattleRecord> { battle },
                        new System.Collections.Generic.List<CampaignRecord>(),
                        null,
                        System.TimeSpan.Zero
                    )
                );
                StringAssert.Contains("## Glamour", md);
                StringAssert.Contains("| Pity Party | 1 |", md);
                StringAssert.EndsWith(
                    ",3,-2",
                    System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, "card_plays.csv"))[1]
                );
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }
    }
}
