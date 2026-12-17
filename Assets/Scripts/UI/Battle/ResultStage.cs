using Crookedile.Gameplay.Battle;
using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Clears the stage for the battle result: when the battle ends the gameplay HUD leaves the screen, the top pieces
    /// sliding up and off and the bottom pieces down and off, and the player's figure is lifted above the result
    /// screen's dimmer so it stays bright, part of the moment, while the crowd darkens. Look only.
    /// </summary>
    public class ResultStage : BattlePanel
    {
        [Tooltip("HUD pieces that slide up and off the screen when the battle ends (the meter, enemies, player plate).")]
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

        [Tooltip("Optional: the player's figure, drawn above the result screen's dimmer once the battle ends.")]
        [SerializeField]
        private RectTransform _spotlit;

        private void OnEnable() => On<BattleEndedEvent>(_ => ClearStage());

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

        // A nested canvas sorted one above the battle canvas draws the figure over the dimmer.
        private void Lift()
        {
            if (_spotlit == null)
                return;
            var parent = _spotlit.parent != null ? _spotlit.parent.GetComponentInParent<Canvas>() : null;
            int below = parent != null ? parent.rootCanvas.sortingOrder : 0;
            if (!_spotlit.TryGetComponent(out Canvas canvas))
                canvas = _spotlit.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = below + 1;
        }
    }
}
