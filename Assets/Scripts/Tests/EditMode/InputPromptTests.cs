using System;
using System.Reflection;
using Crookedile.Gameplay.Input;
using Crookedile.UI.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;

namespace Crookedile.Tests
{
    /// <summary>
    /// Controller prompts: which glyph a binding shows on a given pad, which family a pad belongs to, and remap
    /// swaps. Devices are virtual (InputTestFixture), so no real controller is touched.
    /// </summary>
    public class InputPromptTests : InputTestFixture
    {
        private static InputPromptControl? Prompt(InputAction action, InputDevice device) =>
            InputPromptDisplay.TryGetPromptControl(action, device, out var prompt) ? prompt : null;

        [Test]
        public void UsageBindingsShowTheFaceButtonTheyResolveTo()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Assert.AreEqual(InputPromptControl.FaceSouth, Prompt(new InputAction(binding: "*/{Submit}"), pad));
            Assert.AreEqual(InputPromptControl.FaceEast, Prompt(new InputAction(binding: "*/{Cancel}"), pad));
        }

        [Test]
        public void ARemappedBindingShowsItsNewButton()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var action = new InputAction(binding: "<Gamepad>/buttonWest");
            action.ApplyBindingOverride(0, "<Gamepad>/buttonNorth");
            Assert.AreEqual(InputPromptControl.FaceNorth, Prompt(action, pad));
        }

        [Test]
        public void ACompositePartShowsItsStick()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var action = new InputAction();
            action
                .AddCompositeBinding("1DAxis")
                .With("Positive", "<Gamepad>/rightStick/up")
                .With("Negative", "<Gamepad>/rightStick/down");
            Assert.AreEqual(InputPromptControl.RightStick, Prompt(action, pad));
        }

        [Test]
        public void StartAndShouldersMapToTheirPrompts()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Assert.AreEqual(InputPromptControl.Start, Prompt(new InputAction(binding: "<Gamepad>/start"), pad));
            Assert.AreEqual(
                InputPromptControl.LeftShoulder,
                Prompt(new InputAction(binding: "<Gamepad>/leftShoulder"), pad)
            );
            Assert.AreEqual(
                InputPromptControl.RightTrigger,
                Prompt(new InputAction(binding: "<Gamepad>/rightTrigger"), pad)
            );
        }

        [Test]
        public void WithNoPadAnExplicitGamepadBindingStillHasAPrompt()
        {
            var action = new InputAction(binding: "<Gamepad>/buttonWest");
            Assert.AreEqual(InputPromptControl.FaceWest, Prompt(action, null));
            action.ApplyBindingOverride(0, "<Gamepad>/rightStick/up");
            Assert.AreEqual(InputPromptControl.RightStick, Prompt(action, null));
            Assert.AreEqual(InputPromptControl.FaceSouth, Prompt(new InputAction(binding: "*/{Submit}"), null));
            Assert.AreEqual(InputPromptControl.FaceEast, Prompt(new InputAction(binding: "*/{Cancel}"), null));
        }

        [Test]
        public void ARowCanShowAndEditOneCompositePart()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            var map = new InputActionMap("Campaign");
            var zoom = map.AddAction("Zoom");
            zoom.AddCompositeBinding("1DAxis")
                .With("Positive", "<Gamepad>/rightStick/up", "Gamepad")
                .With("Negative", "<Gamepad>/rightStick/down", "Gamepad");
            zoom.AddCompositeBinding("1DAxis")
                .With("Positive", "<Gamepad>/rightTrigger", "Gamepad")
                .With("Negative", "<Gamepad>/leftTrigger", "Gamepad");

            int zoomOut = InputRebinding.FindBinding(zoom, "Gamepad", "<Gamepad>/leftTrigger");
            Assert.AreEqual(5, zoomOut);
            Assert.IsTrue(InputPromptDisplay.TryGetPromptControl(zoom, pad, out var prompt, zoomOut));
            Assert.AreEqual(InputPromptControl.LeftTrigger, prompt);
            Assert.AreEqual(-1, InputRebinding.FindBinding(zoom, "Gamepad"), "no plain binding to fall back on");
        }

        [Test]
        public void AKeyboardOnlyActionHasNoGamepadPrompt()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            Assert.IsNull(Prompt(new InputAction(binding: "<Keyboard>/space"), pad));
        }

        [Test]
        public void TheMouseTakesOverFromAPadOnlyWhenItIsUsed()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var pad = InputSystem.AddDevice<Gamepad>();
            using var point = new InputAction(type: InputActionType.PassThrough, binding: "<Mouse>/position");
            using var click = new InputAction(binding: "<Mouse>/leftButton");
            using var press = new InputAction(binding: "<Gamepad>/buttonSouth");
            point.Enable();
            click.Enable();
            press.Enable();
            try
            {
                typeof(InputDeviceActivity)
                    .GetMethod("Initialize", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, null);
                Assert.AreSame(pad, InputDeviceActivity.LastDevice, "a pad plugged in at the start is in use");

                MoveMouse(mouse, new Vector2(400.4f, 300f), new Vector2(0.4f, 0f));
                Assert.AreSame(pad, InputDeviceActivity.LastDevice, "a nudged desk");
                MoveMouse(mouse, new Vector2(440f, 300f), new Vector2(39.6f, 0f));
                Assert.AreSame(mouse, InputDeviceActivity.LastDevice, "a real move");

                PressAndRelease(pad.buttonSouth);
                Assert.AreSame(pad, InputDeviceActivity.LastDevice);
                Press(mouse.leftButton);
                Assert.AreSame(mouse, InputDeviceActivity.LastDevice, "a click without moving");
                Release(mouse.leftButton);

                PressAndRelease(pad.buttonSouth);
                InputSystem.RemoveDevice(pad);
                Assert.IsNull(InputDeviceActivity.LastDevice, "an unplugged pad is not in use");
                Assert.IsTrue(Cursor.visible);
            }
            finally
            {
                Cursor.visible = true;
            }
        }

        // Position and movement in one event, as a real mouse sends them; the fixture's Move sends two.
        private static void MoveMouse(Mouse mouse, Vector2 position, Vector2 delta)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, delta = delta });
            InputSystem.Update();
        }

        [Test]
        public void ADualShockPadUsesPlayStationArt()
        {
            var pad = InputSystem.AddDevice<DualShock4GamepadHID>();
            Assert.AreEqual(InputDeviceFamily.PlayStation, InputDeviceFamilyResolver.Resolve(pad));
            Assert.AreEqual(
                InputPromptControl.FaceSouth,
                Prompt(new InputAction(binding: "*/{Submit}"), pad),
                "Cross is the south button"
            );
        }

        [Test]
        public void KeyboardAndUnknownPadsResolve()
        {
            Assert.AreEqual(
                InputDeviceFamily.KeyboardMouse,
                InputDeviceFamilyResolver.Resolve(InputSystem.AddDevice<Keyboard>())
            );
            Assert.AreEqual(
                InputDeviceFamily.GenericGamepad,
                InputDeviceFamilyResolver.Resolve(InputSystem.AddDevice<Gamepad>())
            );
            Assert.AreEqual(InputDeviceFamily.Unknown, InputDeviceFamilyResolver.Resolve(null));
        }

        // What Linux (SDL) and macOS report for pads Unity has no dedicated layout for.
        [TestCase("Gamepad", "Sony Interactive Entertainment", "Wireless Controller", InputDeviceFamily.PlayStation)]
        [TestCase("Gamepad", "Nintendo Co., Ltd.", "Pro Controller", InputDeviceFamily.Nintendo)]
        [TestCase("Gamepad", "Valve Software", "Steam Deck", InputDeviceFamily.SteamDeck)]
        [TestCase("Gamepad", "Valve Software", "Steam Controller", InputDeviceFamily.SteamController)]
        [TestCase("XInputControllerWindows", "", "", InputDeviceFamily.Xbox)]
        [TestCase("Gamepad", "Microsoft", "Xbox Wireless Controller", InputDeviceFamily.Xbox)]
        [TestCase("Gamepad", "8BitDo", "Ultimate", InputDeviceFamily.GenericGamepad)]
        public void DescriptionsResolveToFamilies(
            string layout,
            string manufacturer,
            string product,
            InputDeviceFamily expected
        ) => Assert.AreEqual(expected, InputDeviceFamilyResolver.FromDescription(layout, manufacturer, product));

        [Test]
        public void RebindingOntoAButtonInUseSwapsTheTwoActions()
        {
            var map = new InputActionMap("Campaign");
            var wait = map.AddAction("Wait", binding: "<Gamepad>/buttonWest", groups: "Gamepad");
            var endDay = map.AddAction("EndDay", binding: "<Gamepad>/buttonNorth", groups: "Gamepad");

            wait.ApplyBindingOverride(0, "<Gamepad>/buttonNorth");
            Assert.AreSame(endDay, InputRebinding.SwapDuplicate(wait, 0, "<Gamepad>/buttonWest"));
            Assert.AreEqual("<Gamepad>/buttonWest", endDay.bindings[0].effectivePath);
        }

        [Test]
        public void RebindingLeavesOtherSchemesAlone()
        {
            var map = new InputActionMap("Campaign");
            var wait = map.AddAction("Wait", binding: "<Gamepad>/buttonWest", groups: "Gamepad");
            var other = map.AddAction("Other", binding: "<Gamepad>/buttonNorth", groups: "Joystick");

            wait.ApplyBindingOverride(0, "<Gamepad>/buttonNorth");
            Assert.IsNull(InputRebinding.SwapDuplicate(wait, 0, "<Gamepad>/buttonWest"));
            Assert.AreEqual("<Gamepad>/buttonNorth", other.bindings[0].effectivePath);
        }

        [Test]
        public void TheRemapRowEditsTheGamepadBinding()
        {
            var map = new InputActionMap("Battle");
            var action = map.AddAction("EndTurn");
            action.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/e", "Keyboard&Mouse");
            action.AddBinding("<Keyboard>/enter", groups: "Keyboard&Mouse");
            action.AddBinding("<Gamepad>/start", groups: ";Gamepad");
            Assert.AreEqual(3, InputRebinding.FindBinding(action, "Gamepad"));
            Assert.AreEqual(2, InputRebinding.FindBinding(action, "Keyboard&Mouse"));
            Assert.AreEqual(-1, InputRebinding.FindBinding(action, "Touch"));
        }
    }

    /// <summary>The built glyph catalog: every supported controller has art for every prompt.</summary>
    public class ControllerPromptCatalogTests
    {
        private static readonly InputDeviceFamily[] Families =
        {
            InputDeviceFamily.Xbox,
            InputDeviceFamily.PlayStation,
            InputDeviceFamily.Nintendo,
            InputDeviceFamily.SteamDeck,
            InputDeviceFamily.SteamController,
        };

        private static ControllerPromptGlyphCatalog Catalog() =>
            Resources.Load<ControllerPromptGlyphCatalog>("InputPrompts/ControllerPromptGlyphs");

        [Test]
        public void EverySupportedControllerHasEveryGlyph()
        {
            var catalog = Catalog();
            Assert.IsNotNull(catalog, "Resources/InputPrompts/ControllerPromptGlyphs");
            foreach (var family in Families)
                foreach (InputPromptControl control in Enum.GetValues(typeof(InputPromptControl)))
                    Assert.IsNotNull(catalog.Find(family, control), $"{family} {control}");
        }

        [Test]
        public void EveryGlyphIsTheKenneyImageNamedForIt()
        {
            var catalog = Catalog();
            foreach (var pair in Crookedile.Editor.InputPromptCatalogBuilder.Families)
                for (int i = 0; i < pair.Value.Sprites.Length; i++)
                {
                    var sprite = catalog.Find(pair.Key, (InputPromptControl)i);
                    Assert.AreEqual(
                        $"Assets/Art/Input/{pair.Value.Folder}/Default/{pair.Value.Sprites[i]}.png",
                        UnityEditor.AssetDatabase.GetAssetPath(sprite),
                        $"{pair.Key} {(InputPromptControl)i}"
                    );
                }
        }

        [Test]
        public void PadsWithoutTheirOwnArtFallBackToXbox()
        {
            var catalog = Catalog();
            Assert.AreSame(
                catalog.Find(InputDeviceFamily.Xbox, InputPromptControl.FaceSouth),
                catalog.Get(InputDeviceFamily.GenericGamepad, InputPromptControl.FaceSouth)
            );
        }
    }
}
