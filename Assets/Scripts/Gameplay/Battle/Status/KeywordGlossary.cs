using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Crookedile.Data.Localization;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// The keyword layer for card text: every StatusBehavior plus a small set of core game terms, each
    /// known by a fixed ID. Templates mark a keyword as <c>[soothe:Soothe]</c>: the ID, then the word in
    /// whatever form and language the sentence needs. UI code calls <see cref="Linkify"/> to turn markers
    /// into TMP links, then resolves hovers back through <see cref="TryGet"/> to feed the tooltip. Anything
    /// shown without <see cref="Linkify"/> goes through <see cref="Strip"/>, so a marker never reaches a
    /// player, a log or a CSV.
    /// </summary>
    public static class KeywordGlossary
    {
        public const string LinkPrefix = "kw:";

        // Core non-status terms; name and description are kw.<id>.name and kw.<id>.desc in the Rules table.
        // Statuses come from the registry automatically.
        private static readonly string[] CoreIds =
        {
            "convert",
            "exhaust",
            "retain",
            "unplayable",
            "distraction",
            "scandal",
            "heckle",
            "opinion",
            "support",
            "denial",
            "hostility",
            "aggravate",
            "soothe",
            "hostile",
            "neutral",
            "receptive",
            "sway",
            "energy",
            "pull",
            "rehearse",
            "scry",
            "replay",
            "allowance",
            "overpromise",
        };

        // Linked only where a template marks them: as plain words they'd match ordinary text ("Glamour owed").
        private static readonly string[] MarkedOnlyIds =
        {
            "owed",
            "behind",
            "top_up",
            "line",
            "quotable",
            "conversion",
        };

        private static readonly Regex Marker = new Regex(@"\[(?<id>[a-z_]+):(?<text>[^\]]*)\]");

        private static Dictionary<string, (string title, string description)> _entries;
        private static Dictionary<string, string> _idByEnglish;
        private static Regex _matcher;
        private static string _language;

        private static void EnsureBuilt()
        {
            if (_entries != null && _language == Loc.Current)
                return;

            _language = Loc.Current;
            _entries = new Dictionary<string, (string, string)>();
            _idByEnglish = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var behavior in StatusRegistry.All)
            {
                _entries[behavior.Id] = (behavior.DisplayName, behavior.Describe(1));
                _idByEnglish[Loc.InEnglish(() => behavior.DisplayName)] = behavior.Id;
            }
            foreach (string id in CoreIds)
            {
                AddCore(id);
                _idByEnglish[Loc.InEnglish(() => Loc.Get($"kw.{id}.name"))] = id;
            }
            foreach (string id in MarkedOnlyIds)
                AddCore(id);

            // Markers first, then the English search for text that isn't marked yet, in one pass so no word is
            // linked twice. Longest name first so "Drama King"-style multiword names beat their prefixes; word
            // boundaries keep "Heckle" out of "Heckler"; case is ignored so "hostile" in running text links too.
            // ponytail: the English search goes once phase 2 has marked every sentence (docs/localization.md).
            var names = new List<string>(_idByEnglish.Keys);
            names.Sort((a, b) => b.Length.CompareTo(a.Length));
            for (int i = 0; i < names.Count; i++)
                names[i] = Regex.Escape(names[i]);
            _matcher = new Regex($@"{Marker}|\b(?<word>{string.Join("|", names)})\b", RegexOptions.IgnoreCase);
        }

        private static void AddCore(string id) =>
            _entries[id] = (Loc.Get($"kw.{id}.name"), Loc.Get($"kw.{id}.desc"));

        /// <summary>A marked keyword carrying its own name, to drop into a sentence: "[guilt:Guilt]".</summary>
        public static string Mark(string id)
        {
            EnsureBuilt();
            return $"[{id}:{(_entries.TryGetValue(id, out var entry) ? entry.title : id)}]";
        }

        /// <summary>
        /// English text with a marker on every keyword it names: "Soothe {0}" becomes "[soothe:Soothe] {0}".
        /// The sync tool marks authored card text this way, so a translation keeps its tooltips.
        /// </summary>
        public static string MarkAll(string text)
        {
            EnsureBuilt();
            return _matcher.Replace(
                text,
                m =>
                {
                    var (id, word) = Read(m);
                    return $"[{id}:{word}]";
                }
            );
        }

        /// <summary>
        /// Turns every keyword into a <c>&lt;link&gt;</c> tag (hover detection) plus the
        /// "Keyword" TMP style — the visual treatment lives in the TMP Settings default style
        /// sheet, editable any time without touching code. An undefined style renders as plain
        /// text, so the system degrades gracefully until the style is authored.
        /// </summary>
        public static string Linkify(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            EnsureBuilt();
            return _matcher.Replace(
                text,
                m =>
                {
                    var (id, word) = Read(m);
                    return $"<link=\"{LinkPrefix}{id}\"><style=\"Keyword\">{word}</style></link>";
                }
            );
        }

        /// <summary>The text with each marker replaced by its word: "[soothe:Soothe] 3" reads "Soothe 3".</summary>
        public static string Strip(string text) =>
            string.IsNullOrEmpty(text) ? text : Marker.Replace(text, "${text}");

        /// <summary>Every keyword ID marked in <paramref name="text"/>, in order.</summary>
        public static IEnumerable<string> MarkedIds(string text)
        {
            foreach (Match m in Marker.Matches(text ?? string.Empty))
                yield return m.Groups["id"].Value;
        }

        /// <summary>The first keyword in <paramref name="text"/>, with its glossary entry.</summary>
        public static bool TryGetFirst(string text, out string title, out string description)
        {
            EnsureBuilt();
            var match = string.IsNullOrEmpty(text) ? null : _matcher.Match(text);
            if (match != null && match.Success)
                return TryGet(Read(match).id, out title, out description);
            title = description = null;
            return false;
        }

        /// <summary>The glossary entry of every keyword in <paramref name="text"/>, once each, in order.</summary>
        public static IEnumerable<(string title, string description)> Definitions(string text)
        {
            var seen = new HashSet<string>();
            foreach (string id in MarkedIds(MarkAll(text)))
                if (seen.Add(id) && TryGet(id, out string title, out string description))
                    yield return (title, description);
        }

        /// <summary>Resolves a keyword ID, or a link ID from a TMP hover, to tooltip content.</summary>
        public static bool TryGet(string linkId, out string title, out string description)
        {
            EnsureBuilt();
            string id =
                linkId != null && linkId.StartsWith(LinkPrefix, StringComparison.Ordinal)
                    ? linkId.Substring(LinkPrefix.Length)
                    : linkId;
            if (id != null && _entries.TryGetValue(id, out var entry))
            {
                title = entry.title;
                description = entry.description;
                return true;
            }
            title = description = null;
            return false;
        }

        private static (string id, string word) Read(Match m) =>
            m.Groups["id"].Success
                ? (m.Groups["id"].Value, m.Groups["text"].Value)
                : (_idByEnglish[m.Value], m.Value);
    }
}
