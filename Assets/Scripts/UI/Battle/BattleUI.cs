using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Input;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The battle screen's turn controls and its anchor directory. Every other panel wires and
    /// repaints itself (see <see cref="BattlePanel"/>); nothing is pushed from here.
    ///
    ///  - Turn controls: End Turn, the turn/phase label.
    ///  - Card choices: answers <see cref="BattleManager.CardChoicePrompt"/> with the picker, and
    ///    locks the turn controls while one is open.
    ///  - Anchors: where VFX and floating text aim (player slot, enemy slots, boss, meter).
    /// </summary>
    public class BattleUI : BattlePanel
    {
        #region Panels
        [Header("Panels")]
        [Tooltip("Battle log; records the player ending their turn.")]
        [SerializeField]
        [Required]
        private BattleLogPanel logPanel;

        #endregion

        #region Anchors
        [Header("Anchors")]
        [Tooltip("Enemy row; its slots are the VFX anchors for enemies.")]
        [SerializeField]
        [Required]
        private EnemyRowPanel enemyRow;

        [Tooltip("The rival's figure and moves. Hidden when the session has no boss.")]
        [SerializeField]
        private BossPanel bossPanel;

        #endregion

        #region VFX Anchors
        [Header("VFX Anchors")]
        [Tooltip(
            "RectTransform of the player stats panel — fallback VFX target when PlayerSlotUI is not assigned."
        )]
        [field: SerializeField]
        public RectTransform PlayerStatsPanel { get; private set; }

        #endregion

        #region Player Slot
        [Header("Player Slot")]
        [Tooltip(
            "PlayerSlotUI instance in the scene. Provides the portrait, health bar, and VFX anchor for player-targeted effects."
        )]
        [SerializeField]
        private PlayerSlotUI _playerSlotUI;

        /// <summary>
        /// RectTransform anchor at the player slot — preferred target for VFX and floating damage numbers.
        /// Falls back to <see cref="PlayerStatsPanel"/> when no slot is assigned.
        /// </summary>
        public RectTransform PlayerSlotTransform =>
            _playerSlotUI != null ? _playerSlotUI.SlotRect : PlayerStatsPanel;

        #endregion

        #region Opinion Meter
        [Header("Opinion Meter")]
        [Tooltip(
            "OpinionMeterUI instance in the scene — shows the shared opinion bar and turn countdown."
        )]
        [SerializeField]
        private OpinionMeterUI _opinionMeterUI;

        public OpinionMeterUI OpinionMeter => _opinionMeterUI;

        /// <summary>Anchor for feedback that targets the Opinion Meter (the real damage sink).</summary>
        public RectTransform MeterTransform =>
            _opinionMeterUI != null ? _opinionMeterUI.AnchorTransform : null;

        #endregion

        #region Battle Info
        [Header("Battle Info")]
        [SerializeField]
        private TMP_Text turnNumberText;

        [SerializeField]
        private TMP_Text phaseText;

        [Tooltip("Seconds the turn/phase label stays fully visible before fading.")]
        [SerializeField]
        private float _battleInfoHoldTime = 1.5f;

        [Tooltip("Seconds the fade-out takes after the hold delay.")]
        [SerializeField]
        private float _battleInfoFadeTime = 0.5f;

        #endregion

        #region Controls
        [Header("Controls")]
        [SerializeField]
        private Button endTurnButton;

        [Tooltip(
            "The Save & Quit button (a Button Secondary). Every move is saved as it's made, so "
                + "quitting resumes into this exact battle."
        )]
        [SerializeField]
        private Button _saveQuitButton;

        [Tooltip(
            "General-purpose interactive card picker for card-choice effects (ChooseFromDiscard, Upgrade, Retain, etc.)."
        )]
        [SerializeField]
        private CardPickerPanel cardChoicePanel;

        [Tooltip("Optional: the HUD's entrance. A card choice asked during it opens once the HUD and the hand are in place.")]
        [SerializeField]
        private HudEntrance _entrance;

        #endregion

        #region Runtime
        private bool _cardChoiceActive;
        private CardChoiceRequest _pendingCardChoice;
        private Sequence _battleInfoFadeSeq;

        #endregion

        #region Initialization

        private void Awake()
        {
            if (endTurnButton != null)
            {
                endTurnButton.onClick.AddListener(OnEndTurnClicked);
                InputPromptDisplay.ShowShortcut(endTurnButton, "Battle/EndTurn");
            }
            InitializeSaveQuitButton();
            // Nothing to announce until the player's first turn.
            if (turnNumberText != null)
                turnNumberText.alpha = 0f;
            if (phaseText != null)
                phaseText.alpha = 0f;
        }

        private void InitializeSaveQuitButton()
        {
            if (_saveQuitButton != null)
                _saveQuitButton.onClick.AddListener(AppQuit.Quit);
            AbandonRunOption.AddAfter(_saveQuitButton);
        }

        private void OnEnable()
        {
            // The battle may not have woken yet when this enables; BattleStartedEvent is published
            // before the first state runs, so the prompt is in place before any choice is asked.
            ClaimCardChoicePrompt();
            On<BattleStartedEvent>(_ => ClaimCardChoicePrompt());
            On<BattleStateChangedEvent>(OnBattleStateChanged);
        }

        protected override void OnDisable()
        {
            if (Battle != null && Battle.CardChoicePrompt == OnCardChoiceRequested)
                Battle.CardChoicePrompt = null;
            base.OnDisable();
        }

        /// <summary>Takes the prompt only when nobody holds it: a test or playtest hook keeps its claim.</summary>
        private void ClaimCardChoicePrompt()
        {
            if (Battle != null)
                Battle.CardChoicePrompt ??= OnCardChoiceRequested;
        }

        #endregion

        #region Event Handlers

        private void OnBattleStateChanged(BattleStateChangedEvent evt)
        {
            if (endTurnButton != null)
                endTurnButton.interactable =
                    evt.Current == BattleState.PlayerTurn && !_cardChoiceActive;
            // Only the player's turns are announced; the enemy turn needs no banner.
            if (evt.Current == BattleState.PlayerTurn)
                UpdateBattleInfo();
        }

        private void OnCardChoiceRequested(CardChoiceRequest evt)
        {
            _pendingCardChoice = evt;
            _cardChoiceActive = true;
            if (endTurnButton != null)
                endTurnButton.interactable = false;
            if (_entrance == null || _entrance.HasArrived)
                OpenCardChoice(evt);
            else
                OpenCardChoiceOnceArrived(evt).Forget();
        }

        private async UniTaskVoid OpenCardChoiceOnceArrived(CardChoiceRequest evt)
        {
            await UniTask.WaitUntil(() => _entrance.HasArrived, cancellationToken: this.GetCancellationTokenOnDestroy());
            OpenCardChoice(evt);
        }

        private void OpenCardChoice(CardChoiceRequest evt)
        {
            cardChoicePanel?.Open(
                evt.Title,
                evt.Choices,
                minCount: evt.AllowFewer ? 0 : evt.RequiredCount,
                maxCount: evt.RequiredCount,
                confirmLabel: "Confirm",
                OnCardChoiceConfirmed,
                skippable: evt.AllowFewer, // an exact pick must be answered
                previewFor: evt.Preview
            );
        }

        private void OnCardChoiceConfirmed(List<CardData> selected)
        {
            var confirmed = _pendingCardChoice;
            _pendingCardChoice = null;
            _cardChoiceActive = false;
            cardChoicePanel?.Close();
            if (endTurnButton != null)
                endTurnButton.interactable = true;
            // Resolve after closing: the next choice may open from inside the callback.
            confirmed?.OnConfirmed?.Invoke(selected);
        }

        #endregion

        #region Turn controls

        private void UpdateBattleInfo()
        {
            if (Battle == null)
                return;

            if (turnNumberText != null)
            {
                // The same count as the top bar's "Turn N · Judgment in M": the player's turns only.
                turnNumberText.text = $"Turn {Battle.PlayerTurnsElapsed + 1}";
                turnNumberText.alpha = 1f;
            }

            if (phaseText != null)
                phaseText.alpha = 0f;

            // Restart the fade — cancel any in-progress fade so the text shows fully first.
            _battleInfoFadeSeq?.Kill();
            _battleInfoFadeSeq = DOTween
                .Sequence()
                .SetLink(gameObject)
                .AppendInterval(_battleInfoHoldTime)
                .AppendCallback(() =>
                {
                    if (turnNumberText != null)
                        DOTween
                            .To(
                                () => turnNumberText.alpha,
                                x => turnNumberText.alpha = x,
                                0f,
                                _battleInfoFadeTime
                            )
                            .SetLink(gameObject);
                    if (phaseText != null)
                        DOTween
                            .To(
                                () => phaseText.alpha,
                                x => phaseText.alpha = x,
                                0f,
                                _battleInfoFadeTime
                            )
                            .SetLink(gameObject);
                    _battleInfoFadeSeq = null;
                });
        }

        #endregion

        #region Enemy Slots

        /// <summary>
        /// Returns the <see cref="RectTransform"/> of the enemy slot at the given index,
        /// or null if the index is out of range or the slot has been destroyed.
        /// Used by <see cref="BattleFeedbackController"/> to aim VFX at specific enemy panels.
        /// </summary>
        public RectTransform GetEnemySlotTransform(int index) => enemyRow?.GetSlotTransform(index);

        /// <summary>The enemy's figure at the given index, or null: what lunges and flinches, while its seat stays put.</summary>
        public RectTransform GetEnemyFigure(int index) => enemyRow?.GetFigure(index);

        public RectTransform BossTransform => bossPanel?.Anchor;

        #endregion

        #region Input Handlers

        private void OnEndTurnClicked()
        {
            if (Battle != null && Battle.IsPlayerTurn)
            {
                logPanel?.AddEntry("Player ended turn");
                Battle.RequestEndTurn();
            }
        }

        #endregion
    }
}
