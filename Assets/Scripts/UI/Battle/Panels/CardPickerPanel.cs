using System;
using System.Collections.Generic;
using Crookedile.Data.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// One interactive card picker for every "choose card(s)" flow: post-battle rewards
    /// (<see cref="OpenSingle"/>), in-battle card-choice effects (<see cref="Open"/> —
    /// ChooseFromDiscard, Upgrade, Retain, ReduceCost, MakeFree, mulligan, etc.) and the campaign's
    /// card choices, which open it unskippable.
    ///
    /// The player taps cards to toggle selection (highlighted via <see cref="CardButton.SetSelected"/>);
    /// Confirm activates once the selection is within [minCount, maxCount]. Cancel/skip confirms
    /// with an empty selection. Buttons are rented from <see cref="BattlePoolManager"/> in
    /// picker mode, so a missing pool simply shows nothing (no fallback prefabs).
    ///
    /// Picking one card to upgrade opens a second page: the card as it is, an arrow and the card as it would be.
    /// Upgrade takes it there; Back returns to the cards on offer.
    ///
    /// Attach to a panel that is inactive by default; <c>cardContainer</c> should use a GridLayoutGroup.
    /// Opens as a router popup (dimmer + input blocking) when the router is wired.
    ///
    /// Gamepad: left/right walks a highlight along the cards and Submit toggles the focused one
    /// (a single pick confirms at once); down moves to the Confirm/Cancel buttons, which the
    /// EventSystem then drives, and up comes back; Cancel skips when there is a cancel button.
    /// Moving the mouse hands control back, as in battle (<see cref="BattleGamepadInput"/>).
    /// </summary>
    public class CardPickerPanel : UIView
    {
        [Header("UI References")]
        [SerializeField]
        private TMP_Text titleText;

        [Tooltip("Parent Transform where card buttons spawn. Assign a GridLayoutGroup child.")]
        [SerializeField]
        private Transform cardContainer;

        [Tooltip("Activates once the selection size is within [min, max].")]
        [SerializeField]
        private Button confirmButton;

        [SerializeField]
        private TMP_Text confirmButtonText;

        [Tooltip("Optional. Confirms with an empty selection (skip / no-op).")]
        [SerializeField]
        private Button cancelButton;

        [Tooltip("Optional: the frame, sized to the cards on offer.")]
        [SerializeField]
        private CardWindow _window;

        [Tooltip("Optional: shown between the two cards of an upgrade's before-and-after page. An inactive child of the card container.")]
        [SerializeField]
        private RectTransform _compareArrow;

        [Tooltip("Stick or d-pad deflection (0-1) that counts as one gamepad step.")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float _stepThreshold = 0.5f;

        [Tooltip("Mouse movement in pixels per frame that hands control back to the mouse.")]
        [SerializeField]
        private float _mouseTakeoverPixels = 2f;

        private static CardPickerPanel _open;
        private static int _closedFrame = -1;

        /// <summary>
        /// A picker is open, or closed this frame, so other gamepad input must not also act on
        /// the press that closed it.
        /// </summary>
        public static bool IsOpen => _open != null || _closedFrame == Time.frameCount;

        private InputAction _navigate;
        private InputAction _submit;
        private InputAction _cancel;
        private bool _gamepad; // true from the first gamepad press until the mouse moves
        private Vector2Int _lastStep;
        private int _focusIndex;
        private CardButton _focused;

        // Each pick is a button on screen: copies of one card share their CardData.
        private readonly List<(CardData card, CardButton button)> _selected =
            new List<(CardData, CardButton)>();
        private readonly List<CardButton> _spawned = new List<CardButton>();

        private int _minCount;
        private int _maxCount;
        private string _confirmLabel = "Confirm";
        private Action<List<CardData>> _onConfirmed;
        private Func<CardData, (string label, bool enabled)> _confirmFor;

        // What a card turns into, shown while it is focused (an upgrade pick); null shows it as is.
        private Func<CardData, CardData> _previewFor;

        // The deck's card that is lost along with a pick, shown beside it; null for a card that goes alone.
        private Func<CardData, CardData> _goesWith;
        private bool _skippable = true;
        private bool _cancelShown; // the Cancel button's authored visibility, restored for skippable picks

        // The page that shows a single pick beside what it turns into, or beside the card lost with it. _upgraded is the
        // page's own instance; _tied belongs to the deck. Both null = the page is closed.
        private IReadOnlyList<CardData> _choices;
        private CardData _upgraded;
        private CardData _tied;
        private float _choicesScroll;
        private string _title;
        private string _cancelLabel;

        // What the Cancel button says unless a pick names its own way out.
        private string _authoredCancelLabel;
        private bool Comparing => _upgraded != null || _tied != null;
        private bool ComparesPick => (_previewFor != null || _goesWith != null) && _maxCount == 1;

        /// <summary>Escape dismisses (skips) the picker only when it was opened as skippable.</summary>
        public override bool EscapeClosable => _skippable && !Comparing;

        public override bool HandlesGamepadCancel => true;

        /// <summary>The picker drives its own card focus, so the router never selects inside it.</summary>
        public override GameObject DefaultSelection => null;

        private void Awake()
        {
            confirmButton?.onClick.AddListener(OnConfirmClicked);
            cancelButton?.onClick.AddListener(OnCancelClicked);
            _cancelShown = cancelButton != null && cancelButton.gameObject.activeSelf;
            InputActionAsset actions = InputSystem.actions;
            _navigate = actions?.FindAction("UI/Navigate");
            _submit = actions?.FindAction("UI/Submit");
            _cancel = actions?.FindAction("UI/Cancel");
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_navigate == null || _submit == null || _cancel == null || _spawned.Count == 0)
                return;

            Vector2 stick = _navigate.ReadValue<Vector2>();
            var step = new Vector2Int(Step(stick.x, _lastStep.x), Step(stick.y, _lastStep.y));
            _lastStep = new Vector2Int(Dir(stick.x), Dir(stick.y));
            bool submit = _submit.WasPressedThisFrame();
            bool cancel = _cancel.WasPressedThisFrame();

            if (Comparing)
            {
                UpdateComparePage(step, submit, cancel);
                return;
            }

            if (_gamepad && MouseMoved())
            {
                _gamepad = false;
                FocusCard(null);
            }
            if (!_gamepad)
            {
                if (step == Vector2Int.zero && !submit && !cancel)
                    return;
                // The press that wakes the gamepad only shows where focus is.
                _gamepad = true;
                EventSystem.current?.SetSelectedGameObject(null);
                FocusCard(_spawned[Mathf.Clamp(_focusIndex, 0, _spawned.Count - 1)]);
                return;
            }

            if (cancel && cancelButton != null && cancelButton.isActiveAndEnabled)
            {
                OnCancelClicked();
                return;
            }

            // On the button row the EventSystem navigates and submits; up returns to the cards.
            if (EventSystem.current?.currentSelectedGameObject != null)
            {
                if (step.y > 0)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                    FocusCard(_spawned[_focusIndex]);
                }
                return;
            }

            // Rows: up and down move a row; down from the last row goes to the buttons.
            int columns = Columns();
            if (step.y > 0 && _focusIndex - columns >= 0)
                _focusIndex -= columns;
            else if (step.y < 0 && _focusIndex + columns < _spawned.Count)
                _focusIndex += columns;
            else if (step.y < 0 && _focusIndex / columns < (_spawned.Count - 1) / columns)
                _focusIndex = _spawned.Count - 1; // a short last row: land on its last card
            else if (step.y < 0)
            {
                Button target =
                    confirmButton != null && confirmButton.interactable
                        ? confirmButton
                        : cancelButton;
                if (target != null && target.isActiveAndEnabled)
                {
                    FocusCard(null);
                    EventSystem.current?.SetSelectedGameObject(target.gameObject);
                }
                return;
            }

            _focusIndex = Mathf.Clamp(_focusIndex + step.x, 0, _spawned.Count - 1);
            FocusCard(_spawned[_focusIndex]);
            ScrollIntoView(_spawned[_focusIndex].transform as RectTransform);
            if (!submit || _focused == null)
                return;
            _focused.TryPlay(); // picker mode: toggles the selection
            if (Comparing)
                return; // the pick is confirmed on its before-and-after page
            if (_maxCount == 1 && _selected.Count == 1)
                OnConfirmClicked();
        }

        /// <summary>
        /// Opens the picker. The player must select between <paramref name="minCount"/> and
        /// <paramref name="maxCount"/> cards to confirm. <paramref name="onConfirmed"/> receives
        /// the selection (empty on cancel). <paramref name="cancelLabel"/> renames the Cancel button for this pick.
        /// </summary>
        public void Open(
            string title,
            IReadOnlyList<CardData> choices,
            int minCount,
            int maxCount,
            string confirmLabel,
            Action<List<CardData>> onConfirmed,
            bool skippable = true,
            Func<CardData, (string label, bool enabled)> confirmFor = null,
            Func<CardData, CardData> previewFor = null,
            string cancelLabel = null,
            Func<CardData, CardData> goesWith = null
        )
        {
            CloseComparePage();
            _previewFor = previewFor;
            _goesWith = goesWith;
            _choices = choices;
            _title = title;
            // A single pick's Confirm can read and gate on the selected card (a shop's price).
            _confirmFor = confirmFor;
            // A pick that must be answered has no Cancel and ignores Escape and the pad's Cancel.
            _skippable = skippable;
            if (cancelButton != null)
            {
                cancelButton.gameObject.SetActive(skippable && _cancelShown);
                var label = cancelButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    _authoredCancelLabel ??= label.text;
                    label.text = cancelLabel ?? _authoredCancelLabel;
                }
            }
            _maxCount = Mathf.Max(1, maxCount);
            _confirmLabel = string.IsNullOrEmpty(confirmLabel) ? "Confirm" : confirmLabel;
            _onConfirmed = onConfirmed;
            _selected.Clear();

            if (titleText != null)
                titleText.text = title;

            ClearCards();
            SpawnCards(choices);
            // Never more than there are cards to pick: a pick with no Cancel must stay answerable.
            _minCount = Mathf.Clamp(minCount, 0, _spawned.Count);
            RefreshConfirmButton();
            _open = this;
            _focusIndex = 0;
            PushAsPopup();
            FitWindow(_spawned.Count);
        }

        private void FitWindow(int cells)
        {
            if (_window == null)
                return;
            _window.Fit(cells);
            foreach (var btn in _spawned)
                btn.SetBasePosition(btn.transform.localPosition);
        }

        /// <summary>
        /// Reward convenience: pick exactly one card, single-<see cref="CardData"/> callback
        /// (null when skipped). Selecting a different card replaces the current pick.
        /// </summary>
        public void OpenSingle(
            string title,
            IReadOnlyList<CardData> offers,
            string confirmLabel,
            Action<CardData> onPick,
            bool skippable = true,
            Func<CardData, (string label, bool enabled)> confirmFor = null,
            Func<CardData, CardData> previewFor = null,
            string cancelLabel = null,
            Func<CardData, CardData> goesWith = null
        ) =>
            Open(
                title,
                offers,
                minCount: 1,
                maxCount: 1,
                confirmLabel,
                selection => onPick?.Invoke(selection.Count > 0 ? selection[0] : null),
                skippable,
                confirmFor,
                previewFor,
                cancelLabel,
                goesWith
            );

        /// <summary>Hides the picker and returns all spawned buttons to the pool.</summary>
        public void Close()
        {
            MarkClosed();
            ClearCards();
            CloseComparePage();
            _onConfirmed = null;
            _selected.Clear();
            CloseAsPopup();
        }

        private void SpawnCards(IReadOnlyList<CardData> choices)
        {
            if (cardContainer == null || choices == null || BattlePoolManager.Instance == null)
                return;

            for (int i = 0; i < choices.Count; i++)
            {
                CardData captured = choices[i];
                CardButton btn = SpawnCard(captured, OnCardClicked);
                if (btn != null)
                    btn.SetFocusPreview(_previewFor != null ? () => _previewFor(captured) : null);
            }
        }

        private CardButton SpawnCard(CardData card, Action<CardData, CardButton> onClick)
        {
            CardButton btn =
                card != null ? BattlePoolManager.Instance?.RentCard(card.CardType, cardContainer) : null;
            if (btn == null)
                return null;

            btn.transform.SetAsLastSibling(); // cards sit in the grid in the order they were spawned
            // AP = MaxValue so cards never read as unaffordable in this picker context.
            btn.Initialize(
                card,
                int.MaxValue,
                effectiveCost: card.PrintedCost,
                onClick: () => onClick?.Invoke(card, btn)
            );
            btn.SetPickerMode(true); // plain click-to-select; no hand hover-lift / drag-to-play

            // Force layout so SetBasePosition receives the real grid slot, not (0,0).
            Canvas.ForceUpdateCanvases();
            btn.SetBasePosition(btn.transform.localPosition);

            _spawned.Add(btn);
            return btn;
        }

        #region Before and after
        private void OpenComparePage(CardData card)
        {
            CardData tied = _goesWith?.Invoke(card);
            CardData upgraded = tied == null ? _previewFor?.Invoke(card) : null;
            if (tied == null && upgraded == null)
                return; // nothing to compare: the pick stands as any other
            bool arrow = _compareArrow != null && upgraded != null;

            int focus = _focusIndex;
            _choicesScroll = Scroll != null ? Scroll.verticalNormalizedPosition : 1f;
            ClearCards();
            _focusIndex = focus;
            _upgraded = upgraded;
            _tied = tied;
            _selected.Add((card, null));

            SpawnCard(card, null);
            if (arrow)
            {
                _compareArrow.gameObject.SetActive(true);
                _compareArrow.SetAsLastSibling();
            }
            SpawnCard(tied != null ? tied : upgraded, null);

            if (titleText != null)
                titleText.text =
                    tied != null ? $"Lose {card.LocalizedName} and {tied.LocalizedName}?" : $"Upgrade {card.LocalizedName}?";
            if (cancelButton != null)
            {
                var label = cancelButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    _cancelLabel = label.text;
                    label.text = "Back";
                }
                cancelButton.gameObject.SetActive(true);
            }
            RefreshConfirmButton();
            FitWindow(arrow ? 3 : 2);
            if (Scroll != null)
                Scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>Back to the cards on offer, with none picked.</summary>
        private void BackToChoices()
        {
            CloseComparePage();
            ClearCards();
            SpawnCards(_choices);
            RefreshConfirmButton();
            FitWindow(_spawned.Count);
            if (Scroll != null)
                Scroll.verticalNormalizedPosition = _choicesScroll;
            EventSystem.current?.SetSelectedGameObject(null);
            if (_gamepad && _spawned.Count > 0)
                FocusCard(_spawned[Mathf.Clamp(_focusIndex, 0, _spawned.Count - 1)]);
        }

        // Puts back what the page changed on the panel. Its cards leave with ClearCards.
        private void CloseComparePage()
        {
            if (!Comparing)
                return;
            if (_upgraded != null)
                Destroy(_upgraded);
            _upgraded = null;
            _tied = null;
            if (_compareArrow != null)
                _compareArrow.gameObject.SetActive(false);
            if (titleText != null)
                titleText.text = _title;
            if (cancelButton != null)
            {
                var label = cancelButton.GetComponentInChildren<TMP_Text>(true);
                if (label != null && _cancelLabel != null)
                    label.text = _cancelLabel;
                cancelButton.gameObject.SetActive(_skippable && _cancelShown);
            }
        }

        // The page has only its two buttons to work: the EventSystem walks and presses them, Cancel goes back.
        private void UpdateComparePage(Vector2Int step, bool submit, bool cancel)
        {
            if (cancel)
            {
                BackToChoices();
                return;
            }
            if (_gamepad && MouseMoved())
                _gamepad = false;
            else if (step != Vector2Int.zero || submit)
                _gamepad = true;
            // Not while the press that opened the page is still down, or it would press Confirm as well.
            bool unselected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null;
            if (_gamepad && unselected && !_submit.IsPressed() && confirmButton != null)
                EventSystem.current.SetSelectedGameObject(confirmButton.gameObject);
        }

        #endregion

        private void OnCardClicked(CardData card, CardButton btn)
        {
            if (ComparesPick)
            {
                OpenComparePage(card);
                if (Comparing)
                    return;
            }

            if (_selected.Remove((card, btn)))
                btn.SetSelected(false);
            else
            {
                // Single-pick mode: a new selection replaces the old one.
                if (_maxCount == 1 && _selected.Count == 1)
                {
                    _selected[0].button.SetSelected(false);
                    _selected.Clear();
                }

                if (_selected.Count < _maxCount)
                {
                    _selected.Add((card, btn));
                    btn.SetSelected(true);
                }
                // else at max (multi-pick) — ignore until something is deselected.
            }

            RefreshConfirmButton();
        }

        private void OnConfirmClicked()
        {
            if (_selected.Count < _minCount || _selected.Count > _maxCount)
                return; // guard — button should be disabled anyway
            if (_confirmFor != null && _selected.Count == 1 && !_confirmFor(_selected[0].card).enabled)
                return; // a gamepad Submit confirms a single pick directly

            var confirmed = _selected.ConvertAll(pick => pick.card);
            var callback = _onConfirmed;
            Close();
            callback?.Invoke(confirmed);
        }

        private void OnCancelClicked()
        {
            if (Comparing)
            {
                BackToChoices();
                return;
            }
            var callback = _onConfirmed;
            Close();
            callback?.Invoke(new List<CardData>()); // empty = skip / no-op
        }

        /// <summary>
        /// Router dismissal (ESC) = Cancel: flush the buttons back to the pool and report an
        /// empty selection so the pending flow (e.g. BattleUI's card choice) always resolves.
        /// No-op after a normal Confirm/Cancel — the callback is already consumed by then.
        /// </summary>
        public override void OnPopped()
        {
            var callback = _onConfirmed;
            _onConfirmed = null;
            MarkClosed();
            ClearCards();
            CloseComparePage();
            callback?.Invoke(new List<CardData>());
        }

        private void MarkClosed()
        {
            if (_open != this)
                return;
            _open = null;
            _closedFrame = Time.frameCount;
        }

        /// <summary>Cards per row in the grid, read from where the layout placed them.</summary>
        private int Columns()
        {
            if (_spawned.Count == 0)
                return 1;
            float firstRowY = _spawned[0].transform.position.y;
            int columns = 0;
            foreach (var card in _spawned)
                if (Mathf.Abs(card.transform.position.y - firstRowY) < 1f)
                    columns++;
            return Mathf.Max(1, columns);
        }

        /// <summary>Scrolls the grid's ScrollRect so the focused card's row is fully visible.</summary>
        private void ScrollIntoView(RectTransform target)
        {
            var scroll = Scroll;
            if (
                target == null
                || scroll == null
                || scroll.content == null
                || scroll.viewport == null
            )
                return;
            var content = scroll.content;
            var viewport = scroll.viewport;
            float hidden = content.rect.height - viewport.rect.height;
            if (hidden <= 0f)
                return;
            // The target's top and bottom in content space, measured down from the content's top.
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float top = content.InverseTransformPoint(corners[1]).y;
            float bottom = content.InverseTransformPoint(corners[0]).y;
            float contentTop = content.rect.yMax;
            float fromTopTop = contentTop - top;
            float fromTopBottom = contentTop - bottom;
            float scrolled = (1f - scroll.verticalNormalizedPosition) * hidden;
            if (fromTopTop < scrolled)
                scrolled = fromTopTop;
            else if (fromTopBottom > scrolled + viewport.rect.height)
                scrolled = fromTopBottom - viewport.rect.height;
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(scrolled / hidden);
        }

        private void FocusCard(CardButton card)
        {
            if (card == _focused)
                return;
            if (_focused != null && _focused.isActiveAndEnabled)
                _focused.Unfocus();
            _focused = card;
            if (card != null)
                card.Focus();
        }

        /// <summary>
        /// -1 or +1 on the frame the stick or d-pad crosses the threshold, else 0.
        /// ponytail: one step per press, no hold-to-repeat, same as the battle hand.
        /// </summary>
        private int Step(float axis, int last) => Dir(axis) != last ? Dir(axis) : 0;

        private int Dir(float axis) =>
            axis > _stepThreshold ? 1
            : axis < -_stepThreshold ? -1
            : 0;

        private bool MouseMoved() =>
            Mouse.current != null
            && Mouse.current.delta.ReadValue().sqrMagnitude
                > _mouseTakeoverPixels * _mouseTakeoverPixels;

        private void RefreshConfirmButton()
        {
            if (confirmButton != null)
                confirmButton.interactable =
                    _selected.Count >= _minCount && _selected.Count <= _maxCount;

            if (confirmButtonText == null)
                return;

            if (_confirmFor != null && _selected.Count == 1)
            {
                var (label, enabled) = _confirmFor(_selected[0].card);
                if (confirmButton != null)
                    confirmButton.interactable &= enabled;
                confirmButtonText.text = label;
            }
            else if (_maxCount == 1)
                confirmButtonText.text =
                    _tied != null ? "Lose both"
                    : _upgraded != null ? "Upgrade"
                    : _confirmLabel; // reward: "Take Card"
            else if (_minCount == _maxCount)
                confirmButtonText.text = $"{_confirmLabel} ({_selected.Count}/{_maxCount})";
            else
                confirmButtonText.text = $"{_confirmLabel} ({_selected.Count})";
        }

        private ScrollRect Scroll =>
            cardContainer != null ? cardContainer.GetComponentInParent<ScrollRect>() : null;

        private void ClearCards()
        {
            FocusCard(null);
            foreach (var btn in _spawned)
                if (btn != null)
                    BattlePoolManager.Instance?.ReturnCard(btn);
            _spawned.Clear();
            _selected.Clear();
        }
    }
}
