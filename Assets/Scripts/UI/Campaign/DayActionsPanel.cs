using System;
using Crookedile.UI.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The map's day actions in a corner: Wait, and End Day (or facing the boss on a boss day), with a note line for
    /// news such as allies who just joined or why the day can't end yet. <see cref="CampaignFlow"/> fills it and
    /// handles the presses. Their prompts follow the configured Campaign action bindings.
    /// </summary>
    public class DayActionsPanel : UIPanel
    {
        [Tooltip("Shown while the map is up, hidden behind panels.")]
        [SerializeField]
        private GameObject _root;

        [Tooltip("How the panel comes in and goes.")]
        [SerializeField]
        private UITransition _transition = new UITransition();

        [SerializeField]
        private Button _wait;

        [SerializeField]
        private Button _end;

        [SerializeField]
        private TMP_Text _endLabel;

        [Tooltip("News and hints; hidden when empty.")]
        [SerializeField]
        private TMP_Text _note;

        [Tooltip("The scene's popup router; the pad shortcuts are off while a popup is open.")]
        [SerializeField]
        private UIRouter _router;

        /// <summary>Wait was pressed.</summary>
        public event Action WaitPressed;

        /// <summary>End Day (or the boss) was pressed.</summary>
        public event Action EndPressed;

        private InputAction _waitAction;
        private InputAction _endAction;

        private void Awake()
        {
            SetPromptActions();
            _wait.onClick.AddListener(() => WaitPressed?.Invoke());
            _end.onClick.AddListener(() => EndPressed?.Invoke());
        }

        private void OnEnable()
        {
            _waitAction = InputSystem.actions?.FindAction("Campaign/Wait");
            _endAction = InputSystem.actions?.FindAction("Campaign/EndDay");
        }

        private void Update()
        {
            if (!_root.activeSelf || (_router != null && _router.HasOpenPopup))
                return;
            if (_waitAction != null && _waitAction.WasPressedThisFrame() && _wait.interactable)
                _wait.onClick.Invoke();
            else if (_endAction != null && _endAction.WasPressedThisFrame() && _end.gameObject.activeSelf)
                _end.onClick.Invoke();
        }

        /// <summary>Shows the panel: Wait on or off, the end button's label (null hides it) and the note.</summary>
        public void Show(bool canWait, string endLabel, string note)
        {
            SetPromptActions();
            _transition.Show(_root);
            _wait.interactable = canWait;
            _end.gameObject.SetActive(endLabel != null);
            _endLabel.text = endLabel;
            _note.text = note ?? string.Empty;
            _note.gameObject.SetActive(!string.IsNullOrEmpty(note));
        }

        public void Hide() => _transition.Hide(_root);

        private void SetPromptActions()
        {
            ConfigurePrompt(_wait, "Campaign/Wait");
            ConfigurePrompt(_end, "Campaign/EndDay");
        }

        private static void ConfigurePrompt(Button button, string actionPath)
        {
            var prompt = button.GetComponent<InputPromptDisplay>();
            if (prompt == null)
                prompt = button.gameObject.AddComponent<InputPromptDisplay>();
            prompt.SetActionPath(actionPath);
            prompt.SetShowWhenUnfocused(true);
        }
    }
}
