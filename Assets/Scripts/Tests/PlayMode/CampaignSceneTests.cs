using System;
using System.Collections;
using System.IO;
using Crookedile.Data;
using Crookedile.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crookedile.Tests
{
    /// <summary>Tests that load the campaign scene: saves go to a temporary folder, and the scene is unloaded after each.</summary>
    public abstract class CampaignSceneTests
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

        protected static IEnumerator Until(Func<bool> done)
        {
            float end = Time.realtimeSinceStartup + 10f;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;
        }
    }
}
