using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crookedile.Data.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// Every card's English text, base and upgraded, against the recorded copy in
    /// <see cref="RecordPath"/>. Moving text into tables must not reword a card. After an intended
    /// change (a retune, a new card), run <b>Crookedile → Localization → Record Card Text</b> and
    /// review the diff.
    /// </summary>
    public class CardTextTests
    {
        private const string RecordPath = "Assets/Scripts/Tests/EditMode/CardText.txt";

        [Test]
        public void EnglishCardTextMatchesTheRecord()
        {
            var recorded = File.ReadAllLines(RecordPath);
            var current = Current();
            var changes = current
                .Except(recorded)
                .Select(l => $"now:    {l}")
                .Concat(recorded.Except(current).Select(l => $"before: {l}"))
                .ToList();
            Assert.IsEmpty(changes, string.Join("\n", changes));
        }

        [Test]
        public void EveryOverrideNumberExists()
        {
            foreach (string line in Current())
                StringAssert.DoesNotContain("{", line);
        }

        [MenuItem("Crookedile/Localization/Record Card Text")]
        private static void Record()
        {
            File.WriteAllText(RecordPath, string.Join("\n", Current()) + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(RecordPath);
        }

        private static List<string> Current()
        {
            var lines = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:CardData", new[] { "Assets/Data" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                lines.Add($"{path} | {card.CardName} | {OneLine(card.GetDescription())}");
                AddGenerated(lines, path, card);
                var upgraded = CardData.UpgradePreview(card);
                if (upgraded == null)
                    continue;
                lines.Add($"{path} + | {upgraded.CardName} | {OneLine(upgraded.GetDescription())}");
                AddGenerated(lines, $"{path} +", upgraded);
                Object.DestroyImmediate(upgraded);
            }
            lines.Sort(string.CompareOrdinal);
            return lines;
        }

        // The text an override hides, so changing the effects under one fails the test until the override is reread.
        private static void AddGenerated(List<string> lines, string key, CardData card)
        {
            if (!string.IsNullOrEmpty(card.AuthoredDescription))
                lines.Add($"{key} (generated) | {card.CardName} | {OneLine(card.GeneratedDescription)}");
        }

        private static string OneLine(string text) => text.Replace("\r", "").Replace("\n", "\\n");
    }
}
