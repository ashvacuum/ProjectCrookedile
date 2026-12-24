using System;
using System.Collections;
using System.IO;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.UI.Title;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Crookedile.Tests
{
    /// <summary>The title screen offers "Skip Intro" only for a class whose scripted Day 1 is still due.</summary>
    public class SkipIntroButtonTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "crookedile-skipintro-" + Guid.NewGuid().ToString("N"));
            SaveSystem.UseRoot(_root);
            RunState.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var title = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After skip intro test"));
            yield return SceneManager.UnloadSceneAsync(title);
            RunState.Clear();
            SaveSystem.UseRoot(null);
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        [UnityTest]
        public IEnumerator ShowsWhileTheClassIsNewAndTurnsTheIntroOff()
        {
            SaveSystem.StartNewRun(OriginType.NepoBaby, seed: 1);
            SaveSystem.AbandonRun();
            yield return SceneManager.LoadSceneAsync("title");
            yield return null;
            var panel = UnityEngine.Object.FindFirstObjectByType<ClassSelectPanel>(FindObjectsInactive.Include);

            panel.Show(OriginType.NepoBaby);
            var skip = panel.GetComponentsInChildren<Button>(true).Single(b => b.name == "Skip Intro");
            Assert.IsFalse(skip.gameObject.activeSelf, "Nepo Baby has had its scripted Day 1");

            panel.Show(OriginType.FaithLeader);
            Assert.IsTrue(skip.gameObject.activeSelf);
            Assert.IsFalse(panel.SkipIntro, "the intro plays unless the player turns it off");

            skip.onClick.Invoke();
            Assert.IsTrue(panel.SkipIntro);
        }
    }
}
