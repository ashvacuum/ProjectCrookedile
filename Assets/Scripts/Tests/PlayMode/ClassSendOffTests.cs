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
    /// <summary>Starting as a class plays its Win pose coming at the screen, and the run begins only once it arrives.</summary>
    public class ClassSendOffTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "crookedile-sendoff-" + Guid.NewGuid().ToString("N"));
            SaveSystem.UseRoot(_root);
            SaveSystem.SetUnlockAll(true); // a locked class has no send-off
            RunState.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var title = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After send-off test"));
            yield return SceneManager.UnloadSceneAsync(title);
            RunState.Clear();
            SaveSystem.UseRoot(null);
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        [UnityTest]
        public IEnumerator CheersComesCloserThenStartsOnce(
            [Values(OriginType.FaithLeader, OriginType.NepoBaby, OriginType.Actor)] OriginType origin
        )
        {
            yield return SceneManager.LoadSceneAsync("title");
            yield return null;
            var original = UnityEngine.Object.FindFirstObjectByType<ClassSelectPanel>(FindObjectsInactive.Include);
            // A copy has no TitleFlow listening, so starting here does not load the campaign.
            var panel = UnityEngine.Object.Instantiate(original, original.transform.parent);
            int starts = 0;
            OriginType started = default;
            panel.StartPressed += type =>
            {
                starts++;
                started = type;
            };

            Assert.IsTrue(OriginDatabase.Shared.TryGet(origin, out var entry));
            panel.Show(origin);
            var figure = panel.GetComponentsInChildren<Image>(true).Single(i => i.name == "Portrait");
            Assert.AreSame(entry.Poses.Idle, figure.sprite, "the class select shows the battle pose");
            float resting = Mathf.Abs(figure.rectTransform.localScale.x);

            var start = panel.GetComponentsInChildren<Button>(true).Single(b => b.name == "Start");
            start.onClick.Invoke();
            start.onClick.Invoke();
            Assert.AreSame(entry.Poses.Win, figure.sprite);
            Assert.AreEqual(0, starts, "the run waits for the send-off");

            var other = origin == OriginType.FaithLeader ? OriginType.NepoBaby : OriginType.FaithLeader;
            panel.GetComponentsInChildren<Button>(true).Where(b => b.name.StartsWith("Class")).ElementAt((int)other).onClick.Invoke();
            Assert.AreEqual(origin, panel.Selected, "the class can't change during the send-off");

            float giveUp = Time.realtimeSinceStartup + 5f;
            while (starts == 0 && Time.realtimeSinceStartup < giveUp)
                yield return null;
            Assert.AreEqual(1, starts);
            Assert.AreEqual(origin, started);
            Assert.Greater(Mathf.Abs(figure.rectTransform.localScale.x), resting * 1.5f, "the figure came closer");

            panel.Show(origin);
            Assert.AreSame(entry.Poses.Idle, figure.sprite, "coming back starts over");
            Assert.AreEqual(resting, Mathf.Abs(figure.rectTransform.localScale.x), 0.001f);
        }
    }
}
