using System.Collections.Generic;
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
    /// Up from the hand enters the board: the stick moves a gold focus ring between everything
    /// with a tooltip or a button (intents, status and Policy chips, allies, the Opinion meter,
    /// the pile counters, LOG, End Turn). The focused element gets the pointer-enter a mouse
    /// would send, so every hover read-out works unchanged; Submit presses a focused button;
    /// Cancel, or down past the bottom, goes back to the hand.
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
        private bool _suspended; // board focus kept but unhovered while a popup is up
        private RectTransform _boardFocus;
        private RectTransform _ring;

        private void OnEnable()
        {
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

            // The burger menu opens from Select at any time, unless a popup already has the pad.
            if (!popup && _openMenu != null && _openMenu.WasPressedThisFrame())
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
            if (Battle == null || !Battle.IsPlayerTurn || CardPickerPanel.IsOpen || popup)
            {
                FocusCard(null);
                if (popup && _board)
                    SetSuspended(true); // a popup the board opened (a pile) gives focus back when it closes
                else
                    LeaveBoard();
                return;
            }
            if (_suspended)
            {
                SetSuspended(false); // swallow this frame: its press may be the one that closed the popup
                return;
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
                FocusBoard(null);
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

        private void LateUpdate()
        {
            if (_board && _boardFocus != null && _ring != null)
                FollowRing(_boardFocus);
        }

        #region Board

        private void EnterBoard()
        {
            Vector2 from =
                _focused != null ? ScreenCenter((RectTransform)_focused.transform)
                : new Vector2(Screen.width * 0.5f, 0f);
            FocusCard(null);
            var next = Nearest(from, Vector2.up, null);
            if (next == null)
                return;
            _board = true;
            FocusBoard(next);
        }

        private void LeaveBoard()
        {
            if (_suspended)
                _boardFocus = null; // already unhovered
            _suspended = false;
            FocusBoard(null);
            _board = false;
        }

        private void SetSuspended(bool on)
        {
            if (_suspended == on || _boardFocus == null)
                return;
            _suspended = on;
            if (on)
                SendHover(_boardFocus, null);
            else
            {
                SendHover(null, _boardFocus);
                BattleTooltipUI.Instance?.PinBeside(_boardFocus);
            }
            Ring()?.gameObject.SetActive(!on);
        }

        private void UpdateBoard(Vector2Int dir, bool submit, bool cancel)
        {
            if (cancel || _boardFocus == null || !_boardFocus.gameObject.activeInHierarchy)
            {
                LeaveBoard();
                return;
            }
            if (dir != Vector2Int.zero)
            {
                var next = Nearest(ScreenCenter(_boardFocus), new Vector2(dir.x, dir.y), _boardFocus);
                if (next != null)
                    FocusBoard(next);
                else if (dir.y < 0)
                    LeaveBoard(); // down past the bottom of the board returns to the hand
            }
            if (submit && _boardFocus != null)
            {
                var button = _boardFocus.GetComponent<Button>();
                if (button != null && button.IsInteractable())
                    button.onClick.Invoke();
            }
        }

        /// <summary>Moves focus, sending the pointer exit and enter a mouse would.</summary>
        private void FocusBoard(RectTransform target)
        {
            if (target == _boardFocus)
                return;
            SendHover(_boardFocus, target);
            _boardFocus = target;
            if (target != null)
                BattleTooltipUI.Instance?.PinBeside(target);
            var ring = Ring();
            if (ring != null)
                ring.gameObject.SetActive(target != null);
        }

        /// <summary>
        /// Everything on the board with a read-out or a button: intents, status and Policy chips,
        /// ally chips, the Opinion meter, and the HUD's buttons (not cards, not enemy portraits).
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
            foreach (var c in root.GetComponentsInChildren<EnemyIntentDisplay>())
                if (c.CurrentMove != null)
                    Add(c);
            foreach (var c in root.GetComponentsInChildren<StatusEffectIconUI>())
                Add(c);
            foreach (var c in root.GetComponentsInChildren<EventTrigger>())
                Add(c);
            foreach (var c in root.GetComponentsInChildren<OpinionMeterUI>())
                Add(c);
            foreach (var b in root.GetComponentsInChildren<Button>())
                if (
                    b.IsInteractable()
                    && b.GetComponentInParent<CardButton>() == null
                    && b.GetComponentInParent<EnemySlotUI>() == null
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

        private Vector2 ScreenCenter(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>()?.rootCanvas;
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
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
                _targetIndex = IsTargetable(slots, Battle.FocusedEnemyIndex)
                    ? Battle.FocusedEnemyIndex
                    : NextTargetable(slots, -1, 1);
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

            if (submit)
            {
                _focused = null;
                _targetIndex = -1;
                slot.PlayArmedCard();
            }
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
