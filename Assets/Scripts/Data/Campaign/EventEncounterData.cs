using System;
using System.Collections.Generic;
using Crookedile.Data.Localization;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// One choice the player can pick in an event: a button label, the outcomes it applies,
    /// and the text shown afterwards so the choice reads as a consequence rather than a
    /// silent stat change.
    /// </summary>
    [Serializable]
    // Draws in place rather than behind a foldout: an option is its label plus what it does,
    // and hiding the second half behind a click is how outcomes get forgotten.
    [InlineProperty]
    public class EventOption
    {
        // Set by EventEncounterData.OnValidate. Translations hang off it, so it never changes once set.
        [HideInInspector]
        [SerializeField]
        private string _optionId;

        [Tooltip("Button text, e.g. \"Take the envelope\".")]
        [SerializeField]
        private string _label;

        [Tooltip("Shown after this option is chosen, before returning to the map. Optional.")]
        [TextArea(2, 4)]
        [SerializeField]
        private string _resultText;

        [Tooltip(
            "Conditions for this option to be pickable. ALL must hold.\n"
                + "Unmet options are shown disabled with the reason, never hidden — seeing the "
                + "door you can't open is most of what makes a gate interesting."
        )]
        [SerializeReference]
        [SerializeField]
        private List<RunRequirement> _requirements = new List<RunRequirement>();

        [Tooltip("Everything this choice does to the run. Applied in order, all of them.")]
        [SerializeReference]
        [SerializeField]
        private List<RunOutcome> _outcomes = new List<RunOutcome>();

        /// <summary>Unique within its event, whatever order the options are in.</summary>
        public string ID => _optionId;
        public string Label => _label;
        public string ResultText => _resultText;
        public IReadOnlyList<RunOutcome> Outcomes => _outcomes;
        public IReadOnlyList<RunRequirement> Requirements => _requirements;

        /// <summary>
        /// True when every requirement holds and the player can pay what the option charges. A null state passes
        /// (edit-time preview).
        /// </summary>
        public bool IsAvailable(RunState state)
        {
            if (state == null)
                return true;
            foreach (var req in _requirements)
                if (req != null && !req.IsMet(state))
                    return false;
            return state.Funds >= PriceIn(state);
        }

        private int PriceIn(RunState state)
        {
            int price = 0;
            foreach (var outcome in _outcomes)
                price += outcome?.PriceIn(state) ?? 0;
            return price;
        }

        /// <summary>
        /// What the player reads under this option before choosing: why it is locked, or the extra time it takes and
        /// any terms its outcomes state up front. Null when there is nothing to say. Payoffs are never listed here.
        /// </summary>
        public string DescribeForChoice(RunState state)
        {
            if (IsAvailable(state))
            {
                int minutes = 0;
                var terms = new List<string>();
                foreach (var outcome in _outcomes)
                {
                    if (outcome is SpendTimeOutcome time)
                        minutes += time.Minutes;
                    string said = outcome?.GetTerms(state);
                    if (!string.IsNullOrEmpty(said))
                        terms.Add(said);
                }
                if (minutes > 0)
                    terms.Add(SpendTimeOutcome.Describe(minutes));
                return terms.Count > 0 ? string.Join(" · ", terms) : null;
            }

            var needs = new List<string>();
            foreach (var req in _requirements)
            {
                string need = req?.GetPlayerText();
                if (!string.IsNullOrEmpty(need))
                    needs.Add(need);
            }
            int price = PriceIn(state);
            if (state.Funds < price)
                needs.Add(NumberText.Pesos(price));
            return needs.Count > 0 ? $"Needs {string.Join(" + ", needs)}" : "Not available yet";
        }

        /// <summary>
        /// Applies every outcome to <paramref name="state"/>. Null entries are skipped —
        /// a freshly-added inspector row is null until a type is picked, and a half-authored
        /// event must not throw at runtime.
        /// </summary>
        public void Apply(RunState state)
        {
            if (state == null)
                return;
            foreach (var outcome in _outcomes)
                outcome?.Apply(state);
        }

        /// <summary>Joined designer-facing outcome descriptions, for logs. Players read <see cref="RunOutcome.GetPlayerText"/>.</summary>
        public string DescribeOutcomes()
        {
            var parts = new List<string>();
            foreach (var outcome in _outcomes)
                if (outcome != null)
                    parts.Add(outcome.GetDescription());
            return string.Join(", ", parts);
        }

#if UNITY_EDITOR
        internal void AssignId() => _optionId = Guid.NewGuid().ToString("N").Substring(0, 8);
#endif
    }

    /// <summary>
    /// A campaign-map location that opens a dialogue panel instead of loading a battle:
    /// body text plus a list of <see cref="EventOption"/>s, each mutating the run.
    ///
    /// Deliberately has no battle handoff and no requirement gating yet — see
    /// docs/campaign-build-checklist.md M2 for where those slot in. Being a plain
    /// <see cref="EncounterData"/> means it drops into an encounter pool unchanged
    /// whenever randomised/per-day encounter selection gets built.
    ///
    /// Create via: Assets → Create → Crookedile → Campaign → Event Encounter
    /// </summary>
    [CreateAssetMenu(
        menuName = "Crookedile/Campaign/Event Encounter",
        fileName = "New Event Encounter"
    )]
    public class EventEncounterData : EncounterData
    {
        [Tooltip(
            "The dialogue shown in the event panel. This is the scene text — the inherited "
                + "Blurb is the short line shown on the map before the player commits."
        )]
        [TextArea(4, 10)]
        [SerializeField]
        private string _body;

        [Tooltip("Choices offered. At least one, or the player can't leave the panel.")]
        [ListDrawerSettings(ShowFoldout = true, ListElementLabelName = nameof(EventOption.Label))]
        [SerializeField]
        private List<EventOption> _options = new List<EventOption>();

        public override string LocKind => "event";

        public string Body => _body;

        /// <summary>The scene text in the current language.</summary>
        public string LocalizedBody => Loc.Asset(LocKind, ID, "body", _body);

        /// <summary>An option's button text in the current language.</summary>
        public string LabelOf(EventOption option) =>
            Loc.Asset(LocKind, ID, OptionField(option, "label"), option.Label);

        /// <summary>An option's result text in the current language.</summary>
        public string ResultTextOf(EventOption option) =>
            Loc.Asset(LocKind, ID, OptionField(option, "result"), option.ResultText);

        /// <summary>The field part of an option's text key: "option.&lt;optionId&gt;.label".</summary>
        public static string OptionField(EventOption option, string field) => $"option.{option.ID}.{field}";

        public IReadOnlyList<EventOption> Options => _options;

        /// <summary>
        /// An HQ-like stop: every option ends the day. The daily draw leaves these off the map
        /// while a boss is on offer.
        /// </summary>
        public bool EndsDay
        {
            get
            {
                if (_options.Count == 0)
                    return false;
                foreach (var option in _options)
                    if (!EndsTheDay(option))
                        return false;
                return true;
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Gives every option an ID. A duplicated list row copies its source's, so the later of two alike
        /// gets a new one. Duplicating the whole event keeps them: keys also carry the event's own ID.
        /// </summary>
        protected override void OnValidate()
        {
            base.OnValidate();
            var seen = new HashSet<string>();
            foreach (var option in _options)
            {
                if (option == null || (!string.IsNullOrEmpty(option.ID) && seen.Add(option.ID)))
                    continue;
                do
                    option.AssignId();
                while (!seen.Add(option.ID));
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }
#endif

        private static bool EndsTheDay(EventOption option)
        {
            if (option?.Outcomes == null)
                return false;
            foreach (var outcome in option.Outcomes)
                if (outcome is AdvanceDayOutcome)
                    return true;
            return false;
        }
    }
}
