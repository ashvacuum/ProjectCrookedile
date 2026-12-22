using System.Linq;
using System.Text.RegularExpressions;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Localization;
using Crookedile.EditorTools;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace Crookedile.Tests
{
    /// <summary>The rules every string table and every translatable asset must keep (docs/localization.md).</summary>
    public class LocalizationTests
    {
        #region Event choices

        [Test]
        public void EveryEventChoiceHasItsOwnId()
        {
            foreach (var evt in Load<EventEncounterData>())
            {
                CollectionAssert.DoesNotContain(evt.Options.Select(o => o.ID), string.Empty, evt.name);
                CollectionAssert.AllItemsAreUnique(evt.Options.Select(o => o.ID), evt.name);
            }
        }

        [Test]
        public void ADuplicatedChoiceGetsANewIdAndTheOriginalKeepsIts()
        {
            var evt = ScriptableObject.CreateInstance<EventEncounterData>();
            var serialized = new SerializedObject(evt);
            var options = serialized.FindProperty("_options");
            options.arraySize = 1;
            serialized.ApplyModifiedProperties();
            string original = evt.Options[0].ID;
            Assert.IsNotEmpty(original);

            serialized.Update();
            options.InsertArrayElementAtIndex(0); // the inspector's duplicate: a copy, ID and all
            serialized.ApplyModifiedProperties();
            Assert.AreEqual(2, evt.Options.Count);
            Assert.AreEqual(original, evt.Options[0].ID);
            Assert.AreNotEqual(original, evt.Options[1].ID);

            string second = evt.Options[1].ID;
            serialized.Update();
            options.MoveArrayElement(1, 0);
            serialized.ApplyModifiedProperties();
            Assert.AreEqual(second, evt.Options[0].ID, "Reordering must not change IDs");
            Object.DestroyImmediate(evt);
        }

        #endregion

        #region Tables

        [Test]
        public void EnglishTablesMatchTheAssets()
        {
            var english = Table("Content", Loc.English);
            foreach (var (key, text) in LocalizationSync.AssetText())
                Assert.AreEqual(text, english.GetEntry(key)?.Value, $"{key}: run Crookedile > Localization > Sync Text");
        }

        [Test]
        public void TranslationsKeepTheEnglishValuesAndKeywords()
        {
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                var english = (StringTable)collection.GetTable(Loc.English);
                foreach (var table in collection.StringTables)
                foreach (var entry in table.Values.Where(e => !string.IsNullOrEmpty(e.Value)))
                {
                    string where = $"{table.TableCollectionName} {table.LocaleIdentifier.Code} {entry.Key}";
                    string source = english.GetEntry(entry.KeyId)?.Value;
                    Assert.IsNotNull(source, $"{where} has no English");
                    CollectionAssert.AreEquivalent(ValuesIn(source), ValuesIn(entry.Value), where);
                    CollectionAssert.AreEquivalent(KeywordsIn(source), KeywordsIn(entry.Value), where);
                }
            }
        }

        [TestCase("Draw {count:plural:1 card|{} cards}", "Dráw {count:plural:1 card|{} cards} ~")]
        [TestCase("[soothe:Soothe] {amount}", "[soothe:Sóóthé] {amount} ~")]
        [TestCase("{a}. {b}", "{a}. {b}")]
        public void StretchedTextKeepsValuesAndKeywordIds(string english, string stretched) =>
            Assert.AreEqual(stretched, LocalizationSync.StretchText(english));

        #endregion

        #region Keywords

        [Test]
        public void EveryMarkerNamesAKeywordInTheGlossary()
        {
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            foreach (var table in collection.StringTables)
            foreach (var entry in table.Values)
            foreach (string id in KeywordGlossary.MarkedIds(entry.Value))
                Assert.IsTrue(KeywordGlossary.TryGet(id, out _, out _), $"{entry.Key} marks '{id}'");
        }

        [Test]
        public void AMarkedKeywordLinksToItsTooltipInAnyLanguage()
        {
            string linked = KeywordGlossary.Linkify("[soothe:Calma] 3");
            StringAssert.Contains("<link=\"kw:soothe\">", linked);
            StringAssert.Contains("Calma", linked);
            StringAssert.DoesNotContain("[", linked);
            Assert.IsTrue(KeywordGlossary.TryGet("kw:soothe", out string title, out _));
            Assert.AreEqual("Soothe", title);
        }

        [TestCase("Soothe 3")] // text that isn't marked yet
        [TestCase("[soothe:Soothe] 3")]
        public void AKeywordLinksOnce(string text) =>
            Assert.AreEqual(1, Regex.Matches(KeywordGlossary.Linkify(text), "<link=").Count);

        [Test]
        public void PlainTextNeverShowsAMarker()
        {
            Assert.AreEqual("Soothe 3", KeywordGlossary.Strip("[soothe:Soothe] 3"));
            foreach (var card in Load<CardData>())
                CollectionAssert.IsEmpty(KeywordGlossary.MarkedIds(card.Description), card.name);
            foreach (var ally in Load<AllyData>())
                CollectionAssert.IsEmpty(KeywordGlossary.MarkedIds(ally.Description), ally.name);
            foreach (var move in Load<EnemyMoveData>())
                CollectionAssert.IsEmpty(KeywordGlossary.MarkedIds(move.Description), move.name);
        }

        #endregion

        #region Starting language

        [TestCase("", "", "en")]
        [TestCase("", "latam", "es-419")]
        [TestCase("", "spanish", "es-419")]
        [TestCase("", "brazilian", "pt-BR")]
        [TestCase("", "portuguese", "pt-BR")]
        [TestCase("", "tagalog", "en")]
        [TestCase("en-PH", "latam", "en-PH")]
        [TestCase("no-longer-offered", "latam", "es-419")]
        public void TheSavedLanguageBeatsSteamWhichBeatsEnglish(string saved, string steam, string expected) =>
            Assert.AreEqual(expected, Loc.StartingLanguage(saved, steam, new[] { "en", "en-PH", "es-419", "pt-BR" }));

        [Test]
        public void ALanguageThatIsNotOfferedIsNeverPicked() =>
            Assert.AreEqual("en", Loc.StartingLanguage("", "latam", new[] { "en", "en-PH" }));

        #endregion

        private static StringTable Table(string collection, string code) =>
            (StringTable)LocalizationEditorSettings.GetStringTableCollection(collection).GetTable(code);

        // The name of each {value}: "{count:plural:1 card|{} cards}" is "count".
        private static string[] ValuesIn(string text) =>
            Regex.Matches(text, @"\{([a-z_]+)").Select(m => m.Groups[1].Value).Distinct().ToArray();

        private static string[] KeywordsIn(string text) =>
            Regex.Matches(text, @"\[([a-z_]+):").Select(m => m.Groups[1].Value).ToArray();

        private static T[] Load<T>()
            where T : Object =>
            AssetDatabase
                .FindAssets($"t:{typeof(T).Name}", new[] { "Assets/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
    }
}
