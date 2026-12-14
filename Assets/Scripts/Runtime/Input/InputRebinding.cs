using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crookedile.Gameplay.Input
{
    /// <summary>
    /// Player control remapping on the project-wide actions (<see cref="InputSystem.actions"/>): overrides load
    /// before the first scene, save after every change, and a rebind that takes a button another action in the
    /// same map already uses swaps the two. Overrides are per-machine settings, so they live in PlayerPrefs, not
    /// in the profile save.
    /// </summary>
    public static class InputRebinding
    {
        private const string PrefsKey = "input.bindingOverrides";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
                InputSystem.actions?.LoadBindingOverridesFromJson(json);
        }

        private static void Save()
        {
            if (InputSystem.actions == null)
                return;
            PlayerPrefs.SetString(PrefsKey, InputSystem.actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        /// <summary>Puts every action back on its authored binding and saves.</summary>
        public static void ResetAll()
        {
            InputSystem.actions?.RemoveAllBindingOverrides();
            Save();
        }

        /// <summary>
        /// The binding a settings row edits, or -1: the one authored as <paramref name="path"/> (which may be a
        /// composite part, e.g. Zoom's <c>&lt;Gamepad&gt;/rightTrigger</c>), or with no path, the action's first plain
        /// binding in control scheme <paramref name="group"/>.
        /// </summary>
        public static int FindBinding(InputAction action, string group, string path = null)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isComposite)
                    continue;
                if (string.IsNullOrEmpty(path) ? !bindings[i].isPartOfComposite && InGroup(bindings[i], group) : bindings[i].path == path)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Waits for the next button press on the binding's device type and binds it, then swaps out any duplicate
        /// and saves. A gamepad rebind cancels on B (the east button, Back in every menu, so it is never bound); a
        /// keyboard rebind on Escape. <see cref="InputActionRebindingExtensions.RebindingOperation.Cancel"/> also
        /// cancels. <paramref name="done"/> gets true when a new button was bound, false on cancel.
        /// </summary>
        public static InputActionRebindingExtensions.RebindingOperation Rebind(
            InputAction action,
            int bindingIndex,
            Action<bool> done
        )
        {
            string previous = action.bindings[bindingIndex].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();

            var operation = action.PerformInteractiveRebinding(bindingIndex).OnMatchWaitForAnother(0.1f);
            if (InGroup(action.bindings[bindingIndex], "Gamepad"))
                operation
                    .WithControlsHavingToMatchPath("<Gamepad>")
                    .WithControlsExcluding("<Gamepad>/leftStick/*")
                    .WithControlsExcluding("<Gamepad>/rightStick/*")
                    .WithControlsExcluding("<Gamepad>/buttonEast")
                    .WithCancelingThrough("<Gamepad>/buttonEast");
            else
                operation
                    .WithControlsHavingToMatchPath("<Keyboard>")
                    .WithControlsHavingToMatchPath("<Mouse>")
                    .WithCancelingThrough("<Keyboard>/escape");

            void Finish(InputActionRebindingExtensions.RebindingOperation op, bool bound)
            {
                op.Dispose();
                if (bound)
                {
                    SwapDuplicate(action, bindingIndex, previous);
                    Save();
                }
                if (wasEnabled)
                    action.Enable();
                done?.Invoke(bound);
            }

            return operation.OnComplete(op => Finish(op, true)).OnCancel(op => Finish(op, false)).Start();
        }

        /// <summary>
        /// After <paramref name="changed"/>'s binding moved off <paramref name="previousPath"/>, gives that path to
        /// any other binding in the same map and control scheme that now shares the new button, so no two actions
        /// in one map answer to the same press. Returns the action that was moved, or null.
        /// </summary>
        public static InputAction SwapDuplicate(InputAction changed, int bindingIndex, string previousPath)
        {
            var binding = changed.bindings[bindingIndex];
            string path = binding.effectivePath;
            if (changed.actionMap == null || path == previousPath)
                return null;

            foreach (var other in changed.actionMap.actions)
            {
                if (other == changed)
                    continue;
                var bindings = other.bindings;
                for (int i = 0; i < bindings.Count; i++)
                {
                    if (bindings[i].isComposite || bindings[i].effectivePath != path)
                        continue;
                    if (!SharesGroup(bindings[i], binding))
                        continue;
                    other.ApplyBindingOverride(i, previousPath);
                    return other;
                }
            }
            return null;
        }

        private static bool SharesGroup(InputBinding a, InputBinding b)
        {
            foreach (string group in Groups(b))
                if (InGroup(a, group))
                    return true;
            return false;
        }

        private static bool InGroup(InputBinding binding, string group)
        {
            foreach (string g in Groups(binding))
                if (g == group)
                    return true;
            return false;
        }

        private static IEnumerable<string> Groups(InputBinding binding) =>
            string.IsNullOrEmpty(binding.groups)
                ? Array.Empty<string>()
                : binding.groups.Split(InputBinding.Separator, StringSplitOptions.RemoveEmptyEntries);
    }
}
