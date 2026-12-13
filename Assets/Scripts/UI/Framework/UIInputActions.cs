using UnityEngine.InputSystem;

namespace Crookedile.UI
{
    /// <summary>Shared semantic input queries for UI flows that need device-specific behavior.</summary>
    public static class UIInputActions
    {
        private static InputActionAsset _asset;
        private static InputAction _cancel;

        /// <summary>True when the active gamepad binding for UI/Cancel was pressed this frame.</summary>
        public static bool WasGamepadCancelPressedThisFrame()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions != _asset)
            {
                _asset = actions;
                _cancel = actions?.FindAction("UI/Cancel");
            }

            return _cancel != null
                && _cancel.WasPressedThisFrame()
                && _cancel.activeControl?.device is Gamepad;
        }
    }
}
