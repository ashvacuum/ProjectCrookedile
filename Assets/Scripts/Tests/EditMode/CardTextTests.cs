using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// Every card's (base and upgraded) and ally's English text against the recorded copy in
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
                AddGenerated(lines, path, card.CardName, card.AuthoredDescription, card.GeneratedDescription);
                var upgraded = CardData.UpgradePreview(card);
                if (upgraded == null)
                    continue;
                lines.Add($"{path} + | {upgraded.CardName} | {OneLine(upgraded.GetDescription())}");
                AddGenerated(
                    lines,
                    $"{path} +",
                    upgraded.CardName,
                    upgraded.AuthoredDescription,
                    upgraded.GeneratedDescription
                );
                Object.DestroyImmediate(upgraded);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:AllyData", new[] { "Assets/Data" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ally = AssetDatabase.LoadAssetAtPath<AllyData>(path);
                lines.Add($"{path} | {ally.AllyName} | {OneLine(ally.Description)}");
                AddGenerated(lines, path, ally.AllyName, ally.AuthoredDescription, ally.AutoDescription);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyMoveData", new[] { "Assets/Data" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var move = AssetDatabase.LoadAssetAtPath<EnemyMoveData>(path);
                lines.Add($"{path} | {move.MoveName} | {OneLine(move.Description)}");
                AddGenerated(lines, path, move.MoveName, move.AuthoredDescription, move.AutoDescription);
            }
            lines.Sort(string.CompareOrdinal);
            return lines;
        }

        // The text an override hides, so changing the effects under one fails the test until the override is reread.
        private static void AddGenerated(
            List<string> lines,
            string key,
            string name,
            string authored,
            string generated
        )
        {
            if (!string.IsNullOrEmpty(authored))
                lines.Add($"{key} (generated) | {name} | {OneLine(generated)}");
        }

        private static string OneLine(string text) => text.Replace("\r", "").Replace("\n", "\\n");
    }
}
