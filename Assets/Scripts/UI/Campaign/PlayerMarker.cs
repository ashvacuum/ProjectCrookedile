using Crookedile.Data;
using Crookedile.Gameplay.City;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// "You are here" on the campaign map: a dot with a pulsing halo on the building of the run's current district,
    /// where every trip's travel is counted from (downtown before the run has a district). When that building is
    /// off-screen the dot waits at the nearest edge with a pointer aimed at it. Reads the run; never changes it.
    /// </summary>
    public class PlayerMarker : UIPanel
    {
        [SerializeField]
        private CampaignCity _city;

        [Tooltip("The camera that shows the city.")]
        [SerializeField]
        private Camera _camera;

        [Tooltip("The dot, halo and pointer together; hidden while no run or city exists.")]
        [SerializeField]
        private RectTransform _marker;

        [Tooltip("The ring that pulses out from the dot.")]
        [SerializeField]
        private Image _halo;

        [Tooltip("Points from the dot toward the real spot while the dot waits at an edge.")]
        [SerializeField]
        private RectTransform _pointer;

        [Tooltip("Seconds per pulse of the halo.")]
        [SerializeField, Min(0.2f)]
        private float _pulseSeconds = 1.6f;

        [Tooltip("How far the halo grows, as a multiple of its size, before it fades out.")]
        [SerializeField, Range(1f, 5f)]
        private float _haloReach = 2.6f;

        [Tooltip("Room kept from the screen's sides and bottom when the dot waits at an edge, in canvas units.")]
        [SerializeField, Min(0f)]
        private float _edgeMargin = 30f;

        [Tooltip("Room kept under the top edge (the Top Bar) when the dot waits there.")]
        [SerializeField, Min(0f)]
        private float _topMargin = 90f;

        [Tooltip("Distance from the dot's centre to the pointer, in canvas units.")]
        [SerializeField, Min(0f)]
        private float _pointerOffset = 11f;

        private float _haloAlpha = -1f;

        protected override void LateUpdate()
        {
            base.LateUpdate();
            var state = RunState.Current;
            bool shown = state != null && _city != null && _city.IsBuilt && _camera != null;
            _marker.gameObject.SetActive(shown);
            if (!shown)
                return;

            Vector3 world =
                state.CurrentDistrict != null && _city.DistrictPositions.TryGetValue(state.CurrentDistrict, out var position)
                    ? position
                    : _city.DowntownPosition;
            var parent = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, _camera.WorldToScreenPoint(world), null, out var real);
            Rect area = parent.rect;
            var placed = new Vector2(
                Mathf.Clamp(real.x, area.xMin + _edgeMargin, area.xMax - _edgeMargin),
                Mathf.Clamp(real.y, area.yMin + _edgeMargin, area.yMax - _topMargin)
            );
            _marker.anchoredPosition = placed;

            Vector2 away = real - placed;
            bool offScreen = away.sqrMagnitude > 1f;
            _pointer.gameObject.SetActive(offScreen);
            if (offScreen)
            {
                Vector2 direction = away.normalized;
                _pointer.anchoredPosition = direction * _pointerOffset;
                // The pointer is a square turned 45 degrees; its corner leads along the direction.
                _pointer.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg) - 45f);
            }

            if (_haloAlpha < 0f)
                _haloAlpha = _halo.color.a;
            float t = Mathf.Repeat(Time.unscaledTime / _pulseSeconds, 1f);
            _halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, _haloReach, t);
            Color colour = _halo.color;
            colour.a = _haloAlpha * (1f - t);
            _halo.color = colour;
        }
    }
}
