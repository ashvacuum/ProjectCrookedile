using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Localization;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Copies the English that designers write in assets into the Content table, for translators, and
    /// rebuilds the stretched test language from the English of every table. Safe to run repeatedly: a run
    /// with nothing new writes nothing. Never touches a translation.
    /// </summary>
    public static class LocalizationSync
    {
        /// <summary>The fake language: accented and about 30% longer, to catch untranslated and clipped text.</summary>
        public const string Stretched = "en-XA";

        private const string Category = "Localization";

        // Letters every game font has.
        private const string Plain = "aeiounAEIOUN";
        private const string Accented = "áéíóúñÁÉÍÓÚÑ";

        private static readonly Regex PluralHeader = new Regex(@"\G\{\w+:plural:");

        [MenuItem("Crookedile/Localization/Sync Text")]
        public static void Run()
        {
            int changed = SyncContent();
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
                changed += Stretch(collection);
            if (changed > 0)
                AssetDatabase.SaveAssets();
            GameLogger.LogInfo(Category, $"Text sync: {changed} change(s).");
        }

        /// <summary>Every Content key with the English its asset holds now. Blank fields are left out.</summary>
        public static Dictionary<string, string> AssetText()
        {
            var text = new Dictionary<string, string>();
            void Add(string kind, string id, string field, string english)
            {
                if (!string.IsNullOrWhiteSpace(english))
                    text[Loc.AssetKey(kind, id, field)] = english;
            }

            foreach (var card in ContentChecks.LoadAll<CardData>())
            {
                // A broken story's name is built from the Scandal it was.
                if (!card.IsBreaking)
                    Add(CardData.LocKind, card.ID, "name", card.CardName);
                Add(CardData.LocKind, card.ID, "desc", KeywordGlossary.MarkAll(card.AuthoredDescription ?? ""));
                Add(CardData.LocKind, card.ID, "desc_up", KeywordGlossary.MarkAll(card.AuthoredUpgradedDescription ?? ""));
            }
            foreach (var ally in ContentChecks.LoadAll<AllyData>())
                Add(AllyData.LocKind, ally.Id, "desc", KeywordGlossary.MarkAll(ally.AuthoredDescription ?? ""));
            foreach (var move in ContentChecks.LoadAll<EnemyMoveData>())
                Add(EnemyMoveData.LocKind, move.Id, "desc", KeywordGlossary.MarkAll(move.AuthoredDescription ?? ""));
            foreach (var encounter in ContentChecks.LoadAll<EncounterData>())
            {
                Add(encounter.LocKind, encounter.ID, "name", encounter.DisplayName);
                Add(encounter.LocKind, encounter.ID, "blurb", encounter.Blurb);
                if (encounter is not EventEncounterData evt)
                    continue;
                Add(evt.LocKind, evt.ID, "body", evt.Body);
                foreach (var option in evt.Options)
                {
                    Add(evt.LocKind, evt.ID, EventEncounterData.OptionField(option, "label"), option.Label);
                    Add(evt.LocKind, evt.ID, EventEncounterData.OptionField(option, "result"), option.ResultText);
                }
            }
            return text;
        }

        private static int SyncContent()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("Content");
            var english = (StringTable)collection.GetTable(Loc.English);
            var text = AssetText();
            int changed = 0;

            foreach (var (key, value) in text)
            {
                string before = english.GetEntry(key)?.Value;
                if (before == value)
                    continue;
                english.AddEntry(key, value);
                changed++;
                // ponytail: names the stale rows in the log; mark them in the table once translators work from it.
                if (!string.IsNullOrEmpty(before) && Translated(collection, key))
                    GameLogger.LogWarning(Category, $"English changed under a translation, review it: {key}");
            }

            foreach (string key in english.Values.Select(e => e.Key).Where(k => k != null && !text.ContainsKey(k)).ToList())
            {
                if (Translated(collection, key))
                {
                    GameLogger.LogWarning(Category, $"No asset holds this any more, but it is translated: {key}");
                    continue;
                }
                collection.RemoveEntry(key);
                changed++;
            }

            if (changed > 0)
                MarkChanged(collection, english);
            return changed;
        }

        private static bool Translated(StringTableCollection collection, string key) =>
            collection.StringTables.Any(t =>
                t.LocaleIdentifier.Code != Loc.English
                && t.LocaleIdentifier.Code != Stretched
                && !string.IsNullOrEmpty(t.GetEntry(key)?.Value)
            );

        private static int Stretch(StringTableCollection collection)
        {
            var english = (StringTable)collection.GetTable(Loc.English);
            var stretched = (StringTable)collection.GetTable(Stretched);
            int changed = 0;
            foreach (var entry in english.Values)
            {
                if (string.IsNullOrEmpty(entry.Value))
                    continue;
                string value = StretchText(entry.Value);
                var target = stretched.GetEntry(entry.KeyId);
                if (target != null && target.Value == value && target.IsSmart == entry.IsSmart)
                    continue;
                target = stretched.AddEntry(entry.KeyId, value);
                target.IsSmart = entry.IsSmart;
                changed++;
            }
            if (changed > 0)
                MarkChanged(collection, stretched);
            return changed;
        }

        /// <summary>
        /// Accents the words, plural options included, and pads the end. Leaves <c>{values}</c> and the ID of a
        /// <c>[keyword:marker]</c> alone, so the result still formats and links.
        /// </summary>
        public static string StretchText(string text)
        {
            var result = new StringBuilder(text.Length * 2);
            int depth = 0;
            bool plural = false;
            int letters = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '[' && depth == 0)
                {
                    int colon = text.IndexOf(':', i);
                    int close = text.IndexOf(']', i);
                    if (colon > 0 && colon < close)
                    {
                        result.Append(text, i, colon - i + 1);
                        i = colon;
                        continue;
                    }
                }
                if (c == '{' && depth++ == 0)
                {
                    var header = PluralHeader.Match(text, i);
                    if (plural = header.Success)
                    {
                        result.Append(header.Value);
                        i += header.Length - 1;
                        continue;
                    }
                }
                bool word = depth == 0 || (depth == 1 && plural);
                int accent = word ? Plain.IndexOf(c) : -1;
                result.Append(accent >= 0 ? Accented[accent] : c);
                if (word && char.IsLetter(c))
                    letters++;
                if (c == '}')
                    depth--;
            }
            return letters == 0 ? text : result.Append(' ').Append('~', Math.Max(1, letters * 3 / 10)).ToString();
        }

        private static void MarkChanged(StringTableCollection collection, StringTable table)
        {
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
        }
    }
}
