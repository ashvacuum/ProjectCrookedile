using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Gameplay;
using Crookedile.Managers;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Crookedile.Data.Localization
{
    /// <summary>
    /// Every player-facing string goes through here; nothing else in the game touches the Unity
    /// Localization package (docs/localization.md). Text missing in the current language falls back to
    /// English. Works outside Play Mode, where the language is the one picked in Unity's Localization
    /// Scene Controls window, or English.
    /// </summary>
    public static class Loc
    {
        public const string English = "en";

        private const string Category = "Localization";
        private const string ContentTable = "Content";
        private const string RulesTable = "Rules";
        private const string UiTable = "UI";
        private const string UiPrefix = "ui.";

        // Languages a release build offers. The rest exist as tables but aren't translated yet, so only the
        // editor and development builds list them.
        private static readonly string[] Released = { English, "en-PH" };

        private static readonly Dictionary<(string table, string code), StringTable> Tables = new();
        private static readonly HashSet<string> Warned = new();
        private static bool _forceEnglish;

        #region Lookup

        /// <summary>
        /// A sentence from the Rules table, or from UI when the key starts with "ui.", with named arguments.
        /// </summary>
        public static string Get(string key, params (string name, object value)[] args)
        {
            string table = key.StartsWith(UiPrefix, StringComparison.Ordinal) ? UiTable : RulesTable;
            var entry = (_forceEnglish ? null : Find(table, Current, key)) ?? Find(table, English, key);
            if (entry == null)
                return Missing(key);

            var values = new Dictionary<string, object>(args.Length);
            foreach (var (name, value) in args)
                values[name] = value;
            return entry.GetLocalizedString(null, new object[] { values }, null);
        }

        /// <summary>What <paramref name="build"/> returns with every sentence in English, whatever the language.</summary>
        public static string InEnglish(Func<string> build)
        {
            _forceEnglish = true;
            try
            {
                return build();
            }
            finally
            {
                _forceEnglish = false;
            }
        }

        /// <summary>
        /// Text that lives on an asset: its translation, or <paramref name="english"/> as authored when
        /// there is none. English always reads the asset, so an edit shows without a table sync.
        /// </summary>
        public static string Asset(string kind, string id, string field, string english)
        {
            if (string.IsNullOrEmpty(english) || string.IsNullOrEmpty(id) || Current == English)
                return english;
            return Find(ContentTable, Current, AssetKey(kind, id, field))?.LocalizedValue ?? english;
        }

        /// <summary>The Content table key of one asset field, e.g. "card.&lt;guid&gt;.name".</summary>
        public static string AssetKey(string kind, string id, string field) => $"{kind}.{id}.{field}";

        private static StringTableEntry Find(string table, string code, string key)
        {
            var entry = Table(table, code)?.GetEntry(key);
            return string.IsNullOrEmpty(entry?.LocalizedValue) ? null : entry;
        }

        private static StringTable Table(string table, string code)
        {
            // Outside Play Mode the tables are being edited, so they are read fresh.
            if (Application.isPlaying && Tables.TryGetValue((table, code), out var cached) && cached != null)
                return cached;
            var locale = LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier(code));
            var loaded = locale != null ? LocalizationSettings.StringDatabase.GetTable(table, locale) : null;
            if (Application.isPlaying)
                Tables[(table, code)] = loaded;
            return loaded;
        }

        private static string Missing(string key)
        {
            if (Application.isEditor || Debug.isDebugBuild)
                return $"[!{key}]";
            if (Warned.Add(key))
                GameLogger.LogWarning(Category, $"No text for '{key}'.");
            return key;
        }

        #endregion

        #region Language

        /// <summary>The current language's code, e.g. "en" or "es-419".</summary>
        public static string Current
        {
            get
            {
                var locale = LocalizationSettings.HasSettings ? LocalizationSettings.SelectedLocale : null;
                return locale != null ? locale.Identifier.Code : English;
            }
        }

        /// <summary>Codes the settings screen offers, in menu order.</summary>
        public static IReadOnlyList<string> Languages
        {
            get
            {
                if (!Application.isEditor && !Debug.isDebugBuild)
                    return Released;
                var codes = new List<string>(Released);
                foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
                    if (!codes.Contains(locale.Identifier.Code))
                        codes.Add(locale.Identifier.Code);
                return codes;
            }
        }

        /// <summary>A language's name in that language, for the settings screen.</summary>
        public static string NameOf(string code)
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
            return locale != null ? locale.LocaleName : code;
        }

        /// <summary>
        /// Loads the first language, synchronously. <see cref="StartupLanguage"/> picks it. Called once by
        /// Bootstrap, after Steam.
        /// </summary>
        public static void Start()
        {
            Tables.Clear();
            LocalizationSettings.InitializationOperation.WaitForCompletion();
            GameLogger.LogInfo(Category, $"Language: {Current}.");
        }

        /// <summary>The language to start in, from the saved code and Steam's API language name.</summary>
        public static string StartingLanguage(string saved, string steamLanguage, IReadOnlyList<string> offered)
        {
            string fromSteam = steamLanguage switch
            {
                "spanish" or "latam" => "es-419",
                "brazilian" or "portuguese" => "pt-BR",
                _ => English, // Taglish is only ever picked by hand
            };
            foreach (string code in new[] { saved, fromSteam })
                if (!string.IsNullOrEmpty(code) && offered.Contains(code))
                    return code;
            return English;
        }

        /// <summary>Loads a language, remembers it as the player's choice, then tells open panels.</summary>
        public static UniTask SetLanguage(string code)
        {
            if (Select(code))
            {
                GameSettings.Language = code;
                GameLogger.LogInfo(Category, $"Language: {code}.");
                EventBus.Publish(new LanguageChangedEvent { Code = code });
            }
            return UniTask.CompletedTask;
        }

        private static bool Select(string code)
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(code));
            if (locale == null)
            {
                GameLogger.LogWarning(Category, $"No language '{code}'.");
                return false;
            }
            // The package releases the old language's tables on a switch.
            Tables.Clear();
            // Loads before it returns, because Initialize Synchronously is on. Never switch while the game is
            // starting: the old language's files can't unload during the first frame, and this waits for them.
            LocalizationSettings.SelectedLocale = locale;
            return true;
        }

        private static bool Contains(this IReadOnlyList<string> codes, string code)
        {
            foreach (string c in codes)
                if (c == code)
                    return true;
            return false;
        }

        #endregion
    }

    /// <summary>
    /// Picks the language the game starts in, before any text loads, so starting never needs a switch. Set as
    /// the startup selector in the Localization Settings asset.
    /// </summary>
    [Serializable]
    public class StartupLanguage : IStartupLocaleSelector
    {
        public Locale GetStartupLocale(ILocalesProvider locales) =>
            locales.GetLocale(
                new LocaleIdentifier(
                    Loc.StartingLanguage(GameSettings.Language, SteamManager.GameLanguage, Loc.Languages)
                )
            );
    }

    /// <summary>The language changed and its text is loaded. Open panels refresh on it.</summary>
    public class LanguageChangedEvent : IGameEvent
    {
        public string Code;
    }
}
