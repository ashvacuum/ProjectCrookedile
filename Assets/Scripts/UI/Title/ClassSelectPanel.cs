using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.UI.Battle;
using Crookedile.UI.Input;
using Crookedile.Utilities;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Title
{
    /// <summary>
    /// The class select: the chosen class fills the screen (portrait, name, pitch, Credibility, Funds and Energy, the
    /// starting ally, View Starter Deck), a button per class along the bottom switches between them, and Start
    /// Campaign begins a run as it. Selection follows focus, so a gamepad's left and right switch classes and A starts
    /// the campaign as the focused one. B or Back returns to the main menu. Choosing a class reveals its portrait: it
    /// slides in from the right as a black silhouette, eased, then fills in with colour. Reads <see cref="OriginDatabase"/>; <see cref="TitleFlow"/> starts the run.
    /// </summary>
    public class ClassSelectPanel : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [Tooltip("How the panel comes in and goes.")]
        [SerializeField]
        private UITransition _transition = new UITransition();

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

        [Tooltip("Turns the class's scripted first day off for this run. Shown only while that day is due (docs/ftue.md §7).")]
        [SerializeField]
        private Button _skipIntro;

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

        [Header("Reveal")]
        [Tooltip("How far to the right of its place a chosen class's portrait starts, in canvas units.")]
        [SerializeField, Min(0f)]
        private float _slideDistance = 320f;

        [Tooltip("Seconds the silhouette takes to slide into place.")]
        [SerializeField, Min(0.05f)]
        private float _slideSeconds = 0.5f;

        [Tooltip("Easing of the slide; OutBack overshoots a touch and settles.")]
        [SerializeField]
        private Ease _slideEase = Ease.OutBack;

        [Tooltip("Seconds it takes to fill in from the black silhouette to full colour once it has arrived.")]
        [SerializeField, Min(0.05f)]
        private float _fillSeconds = 0.45f;

        private Vector2 _portraitHome;
        private Vector2 _standInHome;
        private bool _shown;

        public event Action<OriginType> StartPressed;
        public event Action BackPressed;

        /// <summary>True when the run about to start plays the normal Day 1 instead of the class's scripted one.</summary>
        public bool SkipIntro { get; private set; }

        /// <summary>The class shown.</summary>
        public OriginType Selected { get; private set; }

        private void Awake()
        {
            ConfigurePrompt(_start, "UI/Submit");
            ConfigurePrompt(_back, "UI/Cancel");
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
            _portraitHome = _portrait.rectTransform.anchoredPosition;
            _standInHome = _portraitStandIn.rectTransform.anchoredPosition;
            _start.onClick.AddListener(() => StartPressed?.Invoke(Selected));
            _back.onClick.AddListener(() => BackPressed?.Invoke());
            _viewDeck.onClick.AddListener(ShowDeck);
            _skipIntro.onClick.AddListener(() => SetSkipIntro(!SkipIntro));
        }

        private void SetSkipIntro(bool skip)
        {
            SkipIntro = skip;
            _skipIntro.GetComponentInChildren<TMP_Text>().text = skip ? "Skip intro: On" : "Skip intro: Off";
        }

        private static void ConfigurePrompt(Button button, string actionPath)
        {
            var prompt = button.GetComponent<InputPromptDisplay>();
            if (prompt == null)
                prompt = button.gameObject.AddComponent<InputPromptDisplay>();
            prompt.SetActionPath(actionPath);
            prompt.SetShowWhenUnfocused(true);
        }

        private void Update()
        {
            if (_root.activeSelf && (_router == null || !_router.HasOpenPopup)
                && UIInputActions.WasGamepadCancelPressedThisFrame())
                BackPressed?.Invoke();
        }

        /// <summary>Shows the panel on <paramref name="type"/>, its class button focused.</summary>
        public void Show(OriginType type)
        {
            _transition.Show(_root);
            _shown = false; // entering the screen always plays the reveal
            SetSkipIntro(false);
            Select(type);
            EventSystem.current?.SetSelectedGameObject(_classButtons[(int)type].gameObject);
        }

        public void Hide() => _transition.Hide(_root);

        private void Select(OriginType type)
        {
            bool changed = !_shown || type != Selected;
            _shown = true;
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
            _funds.text = NumberText.Pesos(funds);
            _energy.text = entry.MaxActionPoints.ToString();
            _ally.text = entry.StartingAlly != null
                ? $"<b>{entry.StartingAlly.AllyName.ToUpperInvariant()}</b>\n{entry.StartingAlly.Description}"
                : string.Empty;

            _skipIntro.gameObject.SetActive(SaveSystem.IsIntroDue(type));

            for (int i = 0; i < _classButtons.Length; i++)
                _classButtons[i].transform.localScale = Vector3.one * (i == (int)type ? 1.12f : 1f);

            if (changed)
            {
                if (entry.Portrait != null)
                    Reveal(_portrait, _portraitHome, Color.white);
                else
                    Reveal(_portraitStandIn, _standInHome, entry.Color);
            }
        }

        // Slides in from the right as a black silhouette (the sprite tinted black keeps its shape), fading in as it
        // comes, then fills in to full colour once it is in place.
        private void Reveal(Image image, Vector2 home, Color colour)
        {
            var rect = image.rectTransform;
            rect.DOKill();
            image.DOKill();
            rect.anchoredPosition = home + (Vector2.right * _slideDistance);
            image.color = new Color(0f, 0f, 0f, 0f);
            DOTween
                .Sequence()
                .SetTarget(image)
                .SetUpdate(true)
                .Append(rect.DOAnchorPos(home, _slideSeconds).SetEase(_slideEase))
                .Join(image.DOFade(colour.a, _slideSeconds * 0.6f))
                .Append(image.DOColor(colour, _fillSeconds).SetEase(Ease.OutQuad));
        }

        private void ShowDeck()
        {
            var deck = CardDatabase.Shared != null ? CardDatabase.Shared.GetStarterDeck(Selected) : new List<CardData>();
            OriginDatabase.Shared.TryGet(Selected, out var entry);
            _deckView.Open($"{entry.DisplayName} starter deck", deck);
        }
    }
}
