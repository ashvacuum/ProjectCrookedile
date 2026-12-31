using System.Collections.Generic;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Campaign;
using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Clears the stage for the battle result: when the battle ends the gameplay HUD leaves the screen, the top pieces
    /// sliding up and off and the bottom pieces down and off. The Opinion meter, which shows what ended the battle, and
    /// the player's figure stay, lifted above the result screen's dimmer so they stay bright while the crowd darkens.
    /// A popup over the result (the card picker, the menu) covers them like everything else. Look only.
    /// </summary>
    public class ResultStage : BattlePanel
    {
        [Tooltip("HUD pieces that slide up and off the screen when the battle ends (the enemies, player plate, menu).")]
        [SerializeField]
        private RectTransform[] _exitUp = new RectTransform[0];

        [Tooltip("HUD pieces that slide down and off the screen when the battle ends (the hand, counters, End Turn).")]
        [SerializeField]
        private RectTransform[] _exitDown = new RectTransform[0];

        [Tooltip("Canvas units the pieces travel; enough to clear the screen edge.")]
        [SerializeField]
        [Min(0f)]
        private float _exitDistance = 600f;

        [Tooltip("Seconds the pieces take to leave.")]
        [SerializeField]
        [Min(0f)]
        private float _exitSeconds = 0.45f;

        [Tooltip("Seconds between one piece leaving and the next, so the HUD clears in a ripple.")]
        [SerializeField]
        [Min(0f)]
        private float _exitStagger = 0.04f;

        [Tooltip("How the pieces leave: InBack winds up before it goes.")]
        [SerializeField]
        private Ease _exitEase = Ease.InBack;

        [Tooltip("Pieces that stay, drawn above the result screen's dimmer once the battle ends (the meter, the player's figure).")]
        [SerializeField]
        private RectTransform[] _spotlit = new RectTransform[0];

        private readonly List<Canvas> _lifted = new List<Canvas>();
        private bool _isLifted;
        private UIRouter _router;

        private void OnEnable() => On<BattleEndedEvent>(_ => ClearStage());

        private void Update()
        {
            if (_lifted.Count == 0)
                return;
            if (_router == null)
                _router = FindFirstObjectByType<UIRouter>();
            var top = _router != null ? _router.TopPopup : null;
            bool lifted = top == null || top is ChoicePopup; // the result screen is a ChoicePopup
            if (_isLifted != lifted)
                SetLifted(lifted);
        }

        private void ClearStage()
        {
            int i = 0;
            foreach (var piece in _exitUp)
                Leave(piece, Vector2.up, i++);
            foreach (var piece in _exitDown)
                Leave(piece, Vector2.down, i++);
            Lift();
        }

        private void Leave(RectTransform piece, Vector2 way, int order)
        {
            if (piece == null || !piece.gameObject.activeInHierarchy)
                return;
            piece.DOKill(true);
            piece
                .DOAnchorPos(piece.anchoredPosition + way * _exitDistance, _exitSeconds)
                .SetDelay(order * _exitStagger)
                .SetEase(_exitEase)
                .SetUpdate(true)
                .SetLink(piece.gameObject)
                .OnComplete(() => piece.gameObject.SetActive(false));
        }

        // A nested canvas sorted one above the battle canvas draws a piece over the dimmer.
        private void Lift()
        {
            _lifted.Clear();
            foreach (var piece in _spotlit)
                if (piece != null)
                    _lifted.Add(piece.TryGetComponent(out Canvas canvas) ? canvas : piece.gameObject.AddComponent<Canvas>());
            SetLifted(true);
        }

        private void SetLifted(bool on)
        {
            _isLifted = on;
            foreach (var canvas in _lifted)
            {
                canvas.overrideSorting = on;
                if (on)
                    canvas.sortingOrder = canvas.rootCanvas.sortingOrder + 1;
            }
        }
    }
}
