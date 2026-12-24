using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// One encounter's availability window in an <see cref="EncounterPoolData"/>: which days
    /// it can appear on, and how likely it is relative to everything else eligible that day.
    /// </summary>
    [Serializable]
    public class EncounterPoolEntry
    {
        [Required("Blank rows can never be drawn — pick an encounter or delete the row.")]
        [AssetsOnly]
        [TableColumnWidth(190)]
        [SerializeField]
        private EncounterData _encounter;

        [Tooltip("First day this can appear, inclusive.")]
        [MinValue(1)]
        [TableColumnWidth(70, Resizable = false)]
        [SerializeField]
        private int _firstDay = 1;

        [Tooltip("Last day this can appear, inclusive. 0 means no end — available forever.")]
        [MinValue(0)]
        [TableColumnWidth(70, Resizable = false)]
        [SerializeField]
        private int _lastDay;

        [Tooltip(
            "Per-pool override for this encounter's draw weight.\n"
                + "Leave at -1 to inherit EncounterData.DropWeight — the normal case. Set a "
                + "value only when this encounter should be rarer or commoner in THIS pool "
                + "than it is by default. 0 disables it here without removing the row."
        )]
        [ValidateInput(
            "@_weight != 0f || _guaranteed",
            "Weight 0 and not guaranteed — this row can never be drawn.",
            InfoMessageType.Warning
        )]
        [TableColumnWidth(80, Resizable = false)]
        [SerializeField]
        private float _weight = InheritWeight;

        /// <summary>Sentinel for "_weight is unset, inherit from the encounter".</summary>
        // ponytail: negative sentinel rather than a bool + ShowIf pair. One field, and the
        // tooltip carries the meaning. Swap to the toggle if designers keep typing 0 for
        // "default" and silently disabling rows.
        public const float InheritWeight = -1f;

        [Tooltip("Once drawn, never offered again this run.")]
        [TableColumnWidth(60, Resizable = false)]
        [SerializeField]
        private bool _oncePerRun = true;

        [Tooltip(
            "Always appears on every day in its window, ahead of the random picks.\n"
                + "This is how a day-7 boss or a day-1 opener is made certain — a weight alone "
                + "only makes it likely, and 'likely' is not a structure you can design around.\n"
                + "With Once Per Run, it appears as soon as its requirements hold, even partway through a day."
        )]
        [TableColumnWidth(60, Resizable = false)]
        [SerializeField]
        private bool _guaranteed;

        [Tooltip(
            "Takes over the day: while any Exclusive row can appear, only Exclusive rows are offered.\n"
                + "This is how the scripted Day 1 keeps the normal locations off the map. Gate it with "
                + "requirements, or it takes over every run."
        )]
        [ValidateInput(
            "@!_exclusive || _requirements.Count > 0",
            "Exclusive with no requirements: every run loses its normal locations on these days."
        )]
        [TableColumnWidth(60, Resizable = false)]
        [SerializeField]
        private bool _exclusive;

        [Tooltip(
            "Stays off the morning map and appears at the encounter's own opening time, for a player who still has "
                + "hours left. Give the encounter an opening time well into the day.\n"
                + "The pool's Late Stops Per Day caps how many of these a day gets."
        )]
        [TableColumnWidth(50, Resizable = false)]
        [SerializeField]
        private bool _late;

        // Two [SerializeReference] lists in a table row make every row as tall as its longest
        // requirement list, and most rows have none. Folded into one collapsed column, whose
        // header reads the dependencies back so a shut row still says whether it has any.
        [FoldoutGroup("$DependencyLabel", Expanded = false)]
        [TableColumnWidth(230)]
        [Tooltip(
            "Hard gate: ALL must hold or this encounter can't appear at all.\n"
                + "Use for \"B only exists once you've done A\"."
        )]
        [SerializeReference]
        [SerializeField]
        private List<RunRequirement> _requirements = new List<RunRequirement>();

        [FoldoutGroup("$DependencyLabel")]
        [Tooltip(
            "Soft nudge: when ALL of these hold, the draw weight is multiplied by Boost "
                + "Multiplier. The encounter stays available either way.\n"
                + "Use for \"A makes B more likely\"."
        )]
        [SerializeReference]
        [SerializeField]
        private List<RunRequirement> _boostIf = new List<RunRequirement>();

        [FoldoutGroup("$DependencyLabel")]
        [Tooltip("Weight multiplier applied when every Boost If condition holds.")]
        [Min(0f)]
        [SerializeField]
        private float _boostMultiplier = 2f;

        /// <summary>
        /// Header for the collapsed dependency group. Naming the count is the whole point — a
        /// folded row must still admit it is gated, or closing the group hides the one field
        /// that decides whether the encounter can appear at all.
        /// </summary>
        private string DependencyLabel
        {
            get
            {
                int gates = _requirements?.Count ?? 0;
                int boosts = _boostIf?.Count ?? 0;
                if (gates == 0 && boosts == 0)
                    return "Dependencies — none";
                return $"Dependencies — {gates} gate{(gates == 1 ? "" : "s")}, "
                    + $"{boosts} boost{(boosts == 1 ? "" : "s")}";
            }
        }

        public EncounterData Encounter => _encounter;

#if UNITY_EDITOR
        /// <summary>Editor-only wiring for the pool's "New Event/Battle" buttons.</summary>
        internal void EditorSetEncounter(EncounterData encounter) => _encounter = encounter;
#endif

        public int FirstDay => _firstDay;
        public int LastDay => _lastDay;
        public bool OncePerRun => _oncePerRun;
        public bool Guaranteed => _guaranteed;
        public bool Exclusive => _exclusive;
        public bool Late => _late;

        /// <summary>True when this row is inheriting rather than overriding its weight.</summary>
        public bool InheritsWeight => _weight < 0f;

        /// <summary>
        /// The weight actually used when drawing: this row's override, or the encounter's own
        /// <see cref="EncounterData.DropWeight"/> when left unset. Zero when no encounter is
        /// assigned, so a blank row can never be drawn.
        /// </summary>
        public float ResolvedWeight =>
            _encounter == null ? 0f
            : InheritsWeight ? _encounter.DropWeight
            : _weight;

        /// <summary>
        /// Stable key for "already seen this" — the encounter's serialized GUID, so renaming
        /// or moving the asset doesn't reset its visited state.
        /// </summary>
        public string Id => _encounter != null ? _encounter.ID : null;

        /// <summary>True when every hard requirement holds. A null state skips the check.</summary>
        public bool RequirementsMet(RunState state)
        {
            if (state == null)
                return true;
            foreach (var req in _requirements)
                if (req != null && !req.IsMet(state))
                    return false;
            return true;
        }

        /// <summary>True when every boost condition holds — and there is at least one.</summary>
        public bool BoostActive(RunState state)
        {
            if (state == null || _boostIf.Count == 0)
                return false;
            foreach (var req in _boostIf)
                if (req != null && !req.IsMet(state))
                    return false;
            return true;
        }

        /// <summary>
        /// Draw weight for this run's current state: <see cref="ResolvedWeight"/>, multiplied
        /// when the boost conditions hold.
        /// </summary>
        public float WeightFor(RunState state) =>
            BoostActive(state) ? ResolvedWeight * _boostMultiplier : ResolvedWeight;

        /// <summary>
        /// True when this entry's window covers <paramref name="day"/> and its requirements hold.
        /// A guaranteed entry ignores weight — it isn't competing for a slot, so authoring one
        /// with weight 0 (a reasonable thing to assume) must not silently remove it.
        /// </summary>
        /// <param name="state">
        /// Null means "no run to test against", which skips requirement checks so edit-time
        /// tooling can show every authored entry rather than an empty board.
        /// </param>
        public bool IsEligibleOn(int day, RunState state = null) =>
            _encounter != null
            && (_guaranteed || ResolvedWeight > 0f)
            && day >= _firstDay
            && (_lastDay <= 0 || day <= _lastDay)
            && RequirementsMet(state);

        /// <summary>True when this entry gates or boosts on anything — used by tooling.</summary>
        public bool HasDependencies => _requirements.Count > 0 || _boostIf.Count > 0;

        public IReadOnlyList<RunRequirement> Requirements => _requirements;
        public IReadOnlyList<RunRequirement> BoostIf => _boostIf;
        public float BoostMultiplier => _boostMultiplier;

        /// <summary>Human-readable dependency summary for tooling.</summary>
        public string DescribeDependencies()
        {
            var parts = new List<string>();
            foreach (var r in _requirements)
                if (r != null)
                    parts.Add($"needs {r.GetDescription()}");
            foreach (var r in _boostIf)
                if (r != null)
                    parts.Add($"×{_boostMultiplier:0.##} if {r.GetDescription()}");
            return string.Join(", ", parts);
        }
    }

    /// <summary>
    /// The set of encounters a run can draw from, with per-entry day windows and weights.
    /// Replaces hand-placing every location: a day's offering is drawn from whatever is
    /// eligible that day.
    ///
    /// Draws are **deterministic from (seed, day)** — the same seed always produces the same
    /// campaign, which is what makes a seed shareable and a bug reproducible. Uses its own
    /// <see cref="System.Random"/> rather than <c>RandomHelper</c>/<c>UnityEngine.Random</c>
    /// on purpose: seeding the campaign must not perturb battle RNG, and vice versa.
    ///
    /// Author the entries here; visualise the day windows via Crookedile → Encounter Designer.
    ///
    /// Create via: Assets → Create → Crookedile → Campaign → Encounter Pool
    /// </summary>
    [CreateAssetMenu(
        menuName = "Crookedile/Campaign/Encounter Pool",
        fileName = "New Encounter Pool"
    )]
    public class EncounterPoolData : ScriptableObject
    {
        // Coverage is the failure this asset is prone to and the one you cannot see by reading
        // the rows: a day with nothing eligible hands the player an empty map. On the field
        // rather than the class — Odin resolves @Method() against the declaring instance here.
        [Title("Pool", "$PoolSummary", TitleAlignments.Split)]
        [InfoBox(
            "@CoverageWarning()",
            InfoMessageType.Error,
            VisibleIf = "@!string.IsNullOrEmpty(CoverageWarning())"
        )]
        [Tooltip("How many days the campaign runs. Drives the Gantt view's column count.")]
        [PropertyRange(1, 30)]
        [LabelWidth(120)]
        [PropertyOrder(0)]
        [SerializeField]
        private int _days = 7;

        [Tooltip("Minimum distinct event choices offered per day; some will be skipped due to time and the visit limit.")]
        [MinValue(1)]
        [SerializeField]
        private int _eventsOfferedPerDay = 6;

        [Tooltip(
            "Fewest fights offered each morning, one number per day starting with Day 1. Days past the end of the "
                + "list have no minimum. Fights drawn as ordinary locations count toward it."
        )]
        [SerializeField]
        private List<int> _battlesOfferedByDay = new List<int>();

        [Tooltip(
            "Chance that a shop is open each day, one number (0 to 1) per day starting with Day 1. 1 is certain; days "
                + "past the end of the list have none. The shop is picked by weight from that day's shop rows."
        )]
        [SerializeField]
        private List<float> _shopChanceByDay = new List<float>();

        [Tooltip("Most Late rows that appear in one day: each day rolls from 1 to this. 0 turns them off.")]
        [MinValue(0)]
        [SerializeField]
        private int _lateStopsPerDay = 2;

        /// <summary>
        /// The shape of the pool in one line, beside the title: what a designer opening this
        /// asset wants to know before reading any row. Counts entries rather than rows drawn,
        /// so a paged table doesn't hide the total.
        /// </summary>
        private string PoolSummary
        {
            get
            {
                int rows = _entries?.Count ?? 0;
                if (rows == 0)
                    return $"{_days} days · empty";

                int guaranteed = 0;
                int gated = 0;
                int blank = 0;
                foreach (var entry in _entries)
                {
                    if (entry == null || entry.Encounter == null)
                    {
                        blank++;
                        continue;
                    }
                    if (entry.Guaranteed)
                        guaranteed++;
                    if (entry.HasDependencies)
                        gated++;
                }

                string summary = $"{_days} days · {rows} entries · {guaranteed} guaranteed · {gated} gated";
                return blank == 0 ? summary : $"{summary} · ⚑ {blank} blank";
            }
        }

        // A pool outgrows one screen fast. Paging keeps the table a fixed height instead of a
        // page you scroll the whole inspector to get past, and the scroll view caps a page that
        // still runs long once a few rows open their dependency groups.
        [Title("Entries", "Day window, weight, and what gates it", TitleAlignments.Split)]
        [PropertyOrder(20)]
        [TableList(
            ShowPaging = true,
            NumberOfItemsPerPage = 12,
            DrawScrollView = true,
            MaxScrollViewHeight = 460,
            AlwaysExpanded = false
        )]
        [SerializeField]
        private List<EncounterPoolEntry> _entries = new List<EncounterPoolEntry>();

        [Tooltip("District road network and start-of-day clock. Blank keeps encounters local at 08:00.")]
        [InlineEditor]
#if UNITY_EDITOR
        [InlineButton(nameof(CreateTravelNetwork), "New")]
#endif
        [SerializeField]
        private CampaignTravelData _travel;

        public CampaignTravelData Travel
        {
            get { return _travel; }
        }

        public int Days => _days;
        public int EventsOfferedPerDay => Mathf.Max(1, _eventsOfferedPerDay);

        /// <summary>Fewest fights the morning of <paramref name="day"/> offers.</summary>
        public int BattlesOfferedOn(int day) =>
            day >= 1 && day <= _battlesOfferedByDay.Count ? Mathf.Max(0, _battlesOfferedByDay[day - 1]) : 0;

        /// <summary>Chance, 0 to 1, that a shop is open on <paramref name="day"/>.</summary>
        public float ShopChanceOn(int day) =>
            day >= 1 && day <= _shopChanceByDay.Count ? Mathf.Clamp01(_shopChanceByDay[day - 1]) : 0f;

        public IReadOnlyList<EncounterPoolEntry> Entries => _entries;

        /// <summary>
        /// Days with nothing eligible, as an inspector warning. Empty string when the week is
        /// covered. Requirements are skipped (no run to test against), so this is the optimistic
        /// reading — a day named here is empty even before gates narrow it.
        /// </summary>
        private string CoverageWarning()
        {
            var empty = new List<int>();
            var shortEventSlates = new List<int>();
            var shortBattleSlates = new List<int>();
            var shoplessDays = new List<int>();
            for (int day = 1; day <= _days; day++)
            {
                bool any = false;
                var eventIds = new HashSet<string>();
                var battleIds = new HashSet<string>();
                foreach (var entry in EligibleOn(day))
                {
                    any = true;
                    if (entry.Encounter is BattleEncounterData)
                        battleIds.Add(entry.Id);
                    if (entry.Encounter is EventEncounterData { EndsDay: false })
                    {
                        eventIds.Add(entry.Id);
                    }
                }
                if (!any)
                    empty.Add(day);
                if (eventIds.Count < EventsOfferedPerDay)
                    shortEventSlates.Add(day);
                if (battleIds.Count < BattlesOfferedOn(day))
                    shortBattleSlates.Add(day);
                if (ShopChanceOn(day) > 0f && !EligibleOn(day).Any(entry => entry.Encounter is ShopEncounterData))
                    shoplessDays.Add(day);
            }

            var warnings = new List<string>();
            if (empty.Count > 0)
                warnings.Add(
                    $"Nothing is eligible on day{(empty.Count > 1 ? "s" : "")} "
                        + $"{string.Join(", ", empty)} — the player gets an empty map. Widen a "
                        + "Last Day, or add an entry with no end day."
                );
            if (shortEventSlates.Count > 0)
                warnings.Add(
                    $"Fewer than {EventsOfferedPerDay} distinct events are eligible on day{(shortEventSlates.Count > 1 ? "s" : "")} "
                        + $"{string.Join(", ", shortEventSlates)} — the day cannot roll its full event slate."
                );
            if (shortBattleSlates.Count > 0)
                warnings.Add(
                    $"Fewer fights are eligible than Battles Offered By Day asks for on day{(shortBattleSlates.Count > 1 ? "s" : "")} "
                        + $"{string.Join(", ", shortBattleSlates)}."
                );
            if (shoplessDays.Count > 0)
                warnings.Add(
                    $"Shop Chance By Day asks for a shop on day{(shoplessDays.Count > 1 ? "s" : "")} "
                        + $"{string.Join(", ", shoplessDays)}, but no shop row is eligible."
                );
            var noReplacementEvents = Enumerable
                .Range(1, _days)
                .Where(day => EligibleOn(day).Count(entry =>
                    entry.Encounter is EventEncounterData { EndsDay: false }
                ) <= EventsOfferedPerDay)
                .ToList();
            if (noReplacementEvents.Count > 0)
                warnings.Add(
                    $"No extra event is eligible for replacement rolls on day{(noReplacementEvents.Count > 1 ? "s" : "")} "
                        + $"{string.Join(", ", noReplacementEvents)} — the starting slate has no reserve event."
                );
            return string.Join("\n", warnings);
        }

#if UNITY_EDITOR
        #region Authoring
        private void CreateTravelNetwork()
        {
            if (_travel != null)
            {
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Assign travel network");
            _travel = Crookedile.Utilities.AuthoringAssets.CreateBeside<CampaignTravelData>(this, "Campaign Travel");
            UnityEditor.Undo.RegisterCreatedObjectUndo(_travel, "Create travel network");
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }

        // Creates the asset, adds its pool row, and selects it — one click instead of a trip
        // through the Project window.

        [PropertyOrder(10)]
        [ButtonGroup("New")]
        [Button("New Event", ButtonSizes.Medium)]
        private void CreateEventEncounter() => CreateEncounter<EventEncounterData>("New Event");

        [PropertyOrder(10)]
        [ButtonGroup("New")]
        [Button("New Battle", ButtonSizes.Medium)]
        private void CreateBattleEncounter() => CreateEncounter<BattleEncounterData>("New Battle");

        [PropertyOrder(10)]
        [ButtonGroup("New")]
        [Button("New Shop", ButtonSizes.Medium)]
        private void CreateShopEncounter() => CreateEncounter<ShopEncounterData>("New Shop");

        // Via the menu path, not a direct call: the Editor assembly references the runtime one,
        // never the reverse, so the window type isn't visible from here even under UNITY_EDITOR.
        [PropertyOrder(10)]
        [ButtonGroup("New")]
        [Button("Open Designer", ButtonSizes.Medium)]
        private void OpenDesigner() =>
            UnityEditor.EditorApplication.ExecuteMenuItem("Crookedile/Encounter Designer");

        private void CreateEncounter<T>(string baseName)
            where T : EncounterData
        {
            var encounter = Crookedile.Utilities.AuthoringAssets.CreateBeside<T>(this, baseName);

            var entry = new EncounterPoolEntry();
            entry.EditorSetEncounter(encounter);
            _entries.Add(entry);

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.Selection.activeObject = encounter;
        }

        #endregion
#endif

        #region Queries
        /// <summary>
        /// Every entry the morning of <paramref name="day"/> can offer: its window covers the day and its
        /// requirements hold; only the <see cref="EncounterPoolEntry.Exclusive"/> ones while any of those is.
        /// Pass null for <paramref name="state"/> to ignore requirements (edit-time preview), which previews a
        /// normal day: no exclusive entries. <see cref="EncounterPoolEntry.Late"/> ones are in <see cref="LateOn"/>.
        /// </summary>
        public IEnumerable<EncounterPoolEntry> EligibleOn(int day, RunState state = null) =>
            Eligible(day, state, late: false);

        /// <summary>As <see cref="EligibleOn"/>, for the entries that appear later in the day.</summary>
        public IEnumerable<EncounterPoolEntry> LateOn(int day, RunState state = null) =>
            Eligible(day, state, late: true);

        private IEnumerable<EncounterPoolEntry> Eligible(int day, RunState state, bool late)
        {
            bool exclusive =
                state != null
                && _entries.Exists(e => e is { Exclusive: true } && e.IsEligibleOn(day, state));
            foreach (var entry in _entries)
                if (
                    entry != null
                    && entry.Late == late
                    && entry.Exclusive == exclusive
                    && entry.IsEligibleOn(day, state)
                )
                    yield return entry;
        }

        /// <summary>
        /// Guaranteed once-per-run encounters on offer right now that this run hasn't visited, including
        /// any whose requirements came true after the day was drawn.
        /// </summary>
        public IEnumerable<EncounterData> GuaranteedNow(RunState state)
        {
            foreach (var entry in EligibleOn(state.Day, state))
                if (entry.Guaranteed && entry.OncePerRun && !state.IsVisited(entry.Id))
                    yield return entry.Encounter;
        }

        /// <summary>
        /// Summed weight of everything the ordinary draw can pick on <paramref name="day"/>, so without shops
        /// (<see cref="DrawShop"/>). Zero means that day has nothing to offer — the failure the Gantt view exists
        /// to make visible.
        /// </summary>
        public float TotalWeightOn(int day, RunState state = null)
        {
            float total = 0f;
            foreach (var entry in EligibleOn(day, state))
                if (entry.Encounter is not ShopEncounterData)
                    total += entry.WeightFor(state);
            return total;
        }

        /// <summary>Rolls an available event for the current day when the map has no affordable event to offer.</summary>
        public EventEncounterData RollEventForDay(
            int day,
            int seed,
            RunState state = null,
            int rollIndex = 0,
            ICollection<string> excludeToday = null
        )
        {
            var candidates = new List<EncounterPoolEntry>();
            foreach (var entry in EligibleOn(day, state))
            {
                if (
                    entry.Encounter is not EventEncounterData { EndsDay: false }
                    || entry.OncePerRun && state != null && state.VisitedLocationIds.Contains(entry.Id)
                    || excludeToday != null && excludeToday.Contains(entry.Id)
                    || entry.WeightFor(state) <= 0f
                )
                    continue;
                if (state != null && !state.PlanVisit(entry.Encounter).CanEnter)
                    continue;
                candidates.Add(entry);
            }

            var rng = new System.Random(
                unchecked(seed * 397) ^ day ^ 0x45564E54 ^ (rollIndex * 7919)
            );
            return PickWeighted(candidates, rng, state)?.Encounter as EventEncounterData;
        }

        #endregion

        #region Drawing
        /// <summary>
        /// A morning's offering as the campaign draws it: <see cref="DrawForDay"/> with this pool's own event and
        /// fight minimums, then the day's shop if one is open. <see cref="DrawLateStops"/> draws the rest of the day.
        /// </summary>
        public List<EncounterData> DrawMorning(
            int day,
            int count,
            int seed,
            ICollection<string> exclude = null,
            RunState state = null
        )
        {
            var morning = DrawForDay(
                day,
                count,
                seed,
                exclude,
                state,
                EventsOfferedPerDay,
                EventsOfferedPerDay,
                BattlesOfferedOn(day)
            );
            var shop = DrawShop(day, seed, exclude, state);
            if (shop != null && !morning.Contains(shop))
                morning.Add(shop);
            return morning;
        }

        /// <summary>
        /// The shop open on <paramref name="day"/>, or null: <see cref="ShopChanceOn"/> decides whether one is, then
        /// weight decides which. Drawn on a stream of its own, on top of the day's other locations, so shops never
        /// take the place of a fight or an event.
        /// </summary>
        public EncounterData DrawShop(
            int day,
            int seed,
            ICollection<string> exclude = null,
            RunState state = null
        )
        {
            var rng = new System.Random(unchecked(seed * 397) ^ day ^ 0x53484F50);
            if (rng.NextDouble() >= ShopChanceOn(day))
                return null;
            var candidates = EligibleOn(day, state)
                .Where(entry => entry.Encounter is ShopEncounterData)
                .Where(entry => !(entry.OncePerRun && exclude != null && exclude.Contains(entry.Id)))
                .ToList();
            return PickWeighted(candidates, rng, state)?.Encounter;
        }

        /// <summary>
        /// The <see cref="EncounterPoolEntry.Late"/> encounters that will appear on <paramref name="day"/>, earliest
        /// opening first: every guaranteed one, then a weighted pick up to a count rolled for the day. Drawn on a
        /// stream of its own, so adding a late row never shifts a morning.
        /// </summary>
        public List<EncounterData> DrawLateStops(
            int day,
            int seed,
            ICollection<string> exclude = null,
            RunState state = null
        )
        {
            var candidates = LateOn(day, state)
                .Where(entry => !(entry.OncePerRun && exclude != null && exclude.Contains(entry.Id)))
                .ToList();
            var drawn = candidates.Where(entry => entry.Guaranteed).Select(entry => entry.Encounter).Distinct().ToList();

            var rng = new System.Random(unchecked(seed * 397) ^ day ^ 0x4C415445);
            int count = _lateStopsPerDay > 0 ? rng.Next(1, _lateStopsPerDay + 1) : 0;
            while (drawn.Count < count)
            {
                candidates.RemoveAll(entry => drawn.Contains(entry.Encounter));
                var pick = PickWeighted(candidates, rng, state);
                if (pick == null)
                    break;
                drawn.Add(pick.Encounter);
            }
            return drawn.OrderBy(encounter => encounter.OpeningMinute).ToList();
        }

        /// <summary>
        /// Draws up to <paramref name="count"/> distinct encounters for <paramref name="day"/>.
        /// Deterministic for a given <paramref name="seed"/> and day. Returns fewer than
        /// requested (possibly none) when the eligible set is too small — the caller decides
        /// whether that is a content bug or an acceptable quiet day. Shops come only from a guaranteed row here;
        /// <see cref="DrawShop"/> draws the rest.
        /// </summary>
        /// <param name="exclude">
        /// Ids already consumed this run (<c>RunState.VisitedLocationIds</c>). Only filters
        /// entries marked <see cref="EncounterPoolEntry.OncePerRun"/>.
        /// </param>
        /// <param name="state">
        /// The live run, used to evaluate dependency requirements and weight boosts. Null skips
        /// both, which is what edit-time previews want.
        /// </param>
        public List<EncounterData> DrawForDay(
            int day,
            int count,
            int seed,
            ICollection<string> exclude = null,
            RunState state = null,
            int maxEvents = int.MaxValue,
            int minimumEvents = 0,
            int minimumBattles = 0
        )
        {
            var drawn = new List<EncounterData>();
            maxEvents = Mathf.Max(0, maxEvents);
            // One RNG per (seed, day) rather than per draw: successive picks within a day walk
            // the same stream, so day N is reproducible without depending on day N-1 running first.
            var rng = new System.Random(unchecked(seed * 397) ^ day);
            var takenThisDay = new HashSet<string>();

            // Guaranteed entries come first and ignore `count` — a day-7 boss that got crowded
            // out by a full slate of random events would silently break the run's structure.
            foreach (var entry in EligibleOn(day, state))
            {
                if (!entry.Guaranteed)
                    continue;
                if (entry.OncePerRun && exclude != null && exclude.Contains(entry.Id))
                    continue;
                if (
                    entry.Encounter is EventEncounterData { EndsDay: false }
                    && drawn.Count(e => e is EventEncounterData { EndsDay: false }) >= maxEvents
                )
                    continue;
                if (!takenThisDay.Add(entry.Id))
                    continue;
                drawn.Add(entry.Encounter);
            }

            for (int i = drawn.Count; i < count; i++)
            {
                var pick = DrawOne(
                    day,
                    rng,
                    exclude,
                    takenThisDay,
                    state,
                    maxEvents,
                    only: encounter => encounter is not ShopEncounterData
                );
                if (pick == null)
                    break;
                takenThisDay.Add(pick.Id);
                drawn.Add(pick.Encounter);
            }

            // Fill the event slate after the general locations so non-event encounters retain their authored chance.
            for (
                int eventCount = drawn.Count(e => e is EventEncounterData { EndsDay: false });
                eventCount < Mathf.Min(minimumEvents, maxEvents);
                eventCount++
            )
            {
                var eventPick = DrawOne(
                    day,
                    rng,
                    exclude,
                    takenThisDay,
                    state,
                    maxEvents,
                    only: encounter => encounter is EventEncounterData { EndsDay: false }
                );
                if (eventPick == null)
                    break;
                takenThisDay.Add(eventPick.Id);
                drawn.Add(eventPick.Encounter);
            }

            // Fights last, so a pool with no fight minimum draws exactly the slate above.
            for (int battles = drawn.Count(e => e is BattleEncounterData); battles < minimumBattles; battles++)
            {
                var battlePick = DrawOne(
                    day,
                    rng,
                    exclude,
                    takenThisDay,
                    state,
                    maxEvents,
                    only: encounter => encounter is BattleEncounterData
                );
                if (battlePick == null)
                    break;
                takenThisDay.Add(battlePick.Id);
                drawn.Add(battlePick.Encounter);
            }

            // A boss day has no ending it at HQ: the day ends by facing the boss.
            if (drawn.Exists(e => e is BattleEncounterData { IsBoss: true }))
                drawn.RemoveAll(e => e is EventEncounterData { EndsDay: true });
            return drawn;
        }

        private EncounterPoolEntry DrawOne(
            int day,
            System.Random rng,
            ICollection<string> exclude,
            HashSet<string> takenThisDay,
            RunState state,
            int maxEvents,
            Predicate<EncounterData> only
        )
        {
            var candidates = new List<EncounterPoolEntry>();
            foreach (var entry in EligibleOn(day, state))
            {
                if (takenThisDay.Contains(entry.Id))
                    continue;
                if (!only(entry.Encounter))
                    continue;
                if (
                    entry.Encounter is EventEncounterData { EndsDay: false }
                    && (
                        maxEvents <= 0
                        || takenThisDay.Count(id =>
                            _entries.Exists(candidate =>
                                candidate != null
                                && candidate.Id == id
                                && candidate.Encounter is EventEncounterData { EndsDay: false }
                            )
                        ) >= maxEvents
                    )
                )
                    continue;
                if (entry.OncePerRun && exclude != null && exclude.Contains(entry.Id))
                    continue;
                candidates.Add(entry);
            }
            return PickWeighted(candidates, rng, state);
        }

        // One roll by weight; null, without touching the stream, when nothing has any.
        private static EncounterPoolEntry PickWeighted(
            List<EncounterPoolEntry> candidates,
            System.Random rng,
            RunState state
        )
        {
            float total = 0f;
            foreach (var entry in candidates)
                total += entry.WeightFor(state);
            if (candidates.Count == 0 || total <= 0f)
                return null;

            double roll = rng.NextDouble() * total;
            float running = 0f;
            foreach (var entry in candidates)
            {
                running += entry.WeightFor(state);
                if (roll <= running)
                    return entry;
            }
            return candidates[candidates.Count - 1]; // float drift guard
        }

        #endregion
    }
}
