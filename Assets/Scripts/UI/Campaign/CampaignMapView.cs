using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.City;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using TMPro;

namespace Crookedile.UI.Campaign
{
    // The campaign map's camera and district labels over the run's city: drag to pan, scroll to zoom toward the
    // cursor, both clamped to the city and ignored over the HUD. Each district gets a parchment label hanging below its
    // building, and the current district's is gold. Reads the run; never changes it.
    public sealed class CampaignMapView : MonoBehaviour
    {
        private enum DragButton
        {
            Left,
            Right,
            Middle,
        }

        [Tooltip("The run's city: its bounds clamp the camera and its district positions place the markers.")]
        [SerializeField]
        private CampaignCity _city;

        [Tooltip("The camera that shows the city.")]
        [SerializeField]
        private Camera _camera;

        [Tooltip("HUD layer the district labels go in, beneath the pins.")]
        [SerializeField]
        private RectTransform _labelLayer;

        [Tooltip("District Label prefab: a parchment Image with a Name text child, pivot at its top centre.")]
        [SerializeField]
        private GameObject _labelPrefab;

        [Tooltip("Label colour for the district the player is in.")]
        [SerializeField]
        private Color _hereColour = new Color(0.86f, 0.66f, 0.27f, 0.97f);

        [Tooltip("Gap between a building and the label hanging below it, in canvas units.")]
        [SerializeField, Min(0f)]
        private float _labelDrop = 10f;

        [Tooltip("Mouse button that drags the map.")]
        [SerializeField]
        private DragButton _dragButton = DragButton.Left;

        [Tooltip("Zoom when a city is shown: half the screen's height, in world units. One cell is 0.5 units tall.")]
        [SerializeField, Min(0.5f), SuffixLabel("units", true)]
        private float _startZoom = 6f;

        [Tooltip("Closest and farthest zoom the scroll wheel allows, as half the screen's height in world units.")]
        [SerializeField, MinMaxSlider(0.5f, 40f, true)]
        private Vector2 _zoomRange = new Vector2(2.5f, 18f);

        [Tooltip("Seconds the camera takes to pull out from a location on the way back; the clock runs the visit's hours over the same time.")]
        [SerializeField, Min(0f)]
        private float _zoomOutSeconds = 1.4f;

        [Tooltip("How much one scroll notch zooms.")]
        [SerializeField, Range(0.01f, 0.5f)]
        private float _zoomPerNotch = 0.12f;

        [Tooltip("How fast the zoom springs to where the wheel sent it, in cycles per second.")]
        [SerializeField, Range(0.5f, 8f)]
        private float _zoomSpringFrequency = 2.4f;

        [Tooltip("Seconds for the campaign camera to follow the player and travel to a chosen district.")]
        [SerializeField, Min(0f)]
        private float _travelPanSeconds = 0.55f;

        [Tooltip("Zoom spring damping: 1 settles without overshoot, lower overshoots and bounces back a little.")]
        [SerializeField, Range(0.2f, 1.5f)]
        private float _zoomDamping = 0.62f;

        [Tooltip(
            "Outline around the buildings of districts with a location still open today: rgb is the colour, alpha the strength. Alpha 0 turns it off."
        )]
        [SerializeField]
        [FormerlySerializedAs("_openGlow")]
        private Color _openOutline = new Color(1f, 0.8f, 0.35f, 0.9f);

        private readonly HashSet<DistrictData> _outlined = new HashSet<DistrictData>();
        private readonly HashSet<DistrictData> _open = new HashSet<DistrictData>();

        private readonly Dictionary<DistrictData, (RectTransform rect, Image plate, Color colour)> _markers =
            new Dictionary<DistrictData, (RectTransform, Image, Color)>();
        private bool _dragging;
        private Vector3 _dragAnchor;
        private float _zoomTarget = 6f;

        // The location the map last closed in on, kept across the scene change so the map comes back on it.
        private static Vector3? _returnFrom;
        private float _zoomVelocity;
        private bool _zoomAnchored;
        private bool _transitioning;
        private Vector2 _zoomAnchorScreen;
        private Vector3 _zoomAnchorWorld;

        #region Lifecycle

        private void OnEnable()
        {
            if (_city != null)
            {
                _city.Built += OnCityBuilt;
            }
        }

        private void OnDisable()
        {
            if (_city != null)
            {
                _city.Built -= OnCityBuilt;
            }
        }

        private void Update()
        {
            if (_camera == null || _city == null || Mouse.current == null)
            {
                return;
            }

            if (_transitioning)
            {
                SpringZoom(Time.unscaledDeltaTime);
                Clamp();
                return;
            }

            Mouse mouse = Mouse.current;
            Vector2 pointer = mouse.position.ReadValue();
            ButtonControl button = DragControl(mouse);
            if (button.wasPressedThisFrame && !OverPanel(pointer))
            {
                _dragging = true;
                _dragAnchor = ScreenToWorld(pointer);
            }
            else if (!button.isPressed)
            {
                _dragging = false;
            }

            // Keep the world point grabbed under the cursor.
            if (_dragging)
            {
                _camera.transform.position += _dragAnchor - ScreenToWorld(pointer);
            }

            // A notch moves the target; the camera springs to it around the point under the cursor.
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f && !_dragging && !OverPanel(pointer))
            {
                ZoomBy(Mathf.Sign(scroll), pointer);
            }

            if (_dragging)
            {
                _zoomAnchored = false;
            }

            SpringZoom(Time.unscaledDeltaTime);
            Clamp();
        }

        // After the camera moves, so markers never trail it by a frame.
        private void LateUpdate()
        {
            UpdateMarkers();
            UpdateOutlines();
        }

        #endregion

        #region Private API

        private void OnCityBuilt()
        {
            if (_camera == null)
            {
                return;
            }

            // Open on the district the run is in, else downtown; back from a location, close in on it until ZoomOut.
            _camera.orthographic = true;
            _transitioning = _returnFrom.HasValue;
            _zoomTarget = _returnFrom.HasValue ? _zoomRange.x : _startZoom;
            _camera.orthographicSize = _zoomTarget;
            _zoomVelocity = 0f;
            _zoomAnchored = false;
            Vector3 focus = _returnFrom ?? HomeFocus();
            _camera.transform.position = new Vector3(focus.x, focus.y, _camera.transform.position.z);
            Clamp();
            RebuildMarkers();
            // A rebuilt city has fresh buildings with no outline, so every open district is outlined again.
            _outlined.Clear();
            UpdateOutlines();
        }

        // Where the map rests: the district the run is in, else downtown.
        private Vector3 HomeFocus()
        {
            DistrictData here = RunState.Current != null ? RunState.Current.CurrentDistrict : null;
            return here != null && _city.DistrictPositions.TryGetValue(here, out Vector3 position)
                ? position
                : _city.DowntownPosition;
        }

        // Outlines the districts with a location still on today's list and clears the rest. Only changes
        // touch the renderers, so a quiet frame costs one pass over today's few locations.
        private void UpdateOutlines()
        {
            if (_city == null)
                return;
            RunState run = RunState.Current;
            _open.Clear();
            if (run != null && run.TodaysLocationsDay == run.Day)
            {
                foreach (EncounterData location in run.TodaysLocations)
                {
                    if (location != null && location.District != null)
                    {
                        _open.Add(location.District);
                    }
                }
            }

            if (_open.SetEquals(_outlined))
            {
                return;
            }

            foreach (DistrictData district in _outlined)
            {
                if (!_open.Contains(district))
                {
                    _city.SetDistrictOutline(district, Color.clear);
                }
            }

            foreach (DistrictData district in _open)
            {
                if (!_outlined.Contains(district))
                {
                    _city.SetDistrictOutline(district, _openOutline);
                }
            }

            _outlined.Clear();
            _outlined.UnionWith(_open);
        }

        private ButtonControl DragControl(Mouse mouse)
        {
            switch (_dragButton)
            {
                case DragButton.Right:
                    return mouse.rightButton;
                case DragButton.Middle:
                    return mouse.middleButton;
                default:
                    return mouse.leftButton;
            }
        }

        private Vector3 ScreenToWorld(Vector2 screen)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            world.z = 0f;
            return world;
        }

        // The whole view stays on the map, never past its edges: zoom is capped at the most the map's narrow side
        // can fill, then the centre is pulled in until every corner of the view stands on a map cell.
        /// <summary>The camera that shows the city.</summary>
        public Camera Camera => _camera;

        /// <summary>Moves the view by a world-space offset (gamepad stick, aim assist), kept inside the city.</summary>
        public void Pan(Vector3 worldDelta)
        {
            if (_camera == null || _city == null)
            {
                return;
            }

            _camera.transform.position += worldDelta;
            // A zoom still springing keeps its screen point; the world under it moved with the pan.
            _zoomAnchorWorld += worldDelta;
            Clamp();
        }

        /// <summary>Follows the current district, then carries the view to the chosen destination.</summary>
        public async UniTask NavigateToDistrict(DistrictData current, DistrictData destination)
        {
            if (_camera == null || _city == null || !_city.IsBuilt || destination == null)
                return;

            _transitioning = true;
            _dragging = false;
            try
            {
                if (current != null)
                    await FocusDistrict(current);
                if (destination != current)
                    await FocusDistrict(destination);
            }
            finally
            {
                _transitioning = false;
            }
        }

        /// <summary>
        /// Leaving for a location: the camera glides onto it and springs in to the closest zoom over
        /// <paramref name="seconds"/>, so the closing iris lands on it. The map stays there, input off, until
        /// <see cref="ZoomOut"/>, and a map scene loaded in the meantime opens on it too.
        /// </summary>
        public async UniTask ZoomInOn(EncounterData location, float seconds)
        {
            if (_camera == null || _city == null || !_city.TryGetLocationPosition(location, out Vector3 focus))
                return;
            _returnFrom = focus;
            _transitioning = true;
            _dragging = false;
            _zoomAnchored = false;
            _zoomTarget = _zoomRange.x;
            _camera.transform.DOKill();
            await _camera.transform
                .DOMove(new Vector3(focus.x, focus.y, _camera.transform.position.z), seconds)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject)
                .AsyncWaitForCompletion();
        }

        /// <summary>
        /// Back from a location: the camera pulls out from it to the map's usual view over <paramref name="seconds"/>,
        /// then map input comes back. Nothing when the map isn't zoomed in on a location.
        /// </summary>
        public async UniTask ZoomOut(float seconds)
        {
            if (!_returnFrom.HasValue || _camera == null || _city == null)
                return;
            _returnFrom = null;
            Vector3 home = HomeFocus();
            _camera.transform.DOKill();
            DOTween.Kill(this);
            await DOTween
                .Sequence()
                .Join(_camera.transform.DOMove(new Vector3(home.x, home.y, _camera.transform.position.z), seconds))
                .Join(DOTween.To(() => _zoomTarget, value => _zoomTarget = value, _startZoom, seconds))
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetTarget(this)
                .SetLink(gameObject)
                .AsyncWaitForCompletion();
            _transitioning = false;
        }

        /// <summary>Seconds the camera takes to pull out from a location on the way back.</summary>
        public float ZoomOutSeconds => _returnFrom.HasValue ? _zoomOutSeconds : 0f;

        private async UniTask FocusDistrict(DistrictData district)
        {
            if (!_city.DistrictPositions.TryGetValue(district, out Vector3 focus))
                return;

            Vector3 target = _city.ClampViewCenter(
                new Vector3(focus.x, focus.y, _camera.transform.position.z),
                _camera.orthographicSize * _camera.aspect,
                _camera.orthographicSize
            );
            _camera.transform.DOKill();
            if (_travelPanSeconds <= 0f)
            {
                _camera.transform.position = target;
                return;
            }

            await _camera.transform
                .DOMove(target, _travelPanSeconds)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnUpdate(Clamp)
                .AsyncWaitForCompletion();
        }

        /// <summary>
        /// Zooms by wheel notches (positive in, fractions allowed for a held stick), springing there around
        /// <paramref name="screenPoint"/>, which stays put on screen.
        /// </summary>
        public void ZoomBy(float notches, Vector2 screenPoint)
        {
            if (_camera == null || _city == null || notches == 0f)
            {
                return;
            }

            _zoomTarget = Mathf.Clamp(
                _zoomTarget * Mathf.Pow(1f - _zoomPerNotch, notches),
                Mathf.Min(_zoomRange.x, _zoomRange.y),
                Mathf.Min(Mathf.Max(_zoomRange.x, _zoomRange.y), _city.MaxViewHalfHeight(_camera.aspect))
            );
            _zoomAnchorScreen = screenPoint;
            _zoomAnchorWorld = ScreenToWorld(screenPoint);
            _zoomAnchored = true;
        }

        // Moves the zoom toward its target on a damped spring in log space, so each notch feels the same at any zoom and
        // a quick run of notches overshoots a touch and settles. Keeps the scrolled-on point under the cursor meanwhile.
        private void SpringZoom(float deltaTime)
        {
            float target = Mathf.Log(_zoomTarget);
            float current = Mathf.Log(_camera.orthographicSize);
            if (Mathf.Abs(current - target) < 0.0005f && Mathf.Abs(_zoomVelocity) < 0.0005f)
            {
                _zoomVelocity = 0f;
                _zoomAnchored = false;
                return;
            }

            float omega = 2f * Mathf.PI * _zoomSpringFrequency;
            // Small fixed steps keep the spring stable through a frame hitch.
            for (float left = Mathf.Min(deltaTime, 0.1f); left > 0f; left -= 1f / 240f)
            {
                float step = Mathf.Min(left, 1f / 240f);
                _zoomVelocity += (-omega * omega * (current - target) - 2f * _zoomDamping * omega * _zoomVelocity) * step;
                current += _zoomVelocity * step;
            }

            _camera.orthographicSize = Mathf.Exp(current);
            if (_zoomAnchored)
            {
                _camera.transform.position += _zoomAnchorWorld - ScreenToWorld(_zoomAnchorScreen);
            }
        }

        private void Clamp()
        {
            if (!_city.IsBuilt)
            {
                return;
            }

            _camera.orthographicSize = Mathf.Min(
                _camera.orthographicSize,
                _city.MaxViewHalfHeight(_camera.aspect)
            );
            float halfHeight = _camera.orthographicSize;
            _camera.transform.position = _city.ClampViewCenter(
                _camera.transform.position,
                halfHeight * _camera.aspect,
                halfHeight
            );
        }

        // Whether the pointer is over the HUD, where clicks belong to the UI.
        private static bool OverPanel(Vector2 screen) =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private void RebuildMarkers()
        {
            foreach (var marker in _markers.Values)
            {
                if (marker.rect != null)
                {
                    Destroy(marker.rect.gameObject);
                }
            }

            _markers.Clear();
            if (_labelLayer == null || _labelPrefab == null)
            {
                return;
            }

            foreach (DistrictData district in _city.DistrictPositions.Keys)
            {
                var rect = (RectTransform)Instantiate(_labelPrefab, _labelLayer).transform;
                rect.name = district.DisplayName;
                rect.GetComponentInChildren<TMP_Text>().text = district.DisplayName;
                var plate = rect.GetComponentInChildren<Image>();
                _markers[district] = (rect, plate, plate.color);
            }
        }

        private void UpdateMarkers()
        {
            if (_markers.Count == 0 || _camera == null)
            {
                return;
            }

            DistrictData here = RunState.Current != null ? RunState.Current.CurrentDistrict : null;
            foreach (KeyValuePair<DistrictData, (RectTransform rect, Image plate, Color colour)> pair in _markers)
            {
                if (!_city.DistrictPositions.TryGetValue(pair.Key, out Vector3 world))
                {
                    continue;
                }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _labelLayer,
                    _camera.WorldToScreenPoint(world),
                    null,
                    out Vector2 local
                );
                pair.Value.rect.anchoredPosition = local + (Vector2.down * _labelDrop);
                pair.Value.plate.color = pair.Key == here ? _hereColour : pair.Value.colour;
            }
        }

        #endregion
    }
}
