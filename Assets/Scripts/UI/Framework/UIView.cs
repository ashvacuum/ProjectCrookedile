using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// Base class for anything the UIRouter can push/pop — full screens and popups alike.
    /// Show fades and scales the view in; Hide fades it out, then deactivates it. The fade runs on
    /// unscaled time and stops blocking clicks as soon as it starts closing.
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

        [Tooltip("Seconds the view fades in on Show and out on Hide. 0 = instant.")]
        [SerializeField]
        private float _fadeDuration = 0.12f;

        private CanvasGroup Group =>
            TryGetComponent(out CanvasGroup g) ? g : gameObject.AddComponent<CanvasGroup>();

        /// <summary>Shows the view: activates it, then fades and scales it in.</summary>
        public virtual void Show()
        {
            gameObject.SetActive(true);
            // Scrollbars are never a gamepad stop: the stick scrolls through the content instead.
            foreach (var bar in GetComponentsInChildren<UnityEngine.UI.Scrollbar>(true))
                bar.navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.None,
                };
            var group = Group;
            DG.Tweening.DOTween.Kill(group);
            transform.DOKill(true);
            group.blocksRaycasts = true;
            if (_fadeDuration <= 0f)
            {
                group.alpha = 1f;
                return;
            }
            group.alpha = 0f;
            DG.Tweening.DOTween.To(() => group.alpha, a => group.alpha = a, 1f, _fadeDuration)
                .SetUpdate(true)
                .SetTarget(group)
                .SetLink(gameObject);
            var rest = transform.localScale;
            transform.localScale = rest * 0.96f;
            transform.DOScale(rest, _fadeDuration).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Hides the view: stops taking clicks, fades out, then deactivates.</summary>
        public virtual void Hide()
        {
            if (!gameObject.activeInHierarchy || _fadeDuration <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }
            var group = Group;
            DG.Tweening.DOTween.Kill(group);
            group.blocksRaycasts = false;
            DG.Tweening.DOTween.To(() => group.alpha, a => group.alpha = a, 0f, _fadeDuration)
                .SetUpdate(true)
                .SetTarget(group)
                .SetLink(gameObject)
                .OnComplete(() => gameObject.SetActive(false));
        }

        /// <summary>Called by the router when this view enters a stack (after Show).</summary>
        public virtual void OnPushed() { }

        /// <summary>Called by the router when this view leaves a stack (before Hide).</summary>
        public virtual void OnPopped() { }

        internal void MarkOnStack(bool value) => IsOnStack = value;
    }
}
