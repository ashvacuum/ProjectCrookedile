using System;
using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>Which way a card's face leans.</summary>
    public enum CardTilt
    {
        Flat, // resting in the hand, or being flown somewhere
        Pointer, // turned towards the pointer
        Sway, // rocking slowly: highlighted without a pointer (gamepad)
    }

    /// <summary>
    /// The front of a card, built from separate parts that sit at different depths. Turning the card slides each part by
    /// its depth, runs light over the metal of the rarer ones, and moves the picture behind the frame. The parts are laid
    /// out in the prefab in card units (300 x 420); which sprite each one shows comes from <see cref="CardVisualSettings"/>:
    /// the class owns the frame, paper, plate, banner, badge and mark, the rarity owns the gem, metal and light, and the
    /// type owns the opening and icon.
    /// </summary>
    // ponytail: the canvases are flat (orthographic or overlay), so a turned card narrows but doesn't taper. Real
    // perspective would need a mesh effect on every part, text included.
    [Debuggable("Card", LogLevel.Info)]
    public sealed class CardFace : MonoBehaviour
    {
        [Serializable]
        private sealed class Part
        {
            [Tooltip("The part. Where it stands in the prefab is where it rests.")]
            public RectTransform Rect;

            [Tooltip("Units it slides at a full turn: above 0 floats over the card, below 0 sinks behind it.")]
            public float Depth;

            [Tooltip("Optional: the flat shadow it throws, which stays closer to the card than the part does.")]
            public Shadow Shadow;

            [NonSerialized]
            public Vector2 Rest;
        }

        [Header("Class Parts")]
        [SerializeField]
        private Image _frame;

        [SerializeField]
        private Image _rules;

        [SerializeField]
        private Image _plate;

        [SerializeField]
        private Image _banner;

        [SerializeField]
        private Image _badge;

        [SerializeField]
        private Image _mark;

        [Header("Art Window")]
        [Tooltip("Cuts the picture to the type's opening (Image + Mask).")]
        [SerializeField]
        private Image _window;

        [SerializeField]
        private Image _backdrop;

        [SerializeField]
        private Image _artwork;

        [Tooltip("Which part of a picture taller than the window shows: 0 its top, 1 its bottom.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _artFocus = 0.2f;

        [Header("Rarity and Type Parts")]
        [SerializeField]
        private Image _innerFrame;

        [SerializeField]
        private Image _gem;

        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _typeText;

        [Tooltip("Units between the type's icon and its name.")]
        [SerializeField]
        private float _iconGap = 5f;

        [Tooltip("Lines tinted in the rarity's colour (name plate, type banner).")]
        [SerializeField]
        private Graphic[] _trims = { };

        [Tooltip("Shown on an upgraded card.")]
        [SerializeField]
        private GameObject _upgradeTab;

        [Tooltip("Text written on the rules paper, in the class's ink.")]
        [SerializeField]
        private TMP_Text[] _inkTexts = { };

        [Header("Light")]
        [SerializeField]
        private Image _glow;

        [Tooltip("Gold lines over the picture of a foil (Rare) card.")]
        [SerializeField]
        private Image _foil;

        [Tooltip("Sparks of a foil (Rare) card.")]
        [SerializeField]
        private CardGlints _glints;

        [SerializeField]
        private CardSheen _innerFrameSheen;

        [Tooltip("Light on the name plate and type banner, at half the strength of the inner frame's.")]
        [SerializeField]
        private CardSheen[] _softSheens = { };

        [Tooltip("The glow's brightness swings by this much around its resting value on a foil card.")]
        [Range(0f, 0.5f)]
        [SerializeField]
        private float _pulse = 0.22f;

        [Header("Cue")]
        [Tooltip("Rim around the card while it has a cue. The glow takes the cue's colour too, over the rarity's.")]
        [SerializeField]
        private Image _rim;

        [Tooltip("Played now, the card does its special effect. Keep both cues off the rarity glows' colours (blue, gold).")]
        [SerializeField]
        private Color _metColor = new Color(0.25f, 1f, 0.3f, 1f);

        [Tooltip("Played now, the card works but without its special effect.")]
        [SerializeField]
        private Color _unmetColor = new Color(1f, 0.16f, 0.1f, 1f);

        [Tooltip("Strength of a cue's glow, which falls on the neighbouring cards too. The rim stays at full strength.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _cueGlow = 0.3f;

        [Tooltip("Copies of the card's outline that a cue sends outward from its edge, one after another, fading as they go.")]
        [SerializeField]
        private Image[] _ripples = { };

        [Tooltip("Strength of a ripple as it leaves the card.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _rippleStrength = 0.36f;

        [Tooltip("Units a ripple travels before it is gone.")]
        [SerializeField]
        private float _rippleReach = 28f;

        [Tooltip("Seconds a ripple takes. They leave evenly spaced, so four at 1.2 seconds is one every 0.3.")]
        [SerializeField]
        private float _rippleSeconds = 1.2f;

        [Header("Tilt")]
        [Tooltip("Degrees the card turns at most.")]
        [SerializeField]
        private float _maxTilt = 16f;

        [Tooltip("How quickly the card follows. Higher is snappier.")]
        [SerializeField]
        private float _tiltSpeed = 8.4f;

        [Tooltip("The picture, behind the frame.")]
        [SerializeField]
        private Part _artPart = new();

        [Tooltip("The type banner, whose height the card's type sets.")]
        [SerializeField]
        private Part _bannerPart = new();

        [Tooltip("Every other part that slides.")]
        [SerializeField]
        private Part[] _parts = { };

        // Where the band of light crosses the top of a card that faces the viewer, and how far a full turn moves it.
        private const float LightRest = 215f;
        private static readonly Vector2 LightTravel = new Vector2(-60f, 190f);

        // Share of a part's slide its shadow lags behind by.
        private const float ShadowLag = 0.65f;
        private static readonly Vector2 ShadowOffset = new Vector2(2.5f, -4f);

        private CardButton _card;
        private CanvasGroup _group;
        private bool _placed; // the parts' resting spots are known
        private Vector2 _foilRest;
        private bool _foiled;
        private CardRarityLook _rarity;
        private CardCue _cue;
        private float _phase; // so two Rare cards don't pulse together
        private float _swaying; // seconds
        private Vector2 _turn; // degrees around the x and y axes

        private void Awake()
        {
            _card = GetComponentInParent<CardButton>(true);
            _phase = UnityEngine.Random.value * 10f;
            FindRestingSpots();
        }

        private void OnDisable() => Turn(Vector2.zero); // a pooled card comes back facing front

        private void Update()
        {
            Vector2 target = TargetTurn();
            if (_turn != target)
            {
                Vector2 next = Vector2.Lerp(
                    _turn,
                    target,
                    1f - Mathf.Exp(-_tiltSpeed * Time.unscaledDeltaTime)
                );
                Turn((next - target).sqrMagnitude < 0.0004f ? target : next);
            }
            if (_cue != CardCue.None)
                Ripple();
            // On the renderer, not the Image's colour: that would rebuild the canvas every frame.
            else if (_foiled)
                _glow.canvasRenderer.SetAlpha(
                    1f - _pulse + _pulse * Mathf.Sin(Time.unscaledTime * 2.2f + _phase)
                );
        }

        /// <summary>Dresses the face as <paramref name="card"/>: every sprite and colour its class, rarity and type own.</summary>
        public void Show(CardData card, CardVisualSettings settings)
        {
            FindRestingSpots();
            CardClassLook look = settings.GetClassLook(card);
            CardRarityLook rarity = settings.GetRarityLook(card);
            CardTypeLook type = settings.GetTypeLook(card.CardType);

            Set(_frame, look.Frame);
            Set(_rules, look.Rules);
            Set(_plate, look.Plate);
            Set(_banner, look.Banner);
            Set(_badge, look.Badge);
            Set(_mark, look.Mark);
            Set(_backdrop, look.Backdrop);
            Set(_gem, rarity.Gem);
            Set(_innerFrame, type.InnerFrame(card.Rarity));
            Set(_window, type.Window);
            Set(_icon, type.Icon);
            foreach (TMP_Text text in _inkTexts)
                text.color = look.Ink;
            foreach (Graphic trim in _trims)
                trim.color = rarity.Color;
            _upgradeTab.SetActive(card.IsUpgraded);

            _typeText.text = card.CardType.ToString();
            _typeText.color = look.BannerText;
            _icon.color = look.BannerText;
            float iconWidth = _icon.rectTransform.rect.width + _iconGap;
            float half = (_typeText.preferredWidth + iconWidth) * 0.5f;
            _icon.rectTransform.anchoredPosition = new Vector2(-half, _icon.rectTransform.anchoredPosition.y);
            _typeText.margin = new Vector4(iconWidth, 0f, 0f, 0f);

            ShowLight(rarity, type.FrameShape);
            FitArt(card.GetArtwork());
            _bannerPart.Rest = new Vector2(_bannerPart.Rest.x, -type.BannerTop);
            Turn(_turn);
        }

        /// <summary>Glows and rims the card in the cue's colour, or goes back to its rarity's glow.</summary>
        public void SetCue(CardCue cue)
        {
            if (_cue == cue)
                return;
            _cue = cue;
            ShowGlow();
        }

        /// <summary>Hides the whole front, with anything that sticks out past the card back.</summary>
        public void SetVisible(bool visible)
        {
            if (_group == null && !TryGetComponent(out _group))
                _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = visible ? 1f : 0f;
        }

        private void ShowLight(CardRarityLook rarity, Sprite frameShape)
        {
            _rarity = rarity;
            _foiled = rarity.Foil && rarity.Glow > 0f;
            ShowGlow();
            _foil.enabled = rarity.Foil;
            _glints.Image.enabled = rarity.Foil;

            Image metal = _innerFrameSheen.Image;
            metal.sprite = frameShape;
            metal.enabled = frameShape != null && rarity.Shine > 0f;
            metal.color = Faded(Color.white, rarity.Shine);
            foreach (CardSheen sheen in _softSheens)
            {
                sheen.Image.enabled = rarity.Shine > 0f;
                sheen.Image.color = Faded(Color.white, rarity.Shine * 0.5f);
            }
        }

        private void ShowGlow()
        {
            bool cued = _cue != CardCue.None;
            Color color = _cue == CardCue.Met ? _metColor : _unmetColor;
            _rim.enabled = cued;
            _rim.color = color;
            foreach (Image ripple in _ripples)
            {
                ripple.enabled = cued;
                ripple.color = Faded(color, _rippleStrength);
            }
            if (cued)
                Ripple();
            float strength = _rarity?.Glow ?? 0f;
            _glow.enabled = cued || strength > 0f;
            _glow.color = cued || _rarity == null ? Faded(color, _cueGlow) : Faded(_rarity.Color, strength);
            _glow.canvasRenderer.SetAlpha(1f - (cued ? 0f : _pulse));
        }

        // Moves and fades through the transform and the renderer, neither of which rebuilds the ripples' meshes. Every cued
        // card ripples together, so a hand full of them reads as one signal.
        private void Ripple()
        {
            for (int i = 0; i < _ripples.Length; i++)
            {
                float age = Mathf.Repeat(Time.unscaledTime / _rippleSeconds + (float)i / _ripples.Length, 1f);
                float gone = 1f - (1f - age) * (1f - age); // quick off the card, then slowing
                RectTransform rect = _ripples[i].rectTransform;
                Vector2 size = rect.sizeDelta;
                float grow = 2f * _rippleReach * gone;
                rect.localScale = new Vector3(1f + grow / size.x, 1f + grow / size.y, 1f);
                _ripples[i].canvasRenderer.SetAlpha(1f - age);
            }
        }

        // Covers the window with the picture, with room to slide, and keeps the picture's shape.
        private void FitArt(Sprite picture)
        {
            Set(_artwork, picture);
            if (picture == null)
                return;
            Vector2 area =
                _window.rectTransform.rect.size
                + Vector2.one * (2f * Mathf.Abs(_artPart.Depth) * Mathf.Sin(_maxTilt * Mathf.Deg2Rad));
            Vector2 size = picture.rect.size;
            size *= Mathf.Max(area.x / size.x, area.y / size.y);
            _artPart.Rect.sizeDelta = size;
            _artPart.Rest = new Vector2(0f, (size.y - area.y) * (_artFocus - 0.5f));
        }

        private void FindRestingSpots()
        {
            if (_placed)
                return;
            _placed = true;
            _artPart.Rest = _artPart.Rect.anchoredPosition;
            _bannerPart.Rest = _bannerPart.Rect.anchoredPosition;
            _foilRest = _foil.rectTransform.anchoredPosition;
            foreach (Part part in _parts)
                part.Rest = part.Rect.anchoredPosition;
        }

        private Vector2 TargetTurn()
        {
            CardTilt tilt = _card != null ? _card.Tilt : CardTilt.Flat;
            if (tilt == CardTilt.Pointer && Pointer.current != null)
            {
                // Measured on the card's upright slot, not on this turning face, so the turn can't feed back into itself.
                var slot = (RectTransform)transform.parent;
                Canvas canvas = _frame.canvas;
                if (
                    canvas != null
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        slot,
                        Pointer.current.position.ReadValue(),
                        canvas.renderMode == RenderMode.ScreenSpaceOverlay
                            ? null
                            : canvas.worldCamera,
                        out Vector2 at
                    )
                )
                {
                    Rect rect = slot.rect;
                    return Lean(
                        (at.x - rect.center.x) / (rect.width * 0.5f),
                        (at.y - rect.center.y) / (rect.height * 0.5f)
                    );
                }
            }
            if (tilt != CardTilt.Sway)
            {
                _swaying = 0f;
                return Vector2.zero;
            }
            _swaying += Time.unscaledDeltaTime;
            return Lean(Mathf.Sin(_swaying * 0.8f) * 0.75f, Mathf.Sin(_swaying * 1.1f) * 0.45f);
        }

        // Right and up are -1 to 1 across the card.
        private Vector2 Lean(float right, float up) =>
            new Vector2(Mathf.Clamp(up, -1f, 1f), Mathf.Clamp(right, -1f, 1f)) * _maxTilt;

        private void Turn(Vector2 turn)
        {
            _turn = turn;
            transform.localRotation = Quaternion.Euler(turn.x, -turn.y, 0f);
            var slide = new Vector2(
                Mathf.Sin(turn.y * Mathf.Deg2Rad),
                Mathf.Sin(turn.x * Mathf.Deg2Rad)
            );
            Slide(_artPart, slide);
            Slide(_bannerPart, slide);
            foreach (Part part in _parts)
                Slide(part, slide);

            float light = LightRest + Vector2.Dot(turn, LightTravel) / _maxTilt;
            _glints.Slide(light);
            _innerFrameSheen.Slide(LightAt(light, _innerFrameSheen));
            foreach (CardSheen sheen in _softSheens)
                sheen.Slide(LightAt(light, sheen));
            _foil.rectTransform.anchoredPosition = _foilRest + Vector2.right * (light - LightRest);
        }

        private static void Slide(Part part, Vector2 slide)
        {
            part.Rect.anchoredPosition = part.Rest + slide * part.Depth;
            if (part.Shadow != null)
                part.Shadow.effectDistance = ShadowOffset - slide * (part.Depth * ShadowLag);
        }

        // The light's place along a part's own top edge. The band leans, so a lower part meets it further left.
        private float LightAt(float light, CardSheen sheen)
        {
            Vector2 corner = ((RectTransform)sheen.transform.parent).anchoredPosition;
            return light + corner.y * CardSheen.Lean - corner.x;
        }

        private static void Set(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private static Color Faded(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }
    }
}
