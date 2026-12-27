using System.Collections.Generic;
using Crookedile.UI.Hints;
using Crookedile.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Gamepad (and arrow-key) play for the battle, through the same card and slot methods the
    /// mouse uses. Left/right walks a highlight along the hand; Submit plays the focused card. A
    /// card that needs a target arms instead: left/right then cycles living enemies, Submit plays,
    /// Cancel backs out. Battle/EndTurn ends the turn; Battle/Menu opens the <see cref="BattleMenu"/>. Moving the mouse
    /// hands control back to it.
    ///
    /// Up from the hand enters the board, on the enemy above the card. The stick then moves between the figures and
    /// everything else with a tooltip or a button (intents, allies, the Opinion meter, the pile counters, End Turn).
    /// A focused figure (<see cref="IReadableFigure"/>: the player, an enemy, the rival) is outlined and lists all its
    /// statuses at once, so the chips under it are no stops of their own; aiming a card at an enemy lists its statuses
    /// too. Anything else gets a gold ring and the pointer-enter a mouse would send, so every hover read-out works
    /// unchanged; Submit presses a focused button; Cancel, or down towards the cards, goes back to the hand.
    ///
    /// A popup, the card picker or a lesson waiting on Continue has the pad to itself, down to the press that ends it.
    /// Reads the project-wide actions, so it needs no wiring: drop it under the battle canvas.
    /// </summary>
    [Debuggable("Input")]
    public class BattleGamepadInput : BattlePanel
    {
        [Tooltip("Stick or d-pad deflection (0-1) that counts as one step left or right.")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float _stepThreshold = 0.5f;

        [Tooltip("Mouse movement in pixels per frame that hands control back to the mouse.")]
        [SerializeField]
        private float _mouseTakeoverPixels = 2f;

        [Tooltip("Colour of the board focus ring.")]
        [SerializeField]
        private Color _ringColor = new Color(0.95f, 0.75f, 0.30f, 1f);

        [Tooltip("Units the focus ring stands off the focused element, and its line width.")]
        [SerializeField]
        private Vector2 _ringPaddingAndWidth = new Vector2(6f, 3f);

        private InputAction _navigate;
        private InputAction _submit;
        private InputAction _cancel;
        private InputAction _endTurn;
        private InputAction _openMenu; // optional: Battle/Menu opens the burger menu
        private BattleMenu _menu;

        private HandPanel _hand;
        private EnemyRowPanel _enemies;

        private bool _active; // true from the first gamepad press until the mouse moves
        private Vector2Int _lastDir;
        private int _cardIndex;
        private CardButton _focused;
        private int _targetIndex = -1;

        private bool _board; // walking the board instead of the hand

        /// <summary>The gamepad is walking the board, where Cancel goes back to the hand.</summary>
        public static bool OnBoard { get; private set; }

        private bool _suspended; // board focus kept but unhovered while a popup is up
        private bool _held; // something over the battle had the pad last frame
        private RectTransform _boardFocus;
        private IReadableFigure _figure; // the figure being read: the board focus or the armed card's target
        private RectTransform _ring;

        private void OnEnable()
        {
            RefreshOnBattleChanges();
            InputActionAsset actions = InputSystem.actions;
            _navigate = actions?.FindAction("UI/Navigate");
            _submit = actions?.FindAction("UI/Submit");
            _cancel = actions?.FindAction("UI/Cancel");
            _endTurn = actions?.FindAction("Battle/EndTurn");
            _openMenu = actions?.FindAction("Battle/Menu");
            if (_navigate == null || _submit == null || _cancel == null || _endTurn == null)
                GameLogger.LogWarning<BattleGamepadInput>(
                    "Project-wide input actions are missing UI/Navigate, UI/Submit, UI/Cancel or "
                        + "Battle/EndTurn; gamepad battle input is off."
                );
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Release();
        }

        private void Update()
        {
            if (_navigate == null || _submit == null || _cancel == null || _endTurn == null)
                return;

            Vector2Int dir = ReadDir();
            int step = dir.x;
            bool submit = _submit.WasPressedThisFrame();
            bool cancel = _cancel.WasPressedThisFrame();
            bool endTurn = _endTurn.WasPressedThisFrame();

            if (_active && MouseMoved())
                Release();

            // Off-turn and while a picker is up, the result panel or the picker owns the pad.
            bool popup = PopupOpen();
            bool overlay = popup || TutorialPanel.HoldsPad;
            bool held = overlay || CardPickerPanel.IsOpen;
            bool released = _held && !held;
            _held = held;

            // The burger menu opens from Select at any time, unless a popup already has the pad.
            if (!popup && !released && _openMenu != null && _openMenu.WasPressedThisFrame())
            {
                if (_menu == null)
                    _menu = FindFirstObjectByType<BattleMenu>(FindObjectsInactive.Include);
                if (_menu != null)
                {
                    CardButton.DisarmCurrent();
                    FocusCard(null);
                    _menu.Open();
                    return;
                }
            }
            if (Battle == null || !Battle.IsPlayerTurn || held)
            {
                FocusCard(null);
                if (overlay && _board)
                    SetSuspended(true); // a popup the board opened (a pile) gives focus back when it closes
                else
                    LeaveBoard();
                return;
            }
            if (released)
            {
                SetSuspended(false);
                return; // this frame's press may be the one that closed the popup; it mustn't also play a card
            }

            if (!_active)
            {
                if (dir == Vector2Int.zero && !submit && !cancel && !endTurn)
                    return;
                // A mouse click leaves its button selected; Submit must not also press it.
                EventSystem.current?.SetSelectedGameObject(null);
                _active = true;
            }

            if (_hand == null)
                _hand = FindFirstObjectByType<HandPanel>();
            if (_enemies == null)
                _enemies = FindFirstObjectByType<EnemyRowPanel>();
            if (_hand == null)
                return;

            if (endTurn)
            {
                CardButton.DisarmCurrent();
                FocusCard(null);
                LeaveBoard();
                Battle.RequestEndTurn();
                return;
            }

            if (CardButton.ArmedCard != null && CardButton.ArmedCard == _focused)
                UpdateTargeting(step, submit, cancel);
            else if (_board)
                UpdateBoard(dir, submit, cancel);
            else if (dir.y > 0)
                EnterBoard();
            else
                UpdateHand(step, submit);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (_board && _boardFocus != null && _figure == null && _ring != null)
                FollowRing(_boardFocus);
        }

        // A card still resolving when focus moved on can change the statuses being read.
        protected override void Refresh()
        {
            if (_figure != null)
                ShowStatuses(_figure);
        }

        #region Board

        private void EnterBoard()
        {
            Vector2 from =
                _focused != null ? ScreenCenter((RectTransform)_focused.transform)
                : new Vector2(Screen.width * 0.5f, 0f);
            FocusCard(null);
            var next = EnemyNearest(from.x) ?? Nearest(from, Vector2.up, null);
            if (next == null)
                return;
            _board = OnBoard = true;
            FocusBoard(next);
        }

        private void LeaveBoard()
        {
            if (_suspended)
                _boardFocus = null; // already unhovered
            _suspended = false;
            FocusBoard(null);
            StopReading();
            _board = OnBoard = false;
        }

        private void SetSuspended(bool on)
        {
            if (_suspended == on || _boardFocus == null)
                return;
            _suspended = on;
            if (on)
                Hover(_boardFocus, null);
            else
                Hover(null, _boardFocus);
        }

        private void UpdateBoard(Vector2Int dir, bool submit, bool cancel)
        {
            if (
                cancel
                || _boardFocus == null
                || !_boardFocus.gameObject.activeInHierarchy
                || (_figure != null && !_figure.CanRead)
            )
            {
                LeaveBoard();
                return;
            }
            if (dir != Vector2Int.zero)
            {
                var next = Next(_boardFocus, dir);
                if (next != null)
                    FocusBoard(next);
                else if (dir.y < 0)
                    LeaveBoard();
            }
            if (submit && _boardFocus != null)
            {
                var button = _boardFocus.GetComponent<Button>();
                if (button != null && button.IsInteractable())
                    button.onClick.Invoke();
            }
        }

        private void FocusBoard(RectTransform target)
        {
            if (target == _boardFocus)
                return;
            Hover(_boardFocus, target);
            _boardFocus = target;
        }

        /// <summary>
        /// Moves the highlight and its read-out: a figure's outline and statuses, or the ring and whatever the pointer
        /// exit and enter a mouse would send bring up.
        /// </summary>
        private void Hover(RectTransform from, RectTransform to)
        {
            if (_figure != null)
                BattleTooltipUI.Instance?.Hide();
            SendHover(from, to);
            Read(FigureAt(to));
            if (_figure == null && to != null)
                BattleTooltipUI.Instance?.PinBeside(to);
            var ring = Ring();
            if (ring != null)
                ring.gameObject.SetActive(to != null && _figure == null);
        }

        private void Read(IReadableFigure figure)
        {
            _figure = figure;
            FigureReading.Read(figure);
            if (figure != null)
                ShowStatuses(figure);
        }

        private void ShowStatuses(IReadableFigure figure)
        {
            var tooltip = BattleTooltipUI.Instance;
            if (tooltip == null || !figure.CanRead)
                return;
            var entries = figure.ReadOut();
            // On the board the answer to "what's on them?" can be nothing; a card's aim only shows what there is.
            if (entries.Count == 0 && _board)
                entries.Add((figure.ReadName, "No status effects."));
            tooltip.ShowBeside(figure.ReadAnchor, entries);
        }

        private IReadableFigure FigureAt(RectTransform target)
        {
            if (target != null)
                foreach (var figure in Figures())
                    if (figure.ReadAnchor == target)
                        return figure;
            return null;
        }

        private IReadableFigure[] Figures() =>
            BoardCanvas()?.GetComponentsInChildren<IReadableFigure>() ?? System.Array.Empty<IReadableFigure>();

        /// <summary>The standing enemy whose seat is closest to <paramref name="x"/> across the screen; null with none.</summary>
        private RectTransform EnemyNearest(float x)
        {
            RectTransform best = null;
            if (_enemies == null || _enemies.Slots == null)
                return null;
            foreach (var slot in _enemies.Slots)
                if (
                    slot != null
                    && slot.CanRead
                    && (best == null || Mathf.Abs(ScreenCenter(slot.ReadAnchor).x - x) < Mathf.Abs(ScreenCenter(best).x - x))
                )
                    best = slot.ReadAnchor;
            return best;
        }

        /// <summary>One step across the board; null stays put, or returns to the hand when going down.</summary>
        private RectTransform Next(RectTransform from, Vector2Int dir)
        {
            Vector2 at = ScreenCenter(from);
            var next = Nearest(at, new Vector2(dir.x, dir.y), from);
            return next != null && dir.y < 0 && HandIsBetween(at, ScreenCenter(next)) ? null : next;
        }

        // Whether a step down from one point to another would pass over the cards to a pile or button beneath them.
        private bool HandIsBetween(Vector2 from, Vector2 to)
        {
            var cards = _hand != null ? _hand.Cards : null;
            if (cards == null || cards.Count == 0)
                return false;
            var first = (RectTransform)cards[0].transform;
            var last = (RectTransform)cards[cards.Count - 1].transform;
            Vector2 left = ScreenCenter(first);
            Vector2 right = ScreenCenter(last);
            float half = Mathf.Abs(ScreenPoint(first, first.rect.max).x - left.x);
            float y = (left.y + right.y) * 0.5f;
            return from.y > y && to.y < y && from.x >= left.x - half && from.x <= right.x + half;
        }

        /// <summary>
        /// Everything on the board with a read-out or a button: the figures, intents, ally chips, the Opinion meter and
        /// the HUD's buttons. Left out, as they would be stops that say nothing new: cards, the chips a figure's
        /// read-out lists, and the buttons on the figures and the meter, which do nothing.
        /// </summary>
        private List<RectTransform> Focusables()
        {
            var list = new List<RectTransform>();
            var root = BoardCanvas();
            if (root == null)
                return list;
            void Add(Component c)
            {
                if (c != null && c.gameObject.activeInHierarchy && c.transform is RectTransform rt && !list.Contains(rt))
                    list.Add(rt);
            }
            foreach (var figure in Figures())
                if (figure.CanRead)
                    Add(figure.ReadAnchor);
            foreach (var c in root.GetComponentsInChildren<EnemyIntentDisplay>())
                if (c.CurrentMove != null)
                    Add(c);
            foreach (var c in root.GetComponentsInChildren<EventTrigger>())
                if (c.GetComponentInParent<StatusEffectPanelUI>() == null)
                    Add(c);
            foreach (var c in root.GetComponentsInChildren<OpinionMeterUI>())
                Add(c);
            foreach (var b in root.GetComponentsInChildren<Button>())
                if (
                    b.IsInteractable()
                    && b.GetComponentInParent<CardButton>() == null
                    && b.GetComponentInParent<IReadableFigure>() == null
                    && b.GetComponentInParent<OpinionMeterUI>() == null
                    && b.GetComponentInParent<UIView>() == null
                )
                    Add(b);
            return list;
        }

        /// <summary>
        /// The closest focusable within 45 degrees of <paramref name="dir"/> from <paramref name="from"/>,
        /// favouring ones straight ahead over ones off to the side; null when nothing lies that way.
        /// ponytail: a scan of every focusable per step; a cached grid if the board grows large.
        /// </summary>
        private RectTransform Nearest(Vector2 from, Vector2 dir, RectTransform current)
        {
            RectTransform best = null;
            float bestScore = float.MaxValue;
            foreach (var rt in Focusables())
            {
                if (rt == current)
                    continue;
                Vector2 delta = ScreenCenter(rt) - from;
                float along = Vector2.Dot(delta, dir);
                float side = Mathf.Abs(dir.x != 0 ? delta.y : delta.x);
                if (along <= 1f || side > along)
                    continue; // only within 45 degrees of the pressed direction
                float score = along + side * 2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = rt;
                }
            }
            return best;
        }

        private Vector2 ScreenCenter(RectTransform rt) => ScreenPoint(rt, rt.rect.center);

        private Vector2 ScreenPoint(RectTransform rt, Vector2 local)
        {
            var canvas = rt.GetComponentInParent<Canvas>()?.rootCanvas;
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(local));
        }

        /// <summary>
        /// The pointer exits and enters a mouse moving from <paramref name="from"/> to
        /// <paramref name="to"/> would send: exit up the old chain and enter up the new one, each
        /// stopping at the ancestor they share, as the EventSystem does.
        /// </summary>
        private static void SendHover(RectTransform from, RectTransform to)
        {
            var data = new PointerEventData(EventSystem.current);
            var common = from != null && to != null ? CommonAncestor(from, to) : null;
            for (var t = from != null ? from.transform : null; t != null && t != common; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerExitHandler);
            for (var t = to != null ? to.transform : null; t != null && t != common; t = t.parent)
                ExecuteEvents.Execute(t.gameObject, data, ExecuteEvents.pointerEnterHandler);
        }

        private static Transform CommonAncestor(Transform a, Transform b)
        {
            for (var t = a; t != null; t = t.parent)
                if (b.IsChildOf(t))
                    return t;
            return null;
        }

        /// <summary>
        /// The gold ring drawn round the focused board element: four thin edges, no raycasts.
        /// ponytail: built in code; becomes a prefab with the 9-slice kit.
        /// </summary>
        private RectTransform Ring()
        {
            if (_ring != null)
                return _ring;
            var root = BoardCanvas()?.transform;
            if (root == null)
                return null;
            _ring = (RectTransform)new GameObject("Pad Focus Ring", typeof(RectTransform)).transform;
            _ring.SetParent(root, false);
            _ring.anchorMin = _ring.anchorMax = _ring.pivot = new Vector2(0.5f, 0.5f);
            float w = _ringPaddingAndWidth.y;
            void Edge(Vector2 min, Vector2 max, Vector2 size)
            {
                var e = (RectTransform)new GameObject("Edge", typeof(RectTransform)).transform;
                e.SetParent(_ring, false);
                e.anchorMin = min;
                e.anchorMax = max;
                e.sizeDelta = size;
                e.anchoredPosition = Vector2.zero;
                var img = e.gameObject.AddComponent<Image>();
                img.color = _ringColor;
                img.raycastTarget = false;
            }
            Edge(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, w));
            Edge(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, w));
            Edge(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(w, 0f));
            Edge(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(w, 0f));
            _ring.gameObject.SetActive(false);
            return _ring;
        }

        private void FollowRing(RectTransform target)
        {
            var parent = (RectTransform)_ring.parent;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            float pad = _ringPaddingAndWidth.x;
            _ring.SetAsLastSibling();
            _ring.localPosition = (min + max) * 0.5f;
            _ring.sizeDelta = (max - min) + new Vector2(pad, pad) * 2f;
        }

        // This panel sits on the Battle Manager, outside any canvas; the board is the hand's canvas.
        private Canvas BoardCanvas()
        {
            if (_hand == null)
                _hand = FindFirstObjectByType<HandPanel>();
            return _hand != null ? _hand.GetComponentInParent<Canvas>()?.rootCanvas : null;
        }

        private UIRouter _router;

        private bool PopupOpen()
        {
            if (_router == null)
                _router = FindFirstObjectByType<UIRouter>();
            return _router != null && _router.HasOpenPopup;
        }

        #endregion

        private void UpdateHand(int step, bool submit)
        {
            _targetIndex = -1;
            if (_figure != null)
            {
                // The aim was called off: the card is still raised, and its keywords gave way to the target's statuses.
                StopReading();
                if (_focused != null)
                    _focused.ShowKeywordTooltips();
            }
            var cards = _hand.Cards;
            if (cards.Count == 0)
            {
                FocusCard(null);
                return;
            }

            _cardIndex = Mathf.Clamp(_cardIndex + step, 0, cards.Count - 1);
            CardButton card = cards[_cardIndex];
            // ponytail: a card still mid-deal is inactive and can't be focused; waits for the deal.
            FocusCard(card != null && card.gameObject.activeSelf ? card : null);

            if (submit && _focused != null && _focused.TryPlay() && CardButton.ArmedCard != _focused)
                _focused = null; // played at once; the card is leaving the hand
        }

        private void UpdateTargeting(int step, bool submit, bool cancel)
        {
            if (cancel)
            {
                CardButton.DisarmCurrent();
                _targetIndex = -1;
                return;
            }

            var slots = _enemies != null ? _enemies.Slots : null;
            if (slots == null)
                return;

            if (!IsTargetable(slots, _targetIndex))
                _targetIndex = FirstTarget(slots);
            if (step != 0)
                _targetIndex = NextTargetable(slots, _targetIndex, step);
            if (_targetIndex < 0)
                return;

            EnemySlotUI slot = slots[_targetIndex];
            if (EnemySlotUI.TargetedSlot != slot)
            {
                EnemySlotUI.ClearTargetedSlot();
                slot.SetTargeted(true);
            }
            if (!ReferenceEquals(_figure, slot))
                Read(slot);

            if (submit)
            {
                StopReading();
                _focused = null;
                _targetIndex = -1;
                slot.PlayArmedCard();
            }
        }

        /// <summary>Where an aim starts: the enemy a lesson wants the card played on, else the focused one, else any.</summary>
        private int FirstTarget(IReadOnlyList<EnemySlotUI> slots)
        {
            if (Battle.InputGate != null)
                for (int i = 0; i < slots.Count; i++)
                    if (IsTargetable(slots, i) && Battle.InputGate.AllowsPlay(_focused.CardData, i))
                        return i;
            return IsTargetable(slots, Battle.FocusedEnemyIndex)
                ? Battle.FocusedEnemyIndex
                : NextTargetable(slots, -1, 1);
        }

        private void StopReading()
        {
            if (_figure == null)
                return;
            Read(null);
            BattleTooltipUI.Instance?.Hide();
        }

        private static bool IsTargetable(
            IReadOnlyList<EnemySlotUI> slots,
            int index
        ) => index >= 0 && index < slots.Count && slots[index] != null && slots[index].IsTargetable;

        /// <summary>The next targetable slot from <paramref name="from"/> in <paramref name="dir"/>, wrapping; -1 if none.</summary>
        private static int NextTargetable(
            IReadOnlyList<EnemySlotUI> slots,
            int from,
            int dir
        )
        {
            for (int n = 1; n <= slots.Count; n++)
            {
                int i = ((from + dir * n) % slots.Count + slots.Count) % slots.Count;
                if (IsTargetable(slots, i))
                    return i;
            }
            return -1;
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

        /// <summary>Drops focus and any gamepad targeting so the mouse starts clean.</summary>
        private void Release()
        {
            if (CardButton.ArmedCard != null && CardButton.ArmedCard == _focused)
                CardButton.DisarmCurrent();
            FocusCard(null);
            LeaveBoard();
            _targetIndex = -1;
            _active = false;
        }

        /// <summary>
        /// One step (x or y, the stronger axis) on the frame the stick or d-pad crosses the
        /// threshold, else zero.
        /// ponytail: one step per press, no hold-to-repeat; add a repeat delay if long hands feel slow.
        /// </summary>
        private Vector2Int ReadDir()
        {
            Vector2 v = _navigate.ReadValue<Vector2>();
            int x =
                v.x > _stepThreshold ? 1
                : v.x < -_stepThreshold ? -1
                : 0;
            int y =
                v.y > _stepThreshold ? 1
                : v.y < -_stepThreshold ? -1
                : 0;
            if (x != 0 && y != 0)
            {
                if (Mathf.Abs(v.x) >= Mathf.Abs(v.y))
                    y = 0;
                else
                    x = 0;
            }
            var dir = new Vector2Int(x, y);
            var step = dir != _lastDir ? dir : Vector2Int.zero;
            _lastDir = dir;
            return step;
        }

        private bool MouseMoved() =>
            Mouse.current != null
            && Mouse.current.delta.ReadValue().sqrMagnitude
                > _mouseTakeoverPixels * _mouseTakeoverPixels;
    }
}
