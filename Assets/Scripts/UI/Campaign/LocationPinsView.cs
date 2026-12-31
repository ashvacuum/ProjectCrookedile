using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.City;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// Today's locations as pins on the city: name, map icon and travel time, each standing on its own
    /// building in its district (<see cref="CampaignCity.TryGetLocationPosition"/>) and following the camera. A location
    /// that can't be entered now is dimmed, but can still be selected to read why. One that closes soon says when beside
    /// its travel time, one that has just appeared has its name in gold, and an elite battle wears a crown. A click selects its pin
    /// (<see cref="Selected"/>; the location card shows it); the gamepad selects through <see cref="Select"/> after
    /// aiming with <see cref="TryGetNearest"/>. Where names overlap, only the front one shows. The selected pin grows, bobs and wears a gold ring. Reads the run;
    /// never changes it.
    /// </summary>
    public class LocationPinsView : UIPanel
    {
        [Tooltip("The run's city: its district positions place the pins.")]
        [SerializeField]
        private CampaignCity _city;

        [Tooltip("The camera that shows the city.")]
        [SerializeField]
        private Camera _camera;

        [Tooltip("Map Pin prefab: a Button with Name Plate/Name, Circle/Icon, Circle/Elite Crown and Hours/Value children.")]
        [SerializeField]
        private GameObject _pinPrefab;

        [Tooltip("Camera zoom (half the screen's height in world units) at which pins show at the prefab's size.")]
        [SerializeField, Min(0.5f)]
        private float _referenceZoom = 6f;

        [Tooltip(
            "Smallest pin scale when zoomed out. At 0.8 the prefab's 20-unit name and hours text is 16 at the 1080p reference, the smallest that reads on a Steam Deck."
        )]
        [SerializeField, Range(0.3f, 1f)]
        private float _minScale = 0.8f;

        [Tooltip("Largest pin scale when zoomed in.")]
        [SerializeField, Range(1f, 3f)]
        private float _maxScale = 1.35f;

        [Tooltip("Room kept clear under the top edge (the Top Bar) when an off-screen pin waits at the edge.")]
        [SerializeField, Min(0f)]
        private float _topMargin = 74f;

        [Tooltip("Room kept clear above the bottom edge when an off-screen pin waits at the edge.")]
        [SerializeField, Min(0f)]
        private float _bottomMargin = 16f;

        [Tooltip("Pin art for battles; when set it replaces the battle colour.")]
        [SerializeField]
        private Sprite _battlePin;

        [Tooltip("Pin art for events; when set it replaces the event colour.")]
        [SerializeField]
        private Sprite _eventPin;

        [Tooltip("Pin art for shops; when set it replaces the shop colour.")]
        [SerializeField]
        private Sprite _shopPin;

        [Tooltip("Pin circle colour for battles.")]
        [SerializeField]
        private Color _battleColour = new Color(0.55f, 0.16f, 0.14f);

        [Tooltip("Pin circle colour for events.")]
        [SerializeField]
        private Color _eventColour = new Color(0.12f, 0.36f, 0.33f);

        [Tooltip("Pin circle colour for shops.")]
        [SerializeField]
        private Color _shopColour = new Color(0.31f, 0.45f, 0.13f);

        [Tooltip("Opacity of a pin that can't be entered now.")]
        [SerializeField, Range(0f, 1f)]
        private float _blockedAlpha = 0.6f;

        [Tooltip("A pin says when it closes once the player would arrive this many minutes before that, or fewer.")]
        [SerializeField, Min(0)]
        private int _closingSoonMinutes = 60;

        [Tooltip("Room left and right of the text when the travel badge grows to fit a closing time, in total.")]
        [SerializeField, Min(0f)]
        private float _badgePadding = 24f;

        [Tooltip("Colour of a closing time.")]
        [SerializeField]
        private Color _closingColour = new Color(1f, 0.62f, 0.45f);

        [Tooltip("Name colour of a stop that has just appeared.")]
        [SerializeField]
        private Color _newColour = new Color(0.86f, 0.66f, 0.27f);

        [Tooltip("Extra scale on the selected pin.")]
        [SerializeField, Range(1f, 2f)]
        private float _selectedScale = 1.25f;

        [Tooltip("Height and speed (cycles per second) of the selected pin's bob.")]
        [SerializeField]
        private Vector2 _bob = new Vector2(5f, 1.2f);

        [Tooltip("Pins stand this far above their building, in canvas units, so the gamepad reticle on the building stays clear of the travel badge.")]
        [SerializeField, Min(0f)]
        private float _lift = 16f;

        /// <summary>The selected location changed (null: none).</summary>
        public event Action<EncounterData> Selected;

        private sealed class Pin
        {
            public EncounterData Location;
            public RectTransform Rect;
            public RectTransform Plate;
            public CanvasGroup PlateGroup;
            public Button Button;

            // Where the location's building is on screen, in pixels, before the pin is kept inside the edges.
            public Vector2 Screen;
            public bool InFront;
        }

        private readonly List<Pin> _pins = new List<Pin>();
        private EncounterData _selected;

        /// <summary>True while pins are on the map (none while a panel covers it).</summary>
        public bool HasPins => _pins.Count > 0;

        /// <summary>
        /// The pin whose building is nearest <paramref name="screenPoint"/>, within <paramref name="maxPixels"/>, and
        /// where that building is on screen.
        /// </summary>
        public bool TryGetNearest(Vector2 screenPoint, float maxPixels, out EncounterData location, out Vector2 pinScreen)
        {
            location = null;
            pinScreen = default;
            float best = maxPixels;
            foreach (var pin in _pins)
            {
                float distance = Vector2.Distance(pin.Screen, screenPoint);
                if (pin.InFront && distance <= best)
                {
                    best = distance;
                    location = pin.Location;
                    pinScreen = pin.Screen;
                }
            }
            return location != null;
        }

        /// <summary>The selected location, or null.</summary>
        public EncounterData Selection => _selected;

        /// <summary>Selects a location's pin (null clears) and reports a change through <see cref="Selected"/>.</summary>
        public void Select(EncounterData location)
        {
            if (location == _selected)
                return;
            _selected = location;
            Selected?.Invoke(location);
        }

        /// <summary>
        /// Shows a pin per location, replacing any shown before. Null or empty clears the map.
        /// <paramref name="justAppeared"/> are the ones to call out as new.
        /// </summary>
        public void Show(IEnumerable<EncounterData> locations, ICollection<EncounterData> justAppeared = null)
        {
            foreach (var pin in _pins)
                if (pin.Rect != null)
                    Destroy(pin.Rect.gameObject);
            _pins.Clear();
            Select(null);

            var state = RunState.Current;
            if (locations == null || state == null)
                return;

            foreach (var location in locations)
                _pins.Add(Spawn(location, state, justAppeared != null && justAppeared.Contains(location)));

            Place();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            Place();
        }

        private Pin Spawn(EncounterData location, RunState state, bool isNew)
        {
            var plan = state.PlanVisit(location);
            var pin = (RectTransform)Instantiate(_pinPrefab, transform).transform;
            string label = location.LocalizedName;
            pin.name = label;

            var plate = Text(pin, "Name Plate/Name", label);
            if (plate != null && isNew && plan.CanEnter)
                plate.color = _newColour;

            var hours = Text(pin, "Hours/Value", Duration(plan.TravelMinutes));
            if (hours != null && plan.CanEnter && location.ClosingMinute - plan.ArrivalMinute <= _closingSoonMinutes)
            {
                hours.text +=
                    $" <color=#{ColorUtility.ToHtmlStringRGB(_closingColour)}>till {CampaignTravelData.FormatClock(location.ClosingMinute)}</color>";
                // The badge is sized for a travel time alone; it grows by what the closing time adds.
                var badge = (RectTransform)hours.transform.parent;
                badge.sizeDelta = new Vector2(hours.GetPreferredValues(hours.text).x + _badgePadding, badge.sizeDelta.y);
            }

            var icon = pin.Find("Circle/Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = location.MapIcon;
                icon.gameObject.SetActive(location.MapIcon != null);
            }

            var circle = pin.Find("Circle")?.GetComponent<Image>();
            if (circle != null)
            {
                var (art, colour) = location switch
                {
                    BattleEncounterData => (_battlePin, _battleColour),
                    ShopEncounterData => (_shopPin, _shopColour),
                    _ => (_eventPin, _eventColour),
                };
                if (art != null)
                    circle.sprite = art;
                circle.color = art != null ? Color.white : colour;
            }

            var crown = pin.Find("Circle/Elite Crown");
            if (crown != null)
                crown.gameObject.SetActive(location is BattleEncounterData { IsElite: true });

            var group = pin.GetComponent<CanvasGroup>();
            if (group != null)
                group.alpha = plan.CanEnter ? 1f : _blockedAlpha;

            var button = pin.GetComponent<Button>();
            if (button != null)
                button.onClick.AddListener(() => Select(location));
            var namePlate = pin.Find("Name Plate") as RectTransform;
            return new Pin
            {
                Location = location,
                Rect = pin,
                Plate = namePlate,
                PlateGroup = namePlate != null ? namePlate.GetComponent<CanvasGroup>() : null,
                Button = button,
            };
        }

        private void Place()
        {
            if (_pins.Count == 0 || _camera == null || _city == null)
                return;

            var parent = (RectTransform)transform;
            // Pins grow as the map zooms in and shrink as it zooms out, more gently than the map (square root), never
            // below the size the prefab's text stays readable at on a Steam Deck.
            float scale = Mathf.Clamp(
                Mathf.Sqrt(_referenceZoom / Mathf.Max(0.01f, _camera.orthographicSize)),
                _minScale,
                _maxScale
            );
            foreach (var pin in _pins)
            {
                bool selected = pin.Location == _selected;
                float pinScale = selected ? scale * _selectedScale : scale;
                pin.Rect.localScale = new Vector3(pinScale, pinScale, 1f);
                if (selected)
                    pin.Rect.SetAsLastSibling();
                float rise = _lift * scale;
                if (selected)
                    rise += _bob.x * scale * (0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * _bob.y * 2f * Mathf.PI)));

                Vector3 world = _city.TryGetLocationPosition(pin.Location, out var position)
                    ? position
                    : _city.DowntownPosition;
                Vector3 screen = _camera.WorldToScreenPoint(world);
                pin.Screen = screen;
                pin.InFront = screen.z > 0f;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local);
                local.y += rise;
                // A pin whose district is off-screen waits at the nearest edge, so every location stays in reach.
                Rect area = parent.rect;
                // A long name's plate is wider than the pin; the wider of the two stays on screen.
                float width = Mathf.Max(pin.Rect.rect.width, pin.Plate != null ? pin.Plate.rect.width : 0f);
                Vector2 size = new Vector2(width, pin.Rect.rect.height) * pinScale;
                local.x = Mathf.Clamp(local.x, area.xMin + size.x * 0.5f, area.xMax - size.x * 0.5f);
                local.y = Mathf.Clamp(local.y, area.yMin + _bottomMargin, area.yMax - _topMargin - size.y);
                pin.Rect.anchoredPosition = local;
            }

            foreach (var pin in _pins)
                if (pin.PlateGroup != null)
                    pin.PlateGroup.alpha = IsNameCovered(pin) ? 0f : 1f;
        }

        // Names have no background, so two on the same spot would be unreadable.
        private bool IsNameCovered(Pin pin)
        {
            Rect area = NameArea(pin);
            foreach (var other in _pins)
                if (
                    other.Plate != null
                    && other.Rect.GetSiblingIndex() > pin.Rect.GetSiblingIndex()
                    && NameArea(other).Overlaps(area)
                )
                    return true;
            return false;
        }

        private static Rect NameArea(Pin pin)
        {
            float scale = pin.Rect.localScale.x;
            Vector2 size = pin.Plate.rect.size * scale;
            Vector2 foot = pin.Rect.anchoredPosition + pin.Plate.anchoredPosition * scale;
            return new Rect(foot.x - size.x * 0.5f, foot.y, size.x, size.y);
        }

        private static TMP_Text Text(Transform pin, string path, string value)
        {
            var text = pin.Find(path)?.GetComponent<TMP_Text>();
            if (text != null)
                text.text = value;
            return text;
        }

        /// <summary>"2h", "45m" or "1h30".</summary>
        internal static string Duration(int minutes)
        {
            int hours = minutes / CampaignTravelData.MINUTES_PER_HOUR;
            int rest = minutes % CampaignTravelData.MINUTES_PER_HOUR;
            if (hours == 0)
                return $"{rest}m";
            return rest == 0 ? $"{hours}h" : $"{hours}h{rest:00}";
        }
    }
}
