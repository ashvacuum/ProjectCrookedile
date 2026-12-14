using System;
using System.Collections;
using System.Collections.Generic;
using Crookedile.Gameplay.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>
    /// A router popup for gamepad remapping: one row per listed action, showing its current button (text, plus the
    /// controller's glyph while a gamepad is in use). Pressing a row waits for the next gamepad button and binds it
    /// (<see cref="InputRebinding"/>); Escape cancels. Reset puts every binding back. B closes it.
    /// </summary>
    public class ControlsView : UIView
    {
        [Serializable]
        private struct Entry
        {
            [Tooltip("Action as Map/Action in the project-wide input actions, e.g. Battle/EndTurn.")]
            public string Action;

            [Tooltip("Row label shown to the player.")]
            public string Label;
        }

        [Tooltip("Actions the player can remap, in row order.")]
        [SerializeField]
        private Entry[] _entries =
        {
            new Entry { Action = "Battle/EndTurn", Label = "End turn" },
            new Entry { Action = "Campaign/Menu", Label = "Campaign menu" },
            new Entry { Action = "Campaign/Wait", Label = "Wait" },
            new Entry { Action = "Campaign/EndDay", Label = "End day" },
        };

        [Tooltip("Button prefab each row is made from; its first TMP_Text child is the label.")]
        [SerializeField]
        private Button _rowPrefab;

        [Tooltip("Layout the rows are added to.")]
        [SerializeField]
        private Transform _list;

        [SerializeField]
        private Button _resetButton;

        [SerializeField]
        private Button _closeButton;

        private const string Scheme = "Gamepad";

        private readonly List<(Button Button, TMP_Text Label, InputAction Action, int Binding, string Name)> _rows =
            new();

        private InputActionRebindingExtensions.RebindingOperation _rebinding;

        public override bool EscapeClosable => _rebinding == null;

        private void Awake()
        {
            _closeButton.onClick.AddListener(CloseAsPopup);
            _resetButton.onClick.AddListener(() =>
            {
                InputRebinding.ResetAll();
                Refresh();
            });
            gameObject.SetActive(false);
        }

        /// <summary>Builds the rows from the current bindings and shows the popup.</summary>
        public void Open()
        {
            if (_rows.Count == 0)
                BuildRows();
            Refresh();
            PushAsPopup();
        }

        public override void OnPushed() =>
            EventSystem.current?.SetSelectedGameObject(
                _rows.Count > 0 ? _rows[0].Button.gameObject : _closeButton.gameObject
            );

        public override void OnPopped()
        {
            _rebinding?.Cancel();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Update()
        {
            if (IsOnStack && _rebinding == null && UIInputActions.WasGamepadCancelPressedThisFrame())
                CloseAsPopup();
        }

        private void BuildRows()
        {
            foreach (var entry in _entries)
            {
                var action = InputSystem.actions?.FindAction(entry.Action);
                int binding = action == null ? -1 : InputRebinding.FindBinding(action, Scheme);
                if (binding < 0)
                    continue;

                var button = Instantiate(_rowPrefab, _list);
                button.name = entry.Label;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                var prompt = button.GetComponent<InputPromptDisplay>();
                if (prompt == null)
                    prompt = button.gameObject.AddComponent<InputPromptDisplay>();
                prompt.SetActionPath(entry.Action);
                prompt.SetShowWhenUnfocused(true);

                int row = _rows.Count;
                button.onClick.AddListener(() => StartCoroutine(Rebind(row)));
                _rows.Add((button, label, action, binding, entry.Label));
            }
        }

        private void Refresh()
        {
            foreach (var row in _rows)
                row.Label.text = $"{row.Name}: {row.Action.GetBindingDisplayString(row.Binding)}";
        }

        private IEnumerator Rebind(int index)
        {
            if (_rebinding != null)
                yield break;
            var row = _rows[index];
            row.Label.text = $"{row.Name}: press a button (Esc cancels)";

            // The press that chose this row must not become the new binding, and navigation must not move
            // the selection while the player picks a button.
            var events = EventSystem.current;
            if (events != null)
                events.sendNavigationEvents = false;
            yield return new WaitUntil(() => Gamepad.current == null || !Gamepad.current.buttonSouth.isPressed);

            _rebinding = InputRebinding.Rebind(
                row.Action,
                row.Binding,
                _ =>
                {
                    _rebinding = null;
                    if (events != null)
                        events.sendNavigationEvents = true;
                    Refresh();
                }
            );
        }
    }
}
