using System.Collections.Generic;
using System.Reflection;
using Crookedile.Data;
using Crookedile.UI.Campaign;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.Tests
{
    /// <summary>The two-sided Poll Rating bar: which pieces it draws, and where, for a rating that moved.</summary>
    public class PollBarTests
    {
        // 15 Opinion at 1 per point, so a full side is 15.
        private const float Point = 0.5f / 15f;

        private readonly List<Object> _made = new List<Object>();
        private PollBar _bar;
        private RectTransform _fill;
        private RectTransform _change;

        [SetUp]
        public void SetUp()
        {
            var config = ScriptableObject.CreateInstance<OutreachConfig>();
            _made.Add(config);
            Set(config, "_opinionPerPollRating", 1f);
            Set(config, "_startingOpinionCap", new OutreachConfig.ByTier { Standard = 15 });
            Set(config, "_opinionPerPollRating", 1f);
            UseConfig(config);

            var root = new GameObject("Bar", typeof(RectTransform));
            _made.Add(root);
            _bar = root.AddComponent<PollBar>();
            _fill = Piece(root, "_fill");
            _change = Piece(root, "_change");
        }

        [TearDown]
        public void TearDown()
        {
            UseConfig(null);
            foreach (var made in _made)
                Object.DestroyImmediate(made);
            _made.Clear();
        }

        private RectTransform Piece(GameObject root, string field)
        {
            var image = new GameObject(field, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root.transform);
            Set(_bar, field, image);
            return image.rectTransform;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        private static void UseConfig(OutreachConfig config) =>
            typeof(OutreachConfig)
                .GetField("_cached", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, config);

        private static void AssertSpans(RectTransform piece, float from, float to)
        {
            Assert.AreEqual(0.5f + from * Point, piece.anchorMin.x, 0.001f);
            Assert.AreEqual(0.5f + to * Point, piece.anchorMax.x, 0.001f);
        }

        [Test]
        public void ARatingThatDidntMoveFillsFromTheMiddle()
        {
            _bar.Show(6f);

            AssertSpans(_fill, 0f, 6f);
            AssertSpans(_change, 6f, 6f);
        }

        [Test]
        public void AGainAndALossShowTheMovedPartAtTheEnd()
        {
            _bar.Show(3f, 8f);
            AssertSpans(_fill, 0f, 3f);
            AssertSpans(_change, 3f, 8f);

            _bar.Show(8f, 5f);
            AssertSpans(_fill, 0f, 5f);
            AssertSpans(_change, 5f, 8f);
        }

        [Test]
        public void ARatingBelowZeroFillsLeftOfTheMiddle()
        {
            _bar.Show(-2f, -5f);

            AssertSpans(_fill, -2f, 0f);
            AssertSpans(_change, -5f, -2f);
        }

        [Test]
        public void CrossingTheMiddleIsAllChange()
        {
            _bar.Show(3f, -4f);

            AssertSpans(_fill, 0f, 0f);
            AssertSpans(_change, -4f, 3f);
        }

        [Test]
        public void ARatingPastTheEndStopsAtTheEnd()
        {
            _bar.Show(12f, 40f);

            AssertSpans(_change, 12f, 15f);
        }
    }
}
