using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crookedile.Gameplay.Input
{
    /// <summary>
    /// The device the player is using: the one that last produced an action. Button prompts follow it, and the mouse
    /// cursor is hidden while it is a gamepad. A gamepad found at the start counts as in use until something else is.
    /// </summary>
    public static class InputDeviceActivity
    {
        /// <summary>Pixels the mouse moves in a frame to take over from a gamepad.</summary>
        private const float MouseTakeoverPixels = 2f;

        /// <summary>Null until a device is used. Never a device that has been unplugged.</summary>
        public static InputDevice LastDevice { get; private set; }

        public static event Action<InputDevice> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onActionChange += OnActionChange;
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;
            Use(Gamepad.current);
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            bool gone = change is InputDeviceChange.Removed or InputDeviceChange.Disconnected;
            if (gone && device == LastDevice)
                Use(null);
            else if (change == InputDeviceChange.Added && LastDevice == null && device is Gamepad)
                Use(device);
        }

        private static void OnActionChange(object actionOrMap, InputActionChange change)
        {
            if (change != InputActionChange.ActionStarted && change != InputActionChange.ActionPerformed)
                return;

            if (actionOrMap is not InputAction action || action.activeControl == null)
                return;

            InputDevice device = action.activeControl.device;
            if (device is not Gamepad && device is not Keyboard && device is not Mouse)
                return;

            if (device == LastDevice || (LastDevice is Gamepad && device is Mouse mouse && !IsUsed(mouse)))
                return;
            Use(device);
        }

        // The UI reads where the mouse lies whenever a scene turns its input on, which performs an action with nobody
        // touching the mouse; a nudged desk moves it by less than a pixel.
        private static bool IsUsed(Mouse mouse) =>
            mouse.delta.ReadValue().sqrMagnitude >= MouseTakeoverPixels * MouseTakeoverPixels
            || mouse.scroll.ReadValue() != Vector2.zero
            || mouse.leftButton.isPressed
            || mouse.rightButton.isPressed
            || mouse.middleButton.isPressed;

        private static void Use(InputDevice device)
        {
            LastDevice = device;
            Cursor.visible = device is not Gamepad;
            Changed?.Invoke(device);
        }
    }
}
