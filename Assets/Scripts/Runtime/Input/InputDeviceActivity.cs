using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crookedile.Gameplay.Input
{
    /// <summary>Tracks the device that most recently produced an action for controller prompts.</summary>
    public static class InputDeviceActivity
    {
        public static InputDevice LastDevice { get; private set; }

        public static event Action<InputDevice> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onActionChange += OnActionChange;
            LastDevice = null;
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

            if (device == LastDevice)
                return;

            LastDevice = device;
            Changed?.Invoke(device);
        }
    }
}
