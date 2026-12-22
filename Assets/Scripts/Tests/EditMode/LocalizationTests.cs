using System.IO;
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
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Crookedile.Tests
{
    /// <summary>The rules every string table and every translatable asset must keep (docs/localization.md).</summary>
    public class LocalizationTests
    {
        private Locale _before;

        [SetUp]
        public void UseEnglish()
        {
            _before = LocalizationSettings.SelectedLocale;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(Loc.English);
        }

        [TearDown]
        public void RestoreLanguage() => LocalizationSettings.SelectedLocale = _before;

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

        [TestCase("Draw {count:plural:1 card|{} cards}", "Dráw {count:plural:1 cárd|{} cárds} ~~~")]
        [TestCase("[soothe:Soothe] {amount}", "[soothe:Sóóthé] {amount} ~")]
        [TestCase("{a}. {b}", "{a}. {b}")]
        public void StretchedTextKeepsValuesAndKeywordIds(string english, string stretched) =>
            Assert.AreEqual(stretched, LocalizationSync.StretchText(english));

        #endregion

        #region Templates

        [Test]
        public void EveryKeyInCodeHasEnglish()
        {
            var keys = Directory
                .GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains("Tests"))
                .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"Loc\.Get\(\s*""([^""]+)"""))
                .Select(m => m.Groups[1].Value)
                .Concat(Named<EffectContextValue>("unit"))
                .Concat(Named<EffectContextValue>("amount"))
                .Concat(Named<TargetType>("target"))
                .Distinct()
                .ToList();
            Assert.Greater(keys.Count, 100);

            var missing = keys.Where(key =>
                string.IsNullOrEmpty(Table(key.StartsWith("ui.") ? "UI" : "Rules", Loc.English).GetEntry(key)?.Value)
            );
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void EveryTemplateFormats([Values(0, 1, 2, 10)] int count)
        {
            foreach (string name in new[] { "Rules", "UI" })
            foreach (var table in LocalizationEditorSettings.GetStringTableCollection(name).StringTables)
            foreach (var entry in table.Values.Where(e => !string.IsNullOrEmpty(e.Value)))
            {
                var values = ValuesIn(entry.Value).ToDictionary(v => v, _ => (object)count);
                string text = entry.GetLocalizedString(null, new object[] { values }, null);
                Assert.IsNotEmpty(text, entry.Key);
                StringAssert.DoesNotContain("{", text, entry.Key);
            }
        }

        [TestCase(1, "Draw 1 card")]
        [TestCase(2, "Draw 2 cards")]
        [TestCase(0, "Draw 0 cards")]
        public void DrawCountsReadAsEnglish(int count, string expected) =>
            Assert.AreEqual(expected, Loc.Get("fx.draw_cards.fixed", ("count", count)));

        [Test]
        public void AMissingKeyShowsItself() => Assert.AreEqual("[!fx.nope]", Loc.Get("fx.nope"));

        // Every word of a converted card changes in the stretched language, and its numbers don't.
        [TestCase("Family Favor")]
        [TestCase("Charm Offensive")]
        [TestCase("Altar Call")]
        [TestCase("Public Penance")]
        [TestCase("Tithe")]
        public void PhaseOneCardsReadFullyInTheStretchedLanguage(string name)
        {
            var card = Load<CardData>().Single(c => c.CardName == name);
            string english = card.GetDescription();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(
                LocalizationSync.Stretched
            );
            string stretched = card.GetDescription();

            Assert.AreNotEqual(name, card.LocalizedName);
            var links = Regex.Matches(KeywordGlossary.Linkify(card.MarkedDescription), "<link=\"([^\"]+)\">");
            Assert.IsNotEmpty(links, stretched);
            foreach (Match link in links)
                Assert.IsTrue(KeywordGlossary.TryGet(link.Groups[1].Value, out _, out _), link.Value);
            CollectionAssert.IsEmpty(
                Regex.Matches(stretched, @"\b\w*[aeiounAEIOUN]\w*\b").Select(m => m.Value),
                $"{english}\n{stretched}"
            );
            CollectionAssert.AreEqual(
                Regex.Matches(english, @"\d+").Select(m => m.Value),
                Regex.Matches(stretched, @"\d+").Select(m => m.Value),
                stretched
            );
        }

        private static string[] Named<T>(string prefix)
            where T : System.Enum =>
            System
                .Enum.GetNames(typeof(T))
                .Select(n => $"{prefix}.{Regex.Replace(n, "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant()}")
                .ToArray();

        #endregion

        #region Card overrides

        [Test]
        public void AnOverrideShowsTheCardsNumbersInAnyLanguage()
        {
            static string Digits(CardData card) =>
                string.Join(",", Regex.Matches(card.Description, @"\d+(\.\d+)?").Select(m => m.Value));

            var overridden = Load<CardData>().Where(c => c.AuthoredDescription.Contains("{0}")).ToList();
            Assert.IsNotEmpty(overridden);
            var english = overridden.Select(Digits).ToList();
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("en-XA");
            CollectionAssert.AreEqual(english, overridden.Select(Digits).ToList());
        }

        [Test]
        public void AnOverrideMayReorderNumbers() =>
            Assert.AreEqual("9 if Receptive, else 6", EffectText.FillNumbers("{1} if Receptive, else {0}", "Sway 6. Sway 9"));

        [TestCase(null, "Sway 4, then 2 per Hostile enemy")]
        [TestCase(6, "Sway 4, then 6")]
        [TestCase(0, "Sway 4")]
        public void AnOverrideShowsTheAmountAsItStands(int? now, string expected)
        {
            string text = EffectText.FillNow("Sway {0}{=0, then {1} per Hostile enemy|, then #|}", new[] { now });
            Assert.AreEqual(expected, EffectText.FillNumbers(text, "Sway 4. Sway 2 per Hostile enemy"));
        }

        #endregion

        #region Card fit

        // Measured on the card prefab's 170 x 26 name and 184 x 74 text boxes (docs/localization.md, Card fit).
        private const int NameLimit = 36; // one line at size 10, the smallest the name shrinks to
        private const int DescriptionLimit = 213; // Spanish at size 11, still easy to read

        [TestCase("en")]
        [TestCase("en-PH")]
        public void CardTextFitsItsBoxes(string code)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(code);
            foreach (var card in Load<CardData>())
            {
                Assert.LessOrEqual(card.LocalizedName.Length, NameLimit, card.name);
                Assert.LessOrEqual(card.Description.Length, DescriptionLimit, card.name);
            }
        }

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
