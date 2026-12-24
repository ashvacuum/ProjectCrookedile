using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// A condition tested against the run — "has the player done X / got Y / reached Z".
    /// The primitive behind encounter dependencies: gating one encounter behind another,
    /// weighting one up once something has happened, and (later) greying out event options
    /// the player can't afford.
    ///
    /// Stored via <c>[SerializeReference]</c> so Odin renders a type-picker. To add a new
    /// condition: create a <c>[Serializable]</c> class inheriting this and implement
    /// <see cref="Check"/> and <see cref="GetDescription"/>.
    /// </summary>
    [Serializable]
    [InfoBox(
        "@$value == null ? \"(no condition chosen)\" : $value.EditorSafeDescription()",
        InfoMessageType.None
    )]
    public abstract class RunRequirement
    {
        [Tooltip("Invert this condition — met when it would otherwise fail.")]
        [SerializeField]
        private bool _negate;

        /// <summary>
        /// True when this condition holds for <paramref name="state"/>, honouring
        /// <c>_negate</c>. A null state means "no run to test against" and is treated as met,
        /// so edit-time tooling can preview content without a live run.
        /// </summary>
        public bool IsMet(RunState state) => state == null || Check(state) != _negate;

        /// <summary>The raw test, before negation. Implement this, not <see cref="IsMet"/>.</summary>
        protected abstract bool Check(RunState state);

        /// <summary>Human-readable summary, before negation.</summary>
        protected abstract string Describe();

        /// <summary>Human-readable summary including negation.</summary>
        public string GetDescription() => _negate ? $"NOT ({Describe()})" : Describe();

        /// <summary>The reason the player reads on a locked choice. Empty when it should stay unsaid.</summary>
        public virtual string GetPlayerText() => GetDescription();

        /// <summary>Exposed so the Encounter Designer can label an inverted edge.</summary>
        public bool Negated => _negate;

        /// <summary>Guarded wrapper for the inspector InfoBox — see <c>RunOutcome</c>.</summary>
        public string EditorSafeDescription()
        {
            try
            {
                return GetDescription();
            }
            catch (Exception e)
            {
                return $"(description error: {e.GetType().Name})";
            }
        }
    }

    /// <summary>
    /// The direct dependency: true once <see cref="_encounter"/> has been resolved this run.
    /// This is "the vigil only shows up after you've met the Fixer" — and, negated, "these two
    /// events are mutually exclusive".
    /// </summary>
    [Serializable]
    public class HasVisitedEncounter : RunRequirement
    {
        [SerializeField]
        private EncounterData _encounter;

        /// <summary>The gating encounter. Exposed so the dependency graph can draw the edge.</summary>
        public EncounterData Encounter => _encounter;

        protected override bool Check(RunState state) =>
            _encounter != null && state.IsVisited(_encounter.ID);

        protected override string Describe() =>
            _encounter != null ? $"visited {Label(_encounter)}" : "visited (NONE SET)";

        /// <summary>
        /// Display label for an encounter: its DisplayName, or the asset name while that's still
        /// blank. Public because the editor assembly draws it and can't see internals.
        /// </summary>
        public static string Label(EncounterData e) =>
            e == null ? "(none)"
            : string.IsNullOrEmpty(e.DisplayName) ? e.name
            : e.DisplayName;
    }

    /// <summary>
    /// True once <see cref="SetFlagOutcome"/> has set <see cref="_flag"/> this run. The
    /// choice-level counterpart to <see cref="HasVisitedEncounter"/>: that one knows you were
    /// there, this one knows what you did.
    /// </summary>
    [Serializable]
    public class HasFlag : RunRequirement
    {
        [Tooltip("Must match the flag name on the SetFlagOutcome exactly (case-sensitive).")]
        [SerializeField]
        private string _flag;

        /// <summary>Exposed so the Encounter Designer can index who reads this flag.</summary>
        public string Flag => _flag;

        protected override bool Check(RunState state) => state.HasFlag(_flag);

        protected override string Describe() =>
            string.IsNullOrWhiteSpace(_flag) ? "flag (NONE SET)" : $"flag \"{_flag}\"";

        /// <summary>Unsaid: a flag's name is for designers.</summary>
        public override string GetPlayerText() => string.Empty;
    }

    /// <summary>
    /// True when this run started with a card unlocked. Reads the run's unlock snapshot, so
    /// something unlocked mid-run counts from the next run, like every other unlock.
    /// </summary>
    [Serializable]
    public class HasUnlocked : RunRequirement
    {
        [Tooltip("The card that must be unlocked.")]
        [SerializeField]
        private Cards.CardData _card;

        protected override bool Check(RunState state) =>
            _card != null
            && (
                !_card.IsUnlockable
                || !Unlocks.UnlockRules.LocksEnabled
                || state.UnlockedContent.Contains(_card.ID)
            );

        protected override string Describe() =>
            _card == null ? "unlocked (NONE SET)" : $"{_card.CardName} unlocked";
    }

    /// <summary>True when the run holds at least <see cref="_amount"/> Funds.</summary>
    [Serializable]
    public class FundsAtLeast : RunRequirement
    {
        [SerializeField]
        private int _amount = 50_000;

        protected override bool Check(RunState state) => state.Funds >= _amount;

        protected override string Describe() => $"Funds ≥ {NumberText.Pesos(_amount)}";
    }

    /// <summary>True when the run holds at least <see cref="_amount"/> Credibility.</summary>
    [Serializable]
    public class CredibilityAtLeast : RunRequirement
    {
        [SerializeField]
        private int _amount = 25;

        protected override bool Check(RunState state) => state.Credibility >= _amount;

        protected override string Describe() => $"Credibility ≥ {_amount}";
    }

    /// <summary>True when the run has acquired <see cref="_ally"/>.</summary>
    [Serializable]
    public class HasAlly : RunRequirement
    {
        [SerializeField]
        private AllyData _ally;

        protected override bool Check(RunState state) =>
            _ally != null && state.Allies.Contains(_ally);

        protected override string Describe() =>
            _ally != null ? $"has {_ally.AllyName}" : "has ally (NONE SET)";
    }

    /// <summary>
    /// True when the run is being played as <see cref="_origin"/>. The gate for class-specific
    /// content: an ally that only makes sense to a converter (a Faith Leader recruiting a
    /// sacristan) is offered by an encounter option carrying this, so the other two archetypes
    /// never see a reward built around statuses they don't apply.
    /// </summary>
    [Serializable]
    public class OriginIs : RunRequirement
    {
        [Tooltip("The archetype this content is for.")]
        [EnumToggleButtons]
        [SerializeField]
        private OriginType _origin = OriginType.FaithLeader;

        protected override bool Check(RunState state) => state.Origin == _origin;

        protected override string Describe() => $"playing as {_origin}";
    }

    /// <summary>
    /// Compares one of the profile's lifetime counters, as it stood when the run started: "this is their
    /// first run as this class". Starting the run counts, so a first run reads 1.
    /// </summary>
    [Serializable]
    public class ProfileCounterRequirement : RunRequirement
    {
        [Tooltip("The profile counter to read. Code bumps these; pick, don't invent.")]
        [ValueDropdown(nameof(CounterKeys))]
        [SerializeField]
        private string _counter = ProfileCounters.RunsStarted;

        [Tooltip(
            "Read the count for the class being played: Runs Started becomes this class's runs started. "
                + "Only counters that are also kept per class have one."
        )]
        [ValidateInput(
            "@!_forThisClass || CountsPerClass",
            "This counter isn't kept per class, so it would always read 0."
        )]
        [SerializeField]
        private bool _forThisClass;

        [SerializeField]
        private ComparisonType _comparison = ComparisonType.AtMost;

        [Min(0)]
        [SerializeField]
        private int _value = 1;

        private static IEnumerable<string> CounterKeys() => ProfileCounters.All();

        /// <summary>False when the class being played has no count of its own to read.</summary>
        public bool ReadsKnownCounter =>
            _forThisClass ? CountsPerClass : ProfileCounters.All().Contains(_counter);

        private bool CountsPerClass =>
            ProfileCounters.All().Contains(ProfileCounters.ForClass(_counter, OriginType.FaithLeader));

        protected override bool Check(RunState state)
        {
            string key = _forThisClass ? ProfileCounters.ForClass(_counter, state.Origin) : _counter;
            state.CountersAtStart.TryGetValue(key, out int count);
            return _comparison switch
            {
                ComparisonType.AtLeast => count >= _value,
                ComparisonType.AtMost => count <= _value,
                _ => count == _value,
            };
        }

        protected override string Describe()
        {
            string sign = _comparison switch
            {
                ComparisonType.AtLeast => "≥",
                ComparisonType.AtMost => "≤",
                _ => "=",
            };
            return $"{_counter.Replace('_', ' ')}{(_forThisClass ? " as this class" : "")} {sign} {_value}";
        }

        /// <summary>Unsaid: a lifetime count is for designers.</summary>
        public override string GetPlayerText() => string.Empty;
    }

    /// <summary>
    /// True from <see cref="_day"/> onwards. Overlaps with a pool entry's FirstDay, but works
    /// anywhere a requirement does — including as a boost condition or an option gate.
    /// </summary>
    [Serializable]
    public class DayAtLeast : RunRequirement
    {
        [Min(1)]
        [SerializeField]
        private int _day = 3;

        protected override bool Check(RunState state) => state.Day >= _day;

        protected override string Describe() => $"day ≥ {_day}";
    }

    /// <summary>True while the deck holds a card of this type: "there is a Scandal to bury".</summary>
    [Serializable]
    public class HasCardOfType : RunRequirement
    {
        [SerializeField]
        private CardType _type = CardType.Scandal;

        protected override bool Check(RunState state)
        {
            foreach (var card in state.Deck)
                if (card != null && card.CardType == _type)
                    return true;
            return false;
        }

        protected override string Describe() => $"a {_type} card in the deck";
    }

    /// <summary>True once the player knows a district at least this well: "Trusted shows exactly who can be bought".</summary>
    [Serializable]
    public class FamiliarityAtLeast : RunRequirement
    {
        [SerializeField]
        private Familiarity _tier = Familiarity.Acquainted;

        [Tooltip("The district to check. Empty checks the district the player is in, which suits event options.")]
        [SerializeField]
        private DistrictData _district;

        protected override bool Check(RunState state) =>
            state.StandingIn(_district != null ? _district : state.CurrentDistrict).Familiarity >= _tier;

        protected override string Describe() =>
            _district != null ? $"{_tier} in {_district.DisplayName}" : $"{_tier} here";
    }
}
