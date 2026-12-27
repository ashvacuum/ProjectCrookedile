using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Hints;
using Crookedile.Data.Save;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Input;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Crookedile.UI.Hints
{
    /// <summary>
    /// Shows first-time hints (docs/ftue.md §5), one at a time and queued. Every unseen <see cref="HintData"/> is
    /// armed on enable; when its moment comes it is queued, and shown once the card in play has resolved. It
    /// never blocks input or pauses play: its button, a click on the card or Cancel dismisses it, and so does carrying on
    /// (the next card played or the end of your turn, once it has been up a moment). The end of a battle, or leaving its scene, closes the hint
    /// that is up and re-arms the ones still queued, so none opens over the result or the next screen. A hint counts as seen when it shows, and never shows
    /// again on that profile. Off in Settings (Tips) nothing shows and nothing is marked seen. A hint with a
    /// <see cref="HintData.Highlight"/> darkens the screen around the objects it names and frames them; the
    /// darkening takes no clicks, so play goes on underneath.
    ///
    /// Lives on its own overlay canvas, made once by <c>Bootstrap</c> from Resources/UI/HintPanel, so it works in
    /// every scene.
    /// </summary>
    public sealed class HintPanel : UIPanel, IPointerClickHandler
    {
        public const string ResourcePath = "UI/HintPanel";

        [Tooltip("The hint card: faded in and out, and the only part that takes clicks.")]
        [SerializeField]
        private CanvasGroup _card;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _text;

        [Tooltip("Dismisses the hint.")]
        [SerializeField]
        private Button _dismiss;

        [Tooltip("Seconds a hint stays up before carrying on (a card played, a turn ended) can dismiss it.")]
        [SerializeField, Min(0f)]
        private float _minSeconds = 2.5f;

        [Tooltip("Seconds the card fades in or out.")]
        [SerializeField, Min(0f)]
        private float _fadeSeconds = 0.2f;

        [Header("Spotlight")]
        [Tooltip("Colour laid over everything outside the highlighted element.")]
        [SerializeField]
        private Color _dimColor = new Color(0f, 0f, 0f, 0.6f);

        [Tooltip("Colour of the frame drawn around the highlighted element.")]
        [SerializeField]
        private Color _frameColor = new Color(0.95f, 0.73f, 0.21f, 1f);

        [Tooltip("Canvas units of clear space between the element and the frame.")]
        [SerializeField, Min(0f)]
        private float _spotlightPadding = 10f;

        [Tooltip("Frame thickness in canvas units.")]
        [SerializeField, Min(1f)]
        private float _frameThickness = 4f;

        [Tooltip("Frame pulses per second; 0 = steady.")]
        [SerializeField, Min(0f)]
        private float _framePulse = 1.5f;

        private readonly Queue<HintData> _queue = new Queue<HintData>();
        private UISpotlight _spotlight;
        private readonly List<HintData> _armed = new List<HintData>();
        private HintData _showing;
        private float _shownAt;
        private readonly TipCancel _cancel = new TipCancel();

        private void Awake()
        {
            if (_dismiss == null)
                return;
            _dismiss.onClick.AddListener(Dismiss);
            // The pad dismisses with Cancel: its stick must never wander from the battle onto this button.
            _dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            InputPromptDisplay.ShowShortcut(_dismiss, "UI/Cancel");
        }

        private void OnEnable()
        {
            On<CardPlayedEvent>(e =>
            {
                if (e.IsPlayer)
                    CarryOn();
            });
            On<TurnEndedEvent>(e =>
            {
                if (e.WasPlayerTurn)
                    CarryOn();
            });
            On<BattleEndedEvent>(_ => DropMissed());
            SceneManager.activeSceneChanged += OnSceneChanged;
            if (_spotlight == null)
                _spotlight = UISpotlight.Create(transform, _dimColor, _frameColor, _spotlightPadding, _frameThickness, _framePulse);
            SetVisible(false, instant: true);
            ArmUnseen();
        }

        protected override void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            foreach (var hint in _armed)
                hint.Trigger?.Disarm();
            _armed.Clear();
            base.OnDisable();
        }

        // This panel outlives the scene, so a battle left partway (an abandoned run) takes its hints with it.
        private void OnSceneChanged(Scene from, Scene to) => DropMissed();

        // The moment is over: the hint that is up closes, and one still waiting mustn't open over whatever comes next.
        // Unseen, it waits for its moment to come again.
        private void DropMissed()
        {
            Dismiss();
            while (_queue.Count > 0)
                Arm(_queue.Dequeue());
        }

        private void ArmUnseen()
        {
            var hints = HintDatabase.Shared;
            if (hints == null)
                return;
            var seen = SaveSystem.ActiveProfile.SeenHints;
            foreach (var hint in hints.Hints)
            {
                if (hint == null || hint.Trigger == null || seen.Contains(hint.Id))
                    continue;
                Arm(hint);
            }
        }

        private void Arm(HintData hint)
        {
            hint.Trigger.Arm(() => Enqueue(hint));
            _armed.Add(hint);
        }

        private void Enqueue(HintData hint)
        {
            if (!GameSettings.ShowTips)
                return; // stays armed, unseen, for when tips are back on
            if (SaveSystem.ActiveProfile.SeenHints.Contains(hint.Id))
                return; // the profile was switched since it was armed, and this one has seen it
            // The push that ends a battle reports its damage after the end; that hint stays armed too.
            // ponytail: also keeps out a hint meant for the result screen (first card reward); let that one through here.
            if (BattleManager.Current != null && BattleManager.Current.CurrentState == BattleState.BattleEnd)
                return;
            // A bot or test battle is nobody's first time, and must not mark hints seen on the real profile.
            if (BattleManager.Current != null && BattleManager.Current.IsSimulation)
                return;
            if (!hint.IsDue(RunState.Current))
                return;
            hint.Trigger.Disarm();
            _armed.Remove(hint);
            _queue.Enqueue(hint);
        }

        private void Update()
        {
            if (_showing != null && _cancel.Pressed())
                Dismiss();
            if (_showing != null || _queue.Count == 0 || TutorialPanel.IsRunning)
                return; // a guided lesson has the screen; hints wait their turn
            if (BattleManager.Current != null && BattleManager.Current.IsCardResolving)
                return; // wait for the play in progress to land
            Show(_queue.Dequeue());
        }

        private void Show(HintData hint)
        {
            _showing = hint;
            _shownAt = Time.unscaledTime;
            if (SaveSystem.ActiveProfile.SeenHints.Add(hint.Id))
                SaveSystem.SaveProfile();
            _title.text = hint.Title;
            _title.gameObject.SetActive(!string.IsNullOrEmpty(hint.Title));
            _text.text = hint.Text;
            _spotlight.Show(UISpotlight.FindByName(hint.Highlight, transform));
            SetVisible(true, instant: false);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            _cancel.Track();
        }

        private void CarryOn()
        {
            if (_showing != null && Time.unscaledTime - _shownAt >= _minSeconds)
                Dismiss();
        }

        private void Dismiss()
        {
            if (_showing == null)
                return;
            _showing = null;
            // A click leaves the button selected, where a gamepad's next press would go to it.
            var events = EventSystem.current;
            if (_dismiss != null && events != null && events.currentSelectedGameObject == _dismiss.gameObject)
                events.SetSelectedGameObject(null);
            SetVisible(false, instant: false);
        }

        public void OnPointerClick(PointerEventData eventData) => Dismiss();

        private void SetVisible(bool visible, bool instant)
        {
            if (_card == null)
                return;
            DOTween.Kill(_card);
            _card.blocksRaycasts = visible;
            float target = visible ? 1f : 0f;
            foreach (var group in new[] { _card, _spotlight != null ? _spotlight.Group : null })
            {
                if (group == null)
                    continue;
                DOTween.Kill(group);
                if (instant || _fadeSeconds <= 0f)
                    group.alpha = target;
                else
                    group.DOFade(target, _fadeSeconds).SetUpdate(true).SetTarget(group).SetLink(gameObject);
            }
        }
    }
}
