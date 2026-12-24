using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Hints;
using Crookedile.Data.Tutorials;
using Crookedile.EditorTools;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crookedile.Editor.Database
{
    /// <summary>
    /// Everything that teaches the game: each first-time <see cref="HintData"/> with the moment that shows it, and
    /// each guided <see cref="TutorialData"/> with its steps. See docs/ftue.md.
    /// </summary>
    public sealed class HintsTab : ContentTab<ScriptableObject>
    {
        private Dictionary<Object, List<Issue>> _issues;

        public override string Title => "Hints & Tutorials";

        protected override IEnumerable<ScriptableObject> Find() =>
            FindAssets<HintData>().Cast<ScriptableObject>().Concat(FindAssets<TutorialData>());

        protected override string SearchText(ScriptableObject item) =>
            item is HintData hint
                ? $"{hint.Title} {hint.Text} {hint.Highlight} {Moment(hint)}"
                : string.Join(" ", ((TutorialData)item).Steps.Select(s => $"{s.Title} {s.Text} {s.Highlight} {Gate(s)}"));

        protected override void OnReloaded(IReadOnlyList<ScriptableObject> all) =>
            _issues = ProviderAudit.ByAsset(new ContentChecks.HintsProvider());

        protected override IEnumerable<Column> BuildColumns()
        {
            yield return new Column("Name", 170, null, DisplayName);
            yield return new Column("Kind", 60, Kind, Kind);
            yield return new Column("Shows when", 180, When, When);
            yield return new Column("After fights", 70, i => i is HintData { AfterBattles: > 0 } h ? h.AfterBattles.ToString() : "", i => (i as HintData)?.AfterBattles ?? 0);
            yield return new Column("Highlight", 120, i => (i as HintData)?.Highlight ?? "", i => (i as HintData)?.Highlight ?? "");
            yield return new Column("Text", 320, Line, Line);
        }

        protected override IEnumerable<Issue> Audit(ScriptableObject item) => ProviderAudit.For(_issues, item);

        protected override void DrawPreview(ScriptableObject item)
        {
            if (item is HintData hint)
            {
                Box(hint.Title, hint.Text, Moment(hint), hint.Highlight);
                return;
            }
            var steps = ((TutorialData)item).Steps;
            for (int i = 0; i < steps.Count; i++)
                Box($"{i + 1}. {steps[i].Title}", steps[i].Text, Gate(steps[i]), steps[i].Highlight);
        }

        protected override void DrawSummary(IReadOnlyList<ScriptableObject> all)
        {
            EditorGUILayout.LabelField($"{all.Count(i => i is HintData)} hints, {all.Count(i => i is TutorialData)} tutorials.", EditorStyles.miniLabel);
            EditorGUILayout.LabelField($"Hints with no highlight: {all.Count(i => i is HintData h && string.IsNullOrEmpty(h.Highlight))}");
        }

        private static void Box(string title, string text, string moment, string highlight)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(text, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField(string.IsNullOrEmpty(highlight) ? moment : $"{moment} · lights {highlight}", EditorStyles.miniLabel);
            }
        }

        private static string Kind(ScriptableObject item) => item is HintData ? "Hint" : "Tutorial";

        private static string When(ScriptableObject item) =>
            item is HintData hint ? Moment(hint) : $"{((TutorialData)item).Steps.Count} steps";

        private static string Line(ScriptableObject item) =>
            item is HintData hint ? hint.Text ?? "" : ((TutorialData)item).Steps.FirstOrDefault()?.Text ?? "";

        private static string Moment(HintData hint) =>
            hint.Trigger is AllyPassiveFiresTrigger { Ally: { } ally }
                ? $"{ally.AllyName} fires"
                : TypeLabel(hint.Trigger, "Trigger");

        private static string Gate(TutorialStep step) => TypeLabel(step.Gate, "Gate");

        private static string TypeLabel(object value, string suffix) =>
            value == null ? "—" : ObjectNames.NicifyVariableName(value.GetType().Name.Replace(suffix, ""));
    }
}
