using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Data.Tutorials;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Battle;
using Crookedile.UI.Input;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Hints
{
    /// <summary>
    /// Runs a guided lesson (<see cref="TutorialData"/>) on rails: in the first battle a profile plays while tips are on,
    /// once the first player turn starts, each step shows its text, spotlights what it is about (a named element, the
    /// enemy and the cards its gate points at) and becomes the battle's <see cref="IBattleInputGate"/>, so only the
    /// step's action goes through. Continue ends a talking step; Skip, or Cancel, ends the lesson on any step. Done or
    /// skipped, it is recorded in <c>ProfileData.SeenHints</c> and never runs again on that profile. Each step is recorded
    /// there as it ends too, so a lesson left partway picks up at the next step. Hints wait while it runs.
    ///
    /// Made once by <c>Bootstrap</c> from Resources/UI/TutorialPanel, on its own overlay canvas.
    /// </summary>
    public sealed class TutorialPanel : UIPanel
    {
        public const string ResourcePath = "UI/TutorialPanel";

        /// <summary>True while a lesson holds the battle.</summary>
        public static bool IsRunning { get; private set; }

        /// <summary>True while a step waits on Continue: the gamepad presses that, not cards or the board.</summary>
        public static bool HoldsPad { get; private set; }

        [Tooltip("The lesson this panel runs.")]
        [SerializeField]
        private TutorialData _lesson;

        [SerializeField]
        private CanvasGroup _card;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _text;

        [Tooltip("Ends a talking step (a Continue gate).")]
        [SerializeField]
        private Button _continue;

        [Tooltip("Ends the whole lesson and records it as seen.")]
        [SerializeField]
        private Button _skip;

        [SerializeField, Min(0f)]
        private float _fadeSeconds = 0.2f;

        [Header("Spotlight")]
        [SerializeField]
        private Color _dimColor = new Color(0f, 0f, 0f, 0.6f);

        [SerializeField]
        private Color _frameColor = new Color(0.95f, 0.73f, 0.21f, 1f);

        private UISpotlight _spotlight;
        private bool _pending;
        private int _step = -1;
        private TutorialGate _gate;
        private BattleManager _battle;
        private float _nextTargetRefresh;
        private UIRouter _router;
        private readonly TipCancel _cancel = new TipCancel();

        private void Awake()
        {
            _continue.onClick.AddListener(() => _gate?.Continue());
            _skip.onClick.AddListener(Finish);
            InputPromptDisplay.ShowShortcut(_skip, "UI/Cancel");
        }

        private void OnEnable()
        {
            if (_spotlight == null)
                _spotlight = UISpotlight.Create(transform, _dimColor, _frameColor, 10f, 4f, 1.5f);
            SetVisible(false, instant: true);
            On<BattleStartedEvent>(_ =>
            {
                if (IsRunning)
                    Close(); // the last battle was left mid-lesson
                _pending = ShouldRun();
            });
            On<TurnStartedEvent>(e =>
            {
                if (e.IsPlayerTurn)
                    BeginIfDue();
            });
            On<BattleEndedEvent>(_ =>
            {
                if (IsRunning)
                    Finish();
            });
        }

        protected override void OnDisable()
        {
            if (IsRunning)
                Finish();
            base.OnDisable();
        }

        private bool ShouldRun() =>
            _lesson != null
            && _lesson.Steps.Count > 0
            && GameSettings.ShowTips
            && !(BattleManager.Current != null && BattleManager.Current.IsSimulation)
            && (BattleManager.Current == null || BattleManager.Current.PlayerOrigin == OriginDatabase.TeachingClass)
            && !SaveSystem.ActiveProfile.SeenHints.Contains(_lesson.Id);

        // A resumed battle first replays the plays saved from it, which a step's gate would refuse.
        private void BeginIfDue()
        {
            var battle = BattleManager.Current;
            if (!_pending || battle == null || !battle.IsPlayerTurn || battle.InputLog.IsReplaying)
                return;
            _pending = false;
            IsRunning = true;
            _battle = battle;
            _step = -1;
            while (_step + 1 < _lesson.Steps.Count && SaveSystem.ActiveProfile.SeenHints.Contains(StepId(_step + 1)))
                _step++;
            SetVisible(true, instant: false);
            NextStep();
        }

        private string StepId(int step) => $"{_lesson.Id}#{step}";

        private void NextStep()
        {
            _gate?.End();
            _step++;
            if (_step >= _lesson.Steps.Count)
            {
                Finish();
                return;
            }
            var step = _lesson.Steps[_step];
            _gate = step.Gate ?? new ContinueGate();
            _gate.Begin(BattleManager.Current);
            if (BattleManager.Current != null)
                BattleManager.Current.InputGate = _gate;
            _title.text = step.Title;
            _title.gameObject.SetActive(!string.IsNullOrEmpty(step.Title));
            _text.text = step.Text;
            _continue.gameObject.SetActive(_gate.ShowsContinue);
            HoldsPad = _gate.ShowsContinue;
            // While a step waits on a card its buttons are for the mouse: left selected, they would take the pad's presses.
            EventSystem.current?.SetSelectedGameObject(HoldsPad ? _continue.gameObject : null);
            RefreshTargets();
        }

        private void Update()
        {
            BeginIfDue();
            if (!IsRunning || _gate == null)
                return;
            if (_battle == null)
            {
                Close();
                return;
            }
            if (_cancel.Pressed())
            {
                Finish();
                return;
            }
            if (HoldsPad)
                KeepSelection();
            if (Time.unscaledTime >= _nextTargetRefresh)
                RefreshTargets(); // the hand changes as cards are drawn and played
            if (
                _gate.Done
                && (BattleManager.Current == null || !BattleManager.Current.IsCardResolving)
            )
            {
                if (SaveSystem.ActiveProfile.SeenHints.Add(StepId(_step)))
                    SaveSystem.SaveProfile();
                NextStep();
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            _cancel.Track();
        }

        // Navigation can carry the selection off to a battle button, and a click on empty space or a popup closing drops
        // it; Continue must stay one press away or the lesson can't go on without a mouse.
        private void KeepSelection()
        {
            var events = EventSystem.current;
            if (_router == null)
                _router = FindFirstObjectByType<UIRouter>();
            if (events == null || (_router != null && _router.HasOpenPopup))
                return;
            var selected = events.currentSelectedGameObject;
            if (selected != _continue.gameObject && selected != _skip.gameObject)
                events.SetSelectedGameObject(_continue.gameObject);
        }

        // The step's named element, its enemy, and the hand cards its gate wants, lit together.
        private void RefreshTargets()
        {
            _nextTargetRefresh = Time.unscaledTime + 0.25f;
            var step = _lesson.Steps[_step];
            var targets = UISpotlight.FindByName(step.Highlight, transform);
            var ui = FindFirstObjectByType<BattleUI>();
            if (ui != null && _gate.TargetEnemy >= 0)
                targets.Add(ui.GetEnemySlotTransform(_gate.TargetEnemy));
            foreach (var card in FindObjectsByType<CardButton>(FindObjectsSortMode.None))
                if (card.CardData != null && _gate.LightsCard(card.CardData))
                    targets.Add((RectTransform)card.transform);
            _spotlight.Show(targets);
        }

        // Done or skipped: recorded, so it never runs again on this profile.
        private void Finish()
        {
            Close();
            _pending = false;
            if (_lesson != null && SaveSystem.ActiveProfile.SeenHints.Add(_lesson.Id))
                SaveSystem.SaveProfile();
        }

        // Takes the lesson down. This panel outlives the scene, so a battle left mid-lesson (an abandoned run) closes it
        // too, with only the steps already done recorded: the next battle carries on from there.
        private void Close()
        {
            _gate?.End();
            _gate = null;
            if (BattleManager.Current != null)
                BattleManager.Current.InputGate = null;
            IsRunning = false;
            HoldsPad = false;
            // A hidden button still selected would take presses. Anything else selected is the next screen's.
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == _continue.gameObject || selected == _skip.gameObject)
                events.SetSelectedGameObject(null);
            _spotlight.Show(null);
            SetVisible(false, instant: false);
        }

        private void SetVisible(bool visible, bool instant)
        {
            foreach (var group in new[] { _card, _spotlight != null ? _spotlight.Group : null })
            {
                if (group == null)
                    continue;
                DOTween.Kill(group);
                group.blocksRaycasts = visible && group == _card;
                if (instant || _fadeSeconds <= 0f)
                    group.alpha = visible ? 1f : 0f;
                else
                    group
                        .DOFade(visible ? 1f : 0f, _fadeSeconds)
                        .SetUpdate(true)
                        .SetTarget(group)
                        .SetLink(gameObject);
            }
        }
    }
}
