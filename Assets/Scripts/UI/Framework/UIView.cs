using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// Base class for anything the UIRouter can push/pop — full screens and popups alike.
    /// Default Show/Hide is SetActive; override for tweened transitions later.
    /// A <see cref="UIPanel"/>, so a popup subscribes with <c>On&lt;T&gt;</c> like any other panel.
    /// </summary>
    public abstract class UIView : UIPanel
    {
        [Tooltip(
            "Scene router. Modal views push/pop themselves through it (dimmer + input "
                + "blocking). Optional: when unassigned, the nearest router up the hierarchy (or "
                + "in the scene) is used; with none at all, plain Show/Hide."
        )]
        [SerializeField]
        private UIRouter _router;

        private UIRouter Router =>
            _router != null
                ? _router
                : _router = GetComponentInParent<UIRouter>(true) ?? FindAnyObjectByType<UIRouter>();

        /// <summary>True while this view is on a router stack (visible or covered).</summary>
        public bool IsOnStack { get; private set; }

        /// <summary>
        /// False for popups the player must answer (e.g. the battle result) — the router's
        /// ESC handling skips them.
        /// </summary>
        public virtual bool EscapeClosable => true;

        /// <summary>
        /// True for popups that read a gamepad's Cancel themselves (the card picker's first press
        /// only wakes focus). Otherwise the router closes the top popup on it, as it does on ESC.
        /// </summary>
        public virtual bool HandlesGamepadCancel => false;

        /// <summary>Opens this view as a popup via the router (dimmer + input blocking under it).</summary>
        protected void PushAsPopup()
        {
            if (Router != null)
                Router.PushPopup(this);
            else
                Show();
        }

        /// <summary>Closes this view if it is an open popup (or just hides it when unrouted).</summary>
        protected void CloseAsPopup()
        {
            if (Router != null)
                Router.ClosePopup(this);
            else
                Hide();
        }

        /// <summary>Shows the view. Default = SetActive(true). Override to tween.</summary>
        public virtual void Show() => gameObject.SetActive(true);

        /// <summary>Hides the view. Default = SetActive(false). Override to tween.</summary>
        public virtual void Hide() => gameObject.SetActive(false);

        /// <summary>Called by the router when this view enters a stack (after Show).</summary>
        public virtual void OnPushed() { }

        /// <summary>Called by the router when this view leaves a stack (before Hide).</summary>
        public virtual void OnPopped() { }

        internal void MarkOnStack(bool value) => IsOnStack = value;
    }
}
