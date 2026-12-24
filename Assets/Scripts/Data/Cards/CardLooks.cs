using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// The card parts one class owns. Every class's sprite for a part is the same size and outline, so any of them fits
    /// the same place on the card.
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

        [Tooltip("Plate the card's name is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _plate;

        [Tooltip("Ribbon the card's type is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _banner;

        [Tooltip("Circle the Energy cost is written on.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _badge;

        [Tooltip("The class's small mark in the bottom left corner.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _mark;

        [Tooltip("Burst behind the picture. Shows where a picture is transparent, and on a card with no picture yet.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _backdrop;

        [Tooltip("Colour of the rules text, on the paper.")]
        [SerializeField]
        private Color _ink = Color.black;

        [Tooltip("Colour of the type's name, on the ribbon.")]
        [SerializeField]
        private Color _bannerText = Color.white;

        public Sprite Frame => _frame;
        public Sprite Rules => _rules;
        public Sprite Plate => _plate;
        public Sprite Banner => _banner;
        public Sprite Badge => _badge;
        public Sprite Mark => _mark;
        public Sprite Backdrop => _backdrop;
        public Color Ink => _ink;
        public Color BannerText => _bannerText;

        internal IEnumerable<string> Missing() =>
            new[]
            {
                ("frame", _frame),
                ("rules paper", _rules),
                ("name plate", _plate),
                ("type banner", _banner),
                ("cost badge", _badge),
                ("class mark", _mark),
                ("backdrop", _backdrop),
            }
                .Where(part => part.Item2 == null)
                .Select(part => part.Item1);
    }

    /// <summary>What a rarity adds to a card: its gem, the colour of its trim lines and glow, and how strongly it shines.</summary>
    [Serializable]
    public sealed class CardRarityLook
    {
        [Tooltip("Gem at the bottom of the card. Its shape differs per rarity, so rarity reads without colour.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _gem;

        [Tooltip("Colour of the trim lines on the name plate and type banner, and of the glow.")]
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

        public Sprite Gem => _gem;
        public Color Color => _color;
        public float Shine => _shine;
        public float Glow => _glow;
        public bool Foil => _foil;
    }

    /// <summary>What a card type owns: its icon, and the outline of the frame around the art.</summary>
    [Serializable]
    public sealed class CardTypeLook
    {
        [Tooltip("Icon beside the type's name.")]
        [SerializeField, PreviewField(48, ObjectFieldAlignment.Left)]
        private Sprite _icon;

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

        [Tooltip("Units from the top of the card (420 tall) to the top of the type banner.")]
        [SerializeField]
        private float _bannerTop = 219f;

        public Sprite Icon => _icon;
        public Sprite FrameShape => _frameShape;
        public Sprite Window => _window;
        public float BannerTop => _bannerTop;

        /// <summary>The inner frame in the metal of <paramref name="rarity"/>.</summary>
        public Sprite InnerFrame(CardRarity rarity)
        {
            Sprite frame = rarity switch
            {
                CardRarity.Enhanced => _enhancedFrame,
                CardRarity.Rare => _rareFrame,
                _ => _basicFrame,
            };
            return frame != null ? frame : _basicFrame;
        }

        internal IEnumerable<string> Missing(bool oneFrame) =>
            new[]
            {
                ("icon", _icon, true),
                ("inner frame", _basicFrame, true),
                ("Enhanced inner frame", _enhancedFrame, !oneFrame),
                ("Rare inner frame", _rareFrame, !oneFrame),
                ("inner frame shape", _frameShape, !oneFrame),
                ("window", _window, true),
            }
                .Where(part => part.Item3 && part.Item2 == null)
                .Select(part => part.Item1);
    }
}
