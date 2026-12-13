using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Title
{
    /// <summary>
    /// The main menu: Continue (only while a run is saved, with a line saying which), New Run, the not-yet-built
    /// Collection, Stats and Settings (shown, greyed, tagged Soon), and Quit. <see cref="TitleFlow"/> fills it and
    /// handles the presses. The first live option is selected on show, so a gamepad can start at once.
    /// </summary>
    public class MainMenuPanel : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [SerializeField]
        private Button _continue;

        [Tooltip("\"Faith Leader · Day 3 · 72 Credibility\" under Continue.")]
        [SerializeField]
        private TMP_Text _continueLine;

        [SerializeField]
        private Button _newRun;

        [SerializeField]
        private Button _quit;

        [Tooltip("Options whose screens don't exist yet: shown, not pressable.")]
        [SerializeField]
        private Button[] _soon;

        [SerializeField]
        private TMP_Text _profile;

        public event Action ContinuePressed;
        public event Action NewRunPressed;
        public event Action QuitPressed;

        private void Awake()
        {
            _continue.onClick.AddListener(() => ContinuePressed?.Invoke());
            _newRun.onClick.AddListener(() => NewRunPressed?.Invoke());
            _quit.onClick.AddListener(() => QuitPressed?.Invoke());
            foreach (var button in _soon)
                button.interactable = false;
        }

        /// <summary>Shows the menu; <paramref name="continueLine"/> null hides Continue (no saved run).</summary>
        public void Show(string continueLine, string profile)
        {
            _root.SetActive(true);
            _continue.gameObject.SetActive(continueLine != null);
            _continueLine.text = continueLine ?? string.Empty;
            _profile.text = profile;
            var first = continueLine != null ? _continue : _newRun;
            EventSystem.current?.SetSelectedGameObject(first.gameObject);
        }

        public void Hide() => _root.SetActive(false);
    }
}
