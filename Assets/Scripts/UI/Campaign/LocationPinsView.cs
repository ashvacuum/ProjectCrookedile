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
    /// Today's locations as pins on the city: name plate, icon (or initials) and travel time, each standing on its own
    /// building in its district (<see cref="CampaignCity.TryGetLocationPosition"/>) and following the camera. A location
    /// that can't be entered now is dimmed. Clicks go to <see cref="Clicked"/>; <see cref="CampaignFlow"/> decides
    /// what a click does. For the gamepad, <see cref="TryGetNearest"/>, <see cref="Lock"/> and <see cref="Activate"/>
    /// let <see cref="CampaignGamepadInput"/> aim at a pin from the screen's centre. Reads the run; never changes it.
    /// </summary>
    public class LocationPinsView : UIPanel
    {
        [Tooltip("The run's city: its district positions place the pins.")]
        [SerializeField]
        private CampaignCity _city;

        [Tooltip("The camera that shows the city.")]
        [SerializeField]
        private Camera _camera;

        [Tooltip("Map Pin prefab: a Button with Name Plate/Name, Circle/Icon, Circle/Initials and Hours/Value children.")]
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

        [Tooltip("Pin circle colour for battles.")]
        [SerializeField]
        private Color _battleColour = new Color(0.55f, 0.16f, 0.14f);

        [Tooltip("Pin circle colour for events.")]
        [SerializeField]
        private Color _eventColour = new Color(0.12f, 0.36f, 0.33f);

        [Tooltip("Opacity of a pin that can't be entered now.")]
        [SerializeField, Range(0f, 1f)]
        private float _blockedAlpha = 0.6f;

        [Tooltip("Extra scale on the pin the gamepad has locked onto.")]
        [SerializeField, Range(1f, 2f)]
        private float _lockedScale = 1.2f;

        [Tooltip("Ring colour around the locked pin's circle.")]
        [SerializeField]
        private Color _lockedRing = new Color(0.98f, 0.78f, 0.3f);

        /// <summary>A pin was clicked.</summary>
        public event Action<EncounterData> Clicked;

        private sealed class Pin
        {
            public EncounterData Location;
            public RectTransform Rect;
            public Button Button;
            public Outline Ring;
            public Color RingColour;

            // Where the location's building is on screen, in pixels, before the pin is kept inside the edges.
            public Vector2 Screen;
            public bool InFront;
        }

        private readonly List<Pin> _pins = new List<Pin>();
        private EncounterData _locked;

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

        /// <summary>Marks one pin as the gamepad's lock (grown, gold ring); null clears it.</summary>
        public void Lock(EncounterData location) => _locked = location;

        /// <summary>Does what clicking the location's pin does, if that pin can be clicked now.</summary>
        public void Activate(EncounterData location)
        {
            var pin = _pins.Find(p => p.Location == location);
            if (pin != null && pin.Button != null && pin.Button.interactable)
                Clicked?.Invoke(location);
        }

        /// <summary>Shows a pin per location, replacing any shown before. Null or empty clears the map.</summary>
        public void Show(IEnumerable<EncounterData> locations)
        {
            foreach (var pin in _pins)
                if (pin.Rect != null)
                    Destroy(pin.Rect.gameObject);
            _pins.Clear();
            _locked = null;

            var state = RunState.Current;
            if (locations == null || state == null)
                return;

            foreach (var location in locations)
                _pins.Add(Spawn(location, state));

            Place();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            Place();
        }

        private Pin Spawn(EncounterData location, RunState state)
        {
            var plan = state.PlanVisit(location);
            var pin = (RectTransform)Instantiate(_pinPrefab, transform).transform;
            string label = string.IsNullOrEmpty(location.DisplayName) ? location.name : location.DisplayName;
            pin.name = label;

            Text(pin, "Name Plate/Name", label);
            Text(pin, "Hours/Value", Duration(plan.TravelMinutes));

            var icon = pin.Find("Circle/Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = location.MapIcon;
                icon.gameObject.SetActive(location.MapIcon != null);
            }
            var initials = Text(pin, "Circle/Initials", location.MapIcon != null ? string.Empty : Battle.CarriedAlliesPanel.Initials(label));
            if (initials != null)
                initials.gameObject.SetActive(location.MapIcon == null);

            var circle = pin.Find("Circle")?.GetComponent<Image>();
            if (circle != null)
                circle.color = location is BattleEncounterData ? _battleColour : _eventColour;

            var group = pin.GetComponent<CanvasGroup>();
            if (group != null)
                group.alpha = plan.CanEnter ? 1f : _blockedAlpha;

            var button = pin.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = plan.CanEnter;
                button.onClick.AddListener(() => Clicked?.Invoke(location));
            }
            var ring = circle != null ? circle.GetComponent<Outline>() : null;
            return new Pin
            {
                Location = location,
                Rect = pin,
                Button = button,
                Ring = ring,
                RingColour = ring != null ? ring.effectColor : Color.white,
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
                bool locked = pin.Location == _locked;
                float pinScale = locked ? scale * _lockedScale : scale;
                pin.Rect.localScale = new Vector3(pinScale, pinScale, 1f);
                if (pin.Ring != null)
                    pin.Ring.effectColor = locked ? _lockedRing : pin.RingColour;
                if (locked)
                    pin.Rect.SetAsLastSibling();

                Vector3 world = _city.TryGetLocationPosition(pin.Location, out var position)
                    ? position
                    : _city.DowntownPosition;
                Vector3 screen = _camera.WorldToScreenPoint(world);
                pin.Screen = screen;
                pin.InFront = screen.z > 0f;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local);
                // A pin whose district is off-screen waits at the nearest edge, so every location stays in reach.
                Rect area = parent.rect;
                Vector2 size = pin.Rect.rect.size * pinScale;
                local.x = Mathf.Clamp(local.x, area.xMin + size.x * 0.5f, area.xMax - size.x * 0.5f);
                local.y = Mathf.Clamp(local.y, area.yMin + _bottomMargin, area.yMax - _topMargin - size.y);
                pin.Rect.anchoredPosition = local;
            }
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
