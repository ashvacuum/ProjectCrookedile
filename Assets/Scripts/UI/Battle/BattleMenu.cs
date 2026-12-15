using Crookedile.UI.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The battle's burger menu: a router popup opened by the burger button (or Battle/Menu, Select on a gamepad, which
    /// <see cref="BattleGamepadInput"/> listens for since this view starts inactive)
    /// offering the battle log, Settings and Save &amp; Quit. The log and Save &amp; Quit keep their owners' wiring
    /// (<see cref="BattleLogPanel"/>, <see cref="BattleUI"/>); this only closes the menu when any option is chosen
    /// and opens Settings itself. B or Select closes it.
    /// </summary>
    public class BattleMenu : UIView
    {
        [Tooltip("The burger button that opens this menu; shows the Battle/Menu glyph while a gamepad is in use.")]
        [SerializeField]
        private Button _openButton;

        [Tooltip("Options that close the menu when pressed, in order; the first is selected on open.")]
        [SerializeField]
        private Button[] _options;

        [SerializeField]
        private Button _settingsButton;

        [SerializeField]
        private SettingsView _settingsView;

        [SerializeField]
        private Button _closeButton;

        private InputAction _menu;

        private void Awake()
        {
            _openButton.onClick.AddListener(Open);
            InputPromptDisplay.ShowShortcut(_openButton, "Battle/Menu");
            foreach (var option in _options)
                option.onClick.AddListener(CloseAsPopup);
            _settingsButton.onClick.AddListener(_settingsView.Open);
            _closeButton.onClick.AddListener(CloseAsPopup);
            _menu = InputSystem.actions?.FindAction("Battle/Menu");
            gameObject.SetActive(false);
        }

        /// <summary>Opens the menu over the battle.</summary>
        public void Open()
        {
            if (IsOnStack)
                return;
            _openedFrame = Time.frameCount;
            PushAsPopup();
        }

        // The Select press that opened the menu must not also close it.
        private int _openedFrame = -1;

        public override void OnPushed() =>
            EventSystem.current?.SetSelectedGameObject(
                _options.Length > 0 ? _options[0].gameObject : _closeButton.gameObject
            );

        public override void OnPopped() => EventSystem.current?.SetSelectedGameObject(null);

        private void Update()
        {
            // The router closes it on Cancel; the menu button toggles it.
            if (IsOnStack && Time.frameCount != _openedFrame && _menu?.WasPressedThisFrame() == true)
                CloseAsPopup();
        }
    }
}
