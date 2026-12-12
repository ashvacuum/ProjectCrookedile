using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// ScriptableObject containing global card visual settings.
    /// Defines card backs, frames, and other visual elements shared across all cards.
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

        [Header("Card Frames by Type")]
        [Tooltip("Frame for Pressure cards (Green - persuasion, de-escalation)")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _pressureFrame;

        [Tooltip("Frame for Rhetoric cards (Red - aggressive framing, pressure tactics)")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _rhetoricFrame;

        [Tooltip("Frame for Policy cards (Blue - policy positions)")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _policyFrame;

        [Tooltip("Frame for Status cards (Purple - temporary effect cards)")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _statusFrame;

        [Tooltip(
            "Frame for Scandal cards (Dark crimson - manufactured controversy, unplayable, clogs the hand)"
        )]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _curseFrame;

        [Header("Frame Pieces by Type")]
        [Tooltip("Pieces drawn on top of a Pressure card's frame. Leave a piece empty to hide it.")]
        [SerializeField]
        private FramePieces _pressurePieces = new();

        [Tooltip("Pieces drawn on top of a Rhetoric card's frame. Leave a piece empty to hide it.")]
        [SerializeField]
        private FramePieces _rhetoricPieces = new();

        [Tooltip("Pieces drawn on top of a Policy card's frame. Leave a piece empty to hide it.")]
        [SerializeField]
        private FramePieces _policyPieces = new();

        [Tooltip("Pieces drawn on top of a Heckle card's frame. Leave a piece empty to hide it.")]
        [SerializeField]
        private FramePieces _hecklePieces = new();

        [Tooltip("Pieces drawn on top of a Scandal card's frame. Leave a piece empty to hide it.")]
        [SerializeField]
        private FramePieces _scandalPieces = new();

        [Header("Card Frames by Rarity")]
        [Tooltip("Frame overlay for Basic rarity cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _basicFrame;

        [Tooltip("Frame overlay for Enhanced rarity cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _enhancedFrame;

        [Tooltip("Frame overlay for Rare rarity cards")]
        [SerializeField]
        [PreviewField(56, ObjectFieldAlignment.Left)]
        private Sprite _rareFrame;

        [Header("Upgrade Visuals")]
        [Tooltip("Suffix appended to a card's name when it is in its upgraded state (e.g. \"+\")")]
        [SerializeField]
        private string _upgradedNameSuffix = "+";

        [Tooltip(
            "Optional tint color applied to the card name text when the card is upgraded. "
                + "Set alpha to 0 to leave the name color unchanged."
        )]
        [SerializeField]
        private Color _upgradedNameColor = Color.white;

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

        /// <summary>
        /// Card back for Faith Leader origin cards.
        /// </summary>
        public Sprite FaithLeaderCardBack => _faithLeaderCardBack;

        /// <summary>
        /// Card back for Nepo Baby origin cards.
        /// </summary>
        public Sprite NepoBabyCardBack => _nepoBabyCardBack;

        /// <summary>
        /// Card back for Actor origin cards.
        /// </summary>
        public Sprite ActorCardBack => _actorCardBack;

        /// <summary>
        /// Suffix appended to a card's display name when it is in its upgraded state.
        /// </summary>
        public string UpgradedNameSuffix => _upgradedNameSuffix;

        /// <summary>
        /// Tint color applied to the card name text when the card is upgraded.
        /// </summary>
        public Color UpgradedNameColor => _upgradedNameColor;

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
        /// Gets the frame sprite for a specific card type.
        /// </summary>
        /// <param name="cardType">Card type to get frame for</param>
        /// <returns>Frame sprite for the card type</returns>
        /// <summary>The pieces drawn over a card type's frame (crest, target band, type plate, corners).</summary>
        public FramePieces GetPiecesForType(CardType cardType)
        {
            return cardType switch
            {
                CardType.Pressure => _pressurePieces,
                CardType.Rhetoric => _rhetoricPieces,
                CardType.Policy => _policyPieces,
                CardType.Heckle => _hecklePieces,
                CardType.Scandal => _scandalPieces,
                _ => null,
            };
        }

        public Sprite GetFrameForType(CardType cardType)
        {
            return cardType switch
            {
                CardType.Pressure => _pressureFrame,
                CardType.Rhetoric => _rhetoricFrame,
                CardType.Policy => _policyFrame,
                CardType.Heckle => _statusFrame,
                CardType.Scandal => _curseFrame,
                _ => null,
            };
        }

        /// <summary>
        /// Gets the frame overlay sprite for a specific rarity.
        /// </summary>
        /// <param name="rarity">Rarity to get frame for</param>
        /// <returns>Rarity frame overlay sprite</returns>
        public Sprite GetFrameForRarity(CardRarity rarity)
        {
            return rarity switch
            {
                CardRarity.Basic => _basicFrame,
                CardRarity.Enhanced => _enhancedFrame,
                CardRarity.Rare => _rareFrame,
                _ => null,
            };
        }

        #endregion
    }

    /// <summary>
    /// The separate pieces a card frame is cut into (docs/art-bible.md §2a), drawn on top of the type's frame
    /// so each can move on its own. The frame sprite itself is the body.
    /// </summary>
    [Serializable]
    public class FramePieces
    {
        [Tooltip("Crest standing on the card's top edge.")]
        [SerializeField]
        [PreviewField(40, ObjectFieldAlignment.Left)]
        private Sprite _crest;

        [Tooltip("Band under the art window, behind the card's name; replaces the plain name ribbon.")]
        [SerializeField]
        [PreviewField(40, ObjectFieldAlignment.Left)]
        private Sprite _targetBand;

        [Tooltip("Plate along the card's bottom edge.")]
        [SerializeField]
        [PreviewField(40, ObjectFieldAlignment.Left)]
        private Sprite _typePlate;

        [Tooltip("Top-left corner ornament; the card mirrors it to all four corners.")]
        [SerializeField]
        [PreviewField(40, ObjectFieldAlignment.Left)]
        private Sprite _corner;

        public Sprite Crest => _crest;
        public Sprite TargetBand => _targetBand;
        public Sprite TypePlate => _typePlate;
        public Sprite Corner => _corner;
    }
}
