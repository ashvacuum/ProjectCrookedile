using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.UI.Campaign;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crookedile.Tests
{
    /// <summary>The campaign scene sums up a run that is over instead of starting another.</summary>
    public class RunSummaryTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "crookedile-tests-" + Guid.NewGuid().ToString("N"));
            SaveSystem.UseRoot(_root);
            RunState.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var campaign = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After " + Guid.NewGuid()));
            yield return SceneManager.UnloadSceneAsync(campaign);
            RunState.Clear();
            SaveSystem.UseRoot(null);
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [UnityTest]
        public IEnumerator ARunLostInBattle_IsSummedUpAndNoNewOneStarts()
        {
            var run = SaveSystem.StartNewRun(OriginType.NepoBaby, seed: 7, skipIntro: true);
            run.AdjustFunds(50_000);
            run.RecordBattleVictory();
            SaveSystem.EndRun(RunEnding.LostBattle);

            yield return SceneManager.LoadSceneAsync("campaign");
            yield return Until(() => Summary().IsOnStack);

            Assert.IsTrue(Summary().IsOnStack, "the summary is up");
            Assert.IsNull(RunState.Current, "no new run was started");
            Assert.IsFalse(SaveSystem.HasRunInProgress, "nor saved");
            Assert.AreEqual("Campaign Lost", Text("_title"));
        }

        [UnityTest]
        public IEnumerator SurvivingTheLastDay_IsSummedUpAsAWin()
        {
            var run = SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 7, skipIntro: true);
            while (run.Day <= 7)
                run.AdvanceDay();

            yield return SceneManager.LoadSceneAsync("campaign");
            yield return Until(() => Summary().IsOnStack);

            Assert.IsTrue(Summary().IsOnStack, "the summary is up");
            Assert.AreEqual("Campaign Won", Text("_title"));
            Assert.AreEqual(1, SaveSystem.ActiveProfile.GetCounter(ProfileCounters.RunsWon));
        }

        private static RunSummaryView Summary() =>
            UnityEngine.Object.FindFirstObjectByType<RunSummaryView>(FindObjectsInactive.Include);

        private static string Text(string field) =>
            (
                (TMP_Text)
                    typeof(RunSummaryView)
                        .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                        .GetValue(Summary())
            ).text;

        private static IEnumerator Until(Func<bool> done)
        {
            float end = Time.realtimeSinceStartup + 10f;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
        }
    }
}
