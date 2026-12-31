using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Crookedile.UI
{
    /// <summary>
    /// Brings a scene's HUD in once the loading iris has fully opened: the top pieces come down from above the screen,
    /// the bottom pieces up from below, in a ripple. Plays once, when the scene starts. Look only.
    /// Never list a piece that moves itself (a <see cref="UITransition"/> root): its transition kills this slide
    /// mid-way and keeps the off-screen spot as its rest.
    /// </summary>
    public class HudEntrance : MonoBehaviour
    {
        [Tooltip("HUD pieces that come down into place from above the screen.")]
        [SerializeField]
        private RectTransform[] _fromAbove = new RectTransform[0];

        [Tooltip("HUD pieces that come up into place from below the screen.")]
        [SerializeField]
        private RectTransform[] _fromBelow = new RectTransform[0];

        [Tooltip("Canvas units the pieces travel; enough to start past the screen edge.")]
        [SerializeField]
        [Min(0f)]
        private float _distance = 600f;

        [Tooltip("Seconds each piece takes to arrive.")]
        [SerializeField]
        [Min(0f)]
        private float _seconds = 0.6f;

        [Tooltip("Seconds between one piece starting and the next.")]
        [SerializeField]
        [Min(0f)]
        private float _stagger = 0.06f;

        [Tooltip("How the pieces arrive: OutBack overshoots a little and settles.")]
        [SerializeField]
        private Ease _ease = Ease.OutBack;

        /// <summary>Whether every piece is in place. What needs the HUD on screen first, such as a card choice, waits for it.</summary>
        public bool HasArrived { get; private set; }

        private void Start() => Enter().Forget();

        private async UniTaskVoid Enter()
        {
            Vector2[] above = Hide(_fromAbove, Vector2.up);
            Vector2[] below = Hide(_fromBelow, Vector2.down);
            var token = this.GetCancellationTokenOnDestroy();
            await UniTask.WaitUntil(() => SceneLoader.Instance == null || !SceneLoader.Instance.IsCovered, cancellationToken: token);
            int order = 0;
            Show(_fromAbove, above, ref order);
            Show(_fromBelow, below, ref order);
            await UniTask.WaitForSeconds(_seconds + order * _stagger, ignoreTimeScale: true, cancellationToken: token);
            HasArrived = true;
        }

        // Moves each piece off screen and returns where it rests.
        private Vector2[] Hide(RectTransform[] pieces, Vector2 way)
        {
            var rests = new Vector2[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] == null)
                    continue;
                rests[i] = pieces[i].anchoredPosition;
                pieces[i].anchoredPosition = rests[i] + way * _distance;
            }
            return rests;
        }

        private void Show(RectTransform[] pieces, Vector2[] rests, ref int order)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] == null)
                    continue;
                pieces[i]
                    .DOAnchorPos(rests[i], _seconds)
                    .SetDelay(order++ * _stagger)
                    .SetEase(_ease)
                    .SetUpdate(true)
                    .SetLink(pieces[i].gameObject);
            }
        }
    }
}
