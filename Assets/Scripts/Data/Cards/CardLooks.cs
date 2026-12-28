using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// The card parts in one set of colours: a class's, or a Heckle's or Scandal's own. Every set's sprite for a part is
    /// the same size and outline, so any of them fits the same place on the card.
    /// </summary>
    [Serializable]
    public sealed class CardClassLook
    {
        [Tooltip("Outer frame, the whole card's size. The art, inner frame and rules paper cover most of it.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _frame;

        [Tooltip("Paper the rules text is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _rules;

        [Tooltip("Strip between the art and the paper. It says who the card aims at.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _strip;

        [Tooltip("Plate at the bottom the card's type is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _plate;

        [Tooltip("Badge the Energy cost is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _badge;

        [Tooltip("The class's small mark in the bottom left corner.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _mark;

        [Tooltip("Colour of the words and icon on the strip and the plate.")]
        [SerializeField]
        private Color _text = Color.white;

        [Tooltip("Colour of the type's decorations on the frame.")]
        [SerializeField]
        private Color _accent = Color.white;

        public Sprite Frame => _frame;
        public Sprite Rules => _rules;
        public Sprite Strip => _strip;
        public Sprite Plate => _plate;
        public Sprite Badge => _badge;
        public Sprite Mark => _mark;
        public Color Text => _text;
        public Color Accent => _accent;

        internal IEnumerable<string> Missing() =>
            new[]
            {
                ("frame", _frame),
                ("rules paper", _rules),
                ("target strip", _strip),
                ("type plate", _plate),
                ("cost badge", _badge),
                ("class mark", _mark),
            }
                .Where(part => part.Item2 == null)
                .Select(part => part.Item1);
    }

    /// <summary>What a rarity adds to a card: its name ribbon and gem, the colour of its glow, and how strongly it shines.</summary>
    [Serializable]
    public sealed class CardRarityLook
    {
        [Tooltip("Ribbon at the top the card's name is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _ribbon;

        [Tooltip("The ribbon's outline in plain white. The light is drawn with it. Empty = no light.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _ribbonShape;

        [Tooltip("Colour of the card's name, on the ribbon.")]
        [SerializeField]
        private Color _nameColor = Color.black;

        [Tooltip("Colour of an upgraded card's name, on the ribbon.")]
        [SerializeField]
        private Color _upgradedNameColor = Color.black;

        [Tooltip("The name's font material, for an outline. Empty = the font's own.")]
        [SerializeField]
        private Material _nameMaterial;

        [Tooltip("Gem in the bottom right corner. Its shape differs per rarity, so rarity reads without colour.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _gem;

        [Tooltip("Colour of the glow.")]
        [SerializeField]
        private Color _color = Color.white;

        [Tooltip("Strength of the light that runs over the metal as the card tilts. 0 = none.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _shine;

        [Tooltip("Strength of the glow behind the card. 0 = none.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _glow;

        [Tooltip("The glow pulses, gold lines run over the art, and glints catch the light.")]
        [SerializeField]
        private bool _foil;

        public Sprite Ribbon => _ribbon;
        public Sprite RibbonShape => _ribbonShape;
        public Material NameMaterial => _nameMaterial;
        public Sprite Gem => _gem;
        public Color Color => _color;
        public float Shine => _shine;
        public float Glow => _glow;
        public bool Foil => _foil;

        public Color NameColor(bool upgraded) => upgraded ? _upgradedNameColor : _nameColor;

        internal IEnumerable<string> Missing(bool needsGem) =>
            new[]
            {
                ("name ribbon", _ribbon, true),
                ("name ribbon shape", _ribbonShape, _shine > 0f),
                ("gem", _gem, needsGem),
            }
                .Where(part => part.Item3 && part.Item2 == null)
                .Select(part => part.Item1);
    }

    /// <summary>What a card type owns: the outline of the frame around the art, the burst behind it, and its decorations.</summary>
    [Serializable]
    public sealed class CardTypeLook
    {
        [Tooltip("Burst behind the picture. Shows where a picture is transparent, and on a card with no picture yet.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _burst;

        [Tooltip("Small decorations on the outer frame, in white: the class's accent colours them. Heckles and Scandals have theirs drawn into their frame.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _motif;

        [Tooltip("Inner frame of a Basic card, and of every card whose own rarity has none.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _basicFrame;

        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _enhancedFrame;

        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _rareFrame;

        [Tooltip("The inner frame's outline in plain white. The light is drawn with it. Empty = no light.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _frameShape;

        [Tooltip("The opening in plain white, a little larger than the inner frame's hole. It cuts the picture to shape.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _window;

        public Sprite Burst => _burst;
        public Sprite Motif => _motif;
        public Sprite FrameShape => _frameShape;
        public Sprite Window => _window;

        /// <summary>The inner frame in the metal of <paramref name="rarity"/>.</summary>
        public Sprite InnerFrame(CardRarity rarity)
        {
            Sprite frame = rarity switch
            {
                CardRarity.Enhanced => _enhancedFrame,
                CardRarity.Rare or CardRarity.HiddenRare => _rareFrame,
                _ => _basicFrame,
            };
            return frame != null ? frame : _basicFrame;
        }

        internal IEnumerable<string> Missing(bool hasRarities) =>
            new[]
            {
                ("burst", _burst, true),
                ("decorations", _motif, hasRarities),
                ("inner frame", _basicFrame, true),
                ("Enhanced inner frame", _enhancedFrame, hasRarities),
                ("Rare inner frame", _rareFrame, hasRarities),
                ("inner frame shape", _frameShape, hasRarities),
                ("window", _window, true),
            }
                .Where(part => part.Item3 && part.Item2 == null)
                .Select(part => part.Item1);
    }
}
