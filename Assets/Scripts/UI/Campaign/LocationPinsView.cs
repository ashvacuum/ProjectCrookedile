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
    /// Today's locations as pins on the city: name plate, icon (or initials) and travel time, standing on their
    /// district's building and following the camera. Pins sharing a district fan out side by side. A location
    /// that can't be entered now is dimmed. Clicks go to <see cref="Clicked"/>; <see cref="CampaignFlow"/> decides
    /// what a click does. Reads the run; never changes it.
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

        [Tooltip("Gap between the centres of pins that share a district, in canvas units.")]
        [SerializeField, Min(0f)]
        private float _spread = 120f;

        [Tooltip("Room kept clear under the top edge (the Top Bar) when an off-screen pin waits at the edge.")]
        [SerializeField, Min(0f)]
        private float _topMargin = 110f;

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
        private float _blockedAlpha = 0.45f;

        /// <summary>A pin was clicked.</summary>
        public event Action<EncounterData> Clicked;

        private readonly List<(EncounterData location, RectTransform pin, float offset)> _pins =
            new List<(EncounterData, RectTransform, float)>();

        /// <summary>Shows a pin per location, replacing any shown before. Null or empty clears the map.</summary>
        public void Show(IEnumerable<EncounterData> locations)
        {
            foreach (var entry in _pins)
                if (entry.pin != null)
                    Destroy(entry.pin.gameObject);
            _pins.Clear();

            var state = RunState.Current;
            if (locations == null || state == null)
                return;

            var byDistrict = new Dictionary<object, List<EncounterData>>();
            foreach (var location in locations)
            {
                object key = location.District != null ? location.District : state.CurrentDistrict;
                if (key == null)
                    key = NoDistrict;
                if (!byDistrict.TryGetValue(key, out var list))
                    byDistrict[key] = list = new List<EncounterData>();
                list.Add(location);
            }

            foreach (var group in byDistrict.Values)
                for (int i = 0; i < group.Count; i++)
                    _pins.Add((group[i], Spawn(group[i], state), (i - (group.Count - 1) * 0.5f) * _spread));

            Place();
        }

        // Groups local locations while the player is in no district yet (dictionary keys can't be null).
        private static readonly object NoDistrict = new object();

        protected override void LateUpdate()
        {
            base.LateUpdate();
            Place();
        }

        private RectTransform Spawn(EncounterData location, RunState state)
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
            var initials = Text(pin, "Circle/Initials", location.MapIcon != null ? string.Empty : Initials(label));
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
            return pin;
        }

        private void Place()
        {
            if (_pins.Count == 0 || _camera == null || _city == null)
                return;

            var parent = (RectTransform)transform;
            var state = RunState.Current;
            foreach (var (location, pin, offset) in _pins)
            {
                var district = location.District != null ? location.District : state?.CurrentDistrict;
                Vector3 world =
                    district != null && _city.DistrictPositions.TryGetValue(district, out var position)
                        ? position
                        : _city.DowntownPosition;
                Vector3 screen = _camera.WorldToScreenPoint(world);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local);
                // A pin whose district is off-screen waits at the nearest edge, so every location stays in reach.
                Rect area = parent.rect;
                Vector2 size = pin.rect.size;
                local.x = Mathf.Clamp(local.x + offset, area.xMin + size.x * 0.5f, area.xMax - size.x * 0.5f);
                local.y = Mathf.Clamp(local.y, area.yMin + _bottomMargin, area.yMax - _topMargin - size.y);
                pin.anchoredPosition = local;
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

        private static string Initials(string name)
        {
            var words = name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
                return "?";
            return words.Length == 1
                ? words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpperInvariant()
                : $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";
        }
    }
}
