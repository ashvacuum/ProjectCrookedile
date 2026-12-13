using System;
using Crookedile.Data;
using Crookedile.UI.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign's burger menu: a router popup opened by the Top Bar's menu button, offering the run's deck, its
    /// allies, and Save &amp; Quit. It opens the deck and allies views itself; Save &amp; Quit goes to
    /// <see cref="SaveQuitRequested"/>, since saving belongs to <see cref="CampaignFlow"/>.
    /// </summary>
    public class CampaignMenu : UIView
    {
        [Tooltip("The burger button in the Top Bar that opens this menu.")]
        [SerializeField]
        private Button _openButton;

        [SerializeField]
        private Button _deckButton;

        [SerializeField]
        private Button _alliesButton;

        [SerializeField]
        private Button _saveQuitButton;

        [SerializeField]
        private Button _closeButton;

        [Tooltip("Card viewer the deck opens in.")]
        [SerializeField]
        private CardZonePanel _deckView;

        [SerializeField]
        private AlliesView _alliesView;

        /// <summary>The player chose Save &amp; Quit.</summary>
        public event Action SaveQuitRequested;

        private void Awake()
        {
            _openButton.onClick.AddListener(PushAsPopup);
            _closeButton.onClick.AddListener(CloseAsPopup);
            _deckButton.onClick.AddListener(() =>
            {
                CloseAsPopup();
                if (RunState.Current != null)
                    _deckView.Open("Deck", RunState.Current.Deck);
            });
            _alliesButton.onClick.AddListener(() =>
            {
                CloseAsPopup();
                _alliesView.Open();
            });
            _saveQuitButton.onClick.AddListener(() =>
            {
                CloseAsPopup();
                SaveQuitRequested?.Invoke();
            });
            gameObject.SetActive(false);
        }
    }
}
