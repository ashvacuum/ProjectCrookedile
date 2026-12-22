using System.Collections.Generic;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.Battle;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>Where a run can get an ally (docs/allies.md §2).</summary>
    public enum AllyPool
    {
        Starting, // a class's innate passive, recruited by RunState.Create
        Story, // hand-wired to an event by RecruitAllyOutcome; never offered at random
        Elite, // offered after an elite win
        Boss, // offered after a boss win
        Shop, // hired for Funds at a shop's AllyCounter
    }

    /// <summary>
    /// Someone recruited into the campaign, who stays with the run and changes how battles play
    /// — the StS relic slot, framed as a person. Reuses <see cref="BattlePassive"/> the same way
    /// cards do (the class's starting ally is one too), so behaviour is data-authored.
    ///
    /// Wired end to end: <c>RecruitAllyOutcome</c> → <c>RunState.Allies</c> → <c>BattleManager</c>
    /// registers the passives each battle. Only content is missing.
    ///
    /// Create via: Assets → Create → Crookedile → Campaign → Ally
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Ally", fileName = "New Ally")]
    public class AllyData : ScriptableObject
    {
        [ReadOnly]
        [PropertyOrder(100)]
        [FoldoutGroup("Identity", Expanded = false)]
        [Tooltip("Unique identifier — the asset's own file GUID. Never edit by hand.")]
        [SerializeField]
        private string _id;

        [HorizontalGroup("Ally", 76)]
        [PreviewField(72, ObjectFieldAlignment.Left)]
        [HideLabel]
        [Tooltip("Their face. An ally is a person the player recruited, so show one.")]
        [SerializeField]
        private Sprite _icon;

        [VerticalGroup("Ally/Details")]
        [Required("An unnamed ally reads as a bug in the roster.")]
        [LabelText("Name")]
        [SerializeField]
        private string _allyName;

        [VerticalGroup("Ally/Details")]
        [Tooltip(
            "Flavour text shown to the player. Leave blank to fall back to the description "
                + "generated from the passives below, which is always accurate and never drifts."
        )]
        [TextArea(2, 4)]
        [SerializeField]
        private string _description;

        [VerticalGroup("Ally/Details")]
        [EnumToggleButtons]
        [SerializeField]
        private CardRarity _rarity = CardRarity.Basic;

        [VerticalGroup("Ally/Details")]
        [Tooltip("Where a run can get this ally. Elite and Boss allies are offered after those wins; Story allies only come from the event that names them.")]
        [EnumToggleButtons]
        [SerializeField]
        private AllyPool _pool = AllyPool.Story;

        [VerticalGroup("Ally/Details")]
        [Tooltip("On: only that class's runs can be offered this ally. Off: shared by every class.")]
        [LabelText("Class Ally")]
        [SerializeField]
        private bool _hasOrigin;

        [VerticalGroup("Ally/Details")]
        [ShowIf(nameof(_hasOrigin))]
        [Tooltip("The class whose pool this ally belongs to.")]
        [SerializeField]
        private OriginType _origin;

        [VerticalGroup("Ally/Details")]
        [ShowIf(nameof(_pool), AllyPool.Boss)]
        [Tooltip("This ally's upside comes with a political downside. Boss offers mix costly and pure allies.")]
        [SerializeField]
        private bool _hasCost;

        [LabelText("Battle Passives")]
        [Tooltip("Battle abilities this ally grants. Same hierarchy as card/origin passives; overworld abilities are authored separately below.")]
        [ValidateInput(
            "@HasOverworldPassives || HasRecruitOutcomes || (_passives != null && _passives.Count > 0)",
            "No passives or on-recruit outcomes — recruiting this ally would change nothing.",
            InfoMessageType.Warning
        )]
        // Reads back what the passives below actually do, so a hand-written description can be
        // checked against the mechanics instead of being taken on trust.
        [InfoBox("@EditorSafeAutoDescription()", InfoMessageType.None)]
        [SerializeReference]
        [SerializeField]
        private List<BattlePassive> _passives = new List<BattlePassive>();

        [Title("Overworld passives")]
        [Tooltip("Persistent overworld abilities while this ally is recruited. Add a passive type with Odin's picker and edit its settings inline.")]
        [SerializeReference]
        [SerializeField]
        private List<OverworldPassive> _overworldPassives = new List<OverworldPassive>();

        [Title("On recruit")]
        [Tooltip("Applied once, the moment a run recruits this ally (event, elite or boss reward). Not applied to starting allies or when a save loads.")]
        [SerializeReference]
        [SerializeField]
        private List<RunOutcome> _onRecruit = new List<RunOutcome>();

        public IReadOnlyList<RunOutcome> OnRecruit => _onRecruit;

        public bool HasRecruitOutcomes => _onRecruit != null && _onRecruit.Exists(o => o != null);

        public IReadOnlyList<OverworldPassive> OverworldPassives
        {
            get { return _overworldPassives; }
        }

        public bool HasOverworldPassives
        {
            get
            {
                if (_overworldPassives != null)
                {
                    foreach (var passive in _overworldPassives)
                    {
                        if (passive != null)
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }

        public string Id => _id;
        public string AllyName => _allyName;
        public Sprite Icon => _icon;
        public CardRarity Rarity => _rarity;
        public AllyPool Pool => _pool;

        /// <summary>The class this ally belongs to; null for a shared ally.</summary>
        public OriginType? Origin => _hasOrigin ? _origin : (OriginType?)null;

        public bool HasCost => _hasCost;

        public bool HasAuthoredDescription => !string.IsNullOrWhiteSpace(_description);
        public IReadOnlyList<BattlePassive> Passives => _passives;

        /// <summary>
        /// What this ally does, assembled from its passives. Generated rather than typed, so it
        /// cannot drift from the mechanics the way a hand-written line does the moment a passive
        /// is retuned.
        /// </summary>
        public string AutoDescription
        {
            get
            {
                var parts = new List<string>();
                if (_passives != null)
                {
                    foreach (var passive in _passives)
                    {
                        if (passive != null)
                        {
                            parts.Add(passive.GetDescription());
                        }
                    }
                }

                if (_overworldPassives != null)
                {
                    foreach (var passive in _overworldPassives)
                    {
                        if (passive != null)
                        {
                            parts.Add(passive.GetDescription());
                        }
                    }
                }

                if (_onRecruit != null)
                    foreach (var outcome in _onRecruit)
                        if (outcome != null)
                            parts.Add($"On recruit: {outcome.GetDescription()}");

                return parts.Count == 0 ? "Does nothing yet." : KeywordGlossary.Strip(string.Join("\n", parts));
            }
        }

        /// <summary>
        /// Shown to the player: the authored flavour when there is any, the generated mechanical
        /// description otherwise — so an ally is never described as nothing at all.
        /// </summary>
        public string Description =>
            string.IsNullOrWhiteSpace(_description) ? AutoDescription : _description;

#if UNITY_EDITOR
        /// <summary>
        /// Guarded wrapper for the inspector InfoBox — one half-authored passive must not break
        /// the whole asset's inspector. Same affordance as RunOutcome's.
        /// </summary>
        private string EditorSafeAutoDescription()
        {
            try
            {
                return AutoDescription;
            }
            catch (System.Exception e)
            {
                return $"(description error: {e.GetType().Name})";
            }
        }
#endif

#if UNITY_EDITOR
        /// <summary>Keeps <see cref="_id"/> equal to the asset's file GUID, as EncounterData does.</summary>
        private void OnValidate()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(path))
                return; // in-memory instance (tests, runtime) — keep whatever it has

            string assetGuid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(assetGuid) || _id == assetGuid)
                return;

            _id = assetGuid;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
