using System.Collections.Generic;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A shop's hub: the wallet, a row of tiles (one per section the shop has: card stall, ally
    /// counter, shredder) and, under them, the shop's one-off offers and Leave as a choice list.
    /// <see cref="CampaignFlow"/> fills it and opens a section's own screen from its tile.
    /// </summary>
    public class ShopPanel : ChoicePopup
    {
        [Tooltip("The player's Funds.")]
        [SerializeField]
        private TMP_Text _wallet;

        [Tooltip("Row the section tiles are added to (a HorizontalLayoutGroup).")]
        [SerializeField]
        private RectTransform _tiles;

        private readonly List<Button> _tileButtons = new List<Button>();

        /// <summary>Shows (or refills) the hub. The first open tile is selected for a gamepad.</summary>
        public void Open(
            string title,
            string body,
            int funds,
            IReadOnlyList<Choice> tiles,
            IReadOnlyList<Choice> choices
        )
        {
            Open(title, body, null, null, choices);
            _wallet.text = $"Wallet {NumberText.Pesos(funds)}";

            foreach (var button in _tileButtons)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            _tileButtons.Clear();
            foreach (var tile in tiles)
                _tileButtons.Add(Spawn(tile, _tiles));
            _tiles.gameObject.SetActive(_tileButtons.Count > 0);

            var first = _tileButtons.Find(b => b.interactable);
            if (first != null)
                EventSystem.current?.SetSelectedGameObject(first.gameObject);
        }
    }
}
