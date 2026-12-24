using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Crookedile.Data.Localization;
using Crookedile.Gameplay.Battle;

namespace Crookedile.Data
{
    /// <summary>
    /// Player-facing wording for the enums that card descriptions are built from, so card text never shows an
    /// internal name. Each value is a phrase in the Rules table under its snake_case name: "unit.support_gained".
    /// Phrases carry keyword markers (see <see cref="KeywordGlossary"/>).
    /// </summary>
    public static class EffectText
    {
        /// <summary>What one unit of the value is, for "per X" and "costs 1 less per X".</summary>
        public static string PerUnit(EffectContextValue v) => Loc.Get($"unit.{Key(v.ToString())}");

        /// <summary>The value as an amount: "Sway equal to your Glamour", "Support equal to your Glamour".</summary>
        public static string Amount(EffectContextValue v) => Loc.Get($"amount.{Key(v.ToString())}");

        /// <summary>A test of the value: "you are Behind", "you have 5+ Glamour", "the target is Hostile".</summary>
        public static string Condition(EffectContextValue v, ComparisonType c, int threshold)
        {
            // Flags read 1 while true: a "1+" or "= 1" test is the flag; "0 or less" or "= 0" is its negation.
            bool? flag =
                (c == ComparisonType.AtLeast && threshold == 1) || (c == ComparisonType.Equals && threshold == 1)
                    ? true
                : (c == ComparisonType.AtMost && threshold == 0) || (c == ComparisonType.Equals && threshold == 0)
                    ? false
                : null;
            if (flag == true && Flags.Contains(v))
                return Loc.Get($"cond.{Key(v.ToString())}");
            if (flag == false && NegatedFlags.Contains(v))
                return Loc.Get($"cond.not.{Key(v.ToString())}");
            string key = c switch
            {
                ComparisonType.AtLeast => "cond.at_least",
                ComparisonType.AtMost => "cond.at_most",
                _ => "cond.equals",
            };
            // "If Glamour is 3+", though an amount reads "your Glamour".
            string value = v == EffectContextValue.CurrentGlamour ? PerUnit(v) : Amount(v);
            return Loc.Get(key, ("value", value), ("threshold", threshold));
        }

        // Values whose "is it true" test has a sentence of its own.
        private static readonly HashSet<EffectContextValue> Flags = new()
        {
            EffectContextValue.PlayerBehind,
            EffectContextValue.TargetIsHostile,
            EffectContextValue.TargetIsReceptive,
            EffectContextValue.TargetTurnedReceptiveThisTurn,
            EffectContextValue.RoomFullyReceptive,
            EffectContextValue.ThisCardAllowanceFull,
            EffectContextValue.CardsPulledThisTurn,
            EffectContextValue.TurnedReceptiveByThisCard,
            EffectContextValue.TurnedHostileByThisCard,
            EffectContextValue.GlamourOwed,
            EffectContextValue.OpinionLostLastEnemyTurn,
            EffectContextValue.TargetGuilt,
        };

        private static readonly HashSet<EffectContextValue> NegatedFlags = new()
        {
            EffectContextValue.PlayerBehind,
            EffectContextValue.TargetIsHostile,
            EffectContextValue.TargetIsReceptive,
        };

        /// <summary>Who an effect reaches, for "Soothe 2 (all enemies)" and "Apply 1 Fanatic to that enemy".</summary>
        public static string Target(TargetType t) => Loc.Get($"target.{Key(t.ToString())}");

        /// <summary>A Hostility change with its target: "Aggravate 3", or "Aggravate all by 3".</summary>
        public static string Hostility(string verb, object amount, TargetType t) =>
            t == TargetType.Opponent ? $"{verb} {amount}" : $"{verb} {Target(t)} by {amount}";

        /// <summary>
        /// What an asset does: its hand-written override (or that override's translation) with live numbers, else
        /// <paramref name="generated"/>. Numbers are read from the English text, because another language may order
        /// them differently. In battle, <paramref name="generatedNow"/> and <paramref name="now"/> give the text and
        /// the scaled amounts as they stand.
        /// </summary>
        public static string Describe(
            string kind,
            string id,
            string field,
            string authored,
            Func<string> generated,
            string generatedNow = null,
            IReadOnlyList<int?> now = null
        )
        {
            string english = string.IsNullOrWhiteSpace(authored) ? generatedNow ?? generated() : authored;
            string text = Loc.Asset(kind, id, field, english);
            return text.Contains("{") ? FillNumbers(FillNow(text, now), Loc.InEnglish(generated)) : text;
        }

        // {=0 formula|now|zero}: formula may hold {0} numbers.
        private static readonly Regex NowPart = new(@"\{=(\d+) ?((?:[^{}]|\{\d+\})*)\}");

        /// <summary>
        /// Settles each {=0 formula|now|zero} of an override. 0 picks the card's first scaled amount. The formula
        /// shows when <paramref name="now"/> has no value for it; otherwise "now", with # as the amount (only the
        /// amount when left out), or "zero" when that amount is 0.
        /// </summary>
        public static string FillNow(string template, IReadOnlyList<int?> now) =>
            NowPart.Replace(
                template,
                m =>
                {
                    string[] forms = m.Groups[2].Value.Split('|');
                    int i = int.Parse(m.Groups[1].Value);
                    int? amount = now != null && i < now.Count ? now[i] : null;
                    if (amount == null)
                        return forms[0];
                    string form = amount == 0 && forms.Length > 2 ? forms[2] : forms.Length > 1 ? forms[1] : "#";
                    return form.Replace("#", amount.ToString());
                }
            );

        // As NumberText writes them too: "150,000" and "1.25M" are one number each.
        private static readonly Regex Number = new(@"\d{1,3}(?:,\d{3})+|\d+(?:\.\d+)?(?:M\b)?");

        /// <summary>
        /// Puts the numbers of <paramref name="source"/>, in order, into {0}, {1}... of <paramref name="template"/>.
        /// One the source doesn't have stays visible as "{4}".
        /// </summary>
        public static string FillNumbers(string template, string source)
        {
            var numbers = Number.Matches(KeywordGlossary.Strip(source));
            return Regex.Replace(
                template,
                @"\{(\d+)\}",
                m =>
                {
                    int i = int.Parse(m.Groups[1].Value);
                    return i < numbers.Count ? numbers[i].Value : m.Value;
                }
            );
        }

        /// <summary>Complete sentences run together: "Soothe 3. Draw 1 card".</summary>
        public static string Sentences(IEnumerable<string> parts) => Join("join.sentence", parts);

        /// <summary>Steps in order: "Draw 1 card, then Soothe 2".</summary>
        public static string Then(IEnumerable<string> parts) => Join("join.then", parts);

        /// <summary>Conditions that must all hold: "you are Behind and the target is Hostile".</summary>
        public static string And(IEnumerable<string> parts) => Join("join.and", parts);

        private static string Join(string key, IEnumerable<string> parts)
        {
            string text = string.Empty;
            foreach (string part in parts)
                text = text.Length == 0 ? part : Loc.Get(key, ("a", text), ("b", part));
            return text;
        }

        private static string Key(string name) =>
            Regex.Replace(name, "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant();
    }
}
