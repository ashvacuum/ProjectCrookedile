using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Shared overlay panel for viewing a card zone (Discard, Exhaust, or Draw pile).
    /// Spawns fully rendered CardButton instances in display-only (non-interactive) mode.
    /// A router popup (dimmer, ESC, input blocking) built on the Popup Shell; starts hidden.
    /// The cardContainer should have a GridLayoutGroup for card sizing and wrapping.
    /// </summary>
    public class CardZonePanel : UIView
    {
        [SerializeField]
        private TMP_Text titleText;

        [SerializeField]
        private TMP_Text countText;

        [SerializeField]
        private TMP_Text emptyLabel;

        [SerializeField]
        private Transform cardContainer; // Child Content with GridLayoutGroup

        [SerializeField]
        private Button closeButton;

        #region Runtime
        private readonly List<CardButton> _spawnedButtons = new List<CardButton>();

        #endregion

        #region Lifecycle
        private InputAction _padClose;

        private void Awake()
        {
            closeButton?.onClick.AddListener(Close);
            _padClose = InputSystem.actions?.FindAction("UI/Cancel");
            gameObject.SetActive(false);
        }

        // A controller's Cancel closes the viewer (Escape goes through the router).
        private void Update()
        {
            if (IsOnStack && _padClose != null && _padClose.WasPressedThisFrame())
                Close();
        }

        /// <summary>
        /// Populates and shows the panel for the given card list.
        /// Pass cards in oldest-first order; the panel displays them newest-first (reversed).
        /// For the draw pile pass a pre-shuffled display copy so real draw order stays hidden.
        /// </summary>
        public void Open(string title, IReadOnlyList<CardData> cards)
        {
            if (titleText != null)
                titleText.text = title;
            if (countText != null)
                countText.text = cards.Count == 1 ? "1 card" : $"{cards.Count} cards";

            // Return any previously displayed cards before spawning new ones
            ClearCards();

            bool isEmpty = cards.Count == 0;
            if (emptyLabel != null)
                emptyLabel.gameObject.SetActive(isEmpty);

            if (BattlePoolManager.Instance == null)
                GameLogger.LogWarning(
                    "CardZonePanel",
                    "BattlePoolManager missing — the pool is REQUIRED, zone view will be empty"
                );

            // Newest-first: iterate backwards
            for (int i = cards.Count - 1; i >= 0; i--)
            {
                CardData cardData = cards[i];
                CardButton card = BattlePoolManager.Instance?.RentCard(
                    cardData.CardType,
                    cardContainer
                );

                if (card == null)
                    continue;

                // int.MaxValue AP → all cards show as "affordable" (no grey tint)
                // null callback  → nothing fires if interaction somehow reaches the card
                int baseCost =
                    cardData.Costs != null && cardData.Costs.Count > 0
                        ? cardData.Costs[0].BaseAmount
                        : 0;
                card.Initialize(cardData, i, int.MaxValue, baseCost);

                // Kill all interaction — hover scale, drag, click
                CanvasGroup cg = card.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.interactable = false;
                    cg.blocksRaycasts = false;
                }

                _spawnedButtons.Add(card);
            }

            PushAsPopup();
        }

        public void Close() => CloseAsPopup();

        // Every way out (Close, ESC) pops the view; the cards go back to the pool here.
        public override void OnPopped() => ClearCards();

        #endregion

        #region Internal
        private void ClearCards()
        {
            foreach (var btn in _spawnedButtons)
                if (btn != null)
                    BattlePoolManager.Instance?.ReturnCard(btn);
            _spawnedButtons.Clear();
        }
        #endregion
    }
}
