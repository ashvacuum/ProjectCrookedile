#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
#if !DISABLESTEAMWORKS
using Crookedile.Managers;
using Steamworks;
#endif

namespace Crookedile.Gameplay.Input
{
    /// <summary>Physical control layout used to select matching button prompts and artwork.</summary>
    public enum InputDeviceFamily
    {
        Unknown,
        KeyboardMouse,
        Xbox,
        PlayStation,
        Nintendo,
        SteamDeck,
        SteamController,
        GenericGamepad,
    }

    /// <summary>
    /// Resolves a Unity input device to the control layout players see on the hardware. Steam Input
    /// supplies the controller model when available; Unity's device description is the fallback.
    /// </summary>
    public static class InputDeviceFamilyResolver
    {
        public static InputDeviceFamily Resolve(InputDevice device)
        {
            if (device == null)
                return InputDeviceFamily.Unknown;

            if (device is not Gamepad gamepad)
                return device is Keyboard or Mouse
                    ? InputDeviceFamily.KeyboardMouse
                    : InputDeviceFamily.GenericGamepad;

            // Steam Input first: with it on, Unity sees every pad as an emulated Xbox controller.
#if !DISABLESTEAMWORKS
            if (SteamManager.InputInitialized && TryResolveSteamInput(gamepad, out var steamFamily))
                return steamFamily;
#endif

            if (gamepad is DualShockGamepad)
                return InputDeviceFamily.PlayStation;

            var family = FromDescription(
                device.layout,
                device.description.manufacturer,
                device.description.product
            );
            if (family == InputDeviceFamily.GenericGamepad && gamepad is XInputController)
                return InputDeviceFamily.Xbox;
            return family;
        }

#if !DISABLESTEAMWORKS
        private static bool TryResolveSteamInput(Gamepad gamepad, out InputDeviceFamily family)
        {
            family = InputDeviceFamily.GenericGamepad;
            // ponytail: Steam's gamepad index is its emulated XInput slot, matched here to the pad's
            // position in Gamepad.all. Right for one pad; with several mixed pads the order can
            // differ. Match on the XInput userIndex in the device capabilities if that shows up.
            var gamepads = Gamepad.all;
            for (int index = 0; index < gamepads.Count; index++)
            {
                if (gamepads[index] != gamepad)
                    continue;

                InputHandle_t handle = SteamInput.GetControllerForGamepadIndex(index);
                if (handle == (InputHandle_t)0UL)
                    return false;

                family = SteamInput.GetInputTypeForHandle(handle) switch
                {
                    ESteamInputType.k_ESteamInputType_SteamDeckController
                    or ESteamInputType.k_ESteamInputType_SteamOSHandheld => InputDeviceFamily.SteamDeck,
                    ESteamInputType.k_ESteamInputType_SteamController
                    or ESteamInputType.k_ESteamInputType_SteamController2026
                    or ESteamInputType.k_ESteamInputType_SteamFrameControllerPair => InputDeviceFamily.SteamController,
                    ESteamInputType.k_ESteamInputType_PS3Controller
                    or ESteamInputType.k_ESteamInputType_PS4Controller
                    or ESteamInputType.k_ESteamInputType_PS5Controller => InputDeviceFamily.PlayStation,
                    ESteamInputType.k_ESteamInputType_SwitchJoyConPair
                    or ESteamInputType.k_ESteamInputType_SwitchJoyConSingle
                    or ESteamInputType.k_ESteamInputType_SwitchProController
                    or ESteamInputType.k_ESteamInputType_Switch2ProController => InputDeviceFamily.Nintendo,
                    ESteamInputType.k_ESteamInputType_XBox360Controller
                    or ESteamInputType.k_ESteamInputType_XBoxOneController => InputDeviceFamily.Xbox,
                    ESteamInputType.k_ESteamInputType_Unknown
                    or ESteamInputType.k_ESteamInputType_GenericGamepad => InputDeviceFamily.Unknown,
                    _ => InputDeviceFamily.Unknown,
                };
                return family != InputDeviceFamily.Unknown;
            }

            return false;
        }
#endif

        /// <summary>
        /// A gamepad's family from its layout and HID strings, for pads Unity has no dedicated
        /// layout for (Linux and macOS report many pads as a plain Gamepad with the vendor's strings).
        /// </summary>
        public static InputDeviceFamily FromDescription(string layout, string manufacturer, string product)
        {
            string description = $"{layout} {manufacturer} {product}".ToLowerInvariant();

            if (description.Contains("steam deck") || description.Contains("steamos handheld"))
                return InputDeviceFamily.SteamDeck;
            if (description.Contains("steam controller"))
                return InputDeviceFamily.SteamController;
            if (
                description.Contains("playstation")
                || description.Contains("dualshock")
                || description.Contains("dualsense")
                || description.Contains("sony")
            )
                return InputDeviceFamily.PlayStation;
            if (description.Contains("nintendo") || description.Contains("switch"))
                return InputDeviceFamily.Nintendo;
            if (description.Contains("xbox") || description.Contains("xinput"))
                return InputDeviceFamily.Xbox;

            return InputDeviceFamily.GenericGamepad;
        }
    }
}
