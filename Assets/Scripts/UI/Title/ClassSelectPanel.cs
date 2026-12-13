using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.UI.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Title
{
    /// <summary>
    /// The class select: the chosen class fills the screen (portrait, name, pitch, Credibility, Funds and Energy, the
    /// starting ally, View Starter Deck), a button per class along the bottom switches between them, and Start
    /// Campaign begins a run as it. Selection follows focus, so a gamepad's left and right switch classes and A starts
    /// the campaign as the focused one. B or Back returns to the main menu. Reads <see cref="OriginDatabase"/>; <see cref="TitleFlow"/> starts the run.
    /// </summary>
    public class ClassSelectPanel : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [Tooltip("The class's portrait, large on the right.")]
        [SerializeField]
        private Image _portrait;

        [Tooltip("Initials on a plate in the class colour, shown while the class has no portrait.")]
        [SerializeField]
        private Image _portraitStandIn;

        [SerializeField]
        private TMP_Text _standInInitials;

        [SerializeField]
        private TMP_Text _name;

        [SerializeField]
        private TMP_Text _pitch;

        [Tooltip("The class's intro, outlined over the backdrop just above the class buttons.")]
        [SerializeField]
        private TMP_Text _intro;

        [SerializeField]
        private TMP_Text _credibility;

        [SerializeField]
        private TMP_Text _funds;

        [SerializeField]
        private TMP_Text _energy;

        [Tooltip("\"THE DEACON\" and what the starting ally does.")]
        [SerializeField]
        private TMP_Text _ally;

        [Tooltip("Class colour stripe behind the name.")]
        [SerializeField]
        private Image _accent;

        [SerializeField]
        private Button _viewDeck;

        [SerializeField]
        private Button _start;

        [SerializeField]
        private Button _back;

        [Tooltip("One button per class, in OriginType order: Icon and Name children.")]
        [SerializeField]
        private Button[] _classButtons;

        [Tooltip("Card viewer the starter deck opens in.")]
        [SerializeField]
        private CardZonePanel _deckView;

        [Tooltip("The scene's popup router; B does nothing while a popup (the deck view) is open.")]
        [SerializeField]
        private UIRouter _router;

        public event Action<OriginType> StartPressed;
        public event Action BackPressed;

        /// <summary>The class shown.</summary>
        public OriginType Selected { get; private set; }

        private void Awake()
        {
            var types = (OriginType[])Enum.GetValues(typeof(OriginType));
            for (int i = 0; i < _classButtons.Length && i < types.Length; i++)
            {
                var type = types[i];
                var button = _classButtons[i];
                OriginDatabase.Shared.TryGet(type, out var entry);
                button.transform.Find("Name").GetComponent<TMP_Text>().text = entry.DisplayName ?? type.ToString();
                // The class's icon, else its portrait, else the button's round plate in the class colour.
                var icon = button.transform.Find("Icon").GetComponent<Image>();
                var art = entry.Icon != null ? entry.Icon : entry.Portrait;
                if (art != null)
                    icon.sprite = art;
                icon.color = art != null ? Color.white : entry.Color;
                button.onClick.AddListener(() => Select(type));
                // Focus selects too, so a pad's left and right switch classes without pressing.
                var trigger = button.gameObject.AddComponent<EventTrigger>();
                var onSelect = new EventTrigger.Entry { eventID = EventTriggerType.Select };
                onSelect.callback.AddListener(_ => Select(type));
                trigger.triggers.Add(onSelect);
                // A pad's A (Submit) on the focused class starts the campaign; a mouse click only selects.
                var onSubmit = new EventTrigger.Entry { eventID = EventTriggerType.Submit };
                onSubmit.callback.AddListener(_ => StartPressed?.Invoke(type));
                trigger.triggers.Add(onSubmit);
            }
            _start.onClick.AddListener(() => StartPressed?.Invoke(Selected));
            _back.onClick.AddListener(() => BackPressed?.Invoke());
            _viewDeck.onClick.AddListener(ShowDeck);
        }

        private void Update()
        {
            if (_root.activeSelf && (_router == null || !_router.HasOpenPopup)
                && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                BackPressed?.Invoke();
        }

        /// <summary>Shows the panel on <paramref name="type"/>, its class button focused.</summary>
        public void Show(OriginType type)
        {
            _root.SetActive(true);
            Select(type);
            EventSystem.current?.SetSelectedGameObject(_classButtons[(int)type].gameObject);
        }

        public void Hide() => _root.SetActive(false);

        private void Select(OriginType type)
        {
            Selected = type;
            if (!OriginDatabase.Shared.TryGet(type, out var entry))
                return;
            var (funds, credibility, _) = OriginDatabase.Shared.GetCampaignStart(type);

            _portrait.sprite = entry.Portrait;
            _portrait.gameObject.SetActive(entry.Portrait != null);
            _portraitStandIn.gameObject.SetActive(entry.Portrait == null);
            _portraitStandIn.color = entry.Color;
            _standInInitials.text = CarriedAlliesPanel.Initials(entry.DisplayName);

            _name.text = entry.DisplayName;
            _pitch.text = entry.Description;
            _intro.text = entry.Intro ?? string.Empty;
            _intro.gameObject.SetActive(!string.IsNullOrEmpty(entry.Intro));
            _accent.color = entry.Color;
            _credibility.text = credibility.ToString();
            _funds.text = $"₱ {funds}";
            _energy.text = entry.MaxActionPoints.ToString();
            _ally.text = entry.StartingAlly != null
                ? $"<b>{entry.StartingAlly.AllyName.ToUpperInvariant()}</b>\n{entry.StartingAlly.Description}"
                : string.Empty;

            for (int i = 0; i < _classButtons.Length; i++)
                _classButtons[i].transform.localScale = Vector3.one * (i == (int)type ? 1.12f : 1f);
        }

        private void ShowDeck()
        {
            var deck = CardDatabase.Shared != null ? CardDatabase.Shared.GetStarterDeck(Selected) : new List<CardData>();
            OriginDatabase.Shared.TryGet(Selected, out var entry);
            _deckView.Open($"{entry.DisplayName} starter deck", deck);
        }
    }
}
