using Crookedile.Data.Campaign;
using Crookedile.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// Gamepad play for the campaign map, aimed from the screen's centre. The left stick pans, the right stick or the
    /// triggers zoom, Start opens the menu. A reticle marks the centre. Aim assist: near a pin the stick slows (friction)
    /// and, once the stick is let go, the view drifts the pin under the reticle; inside the lock radius the pin locks,
    /// which selects it and opens its location card, and Submit presses the card's Go. A firm push breaks the lock and
    /// closes the card. Moving the mouse hands
    /// control back to it and hides the reticle. Reads the project-wide Campaign and UI actions.
    /// </summary>
    [Debuggable("Input")]
    public class CampaignGamepadInput : UIPanel
    {
        [SerializeField]
        private CampaignMapView _map;

        [SerializeField]
        private LocationPinsView _pins;

        [SerializeField]
        private CampaignMenu _menu;

        [Tooltip("The location card; Submit presses its Go while a pin is locked.")]
        [SerializeField]
        private LocationCard _card;

        [Tooltip("The scene's popup router; the map takes no gamepad input while a popup is open.")]
        [SerializeField]
        private UIRouter _router;

        [Tooltip("Centre reticle, shown while the gamepad is in control.")]
        [SerializeField]
        private Graphic _reticle;

        [Tooltip("Reticle colour while a pin is locked.")]
        [SerializeField]
        private Color _reticleLocked = new Color(0.98f, 0.78f, 0.3f);

        [Header("Stick")]
        [Tooltip("Pan speed at full tilt, in screen heights per second.")]
        [SerializeField, Range(0.1f, 3f)]
        private float _panSpeed = 0.9f;

        [Tooltip("Zoom speed at full tilt, in wheel notches per second.")]
        [SerializeField, Range(0.5f, 20f)]
        private float _zoomSpeed = 6f;

        [Tooltip("Stick deflection below which the stick counts as let go.")]
        [SerializeField, Range(0f, 0.5f)]
        private float _deadZone = 0.15f;

        [Header("Aim assist (distances at the 1080p reference)")]
        [Tooltip("Within this distance of the centre a pin slows the stick and pulls the view.")]
        [SerializeField, Min(0f)]
        private float _assistRadius = 220f;

        [Tooltip("Within this distance the pin locks and Submit enters it.")]
        [SerializeField, Min(0f)]
        private float _lockRadius = 70f;

        [Tooltip("Stick speed left at a pin's centre (1 = no friction); it eases back to full at the assist radius.")]
        [SerializeField, Range(0.1f, 1f)]
        private float _friction = 0.45f;

        [Tooltip("How fast the view drifts a nearby pin under the reticle once the stick is let go, per second.")]
        [SerializeField, Range(0f, 20f)]
        private float _pull = 7f;

        [Tooltip("Stick deflection that breaks a lock.")]
        [SerializeField, Range(0.2f, 1f)]
        private float _breakout = 0.6f;

        private InputAction _pan;
        private InputAction _zoom;
        private InputAction _openMenu;
        private InputAction _submit;

        private bool _active;
        private EncounterData _locked;
        private Color _reticleIdle;

        private void OnEnable()
        {
            InputActionAsset actions = InputSystem.actions;
            _pan = actions?.FindAction("Campaign/Pan");
            _zoom = actions?.FindAction("Campaign/Zoom");
            _openMenu = actions?.FindAction("Campaign/Menu");
            _submit = actions?.FindAction("UI/Submit");
            if (_pan == null || _zoom == null || _openMenu == null || _submit == null)
                GameLogger.LogWarning<CampaignGamepadInput>(
                    "Project-wide input actions are missing Campaign/Pan, Campaign/Zoom, Campaign/Menu or UI/Submit; "
                        + "gamepad map input is off."
                );
            if (_reticle != null)
            {
                _reticleIdle = _reticle.color;
                _reticle.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_pan == null || _map == null || _pins == null)
                return;

            Gamepad pad = Gamepad.current;
            if (pad != null && PadTouched(pad))
                _active = true;
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)
                _active = false;

            bool popup = _router != null && _router.HasOpenPopup;
            if (_openMenu.WasPressedThisFrame() && _menu != null && !popup)
                _menu.Open();

            bool aiming = _active && !popup && _pins.HasPins;
            if (_reticle != null)
                _reticle.gameObject.SetActive(aiming);
            if (!aiming)
            {
                SetLock(null);
                return;
            }

            Aim(Time.unscaledDeltaTime);
            if (_locked != null && _submit.WasPressedThisFrame() && _card != null)
                _card.PressGo();
        }

        private void Aim(float deltaTime)
        {
            Camera camera = _map.Camera;
            var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float toPixels = Screen.height / 1080f;
            Vector2 stick = _pan.ReadValue<Vector2>();
            bool held = stick.magnitude > _deadZone;

            bool near = _pins.TryGetNearest(centre, _assistRadius * toPixels, out var target, out var pinScreen);
            float distance = near ? Vector2.Distance(pinScreen, centre) / toPixels : float.MaxValue;

            if (held)
            {
                // Friction: the stick slows across a pin so it is easy to stop on.
                float speed = near ? Mathf.Lerp(_friction, 1f, distance / _assistRadius) : 1f;
                Vector2 screenMove = stick * (_panSpeed * speed * Screen.height * deltaTime);
                _map.Pan(camera.ScreenToWorldPoint(centre + screenMove) - camera.ScreenToWorldPoint(centre));
            }
            else if (near)
            {
                // Pull: with the stick let go, the view settles the nearest pin under the reticle.
                float step = 1f - Mathf.Exp(-_pull * deltaTime);
                _map.Pan((camera.ScreenToWorldPoint(pinScreen) - camera.ScreenToWorldPoint(centre)) * step);
            }

            float zoom = _zoom.ReadValue<float>();
            if (Mathf.Abs(zoom) > _deadZone)
                _map.ZoomBy(zoom * _zoomSpeed * deltaTime, centre);

            if (_locked != null && (stick.magnitude > _breakout || !near || target != _locked || distance > _lockRadius * 1.5f))
                SetLock(null);
            if (_locked == null && near && distance <= _lockRadius && stick.magnitude <= _breakout)
                SetLock(target);
        }

        private void SetLock(EncounterData location)
        {
            if (location == _locked)
                return;
            _locked = location;
            _pins.Select(location);
            if (_reticle != null)
                _reticle.color = location != null ? _reticleLocked : _reticleIdle;
        }

        private bool PadTouched(Gamepad pad) =>
            pad.leftStick.ReadValue().magnitude > _deadZone
            || pad.rightStick.ReadValue().magnitude > _deadZone
            || pad.leftTrigger.ReadValue() > _deadZone
            || pad.rightTrigger.ReadValue() > _deadZone
            || pad.buttonSouth.wasPressedThisFrame
            || pad.startButton.wasPressedThisFrame
            || pad.dpad.ReadValue().sqrMagnitude > 0f;
    }
}
