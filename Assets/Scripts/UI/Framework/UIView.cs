using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// Base class for anything the UIRouter can push/pop — full screens and popups alike.
    /// Show and Hide run its <see cref="UITransition"/>: in with a fade and a drift up, out with a fade and a sink, on
    /// unscaled time, no longer blocking clicks once it starts closing.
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

        /// <summary>
        /// Where gamepad focus lands when this view is the top popup and nothing better is known:
        /// the first active, interactable Selectable inside it. Override to pick another.
        /// </summary>
        public virtual GameObject DefaultSelection
        {
            get
            {
                foreach (var s in GetComponentsInChildren<UnityEngine.UI.Selectable>())
                    if (s.IsInteractable() && s.gameObject.activeInHierarchy)
                        return s.gameObject;
                return null;
            }
        }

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

        [Tooltip("As a popup, darken what's beneath it. Off for a popup that shares the moment with the scene (the battle result, with the player's Win or Lose pose); clicks beneath are blocked either way.")]
        [SerializeField]
        private bool _dimBelow = true;

        /// <summary>Whether the router's dimmer darkens beneath this popup or only blocks clicks.</summary>
        public bool DimsBelow => _dimBelow;

        [Tooltip("How the view comes in on Show and goes on Hide.")]
        [SerializeField]
        private UITransition _transition = new UITransition();

        /// <summary>Shows the view: activates it, then fades it in as it drifts up into place.</summary>
        public virtual void Show()
        {
            // Scrollbars are never a gamepad stop: the stick scrolls through the content instead.
            foreach (var bar in GetComponentsInChildren<UnityEngine.UI.Scrollbar>(true))
                bar.navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.None,
                };
            _transition.Show(gameObject);
        }

        /// <summary>Hides the view: stops taking clicks, fades out as it sinks, then deactivates.</summary>
        public virtual void Hide() => _transition.Hide(gameObject);

        /// <summary>Called by the router when this view enters a stack (after Show).</summary>
        public virtual void OnPushed() { }

        /// <summary>Called by the router when this view has left a stack (after Hide), so it may open again.</summary>
        public virtual void OnPopped() { }

        internal void MarkOnStack(bool value) => IsOnStack = value;
    }
}
