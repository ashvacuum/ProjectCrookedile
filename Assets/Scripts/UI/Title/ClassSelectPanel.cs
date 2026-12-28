using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Data.Unlocks;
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
    /// the campaign as the focused one. B or Back returns to the main menu. The figure is the class's battle Idle pose,
    /// turned to face the details. Choosing a class reveals it: it slides in from the right as a black silhouette,
    /// eased, then fills in with colour. Starting plays the send-off: the rest of the screen fades, the figure cheers in
    /// its Win pose and comes at the screen until its face is centred, where the loading screen's iris closes. A locked
    /// class stays a silhouette that says how to open it, and can't start. Reads
    /// <see cref="OriginDatabase"/>; <see cref="TitleFlow"/> starts the run on <see cref="StartPressed"/>.
    /// </summary>
    public class ClassSelectPanel : UIPanel
    {
        [SerializeField]
        private GameObject _root;

        [Tooltip("How the panel comes in and goes.")]
        [SerializeField]
        private UITransition _transition = new UITransition();

        [Tooltip("The class's figure, large on the right: its battle poses, or its Portrait while it has none.")]
        [SerializeField]
        private Image _portrait;

        [Tooltip("Initials on a plate in the class colour, shown while the class has no figure.")]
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

        [Tooltip("Tint of a locked class: its icon, and its figure, which stays a silhouette.")]
        [SerializeField]
        private Color _lockedTint = new Color(0.09f, 0.07f, 0.11f, 1f);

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

        [Header("Send-off")]
        [Tooltip("Seconds the Win pose takes to dissolve in over the resting one, and the rest of the screen to fade.")]
        [SerializeField, Min(0f)]
        private float _cheerSeconds = 0.2f;

        [Tooltip("How much the figure swells as the cheer lands, then settles: 0.06 = 6%.")]
        [SerializeField, Min(0f)]
        private float _cheerPop = 0.06f;

        [Tooltip("Seconds the cheer holds before the figure comes at the screen.")]
        [SerializeField, Min(0f)]
        private float _cheerHold = 0.35f;

        [Tooltip("Seconds the figure takes to come at the screen; loading starts when it arrives.")]
        [SerializeField, Min(0.05f)]
        private float _approachSeconds = 0.6f;

        [Tooltip("How big the figure gets by the time loading starts, as a multiple of its size here.")]
        [SerializeField, Min(1f)]
        private float _approachScale = 2f;

        [Tooltip("Easing of the approach; InCubic starts slow and rushes the screen.")]
        [SerializeField]
        private Ease _approachEase = Ease.InCubic;

        [Tooltip("Where the Win pose's face is on the figure, from its feet (0) to the top (1). It ends on the screen's centre.")]
        [SerializeField, Range(0f, 1f)]
        private float _faceHeight = 0.85f;

        private readonly Dictionary<OriginType, (Image icon, Color colour)> _icons = new();
        private Vector2 _portraitHome;
        private Vector2 _standInHome;
        private Image _dissolve;
        private PlayerPoses _poses;
        private bool _shown;
        private bool _starting;

        /// <summary>Start was pressed and the send-off has played: begin a run as this class.</summary>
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
                _icons[type] = (icon, icon.color);
                button.onClick.AddListener(() => Select(type));
                // Focus selects too, so a pad's left and right switch classes without pressing.
                var trigger = button.gameObject.AddComponent<EventTrigger>();
                var onSelect = new EventTrigger.Entry { eventID = EventTriggerType.Select };
                onSelect.callback.AddListener(_ => Select(type));
                trigger.triggers.Add(onSelect);
                // A pad's A (Submit) on the focused class starts the campaign; a mouse click only selects.
                var onSubmit = new EventTrigger.Entry { eventID = EventTriggerType.Submit };
                onSubmit.callback.AddListener(_ => PlaySendOff(type));
                trigger.triggers.Add(onSubmit);
            }
            _portraitHome = _portrait.rectTransform.anchoredPosition;
            _standInHome = _portraitStandIn.rectTransform.anchoredPosition;
            _start.onClick.AddListener(() => PlaySendOff(Selected));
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
            if (_root.activeSelf && !_starting && (_router == null || !_router.HasOpenPopup)
                && UIInputActions.WasGamepadCancelPressedThisFrame())
                BackPressed?.Invoke();
        }

        /// <summary>Shows the panel on <paramref name="type"/>, its class button focused.</summary>
        public void Show(OriginType type)
        {
            _transition.Show(_root);
            _shown = false; // entering the screen always plays the reveal
            EndSendOff();
            SetSkipIntro(false);
            foreach (var pair in _icons)
                pair.Value.icon.color = SaveSystem.IsUnlocked(pair.Key) ? pair.Value.colour : _lockedTint;
            Select(type);
            EventSystem.current?.SetSelectedGameObject(_classButtons[(int)type].gameObject);
        }

        public void Hide() => _transition.Hide(_root);

        private void Select(OriginType type)
        {
            if (_starting)
                return;
            bool changed = !_shown || type != Selected;
            _shown = true;
            Selected = type;
            if (!OriginDatabase.Shared.TryGet(type, out var entry))
                return;
            var (funds, credibility, _) = OriginDatabase.Shared.GetCampaignStart(type);

            _poses = entry.Poses?.Idle != null ? entry.Poses : null;
            _portrait.sprite = entry.Portrait;
            _portrait.rectTransform.localScale = Vector3.one;
            if (_poses != null)
                ShowPose(PlayerPose.Idle);
            bool hasFigure = _portrait.sprite != null;
            _portrait.gameObject.SetActive(hasFigure);
            _portraitStandIn.gameObject.SetActive(!hasFigure);
            _portraitStandIn.color = entry.Color;
            _standInInitials.text = CarriedAlliesPanel.Initials(entry.DisplayName);

            _name.text = entry.DisplayName;
            _pitch.text = entry.Description;
            bool open = SaveSystem.IsUnlocked(type);
            _start.interactable = open;
            _intro.text = open ? entry.Intro ?? string.Empty : $"Locked. {UnlockRules.HowToUnlock(type)} to play as this class.";
            _intro.gameObject.SetActive(!string.IsNullOrEmpty(_intro.text));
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
                if (hasFigure)
                    Reveal(_portrait, _portraitHome, open ? Color.white : _lockedTint);
                else
                    Reveal(_portraitStandIn, _standInHome, open ? entry.Color : _lockedTint);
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

        // The poses' mirroring turns them to face the crowd on their right; here the details are on the figure's left.
        private void ShowPose(PlayerPose pose)
        {
            _portrait.sprite = _poses.Get(pose);
            _portrait.rectTransform.localScale = new Vector3(_poses.IsMirrored(pose) ? 1f : -1f, 1f, 1f);
        }

        // The figure cheers and comes at the screen, then StartPressed. Everything drawn over it fades out and stops
        // taking input, and nothing can switch class, go back or start again until the panel is next shown.
        private void PlaySendOff(OriginType type)
        {
            if (_starting)
                return;
            Select(type);
            if (!SaveSystem.IsUnlocked(type))
                return;
            _starting = true;
            bool hasFigure = _portrait.gameObject.activeSelf;
            var figure = hasFigure ? _portrait : _portraitStandIn;
            var home = hasFigure ? _portraitHome : _standInHome;
            var rect = figure.rectTransform;
            rect.DOKill();
            figure.DOKill();
            rect.anchoredPosition = home;
            figure.color = hasFigure ? Color.white : _accent.color; // the class colour, as Select set it

            foreach (var group in OverFigure())
            {
                group.interactable = false;
                group.blocksRaycasts = false;
                group.DOFade(0f, _cheerSeconds).SetUpdate(true).SetTarget(group).SetLink(group.gameObject);
            }

            if (hasFigure && _poses != null)
            {
                var resting = _portrait.sprite;
                float facing = rect.localScale.x;
                ShowPose(PlayerPose.Win);
                if (_cheerSeconds > 0f)
                {
                    if (_dissolve == null)
                        _dissolve = FigureFx.Overlay(_portrait, "Dissolve");
                    // The copy rides on the figure's scale, so it is turned back when the two poses are mirrored differently.
                    _dissolve.rectTransform.localScale = new Vector3(facing * rect.localScale.x, 1f, 1f);
                    FigureFx.FadeOut(_dissolve, resting, Color.white, _cheerSeconds).SetUpdate(true);
                }
            }

            var stood = rect.localScale;
            var parent = (RectTransform)rect.parent;
            var face = new Vector2(0f, hasFigure ? (_faceHeight - 0.5f) * rect.rect.height : 0f);
            var arrival = home + parent.rect.center - (Vector2)rect.localPosition - (face * _approachScale);
            DOTween
                .Sequence()
                .SetTarget(figure)
                .SetUpdate(true)
                .SetLink(figure.gameObject)
                .Append(rect.DOScale(stood * (1f + _cheerPop), _cheerSeconds).SetEase(Ease.OutQuad))
                .Append(rect.DOScale(stood, _cheerHold).SetEase(Ease.InOutSine))
                .Append(rect.DOScale(stood * _approachScale, _approachSeconds).SetEase(_approachEase))
                .Join(rect.DOAnchorPos(arrival, _approachSeconds).SetEase(_approachEase))
                .OnComplete(() => StartPressed?.Invoke(type));
        }

        // Back to a screen that can be used, after a send-off.
        private void EndSendOff()
        {
            _starting = false;
            _portrait.DOKill();
            _portraitStandIn.DOKill();
            _portraitStandIn.rectTransform.localScale = Vector3.one;
            foreach (var group in OverFigure())
            {
                DOTween.Kill(group);
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
            }
        }

        // Everything drawn in front of the figure: the details, the class buttons, Start and Back.
        private IEnumerable<CanvasGroup> OverFigure()
        {
            var parent = _portrait.transform.parent;
            int figure = Mathf.Max(_portrait.transform.GetSiblingIndex(), _portraitStandIn.transform.GetSiblingIndex());
            for (int i = figure + 1; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i).gameObject;
                yield return child.TryGetComponent(out CanvasGroup group) ? group : child.AddComponent<CanvasGroup>();
            }
        }

        private void ShowDeck()
        {
            var deck = CardDatabase.Shared != null ? CardDatabase.Shared.GetStarterDeck(Selected) : new List<CardData>();
            OriginDatabase.Shared.TryGet(Selected, out var entry);
            _deckView.Open($"{entry.DisplayName} starter deck", deck);
        }
    }
}
