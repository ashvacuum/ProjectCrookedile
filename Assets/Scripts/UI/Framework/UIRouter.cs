using DG.Tweening;
using System.Collections.Generic;
using Crookedile.Utilities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Crookedile.UI
{
    /// <summary>
    /// Owns the canvas's popup stack and the one shared dimmer it keeps directly beneath the
    /// top popup — so modality is a mechanism rather than something every panel re-implements.
    ///
    /// <para>There is deliberately no screen stack. Nothing in this game navigates "back": every
    /// return to the campaign map is a re-entry that rebuilds (hours spent, locations consumed,
    /// day advanced), so a stack would only promise restored state it then throws away. Exclusive
    /// views are plain <c>SetActive</c>. Popups genuinely nest — the reward picker opens over the
    /// still-open battle result — which is the whole reason this stack exists.</para>
    ///
    /// <para>The router also owns gamepad focus across the stack: it remembers what was selected
    /// when a popup opens and gives it back when that popup closes, and while a popup is open a
    /// selection that wanders outside it (onto the board beneath the dimmer) is pulled back in.</para>
    /// </summary>
    [Debuggable("UIRouter", LogLevel.Info)]
    public class UIRouter : MonoBehaviour
    {
        [Tooltip(
            "Full-screen blocker + dim behind the top popup. A disabled Image on its own "
                + "GameObject under the popup layer; the router toggles and re-orders it."
        )]
        [SerializeField]
        private GameObject _dimmer;

        [Tooltip("How the dimmer fades in under the first popup and out after the last. Keep Rise and Sink at 0.")]
        [SerializeField]
        private UITransition _dimmerFade = new UITransition { Seconds = 0.2f, Rise = 0f, Sink = 0f };

        private Color? _dimColor;

        [Tooltip("Escape, or a gamepad's Cancel, pops the top popup.")]
        [SerializeField]
        private bool _escapePopsPopup = true;

        private readonly List<UIView> _popups = new List<UIView>();

        /// <summary>The top popup, or null when no popup is open.</summary>
        public UIView TopPopup => _popups.Count > 0 ? _popups[_popups.Count - 1] : null;

        /// <summary>True while at least one popup is open (input beneath is blocked).</summary>
        public bool HasOpenPopup => _popups.Count > 0;

        /// <summary>Shows a popup above everything, moving the shared dimmer beneath it.</summary>
        public void PushPopup(UIView popup)
        {
            if (popup == null || popup.IsOnStack)
            {
                GameLogger.LogWarning<UIRouter>(
                    $"PushPopup rejected: {(popup == null ? "null" : popup.name + " already open")}"
                );
                return;
            }

            _popups.Add(popup);
            _returnFocus.Add(
                EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null
            );
            _pushedFrame = Time.frameCount;
            popup.MarkOnStack(true);
            popup.transform.SetAsLastSibling();
            popup.Show();
            popup.OnPushed();
            UpdateDimmer();
            GameLogger.LogInfo<UIRouter>($"PushPopup: {popup.name} (depth {_popups.Count})");
        }

        /// <summary>Closes the top popup.</summary>
        public void PopPopup()
        {
            if (_popups.Count > 0)
                ClosePopup(_popups[_popups.Count - 1]);
        }

        /// <summary>Closes a popup wherever it sits in the stack (e.g. dismissed by its own button).</summary>
        public void ClosePopup(UIView popup)
        {
            int index = popup != null ? _popups.IndexOf(popup) : -1;
            if (index < 0)
                return;
            bool wasTop = index == _popups.Count - 1;
            var giveBack = _returnFocus[index];
            _popups.RemoveAt(index);
            _returnFocus.RemoveAt(index);

            popup.MarkOnStack(false);
            popup.Hide();
            // Last: the popup may open again from here, as the card picker does for the next choice.
            popup.OnPopped();
            UpdateDimmer();
            if (wasTop)
            {
                // Next frame, so the press that closed the popup can't also press what gets focus.
                _pendingFocus = giveBack;
                _pendingFocusFrame = Time.frameCount;
                _hasPendingFocus = true;
            }
            GameLogger.LogInfo<UIRouter>($"ClosePopup: {popup.name} (depth {_popups.Count})");
        }

        /// <summary>
        /// Keeps the shared dimmer active and ordered directly beneath the top popup — it
        /// swallows clicks for everything below and dims the scene.
        /// </summary>
        private void UpdateDimmer()
        {
            if (_dimmer == null)
                return;

            if (_popups.Count == 0)
            {
                _dimmerFade.Hide(_dimmer);
                return;
            }

            _dimmerFade.Show(_dimmer);
            // A popup that shares the moment with the scene keeps the dimmer clear: it still blocks clicks beneath.
            if (_dimmer.TryGetComponent(out UnityEngine.UI.Graphic shade))
            {
                if (_dimColor == null)
                    _dimColor = shade.color;
                var want = TopPopup.DimsBelow ? _dimColor.Value : new Color(_dimColor.Value.r, _dimColor.Value.g, _dimColor.Value.b, 0f);
                shade.DOKill();
                shade.DOColor(want, _dimmerFade.Seconds).SetUpdate(true).SetLink(_dimmer);
            }
            // SetSiblingIndex is the dimmer's index after the move: coming from below the
            // popup it lands one short of the popup's index, which is directly beneath it.
            int top = _popups[_popups.Count - 1].transform.GetSiblingIndex();
            int dim = _dimmer.transform.GetSiblingIndex();
            _dimmer.transform.SetSiblingIndex(Mathf.Max(0, dim < top ? top - 1 : top));
        }

        // The press that opened a popup must not also close it.
        private int _pushedFrame = -1;

        // What was selected when each popup opened, index for index with _popups.
        private readonly List<GameObject> _returnFocus = new List<GameObject>();

        private GameObject _pendingFocus;
        private int _pendingFocusFrame;
        private bool _hasPendingFocus;

        // The latest selection inside the top popup, to return to if focus wanders out.
        private GameObject _lastInside;

        private void Update()
        {
            KeepFocus();
            if (
                !_escapePopsPopup
                || !HasOpenPopup
                || !TopPopup.EscapeClosable
                || Time.frameCount == _pushedFrame
            )
                return;
            bool escape =
                Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool padCancel =
                !TopPopup.HandlesGamepadCancel && UIInputActions.WasGamepadCancelPressedThisFrame();
            if (escape || padCancel)
                PopPopup();
        }

        private void KeepFocus()
        {
            var events = EventSystem.current;
            if (events == null)
                return;

            if (_hasPendingFocus && Time.frameCount > _pendingFocusFrame)
            {
                _hasPendingFocus = false;
                var target =
                    !HasOpenPopup ? (Usable(_pendingFocus) ? _pendingFocus : null)
                    : Usable(_pendingFocus) && Inside(_pendingFocus) ? _pendingFocus
                    : TopPopup.DefaultSelection;
                if (target != null)
                    events.SetSelectedGameObject(target);
                _pendingFocus = null;
            }

            if (!HasOpenPopup)
                return;
            var selected = events.currentSelectedGameObject;
            if (selected == null)
                return; // a popup that drives its own focus (the card picker) leaves nothing selected
            if (Inside(selected))
            {
                _lastInside = selected;
                return;
            }
            var back =
                Usable(_lastInside) && Inside(_lastInside)
                    ? _lastInside
                    : TopPopup.DefaultSelection;
            events.SetSelectedGameObject(back);
            GameLogger.LogInfo<UIRouter>(
                $"Focus left {TopPopup.name} for {selected.name}; back to {(back ? back.name : "nothing")}"
            );
        }

        private bool Inside(GameObject go) =>
            go != null && go.transform.IsChildOf(TopPopup.transform);

        private static bool Usable(GameObject go) =>
            go != null
            && go.activeInHierarchy
            && (!go.TryGetComponent(out UnityEngine.UI.Selectable s) || s.IsInteractable());
    }
}
