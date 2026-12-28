using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// ScriptableObject containing global card visual settings.
    /// Defines card backs, the sprites a card is built from, and other visual elements shared across all cards.
    /// </summary>
    [CreateAssetMenu(
        fileName = "CardVisualSettings",
        menuName = "Crookedile/Cards/Card Visual Settings"
    )]
    public class CardVisualSettings : ScriptableObject
    {
        [Header("Card Backs")]
        [Tooltip("Default card back used for all cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _defaultCardBack;

        [Tooltip("Card back for Faith Leader origin cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _faithLeaderCardBack;

        [Tooltip("Card back for Nepo Baby origin cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _nepoBabyCardBack;

        [Tooltip("Card back for Actor origin cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _actorCardBack;

        [Header("Colours")]
        [Tooltip("Parts of a Faith Leader card (tagged faithleader)")]
        [SerializeField]
        private CardClassLook _faithLeaderLook = new();

        [Tooltip("Parts of a Nepo Baby card (tagged nepobaby)")]
        [SerializeField]
        private CardClassLook _nepoBabyLook = new();

        [Tooltip("Parts of a Celebrity card (tagged actor)")]
        [SerializeField]
        private CardClassLook _celebrityLook = new();

        [Tooltip("Parts of a card that belongs to no class")]
        [SerializeField]
        private CardClassLook _neutralLook = new();

        [Tooltip("Parts of every Heckle, whatever its class")]
        [SerializeField]
        private CardClassLook _heckleColors = new();

        [Tooltip("Parts of every Scandal, whatever its class")]
        [SerializeField]
        private CardClassLook _scandalColors = new();

        [Header("Rarity Parts")]
        [SerializeField]
        private CardRarityLook _basicLook = new();

        [SerializeField]
        private CardRarityLook _enhancedLook = new();

        [SerializeField]
        private CardRarityLook _rareLook = new();

        [Tooltip("Hidden Rares. The inner frame is the Rare one")]
        [SerializeField]
        private CardRarityLook _hiddenRareLook = new();

        [Tooltip("Heckles and Scandals, which have no rarity: a plain ribbon and no gem, whatever their rarity says")]
        [SerializeField]
        private CardRarityLook _noRarityLook = new();

        [Header("Type Parts")]
        [SerializeField]
        private CardTypeLook _pressureLook = new();

        [SerializeField]
        private CardTypeLook _rhetoricLook = new();

        [SerializeField]
        private CardTypeLook _policyLook = new();

        [SerializeField]
        private CardTypeLook _heckleLook = new();

        [SerializeField]
        private CardTypeLook _scandalLook = new();

        [Header("Keyword Badges")]
        [Tooltip("Badge under the cost of a card that costs Glamour; the cost is written on it")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _glamourBadge;

        [Tooltip("Badge under the cost of a card with Allowance; the Allowance left is written on it")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _allowanceBadge;

        [Tooltip("Badge under the cost of an Owed card; it has no number")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _owedBadge;

        [Header("Upgrade Visuals")]
        [Tooltip("Suffix appended to a card's name when it is in its upgraded state (e.g. \"+\")")]
        [SerializeField]
        private string _upgradedNameSuffix = "+";

        [Header("Cost Display")]
        [Tooltip(
            "Color applied to the cost text when the card's AP cost has been temporarily "
                + "reduced or made free by a battle effect (e.g. MakeCardFree, MakeAllCardsFreeNextPlay). "
                + "Set alpha to 0 to disable the tint."
        )]
        [SerializeField]
        private Color _discountedCostColor = new Color(0.3f, 1f, 0.3f, 1f);

        #region Properties

        /// <summary>
        /// Default card back used for all cards.
        /// </summary>
        public Sprite DefaultCardBack => _defaultCardBack;

        /// <summary>Icons of the badge under a card's cost.</summary>
        public Sprite GlamourBadge => _glamourBadge;
        public Sprite AllowanceBadge => _allowanceBadge;
        public Sprite OwedBadge => _owedBadge;

        /// <summary>
        /// Suffix appended to a card's display name when it is in its upgraded state.
        /// </summary>
        public string UpgradedNameSuffix => _upgradedNameSuffix;

        /// <summary>
        /// Color applied to the cost text when the card's cost has been temporarily reduced
        /// or made free by a battle effect. Alpha 0 disables the tint.
        /// </summary>
        public Color DiscountedCostColor => _discountedCostColor;

        #endregion

        #region Public Methods

        /// <summary>
        /// Gets the appropriate card back for a specific origin.
        /// Falls back to default if origin-specific back is not set.
        /// </summary>
        /// <param name="origin">Origin type to get card back for</param>
        /// <returns>Card back sprite for the origin</returns>
        public Sprite GetCardBackForOrigin(OriginType origin)
        {
            Sprite originBack = origin switch
            {
                OriginType.Actor => _actorCardBack,
                OriginType.FaithLeader => _faithLeaderCardBack,
                OriginType.NepoBaby => _nepoBabyCardBack,
                _ => null,
            };

            return originBack != null ? originBack : _defaultCardBack;
        }

        /// <summary>
        /// The parts in <paramref name="card"/>'s colours: its class's, except that a Heckle or Scandal has its own.
        /// </summary>
        public CardClassLook GetClassLook(CardData card) =>
            card.CardType switch
            {
                CardType.Heckle => _heckleColors,
                CardType.Scandal => _scandalColors,
                _ => card.Origin switch
                {
                    OriginType.FaithLeader => _faithLeaderLook,
                    OriginType.NepoBaby => _nepoBabyLook,
                    OriginType.Actor => _celebrityLook,
                    _ => _neutralLook,
                },
            };

        /// <summary>The ribbon, gem and light of <paramref name="card"/>'s rarity.</summary>
        public CardRarityLook GetRarityLook(CardData card) =>
            card.IsJunk
                ? _noRarityLook
                : card.Rarity switch
                {
                    CardRarity.Enhanced => _enhancedLook,
                    CardRarity.Rare => _rareLook,
                    CardRarity.HiddenRare => _hiddenRareLook,
                    _ => _basicLook,
                };

        /// <summary>The inner frames, burst and decorations of a card type.</summary>
        public CardTypeLook GetTypeLook(CardType cardType) =>
            cardType switch
            {
                CardType.Rhetoric => _rhetoricLook,
                CardType.Policy => _policyLook,
                CardType.Heckle => _heckleLook,
                CardType.Scandal => _scandalLook,
                _ => _pressureLook,
            };

        /// <summary>Names every part slot that has no sprite, for the Database window's checks.</summary>
        public IEnumerable<string> MissingParts()
        {
            foreach (
                var (name, look) in new[]
                {
                    ("Faith Leader", _faithLeaderLook),
                    ("Nepo Baby", _nepoBabyLook),
                    ("Celebrity", _celebrityLook),
                    ("neutral", _neutralLook),
                    ("Heckle", _heckleColors),
                    ("Scandal", _scandalColors),
                }
            )
            foreach (string part in look.Missing())
                yield return $"{name} {part}";
            foreach (
                var (name, look) in new[]
                {
                    ("Basic", _basicLook),
                    ("Enhanced", _enhancedLook),
                    ("Rare", _rareLook),
                    ("Hidden Rare", _hiddenRareLook),
                    ("no-rarity", _noRarityLook),
                }
            )
            foreach (string part in look.Missing(needsGem: look != _noRarityLook))
                yield return $"{name} {part}";
            foreach (CardType type in Enum.GetValues(typeof(CardType)))
            foreach (
                string part in GetTypeLook(type)
                    .Missing(hasRarities: type is not (CardType.Heckle or CardType.Scandal))
            )
                yield return $"{type} {part}";
        }

        #endregion
    }
}
