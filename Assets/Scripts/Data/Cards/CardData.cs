using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Localization;
using Crookedile.Data.VFX;
using Crookedile.Gameplay.Battle;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// ScriptableObject containing all data for a single card in the CCG.
    /// Cards can have costs, effects, origin bonuses, and can be upgraded.
    /// IDs are auto-generated as GUIDs and should never be manually edited.
    /// </summary>
    [CreateAssetMenu(fileName = "New Card", menuName = "Crookedile/Cards/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Identity")]
        [HorizontalGroup("ID")]
        [ReadOnly]
        [HideLabel]
        [Tooltip("Unique identifier — the asset's own file GUID. Never edit by hand.")]
        [SerializeField]
        private string _id;

        [Tooltip("Display name of the card shown to players")]
        [SerializeField]
        private string _cardName;

        [Tooltip("Card type determines general behavior (Pressure, Rhetoric, Policy)")]
        [SerializeField]
        private CardType _cardType;

        [Tooltip("Rarity affects card acquisition chance and power level")]
        [SerializeField]
        private CardRarity _rarity;

        [Header("Visuals")]
        [Tooltip("Main artwork displayed on the front of the card")]
        [SerializeField]
        [PreviewField]
        private Sprite _artwork;

        [Button("Assign Unused Character Art")]
        [Tooltip("Picks a random Character_ sprite not already used by any other card.")]
        private void AssignUnusedCharacterArt()
        {
#if UNITY_EDITOR
            const string charDir = "Assets/Art/CCG Fantasy Game UI/Sprites/Characters";

            // Sprites already in use by every OTHER card.
            var used = new HashSet<string>();
            foreach (var cardGuid in UnityEditor.AssetDatabase.FindAssets("t:CardData"))
            {
                var card = UnityEditor.AssetDatabase.LoadAssetAtPath<CardData>(
                    UnityEditor.AssetDatabase.GUIDToAssetPath(cardGuid)
                );
                if (card == null || card == this || card._artwork == null)
                    continue;
                var sp = UnityEditor.AssetDatabase.GetAssetPath(card._artwork);
                if (!string.IsNullOrEmpty(sp))
                    used.Add(UnityEditor.AssetDatabase.AssetPathToGUID(sp));
            }

            // Character_ sprites not used by any other card.
            var candidates = new List<Sprite>();
            foreach (
                var guid in UnityEditor.AssetDatabase.FindAssets("t:Sprite", new[] { charDir })
            )
            {
                if (used.Contains(guid))
                    continue;
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (!System.IO.Path.GetFileName(path).StartsWith("Character_"))
                    continue;
                var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    candidates.Add(sprite);
            }

            if (candidates.Count == 0)
            {
                Debug.LogWarning($"[{name}] No unused Character_ sprites left in {charDir}.");
                return;
            }

            _artwork = candidates[Random.Range(0, candidates.Count)];
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[{name}] Assigned unused art: {_artwork.name}");
#endif
        }

        [FoldoutGroup("Description Override")]
        [ShowInInspector]
        [ReadOnly]
        [MultiLineProperty(4)]
        [PropertyTooltip(
            "Live preview of the auto-generated description (from the effect list). Fill the override below to replace it with something shorter."
        )]
        private string AutoDescriptionPreview
        {
            get
            {
                string text = KeywordGlossary.Strip(BuildEffectText(upgraded: false));
                return string.IsNullOrEmpty(text) ? "(no effects or passives)" : text;
            }
        }

        [FoldoutGroup("Description Override")]
        [ShowInInspector]
        [ReadOnly]
        [MultiLineProperty(4)]
        [ShowIf(
            "@(_upgradedEffects != null && _upgradedEffects.Count > 0) "
                + "|| (_upgradedPassives != null && _upgradedPassives.Count > 0) "
                + "|| _upgradedInnateRetain || _upgradedInnate"
        )]
        [PropertyTooltip("Live preview of what the UPGRADED variant of this card will read.")]
        private string UpgradedDescriptionPreview
        {
            get
            {
                string text = GetPreview(upgraded: true);
                return string.IsNullOrEmpty(text) ? "(same as base)" : text;
            }
        }

        [FoldoutGroup("Description Override")]
        [InfoBox(
            "Leave blank — description is auto-generated from card effects at runtime "
                + "(preview above). Only fill this when the auto-generated text is too long or unclear.",
            InfoMessageType.Info
        )]
        [Tooltip(
            "Optional shorter wording for the effects. {0}, {1}... are the numbers of the generated text in order, "
                + "so 'Sway {0}, or {1} if Behind' stays right after a retune and on the upgraded card. "
                + "In '{=0 {0}× your Glamour}' the 0 after = is the first scaled amount, which replaces the phrase in battle. "
                + "Retain, Innate, Allowance, Owed and the cost discount are added for you. Leave blank to auto-generate."
        )]
        [TextArea(2, 5)]
        [SerializeField]
        private string _description;

        [Tooltip("Wording for the upgraded card, when the upgrade changes more than numbers. Blank uses the one above.")]
        [TextArea(2, 5)]
        [SerializeField]
        private string _upgradedDescription;

        [Tooltip("Optional flavor text for storytelling and theme (e.g., 'A direct threat.')")]
        [TextArea(2, 3)]
        [SerializeField]
        private string _flavorText;

        [Header("Costs")]
        [Tooltip("List of resources required to play this card (₱, Lagay, Energy, etc.)")]
        [SerializeField]
        private List<CardCost> _costs = new List<CardCost>();

        [Tooltip(
            "Dynamic printed discount: the AP cost is reduced by 1 per unit of this context "
                + "value, LIVE (e.g. ReceptiveEnemyCount = costs 1 less per receptive enemy). "
                + "None = no dynamic discount."
        )]
        [SerializeField]
        private EffectContextValue _costReductionPerX = EffectContextValue.None;

        [Tooltip(
            "Costs 0 energy while this context value is 1 or more (Daddy's Money: PlayerBehind; "
                + "Spoiled Rotten: ThisCardAllowanceFull). None = never."
        )]
        [SerializeField]
        private EffectContextValue _freeWhile = EffectContextValue.None;

        [Header("Effects")]
        [Tooltip("Polymorphic effect list. Add effects via the + button.")]
        [SerializeReference]
        [SerializeField]
        private List<BattleEffect> _effects = new List<BattleEffect>();

        [Header("Card Passives")]
        [Tooltip(
            "Battle-scoped passives that fire on broad battle events (turn start, damage dealt, etc.) "
                + "for the entire battle regardless of card location in the deck.\n\n"
                + "Each entry has its own polymorphic trigger, optional conditions, and a list of "
                + "BattleEffects to execute. Add entries via the + button and use the type picker "
                + "to choose trigger and condition classes."
        )]
        [SerializeReference]
        [SerializeField]
        private List<BattlePassive> _passives = new List<BattlePassive>();

        #region Upgrade
        [FoldoutGroup("Upgrade")]
        [Tooltip("Is this card currently in its upgraded state?")]
        [SerializeField]
        private bool _isUpgraded = false;

        [FoldoutGroup("Upgrade")]
        [Tooltip("Overridden costs when this card is upgraded. If empty, base costs are used.")]
        [SerializeField]
        private List<CardCost> _upgradedCosts = new List<CardCost>();

        [FoldoutGroup("Upgrade")]
        [Tooltip("Overridden effects when this card is upgraded. If empty, base effects are used.")]
        [SerializeReference]
        [SerializeField]
        private List<BattleEffect> _upgradedEffects = new List<BattleEffect>();

        [FoldoutGroup("Upgrade")]
        [Tooltip(
            "Overridden battle-scoped passives when this card is upgraded. If empty, base passives are used."
        )]
        [SerializeReference]
        [SerializeField]
        private List<BattlePassive> _upgradedPassives = new List<BattlePassive>();

        [FoldoutGroup("Upgrade")]
        [Tooltip(
            "Overridden Innate Retain when this card is upgraded. Base retain is used otherwise."
        )]
        [SerializeField]
        private bool _upgradedInnateRetain = false;

        [FoldoutGroup("Upgrade")]
        [Tooltip("Overridden Innate when this card is upgraded. Base Innate is used otherwise.")]
        [SerializeField]
        private bool _upgradedInnate = false;

        #endregion

        #region Metadata
        [Header("Metadata")]
        [Tooltip("Tags for searching/filtering (e.g., 'violence', 'corruption', 'persuasion')")]
        [SerializeField]
        private List<string> _tags = new List<string>();

        [Tooltip(
            "Build fantasies this card supports (Convert / Agreeable / Underdog). Informational only: "
                + "never restricts drafting or play, and a card may serve several or none."
        )]
        [SerializeField]
        private CardFantasy _fantasies = CardFantasy.None;

        [Tooltip("Is this card included in starter decks?")]
        [SerializeField]
        private bool _isStarterCard = false;

        [Tooltip(
            "Locked until the profile unlocks it. Reward offers and random card gains skip it in "
                + "runs started before it was unlocked."
        )]
        [SerializeField]
        private bool _isUnlockable = false;

        [ShowIf("_isUnlockable")]
        [Tooltip(
            "How the profile unlocks this card. Empty: only an explicit grant from a campaign "
                + "event (UnlockContentOutcome) unlocks it."
        )]
        [SerializeReference]
        private Unlocks.UnlockCondition _unlockCondition;

        [Tooltip(
            "Generated in-game only (by effects, summons, events). Never offered by the reward "
                + "randomizer or any other acquisition pool."
        )]
        [SerializeField]
        private bool _isGeneratedOnly = false;

        [Tooltip(
            "If true, this card is never discarded at end of turn — it stays in hand until "
                + "played. A card property (like Unplayable), not an effect."
        )]
        [SerializeField]
        private bool _innateRetain = false;

        [Tooltip(
            "If true, this card starts every battle in your opening hand. A card property (like "
                + "Retain), not an effect."
        )]
        [SerializeField]
        private bool _innate = false;

        [Tooltip(
            "Allowance X (Nepo Baby, Trust Fund): the card starts each battle with this many "
                + "points, uses one each play and is refilled by Top Up. Effects read the count via "
                + "the ThisCardAllowance context value. 0 = no Allowance."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _allowance = 0;

        [Tooltip(
            "Owed (Nepo Baby): when an effect discards this card (Skim, choose-to-discard, "
                + "redraw), it plays itself for free. The end-of-turn discard doesn't count."
        )]
        [SerializeField]
        private bool _owed = false;

        [Tooltip(
            "Latch X (Scandals): while the player holds this card, every enemy hit lands X harder. What they hold "
                + "when their turn ends counts through the enemy turn. 0 = no Latch."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _latch = 0;

        [Header("VFX")]
        [Tooltip(
            "VFX played when this card is used. Leave null for no card VFX.\n"
                + "Add an 'ApplyEffects' AnimationEvent at the hit frame to resolve damage in sync with the animation."
        )]
        [SerializeField]
        private VFXEvent _cardVFX;

        #endregion

        #region Configuration Tracking
        [FoldoutGroup("Configuration")]
        [InfoBox(
            "Outstanding setup steps — see notes below. Clear this field when done.",
            InfoMessageType.Warning,
            "NeedsConfiguration"
        )]
        [Tooltip(
            "Designer notes for effects/passives still needing manual Inspector setup. "
                + "Populated by the card generator. Clear this field when all steps are complete."
        )]
        [TextArea(2, 6)]
        [SerializeField]
        private string _configurationNotes;

        #region Properties

        /// <summary>Unique identifier for this card. Auto-generated GUID.</summary>
        public string ID => _id;

        /// <summary>Kind part of this card's text keys: "card.&lt;id&gt;.name".</summary>
        public const string LocKind = "card";

        /// <summary>
        /// The card's name in English, as authored. Cards are compared and logged by it; players see
        /// <see cref="LocalizedName"/>.
        /// </summary>
        public string CardName => _cardName;

        /// <summary>The card's name in the current language.</summary>
        public string LocalizedName => Loc.Asset(LocKind, _id, "name", _cardName);

        /// <summary>The hand-written description, in English; empty when the text is generated from the effects.</summary>
        public string AuthoredDescription => _description;

        /// <summary>The override for the upgraded card, blank when the base one covers both.</summary>
        public string AuthoredUpgradedDescription => _upgradedDescription;

        /// <summary>The text generated from the effects alone, whether or not an override hides it.</summary>
        public string GeneratedDescription => KeywordGlossary.Strip(BuildEffectText(_isUpgraded));

        /// <summary>Type of card (Pressure, Rhetoric, Policy).</summary>
        public CardType CardType => _cardType;

        /// <summary>Rarity level (Common, Uncommon, Rare, Legendary).</summary>
        public CardRarity Rarity => _rarity;

        /// <summary>Main artwork displayed on the front of the card.</summary>
        public Sprite Artwork => _artwork;

        /// <summary>
        /// Mechanical description of card effects, as plain text.
        /// Returns the manual override if set, otherwise auto-generates from the card's effects.
        /// </summary>
        public string Description => GetDescription();

        /// <summary>
        /// <see cref="Description"/> with its keyword markers, for <see cref="KeywordGlossary.Linkify"/> only.
        /// </summary>
        public string MarkedDescription => BuildDescription(_isUpgraded);

        /// <summary>
        /// <see cref="MarkedDescription"/> with its scaled amounts as they stand in battle: "Sway 8", not "Sway 2×
        /// your Glamour". An amount only known once the card is aimed or played keeps its formula.
        /// </summary>
        public string MarkedDescriptionNow(EffectExecutionContext ctx) => BuildDescription(_isUpgraded, ctx);

        /// <summary>Flavor text for storytelling and theme.</summary>
        public string FlavorText => _flavorText;

        /// <summary>List of costs required to play this card.</summary>
        public List<CardCost> Costs => _costs;

        /// <summary>The card's printed Energy cost entry, or null when it has none.</summary>
        public CardCost EnergyCost => _costs?.Find(cost => cost.CostType == CostType.ActionPoints);

        /// <summary>
        /// Dynamic printed discount: AP cost reduced by 1 per unit of this context value, live.
        /// Sentinels: None AND FixedAmount mean "no discount" (missing enum fields deserialize
        /// to FixedAmount = 0, matching the per-X scaling convention).
        /// </summary>
        public EffectContextValue CostReductionPerX => _costReductionPerX;
        public EffectContextValue FreeWhile => _freeWhile;

        /// <summary>Polymorphic effect list for this card.</summary>
        public List<BattleEffect> Effects => _effects;

        /// <summary>Is this card currently in its upgraded state?</summary>
        public bool IsUpgraded => _isUpgraded;

        /// <summary>Overridden effects used when this card is upgraded. Empty means base effects apply.</summary>
        public List<BattleEffect> UpgradedEffects => _upgradedEffects;

        /// <summary>Overridden passives used when this card is upgraded. Empty means base passives apply.</summary>
        public IReadOnlyList<BattlePassive> UpgradedPassives => _upgradedPassives;

        /// <summary>
        /// Can this card be upgraded? True if it is not already upgraded and has at least one
        /// upgraded field defined (costs, effects, passives, or retain). Generated-only tokens
        /// never upgrade; effects transform them instead.
        /// </summary>
        public bool CanUpgrade =>
            _cardType != CardType.Scandal
            && _cardType != CardType.Heckle
            && !_isGeneratedOnly
            && !_isUpgraded
            && (
                // Null-tolerant: older assets deserialize with null upgraded lists.
                (_upgradedCosts?.Count ?? 0) > 0
                || (_upgradedEffects?.Count ?? 0) > 0
                || (_upgradedPassives?.Count ?? 0) > 0
                || _upgradedInnateRetain
                || _upgradedInnate
            );

        /// <summary>Tags for searching and filtering.</summary>
        public List<string> Tags => _tags;

        private static readonly (OriginType origin, string tag)[] OriginTags = System.Array.ConvertAll(
            (OriginType[])System.Enum.GetValues(typeof(OriginType)),
            origin => (origin, origin.ToString().ToLowerInvariant())
        );

        /// <summary>The class this card is tagged for, or null for one any class can hold (Scandals, Heckles).</summary>
        public OriginType? Origin
        {
            get
            {
                foreach (var (origin, tag) in OriginTags)
                    if (HasTag(tag))
                        return origin;
                return null;
            }
        }

        /// <summary>Build fantasies this card supports. Informational; restricts nothing.</summary>
        public CardFantasy Fantasies => _fantasies;

        /// <summary>Whether this card appears in starter decks.</summary>
        public bool IsStarterCard => _isStarterCard;

        /// <summary>
        /// Generated in-game only (by effects/summons/events) — excluded from the reward
        /// randomizer and every other acquisition pool.
        /// </summary>
        public bool IsGeneratedOnly => _isGeneratedOnly;

        /// <summary>Allowance points the card starts each battle with (0 = no Allowance).</summary>
        public int BaseAllowance => _allowance;

        /// <summary>Owed: plays itself when an effect discards it.</summary>
        public bool IsOwed => _owed;

        /// <summary>How much harder every enemy hit lands while the player holds this card.</summary>
        public int Latch => _latch;

        /// <summary>Whether this card must be unlocked.</summary>
        public bool IsUnlockable => _isUnlockable;

        /// <summary>How the profile unlocks this card; null means only an explicit grant does.</summary>
        public Unlocks.UnlockCondition UnlockCondition => _unlockCondition;

        /// <summary>
        /// True if this card always stays in hand at end of turn (never discarded until played).
        /// Checked by <c>DeckManager.DiscardHand</c> alongside per-turn granted retains.
        /// </summary>
        /// <summary>
        /// Never discarded at end of turn. When <paramref name="useUpgraded"/> and the card is
        /// upgraded, reads the upgraded override instead of the base flag.
        /// </summary>
        public bool GetInnateRetain(bool useUpgraded = true) =>
            useUpgraded && _isUpgraded ? _upgradedInnateRetain : _innateRetain;

        /// <summary>
        /// Starts every battle in the opening hand (<c>DeckManager.StartBattle</c>). When
        /// <paramref name="useUpgraded"/> and the card is upgraded, reads the upgraded override.
        /// </summary>
        public bool GetInnate(bool useUpgraded = true) =>
            useUpgraded && _isUpgraded ? _upgradedInnate : _innate;

        /// <summary>
        /// True if this card can never be played: a Heckle or Scandal with no Energy cost. Any other card without a cost
        /// is free.
        /// The hand displays these cards at half alpha; dragging is blocked.
        /// </summary>
        public bool IsUnplayable =>
            IsJunk && EnergyCost is not ({ IsXCost: true } or { BaseAmount: > 0 });

        /// <summary>
        /// Battle-scoped passives that fire on broad battle events.
        /// DEFAULT passives (every non-Policy card): active from battle start while the card is
        /// anywhere in the deck — the card never needs to be played.
        /// ACTIVATED passives (Policy cards, <see cref="IsActivatedPassive"/>): switch on only
        /// when the card is played, then the card exhausts.
        /// </summary>
        public IReadOnlyList<BattlePassive> Passives => _passives;

        /// <summary>
        /// True for Policy cards: their <see cref="Passives"/> activate on play (not at battle
        /// start) and the card is exhausted afterwards. Every other card type carries DEFAULT
        /// passives — ambient from battle start. See PassiveResolver / CardPlayController.
        /// </summary>
        public bool IsActivatedPassive => _cardType == CardType.Policy;

        /// <summary>
        /// VFX played when this card is used. Null means effects resolve immediately (no regression).
        /// When set, card effects are deferred to the 'ApplyEffects' Animation Event in the clip,
        /// or to <see cref="Crookedile.UI.VFXAnimatedImage.OnAnimationComplete"/> as a safety net.
        /// </summary>
        public VFXEvent CardVFX => _cardVFX;

        /// <summary>
        /// True when this card asset still has manual Inspector setup steps outstanding.
        /// Populated by the card generator; designer clears the notes when complete.
        /// </summary>
        public bool NeedsConfiguration => !string.IsNullOrEmpty(_configurationNotes);

        /// <summary>
        /// Human-readable description of what still needs to be configured in the Unity Inspector.
        /// </summary>
        public string ConfigurationNotes => _configurationNotes;

        /// <summary>
        /// True if this card has no artwork assigned yet. Art-only: the card is still offered and
        /// played (a blank frame); the Database's Cards tab lists these as art to generate.
        /// </summary>
        public bool IsInDevelopment => _artwork == null;

        #endregion

        #region Public Methods

        /// <summary>
        /// Copies the card ID to the clipboard.
        /// </summary>
        [Button("Copy ID", ButtonSizes.Small)]
        [HorizontalGroup("ID", Width = 80)]
        private void CopyIDToClipboard()
        {
            GUIUtility.systemCopyBuffer = _id;
            Debug.Log($"Copied card ID to clipboard: {_id}");
        }

#if UNITY_EDITOR
        /// <summary>
        /// Duplicates this card as a new card.
        /// </summary>
        [Button("Duplicate Card", ButtonSizes.Medium)]
        [PropertySpace(SpaceBefore = 10)]
        private void DuplicateCard()
        {
            string currentPath = UnityEditor.AssetDatabase.GetAssetPath(this);
            string directory = System.IO.Path.GetDirectoryName(currentPath);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(currentPath);
            string newPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(
                $"{directory}/{fileName} Copy.asset"
            );

            CardData duplicate = Instantiate(this);
            duplicate._id = null; // takes the new asset's GUID once created, below
            duplicate._cardName = $"{_cardName} Copy";
            duplicate._isUpgraded = false;
            duplicate._upgradedCosts = new List<CardCost>();
            duplicate._upgradedEffects = new List<BattleEffect>();
            duplicate._upgradedPassives = new List<BattlePassive>();

            UnityEditor.AssetDatabase.CreateAsset(duplicate, newPath);
            duplicate._id = UnityEditor.AssetDatabase.AssetPathToGUID(newPath);
            UnityEditor.EditorUtility.SetDirty(duplicate);
            UnityEditor.AssetDatabase.SaveAssets();

            Debug.Log($"Duplicated card to: {newPath}");
            UnityEditor.Selection.activeObject = duplicate;
        }
#endif

        /// <summary>
        /// Checks if this card has a specific tag.
        /// </summary>
        public bool HasTag(string tag) => _tags.Contains(tag);

        /// <summary>
        /// Gets the display name, in the current language, with upgrade indicator.
        /// </summary>
        /// <param name="upgradedSuffix">Suffix appended when the card is upgraded (default "+").</param>
        public string GetDisplayName(string upgradedSuffix = "+")
        {
            return _isUpgraded ? $"{LocalizedName}{upgradedSuffix}" : LocalizedName;
        }

        /// <summary>
        /// Creates a runtime instance of this card in its upgraded state.
        /// The returned object is a new <see cref="ScriptableObject"/> instance; caller is
        /// responsible for managing its lifetime (e.g. destroying it when the battle ends).
        /// </summary>
        public CardData CreateUpgradedInstance()
        {
            var copy = Instantiate(this);
            copy._isUpgraded = true;
            return copy;
        }

        /// <summary>
        /// What an upgrade pick shows on a focused card: a fresh upgraded instance, or null when the
        /// card has no upgrade (or already has it). The caller owns and destroys the instance.
        /// </summary>
        public static CardData UpgradePreview(CardData card) =>
            card != null && card.CanUpgrade && !card.IsUpgraded
                ? card.CreateUpgradedInstance()
                : null;

        /// <summary>
        /// Gets the costs to use, respecting upgrade state.
        /// Returns <see cref="_upgradedCosts"/> when upgraded and the list is non-empty;
        /// falls back to base <see cref="_costs"/> otherwise.
        /// </summary>
        public List<CardCost> GetCosts(bool useUpgraded = true)
        {
            if (useUpgraded && _isUpgraded && (_upgradedCosts?.Count ?? 0) > 0)
                return _upgradedCosts;
            return _costs;
        }

        /// <summary>
        /// The card's printed energy cost: the base AP amount of its active cost list, ignoring
        /// every discount and status. 0 for cards with no AP cost.
        /// </summary>
        public int PrintedCost
        {
            get
            {
                var costs = GetCosts();
                if (costs == null)
                    return 0;
                foreach (var cost in costs)
                    if (cost != null && cost.CostType == CostType.ActionPoints)
                        return cost.BaseAmount;
                return 0;
            }
        }

        /// <summary>True for enemy-inflicted junk: Heckles and Scandals.</summary>
        public bool IsJunk => _cardType == CardType.Heckle || _cardType == CardType.Scandal;

        /// <summary>
        /// Gets the polymorphic effects to use, respecting upgrade state.
        /// Returns <see cref="_upgradedEffects"/> when upgraded and the list is non-empty;
        /// falls back to base <see cref="_effects"/> otherwise.
        /// </summary>
        public List<BattleEffect> GetNewEffects(bool useUpgraded = true)
        {
            if (useUpgraded && _isUpgraded && (_upgradedEffects?.Count ?? 0) > 0)
                return _upgradedEffects;
            return _effects;
        }

        /// <summary>True when the player must pick an enemy for this card, as it is now (upgraded or not).</summary>
        public bool NeedsChosenEnemy => BattleEffect.AnyNeedsChosenEnemy(GetNewEffects());

        /// <summary>
        /// Gets the battle-scoped passives to use, respecting upgrade state.
        /// Returns <see cref="_upgradedPassives"/> when upgraded and the list is non-empty;
        /// falls back to base <see cref="_passives"/> otherwise.
        /// </summary>
        public IReadOnlyList<BattlePassive> GetPassives(bool useUpgraded = true)
        {
            if (useUpgraded && _isUpgraded && (_upgradedPassives?.Count ?? 0) > 0)
                return _upgradedPassives;
            return _passives;
        }

        /// <summary>
        /// Gets the description for this card, as plain text.
        /// Returns the manual override if set, otherwise auto-generates from the card's effects.
        /// </summary>
        public string GetDescription(bool useUpgraded = true) =>
            KeywordGlossary.Strip(BuildDescription(useUpgraded && _isUpgraded));

        private string GetPreview(bool upgraded) => KeywordGlossary.Strip(BuildDescription(upgraded));

        /// <summary>
        /// The card's keywords, then what it does, then what holding it costs and its discount. What it does is the override (or its
        /// translation, card.&lt;id&gt;.desc and card.&lt;id&gt;.desc_up) with live numbers, else the generated text.
        /// </summary>
        private string BuildDescription(bool upgraded, EffectExecutionContext ctx = null)
        {
            var parts = new System.Collections.Generic.List<string>();

            if (upgraded ? _upgradedInnate : _innate)
                parts.Add(Loc.Get("card.innate"));
            if (upgraded ? _upgradedInnateRetain : _innateRetain)
                parts.Add(Loc.Get("card.retain"));
            if (_allowance > 0)
                parts.Add(Loc.Get("card.allowance", ("amount", _allowance)));
            if (_owed)
                parts.Add(Loc.Get("card.owed"));

            bool ownUpgrade = upgraded && !string.IsNullOrEmpty(_upgradedDescription);
            var now = ctx != null ? new System.Collections.Generic.List<int?>() : null;
            string generatedNow = ctx != null ? BuildEffectText(upgraded, ctx, now) : null;
            string text = EffectText.Describe(
                LocKind,
                _id,
                ownUpgrade ? "desc_up" : "desc",
                ownUpgrade ? _upgradedDescription : _description,
                () => BuildEffectText(upgraded),
                generatedNow,
                now
            );
            if (text.Length > 0)
                parts.Add(text);
            // After the effects: this is the price of not playing it.
            if (_latch > 0)
                parts.Add(Loc.Get("card.latch", ("amount", _latch)));

            if (
                _costReductionPerX != EffectContextValue.None
                && _costReductionPerX != EffectContextValue.FixedAmount
            )
                parts.Add(Loc.Get("card.cost_less", ("unit", EffectText.PerUnit(_costReductionPerX))));

            return EffectText.Sentences(parts);
        }

        /// <summary>
        /// The card's effects, then its passives, as sentences, so passive-only cards (Policies) still describe
        /// themselves. The upgraded variant falls back to the base list wherever no upgraded list is authored,
        /// mirroring GetNewEffects. Empty when the card has neither. With <paramref name="ctx"/>, the effects' scaled
        /// amounts read as they stand and are added to <paramref name="now"/>; passives act later and keep formulas.
        /// </summary>
        private string BuildEffectText(
            bool upgraded,
            EffectExecutionContext ctx = null,
            System.Collections.Generic.List<int?> now = null
        )
        {
            var parts = new System.Collections.Generic.List<string>();
            var effects =
                upgraded && (_upgradedEffects?.Count ?? 0) > 0 ? _upgradedEffects : _effects;
            var passives =
                upgraded && (_upgradedPassives?.Count ?? 0) > 0
                    ? (System.Collections.Generic.IReadOnlyList<BattlePassive>)_upgradedPassives
                    : _passives;

            if (effects != null)
            {
                foreach (var e in effects)
                {
                    if (e == null)
                        continue;
                    string d = ctx != null ? e.DescribeNow(ctx, now) : e.GetDescription();
                    if (!string.IsNullOrEmpty(d))
                        parts.Add(d);
                }
            }

            if (passives != null)
            {
                foreach (var p in passives)
                {
                    if (p == null)
                        continue;
                    string d = p.GetDescription();
                    if (!string.IsNullOrEmpty(d))
                        parts.Add(d);
                }
            }

            return EffectText.Sentences(parts);
        }

        /// <summary>Gets the artwork for this card.</summary>
        public Sprite GetArtwork(bool useUpgraded = true) => _artwork;

        #endregion

#if UNITY_EDITOR
        /// <summary>Keeps <see cref="_id"/> equal to the asset's file GUID. Saves store cards by it.</summary>
        private void OnValidate() => Crookedile.Utilities.AuthoringAssets.SyncId(this, ref _id);
#endif
        #endregion
    }
}
