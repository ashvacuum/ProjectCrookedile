using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.VFX;
using Crookedile.Managers;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Published each time a drawn card leaves the deck on screen. The draw pile counter ticks
    /// down on this rather than when the model draws, so the number matches what you see.
    /// </summary>
    public struct DrawnCardLaunchedEvent : IGameEvent { }

    /// <summary>Published as a bonus card for an enemy that turned hostile leaves that enemy for the hand.</summary>
    public struct HostilityCardLaunchedEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> of the enemy that paid for the card.</summary>
        public int EnemyIndex;
    }

    /// <summary>
    /// Handles card draw, reshuffle, discard, and grant fly animations.
    ///
    /// Draw:  <see cref="AnimateDrawIn"/> launches new cards one at a time from
    ///        <see cref="DeckTransform"/>, face-down and small. Each flips face-up in flight
    ///        and glides into its slot, and the hand re-fans to make room as each card
    ///        arrives. Every card chases its slot with a critically damped spring, so a
    ///        re-fan retargets cards already in flight without a hitch.
    ///
    /// Reshuffle: <see cref="AnimateReshuffle"/> arcs a few card backs from discard to deck. In a deal that runs the
    ///            deck out, the cards still in the deck are dealt first, then the reshuffle flies, and the rest are
    ///            dealt once its last card has landed.
    ///
    /// Discard: <see cref="AnimateDiscardOut"/> flies the card from its current position to
    ///          <see cref="DiscardTransform"/>, shrinking to about the pile's size, so the eye
    ///          follows it there; a hand discarded together leaves in a quick stagger. World-space
    ///          <c>transform.position</c> is used — no anchor arithmetic, no re-parenting.
    ///
    /// Grant:  <see cref="AnimateCardGranted"/> pops the card in at screen centre, holds it
    ///         so the player can read it, then flies it to the target zone. Requests are
    ///         queued so simultaneous grants play one after another instead of overlapping.
    ///
    /// Remove and upgrade (the campaign's deck): <see cref="AnimateCardRemoved"/> shows the card like a grant, then
    ///         burns it away like an exhaust; <see cref="AnimateCardUpgraded"/> burns the old card off the upgraded
    ///         one, which then flies to its zone. Both share the grant queue.
    ///
    /// Setup:
    ///   1. Add this component to a scene GameObject (e.g. a child of BattleUI).
    ///   2. Assign <see cref="_rootCanvas"/> to the root battle Canvas (grant centring).
    ///   3. Assign <see cref="_visualSettings"/> (origin card backs for reshuffle ghosts).
    ///   4. Tune the draw/discard parameters in the Inspector.
    ///   <see cref="DeckTransform"/> and <see cref="DiscardTransform"/> are supplied at runtime
    ///   by <see cref="CardZoneBar"/>, so moving a pile on screen moves where cards fly.
    /// </summary>
    [Debuggable("Card", LogLevel.Info)]
    public class CardFlyAnimator : SceneSingleton<CardFlyAnimator>
    {
        #region Inspector
        [Header("Transforms")]
        [Tooltip("Root battle canvas. Granted cards are centred on it during the hold phase.")]
        [SerializeField]
        private Canvas _rootCanvas;

        [Header("Draw Settings")]
        [Tooltip(
            "Seconds between successive cards leaving the deck in a draw batch.\n"
                + "Set to 0 to launch all cards simultaneously."
        )]
        [SerializeField]
        private float _drawStaggerDelay = 0.08f;

        [Tooltip(
            "Seconds between the last normal card and the first bonus card for an enemy that turned hostile, and "
                + "between bonus cards, so each reads as its own draw."
        )]
        [Min(0f)]
        [SerializeField]
        private float _hostilityDrawDelay = 0.45f;

        [Tooltip(
            "Spring smoothing time (seconds) for cards gliding to their hand slot, including "
                + "the re-fan as each new card arrives. Lower = snappier; a card settles in "
                + "roughly 3x this."
        )]
        [SerializeField]
        [Min(0.01f)]
        private float _drawSmoothTime = 0.09f;

        [Tooltip("Scale a drawn card starts at as it leaves the deck.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _drawStartScale = 0.35f;

        [Tooltip(
            "Seconds for a drawn card to flip from its back to its face, starting at launch. "
                + "0 = drawn cards fly face-up."
        )]
        [SerializeField]
        [Min(0f)]
        private float _drawFlipDuration = 0.22f;

        [Header("Reshuffle Settings")]
        [Tooltip("Source of the player's origin card back shown on the reshuffle ghosts.")]
        [SerializeField]
        private CardVisualSettings _visualSettings;

        [Tooltip("Most card backs flown from discard to deck on a reshuffle.")]
        [SerializeField]
        [Min(0)]
        private int _reshuffleMaxGhosts = 5;

        [Tooltip("Seconds for one ghost's arc from discard to deck.")]
        [SerializeField]
        private float _reshuffleGhostDuration = 0.35f;

        [Tooltip("Seconds between successive ghosts leaving the discard pile.")]
        [SerializeField]
        private float _reshuffleGhostStagger = 0.05f;

        [Tooltip("Size of a ghost card back, in root canvas pixels.")]
        [SerializeField]
        private Vector2 _reshuffleGhostSize = new Vector2(66f, 99f);

        [Tooltip("Height of the ghost arc above the straight discard-to-deck line.")]
        [SerializeField]
        private float _reshuffleArcHeight = 80f;

        [Header("Discard Settings")]
        [Tooltip("Total duration (seconds) of the fly-to-discard animation.")]
        [SerializeField]
        private float _discardDuration = 0.42f;

        [Tooltip("Scale a discarded card shrinks to as it reaches the pile; about the pile's size reads as landing in it.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _discardEndScale = 0.3f;

        [Tooltip("Seconds between cards leaving when several are discarded together (end of turn).")]
        [SerializeField]
        [Min(0f)]
        private float _discardStagger = 0.06f;

        [Header("Missile Flight")]
        [Tooltip("How far a card climbs out of its start before curving over, in root canvas pixels. Used by discards and cards added to a pile.")]
        [SerializeField]
        [Min(0f)]
        private float _missileLaunchHeight = 220f;

        [Tooltip("How far above its pile a card turns down to dive in, in root canvas pixels.")]
        [SerializeField]
        [Min(0f)]
        private float _missileDiveHeight = 160f;

        [Header("Card Grant Settings")]
        [Tooltip("Seconds to scale the card in from zero at the start of the grant animation.")]
        [SerializeField]
        private float _grantScaleInDuration = 0.15f;

        [Tooltip("Seconds the granted card is held at full size before flying to the zone.")]
        [SerializeField]
        private float _grantHoldDuration = 0.7f;

        [Tooltip("Seconds for the card to fly from screen center to the target zone.")]
        [SerializeField]
        private float _grantFlyDuration = 0.35f;

        [Header("Played Card")]
        [Tooltip("Scale a played card is shown at in the middle of the screen while its effects resolve.")]
        [SerializeField]
        [Range(0.1f, 2f)]
        private float _presentScale = 1.15f;

        [Tooltip("Seconds a played card takes to fly from the hand to the middle of the screen. Its effects wait for it.")]
        [SerializeField]
        [Min(0f)]
        private float _presentDuration = 0.28f;

        [Header("Exhaust")]
        [Tooltip("Seconds an exhausted card takes to burn away where it was played.")]
        [SerializeField]
        [Min(0.05f)]
        private float _exhaustDuration = 0.9f;

        [Tooltip("Colour of the glowing edge that eats an exhausted card.")]
        [SerializeField]
        [ColorUsage(false, true)]
        private Color _exhaustEdgeColor = new Color(1f, 0.55f, 0.15f, 1f);

        [Header("Fly Trail")]
        [Tooltip("Ribbon drawn behind a card flying to a pile (played, discarded or added). Alpha 0 = no trail.")]
        [SerializeField]
        private Color _trailColor = new Color(0.99f, 0.77f, 0.3f, 0.85f);

        [Tooltip("Ribbon width at the card, in root canvas pixels at full card scale; it thins as the card shrinks.")]
        [SerializeField]
        [Min(0f)]
        private float _trailWidth = 90f;

        [Tooltip("Seconds a point of the ribbon lasts; longer = a longer tail.")]
        [SerializeField]
        [Min(0.01f)]
        private float _trailLifetime = 0.22f;

        [Tooltip("Optional soft-edged texture across the ribbon's width (v = 0..1). None = a flat ribbon.")]
        [SerializeField]
        private Texture2D _trailTexture;

        #endregion

        #region Runtime
        // Cards waiting to be shown in the middle of the screen; each entry plays, then calls back when it's done.
        private readonly Queue<(CardButton btn, Action<Action> play)> _grantQueue =
            new Queue<(CardButton, Action<Action>)>();
        private bool _grantRunning;

        /// <summary>The draw in progress, or null. The loop exits as soon as this stops being its run.</summary>
        private DrawRun _draw;

        /// <summary>Hard stop, after the last card has left, for a draw loop that never settles (e.g. a slot that keeps moving).</summary>
        private const float MaxDrawSeconds = 3f;

        /// <summary>Draw pile button — where drawn cards fly from. Set by <see cref="CardZoneBar"/>.</summary>
        public Transform DeckTransform { get; set; }

        /// <summary>The slot of the enemy at an index, where its bonus cards fly from. Set by <see cref="EnemyRowPanel"/>.</summary>
        public Func<int, Transform> EnemySlot { get; set; }

        /// <summary>Discard pile button — where discarded cards fly to. Set by <see cref="CardZoneBar"/>.</summary>
        public Transform DiscardTransform { get; set; }

        /// <summary>Exhaust pile button — where exhausted played cards fly to. Set by <see cref="CardZoneBar"/>.</summary>
        public Transform ExhaustTransform { get; set; }

        private sealed class DrawCard
        {
            public CardButton Btn;
            public bool IsNew;

            /// <summary>The enemy whose turn to hostile paid for this card, or -1 for a normal draw.</summary>
            public int FromEnemy = -1;

            /// <summary>Seconds into the deal at which this card leaves.</summary>
            public float LaunchAt;
            public bool Launched;
            public bool Landed;
            public float LaunchTime;
            public Vector3 TargetPos;
            public float TargetAngle;
            public Vector3 Velocity;
            public float AngleVelocity;
            public float Scale;
            public float ScaleVelocity;
        }

        private sealed class DrawRun
        {
            public CardHandLayout Layout;

            /// <summary>Whole hand, left to right — the order slots are assigned in.</summary>
            public List<DrawCard> Cards;
        }

        #endregion

        #region Fly Trail
        /// <summary>Starts a ribbon behind <paramref name="card"/>; null when the trail is turned off.</summary>
        private UITrail StartTrail(Transform card)
        {
            if (_trailColor.a <= 0f || _trailWidth <= 0f)
                return null;
            return UITrail.Follow(card, _trailColor, _trailWidth, _trailLifetime, _trailTexture);
        }

        #endregion

        #region Draw API
        /// <summary>
        /// Deals <paramref name="newCards"/> into the hand. <paramref name="allCards"/> is the
        /// whole hand left to right, including the new cards; the rest are already on screen and
        /// glide from wherever they are now. New cards launch one per
        /// <see cref="_drawStaggerDelay"/> from <see cref="DeckTransform"/>, and each launch
        /// re-fans the visible hand, so the hand grows one slot at a time.
        ///
        /// Cards in <paramref name="fromEnemy"/> (button to enemy index) are the hostility draw: each leaves that
        /// enemy's slot <see cref="_hostilityDrawDelay"/> after the card before it.
        ///
        /// Cards are placed at PostLateUpdate, after DOTween's Update pass, so a stray hover
        /// tween can't pull a card out of the deal. A draw already running is finished first.
        /// New cards ignore the pointer until the deal ends.
        /// </summary>
        public void AnimateDrawIn(
            List<CardButton> allCards,
            List<CardButton> newCards,
            CardHandLayout layout,
            IReadOnlyDictionary<CardButton, int> fromEnemy = null
        )
        {
            FinishDraw();
            layout?.StopArrangeAnimation();

            var run = new DrawRun { Layout = layout, Cards = new List<DrawCard>(allCards.Count) };
            var launchOrder = new List<DrawCard>(newCards.Count);
            float launchAt = 0f;
            foreach (var btn in allCards)
            {
                if (btn == null)
                    continue;
                bool isNew = newCards.Contains(btn);
                var card = new DrawCard
                {
                    Btn = btn,
                    IsNew = isNew,
                    Launched = !isNew,
                    Landed = !isNew,
                    Scale = btn.transform.localScale.y,
                };
                run.Cards.Add(card);
                btn.gameObject.SetActive(!isNew); // new cards wait, hidden, until launched
                if (!isNew)
                    continue;
                if (fromEnemy != null && fromEnemy.TryGetValue(btn, out int enemy))
                    card.FromEnemy = enemy;
                if (launchOrder.Count > 0)
                    launchAt += card.FromEnemy >= 0 ? _hostilityDrawDelay : _drawStaggerDelay;
                card.LaunchAt = launchAt;
                launchOrder.Add(card);
            }

            if (layout == null || launchOrder.Count == 0)
            {
                _draw = run;
                FinishDraw();
                return;
            }

            _draw = run;
            RunDraw(run, launchOrder).Forget();
        }

        private async UniTaskVoid RunDraw(DrawRun run, List<DrawCard> launchOrder)
        {
            float elapsed = 0f;
            float dealing = 0f; // elapsed, less the time spent waiting for reshuffles
            int next = 0;
            bool first = true;
            while (_draw == run)
            {
                float dt = first ? 0f : Time.deltaTime;
                first = false;
                elapsed += dt;

                // While a reshuffle is in the air the deck is empty: nothing leaves it until the last card lands. Cards
                // already dealt keep gliding to their slots.
                bool waiting = Time.time < _reshuffleLandsAt;
                if (!waiting)
                    dealing += dt;

                int launchedNow = next;
                while (!waiting && next < launchOrder.Count && dealing >= launchOrder[next].LaunchAt)
                {
                    launchOrder[next++].Launched = true;
                    waiting = CountLaunch();
                }
                if (next > launchedNow)
                {
                    Refan(run);
                    for (int i = launchedNow; i < next; i++)
                        Launch(launchOrder[i], run.Layout.transform, elapsed);
                    FlyDueReshuffles();
                }

                bool settled = next == launchOrder.Count;
                foreach (var card in run.Cards)
                    if (card.Launched && card.Btn != null)
                        settled &= StepCard(card, dt, elapsed);

                if (settled)
                    break;
                if (dealing > launchOrder[launchOrder.Count - 1].LaunchAt + MaxDrawSeconds)
                {
                    LogUnsettled(run, launchOrder.Count - next);
                    break;
                }

                await UniTask.Yield(PlayerLoopTiming.PostLateUpdate);
                if (this == null)
                    return;
            }

            if (_draw == run)
                FinishDraw();
        }

        /// <summary>
        /// A deal that hits <see cref="MaxDrawSeconds"/> has a card that never came to rest. Names
        /// each one and why (off its slot, tilted, scaled, or driven by a tween), so the cause
        /// shows in the log instead of as a card hanging mid-hand.
        /// </summary>
        private void LogUnsettled(DrawRun run, int notLaunched)
        {
            var report = new System.Text.StringBuilder(
                $"Deal still moving {MaxDrawSeconds:0} s after its last card left; snapping. Not launched: {notLaunched}."
            );
            foreach (var card in run.Cards)
            {
                if (!card.Launched || card.Btn == null)
                    continue;
                var t = card.Btn.transform;
                float offSlot = (t.localPosition - card.TargetPos).magnitude;
                float tilt = Mathf.Abs(Mathf.DeltaAngle(t.localEulerAngles.z, -card.TargetAngle));
                if (offSlot < 1f && tilt < 0.5f && Mathf.Abs(card.Scale - 1f) < 0.01f)
                    continue;
                report.Append(
                    $" | '{card.Btn.CardData?.CardName}' new={card.IsNew} active={card.Btn.gameObject.activeInHierarchy} "
                        + $"offSlot={offSlot:F1} tilt={tilt:F1} scale={card.Scale:F2} "
                        + $"tweening={DOTween.IsTweening(t)} parent='{(t.parent != null ? t.parent.name : "none")}'"
                );
            }
            GameLogger.LogWarning("Card", report.ToString(), this);
        }

        /// <summary>
        /// Re-slots the launched cards as a hand of their own size, keeping hand order, and
        /// restacks siblings: landed cards left to right, cards still in flight on top.
        /// </summary>
        private static void Refan(DrawRun run)
        {
            var visible = run.Cards.FindAll(c => c.Launched && c.Btn != null);
            var slots = run.Layout.ComputeSlots(visible.Count);
            for (int i = 0; i < visible.Count; i++)
            {
                visible[i].TargetPos = slots[i].pos;
                visible[i].TargetAngle = slots[i].angle;
                visible[i].Btn.transform.SetSiblingIndex(i);
            }
            foreach (var card in visible)
                if (!card.Landed)
                    card.Btn.transform.SetAsLastSibling();
        }

        private void Launch(DrawCard card, Transform container, float elapsed)
        {
            var t = card.Btn.transform;
            card.LaunchTime = elapsed;
            card.Scale = _drawStartScale;
            // ponytail: with no deck button bound, cards rise from just below their slot.
            Transform from = card.FromEnemy >= 0 ? EnemySlot?.Invoke(card.FromEnemy) : null;
            if (from == null)
                from = DeckTransform;
            t.localPosition =
                from != null
                    ? container.InverseTransformPoint(from.position)
                    : card.TargetPos + Vector3.down * 250f;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one * _drawStartScale;
            card.Btn.SetFaceDown(_drawFlipDuration > 0f);
            if (card.Btn.TryGetComponent<CanvasGroup>(out var cg))
                cg.blocksRaycasts = false;
            card.Btn.gameObject.SetActive(true);
            EventBus.Publish(new DrawnCardLaunchedEvent());
            if (card.FromEnemy >= 0)
                EventBus.Publish(new HostilityCardLaunchedEvent { EnemyIndex = card.FromEnemy });
        }

        /// <summary>Springs one card toward its slot for a frame; true once it is at rest.</summary>
        private bool StepCard(DrawCard card, float dt, float elapsed)
        {
            var t = card.Btn.transform;
            t.localPosition = Vector3.SmoothDamp(
                t.localPosition,
                card.TargetPos,
                ref card.Velocity,
                _drawSmoothTime,
                Mathf.Infinity,
                dt
            );
            float targetZ = -card.TargetAngle;
            float z = Mathf.SmoothDampAngle(
                t.localEulerAngles.z,
                targetZ,
                ref card.AngleVelocity,
                _drawSmoothTime,
                Mathf.Infinity,
                dt
            );
            t.localRotation = Quaternion.Euler(0f, 0f, z);
            card.Scale = Mathf.SmoothDamp(
                card.Scale,
                1f,
                ref card.ScaleVelocity,
                _drawSmoothTime,
                Mathf.Infinity,
                dt
            );

            // Flip: squash the width to zero with the back showing, swap to the face, widen again.
            float widthFactor = 1f;
            bool flipped = true;
            if (card.IsNew && _drawFlipDuration > 0f)
            {
                float p = (elapsed - card.LaunchTime) / _drawFlipDuration;
                flipped = p >= 1f;
                if (!flipped)
                    widthFactor = Mathf.Abs(Mathf.Cos(p * Mathf.PI));
                card.Btn.SetFaceDown(p < 0.5f);
            }
            t.localScale = new Vector3(card.Scale * widthFactor, card.Scale, 1f);

            bool atRest =
                flipped
                && (t.localPosition - card.TargetPos).sqrMagnitude < 1f
                && Mathf.Abs(Mathf.DeltaAngle(z, targetZ)) < 0.5f
                && Mathf.Abs(card.Scale - 1f) < 0.01f;
            if (atRest && !card.Landed)
                card.Landed = true;
            return atRest;
        }

        /// <summary>Returns a card to its resting look: face-up, full scale, clickable.</summary>
        private static void ResetDrawVisuals(DrawCard card)
        {
            card.Btn.SetFaceDown(false);
            card.Btn.transform.localScale = Vector3.one;
            if (card.Btn.TryGetComponent<CanvasGroup>(out var cg))
                cg.blocksRaycasts = true;
        }

        /// <summary>
        /// Ends the draw in progress with every card snapped into its final slot, face-up and
        /// clickable. Cards still waiting in the deck appear at once. Call before anything else
        /// moves hand cards (a card being played) so the draw loop can't fight it.
        /// </summary>
        public void FinishDraw()
        {
            var run = _draw;
            if (run == null)
                return;
            _draw = null;

            var hand = new List<CardButton>(run.Cards.Count);
            foreach (var card in run.Cards)
            {
                if (card.Btn == null)
                    continue;
                if (!card.Launched)
                    EventBus.Publish(new DrawnCardLaunchedEvent());
                ResetDrawVisuals(card);
                card.Btn.gameObject.SetActive(true);
                hand.Add(card.Btn);
            }
            if (run.Layout != null)
                run.Layout.ArrangeCards(hand);
            FlyQueuedReshuffles();
        }

        /// <summary>
        /// Stops the draw in progress without placing anything: cards are left face-up at full
        /// scale where they are. Call when the hand is being torn down (pooled or discarded) so
        /// the loop can't keep driving buttons that have been returned or re-rented.
        /// </summary>
        public void CancelDraw()
        {
            var run = _draw;
            if (run == null)
                return;
            _draw = null;
            foreach (var card in run.Cards)
                if (card.Btn != null)
                    ResetDrawVisuals(card);
        }

        #endregion

        #region Reshuffle API

        // When the running reshuffle's last card back lands; a deal holds its launches until then.
        private float _reshuffleLandsAt;

        private sealed class QueuedReshuffle
        {
            public int LaunchesFirst;
            public Action Fly;
        }

        private readonly List<QueuedReshuffle> _reshuffles = new List<QueuedReshuffle>();

        /// <summary>
        /// Runs <paramref name="fly"/> (which calls <see cref="AnimateReshuffle"/>) once <paramref name="launchesFirst"/>
        /// more drawn cards have left the deck: the ones that were still in it when it ran out. At once with none.
        /// </summary>
        public void QueueReshuffle(int launchesFirst, Action fly)
        {
            _reshuffles.Add(new QueuedReshuffle { LaunchesFirst = launchesFirst, Fly = fly });
            FlyDueReshuffles();
        }

        /// <summary>Flies every reshuffle still queued, for a deal that ended early or never came.</summary>
        public void FlyQueuedReshuffles()
        {
            foreach (var reshuffle in _reshuffles)
                reshuffle.LaunchesFirst = 0;
            FlyDueReshuffles();
        }

        // Counts one card out of the deck; true when that was the last one before a reshuffle.
        private bool CountLaunch()
        {
            foreach (var reshuffle in _reshuffles)
                reshuffle.LaunchesFirst--;
            return _reshuffles.Count > 0 && _reshuffles[0].LaunchesFirst <= 0;
        }

        private void FlyDueReshuffles()
        {
            while (_reshuffles.Count > 0 && _reshuffles[0].LaunchesFirst <= 0)
            {
                var due = _reshuffles[0];
                _reshuffles.RemoveAt(0);
                due.Fly();
            }
        }

        /// <summary>
        /// Arcs up to <see cref="_reshuffleMaxGhosts"/> card backs from <paramref name="from"/>
        /// (discard) to <paramref name="to"/> (deck) on the root canvas.
        /// <paramref name="onComplete"/> fires when the last one lands, or at once when there
        /// is nothing to show (no canvas, no card back, zero cards).
        /// </summary>
        // ponytail: ghosts are plain Images created and destroyed per reshuffle — a handful, a
        // few times a battle. Pool them if a profiler ever flags it.
        public void AnimateReshuffle(
            Transform from,
            Transform to,
            int count,
            OriginType origin,
            Action onComplete
        )
        {
            int ghostCount = Mathf.Min(count, _reshuffleMaxGhosts);
            if (ghostCount > 0)
                _reshuffleLandsAt =
                    Time.time + (ghostCount - 1) * _reshuffleGhostStagger + _reshuffleGhostDuration;
            Sprite back =
                _visualSettings != null ? _visualSettings.GetCardBackForOrigin(origin) : null;
            if (ghostCount <= 0 || from == null || to == null || _rootCanvas == null || back == null)
            {
                onComplete?.Invoke();
                return;
            }

            Transform parent = _rootCanvas.transform;
            Vector3 start = parent.InverseTransformPoint(from.position);
            Vector3 end = parent.InverseTransformPoint(to.position);
            var ghosts = new List<GameObject>(ghostCount);
            var seq = DOTween.Sequence().SetLink(gameObject);

            for (int i = 0; i < ghostCount; i++)
            {
                var go = new GameObject("ReshuffleGhost", typeof(RectTransform), typeof(Image));
                ghosts.Add(go);
                var rt = (RectTransform)go.transform;
                rt.SetParent(parent, false);
                rt.SetAsLastSibling();
                rt.sizeDelta = _reshuffleGhostSize;
                rt.localPosition = start;
                rt.localScale = Vector3.zero; // invisible until its turn
                var img = go.GetComponent<Image>();
                img.sprite = back;
                img.raycastTarget = false;

                float at = i * _reshuffleGhostStagger;
                float d = _reshuffleGhostDuration;
                seq.Insert(at, rt.DOScale(1f, d * 0.25f).SetEase(Ease.OutQuad));
                seq.Insert(
                    at,
                    rt.DOLocalJump(end, _reshuffleArcHeight, 1, d).SetEase(Ease.InOutSine)
                );
                seq.Insert(at, rt.DOLocalRotate(new Vector3(0f, 0f, -20f), d).SetEase(Ease.OutQuad));
                seq.Insert(at + d * 0.75f, rt.DOScale(0.5f, d * 0.25f).SetEase(Ease.InQuad));
            }

            seq.OnComplete(() => onComplete?.Invoke());
            seq.OnKill(() =>
            {
                foreach (var go in ghosts)
                    if (go != null)
                        Destroy(go);
            });
        }

        #endregion

        #region Discard API
        /// <summary>Seconds a played card takes to reach the middle of the screen.</summary>
        public float PresentDuration => _presentDuration;

        /// <summary>
        /// A played card flies to the middle of the screen and is shown there, upright and a little large, while its
        /// effects resolve; <see cref="AnimateDiscardOut"/> then flies it from there to its pile.
        /// </summary>
        public void PresentPlayed(CardButton btn)
        {
            if (btn == null)
                return;
            btn.LeaveHand();
            var card = btn.transform;
            card.DOKill();
            card.SetAsLastSibling();
            Vector3 centre = _rootCanvas != null ? _rootCanvas.transform.position : card.position;
            DOTween
                .Sequence()
                .Join(card.DOMove(centre, _presentDuration).SetEase(Ease.OutCubic))
                .Join(card.DOScale(_presentScale, _presentDuration).SetEase(Ease.OutBack))
                .Join(card.DORotate(Vector3.zero, _presentDuration))
                .SetTarget(card) // so the discard's DOKill stops it: nested tweens can't be killed on their own
                .SetLink(btn.gameObject);
        }

        /// <summary>
        /// Flies <paramref name="btn"/> from its current position to the discard pile (or the
        /// exhaust pile when <paramref name="toExhaust"/>), shrinking it to the pile's size with a
        /// trail behind it. <paramref name="order"/> staggers cards discarded together.
        /// <paramref name="onComplete"/> is invoked when finished (use it to return the button to
        /// <see cref="BattlePoolManager"/>). Shrinks in place if the pile has no transform.
        /// </summary>
        public void AnimateDiscardOut(CardButton btn, Action onComplete, int order = 0, bool toExhaust = false)
        {
            if (toExhaust && DissolveShader() != null)
            {
                AnimateExhaust(btn, onComplete, order);
                return;
            }
            var pile = toExhaust && ExhaustTransform != null ? ExhaustTransform : DiscardTransform;
            btn.LeaveHand();
            btn.transform.DOKill();

            UITrail trail = null;
            var seq = DOTween.Sequence().SetLink(btn.gameObject);
            seq.AppendInterval(order * _discardStagger);
            seq.AppendCallback(() => trail = StartTrail(btn.transform));
            if (pile != null)
                seq.Append(
                    MissileTo(btn.transform, pile.position, _discardDuration)
                        .SetEase(Ease.InOutQuad)
                );
            // Shrinks in step with the flight, and only to the pile's size, so the card stays visible all the way there.
            float endScale = pile != null ? _discardEndScale : 0f;
            seq.Join(btn.transform.DOScale(endScale, _discardDuration).SetEase(Ease.InOutQuad));
            seq.OnComplete(() =>
            {
                trail?.Stop();
                GameLogger.LogVerbose(
                    "Card",
                    $"Discard animation complete for '{btn.CardData?.CardName}'",
                    this
                );
                btn.transform.localScale = Vector3.one;
                btn.transform.localRotation = Quaternion.identity;
                onComplete?.Invoke(); // the pool turns its input back on
            });
        }

        /// <summary>
        /// An exhausted card burns away where it stands (the middle of the screen, after its effects): its text fades
        /// and a glowing edge eats its art. Everything it changed is put back before <paramref name="onComplete"/>,
        /// which returns the button to the pool.
        /// </summary>
        private void AnimateExhaust(CardButton btn, Action onComplete, int order)
        {
            btn.LeaveHand();
            btn.transform.DOKill();

            var material = new Material(DissolveShader()) { name = "Card Dissolve" };
            material.SetColor(EdgeColorId, _exhaustEdgeColor);
            var images = btn.GetComponentsInChildren<Image>(true);
            var materials = new Material[images.Length];
            for (int i = 0; i < images.Length; i++)
            {
                materials[i] = images[i].material == images[i].defaultMaterial ? null : images[i].material;
                images[i].material = material;
            }
            var texts = btn.GetComponentsInChildren<TMPro.TMP_Text>(true);
            var alphas = new float[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                alphas[i] = texts[i].alpha;

            // An image in a Mask, as the card's art is, is drawn with the mask's own copy of its material, and a copy
            // doesn't follow the original: the burn is set on what each image is drawn with.
            void Burn(float amount)
            {
                material.SetFloat(DissolveId, amount);
                foreach (var image in images)
                    if (image != null && image.isActiveAndEnabled)
                        image.materialForRendering.SetFloat(DissolveId, amount);
            }

            var seq = DOTween.Sequence().SetLink(btn.gameObject);
            seq.AppendInterval(order * _discardStagger);
            seq.Append(DOVirtual.Float(0f, 1f, _exhaustDuration, Burn).SetEase(Ease.InOutSine));
            foreach (var text in texts)
                seq.Join(text.DOFade(0f, _exhaustDuration * 0.4f));
            seq.Join(btn.transform.DOScale(btn.transform.localScale * 1.05f, _exhaustDuration).SetEase(Ease.OutQuad));
            seq.OnComplete(() =>
            {
                for (int i = 0; i < images.Length; i++)
                    if (images[i] != null)
                        images[i].material = materials[i];
                for (int i = 0; i < texts.Length; i++)
                    if (texts[i] != null)
                        texts[i].alpha = alphas[i];
                Destroy(material);
                btn.transform.localScale = Vector3.one;
                btn.transform.localRotation = Quaternion.identity;
                onComplete?.Invoke();
            });
        }

        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static Shader _dissolveShader;

        private static Shader DissolveShader() =>
            _dissolveShader != null ? _dissolveShader : _dissolveShader = Resources.Load<Shader>("Shaders/UIDissolve");

        /// <summary>
        /// Flies <paramref name="card"/> like a missile: up out of its start, over in an arc and
        /// down into <paramref name="end"/> along a cubic Bézier, its top turned along the path.
        /// </summary>
        private Tween MissileTo(Transform card, Vector3 end, float duration)
        {
            float px = _rootCanvas != null ? _rootCanvas.transform.lossyScale.y : 1f;
            Vector3 p0 = Vector3.zero, p1 = Vector3.zero, p2 = Vector3.zero;
            Vector3 up = Vector3.up * px;
            return DOVirtual
                .Float(0f, 1f, duration, t =>
                {
                    float u = 1f - t;
                    card.position = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * end;
                    Vector3 dir = 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (end - p2);
                    if (dir.sqrMagnitude > 1e-6f)
                        card.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                })
                // Read the start when the flight begins: a staggered card may still be moving.
                .OnStart(() =>
                {
                    p0 = card.position;
                    p1 = p0 + up * _missileLaunchHeight;
                    p2 = end + up * _missileDiveHeight;
                })
                .SetTarget(card);
        }

        #endregion

        #region Card Grant API
        /// <summary>
        /// Shows <paramref name="btn"/> at the center of the battle canvas with a pop scale-in,
        /// holds it so the player can read it, then flies it to <paramref name="targetZone"/>
        /// while shrinking to zero.
        /// <paramref name="onArrival"/> is invoked once the card reaches the zone
        /// (use it to bump the count text and return the button to the pool).
        /// Requests are queued: simultaneous grants play sequentially rather than stacking.
        /// </summary>
        public void AnimateCardGranted(CardButton btn, Transform targetZone, Action onArrival) =>
            QueueShow(btn, done => PlayGrantAnimation(btn, targetZone, onArrival + done));

        /// <summary>
        /// Shows <paramref name="btn"/> in the middle of the screen as a granted card is, then burns it away as an
        /// exhausted one is. <paramref name="onGone"/> is invoked once it has burned (return the button to the pool).
        /// </summary>
        public void AnimateCardRemoved(CardButton btn, Action onGone) =>
            QueueShow(
                btn,
                done =>
                    PopIn(btn, _grantHoldDuration)
                        .OnComplete(() => AnimateDiscardOut(btn, onGone + done, toExhaust: true))
            );

        /// <summary>
        /// Shows <paramref name="before"/> in the middle of the screen and burns it off <paramref name="after"/>, which
        /// is held to be read and then flies to <paramref name="targetZone"/>. <paramref name="onBurned"/> is invoked
        /// once the old card is gone and <paramref name="onArrival"/> once the upgraded one has landed.
        /// </summary>
        public void AnimateCardUpgraded(
            CardButton before,
            CardButton after,
            Transform targetZone,
            Action onBurned,
            Action onArrival
        )
        {
            after.gameObject.SetActive(false);
            QueueShow(
                before,
                done =>
                    PopIn(before, _grantHoldDuration * 0.5f)
                        .OnComplete(() =>
                        {
                            PlaceAtCentre(after);
                            before.transform.SetAsLastSibling(); // the upgraded card waits underneath
                            onBurned += () =>
                                FlyToZone(
                                    DOTween.Sequence().SetLink(gameObject).AppendInterval(_grantHoldDuration),
                                    after,
                                    targetZone,
                                    onArrival + done
                                );
                            AnimateDiscardOut(before, onBurned, toExhaust: true);
                        })
            );
        }

        private void QueueShow(CardButton btn, Action<Action> play)
        {
            // Park the card hidden until its turn in the queue comes up.
            btn.gameObject.SetActive(false);
            _grantQueue.Enqueue((btn, play));
            if (!_grantRunning)
                ProcessGrantQueue().Forget();
        }

        private async UniTaskVoid ProcessGrantQueue()
        {
            _grantRunning = true;
            try
            {
                while (_grantQueue.Count > 0)
                {
                    var (btn, play) = _grantQueue.Dequeue();
                    if (btn == null)
                        continue;

                    var completion = new UniTaskCompletionSource();
                    play(() => completion.TrySetResult());
                    await completion.Task.AttachExternalCancellation(
                        this.GetCancellationTokenOnDestroy()
                    );
                }
            }
            finally
            {
                _grantRunning = false;
            }
        }

        private void PlayGrantAnimation(CardButton btn, Transform targetZone, Action onArrival) =>
            FlyToZone(PopIn(btn, _grantHoldDuration), btn, targetZone, onArrival);

        // Puts a card in the middle of the screen, on top of everything, deaf to the pointer.
        private void PlaceAtCentre(CardButton btn)
        {
            btn.enabled = false;
            if (btn.TryGetComponent<CanvasGroup>(out var cg))
                cg.blocksRaycasts = false;

            var rt = btn.GetComponent<RectTransform>();
            if (_rootCanvas != null)
                btn.transform.SetParent(_rootCanvas.transform, false);
            // A grid (the card picker's) anchors its cards to its corner, and a pooled card keeps that.
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            btn.transform.localScale = Vector3.one;
            btn.gameObject.SetActive(true);
        }

        // Pops a card in at the middle of the screen, then holds it there so the player can read it.
        private Sequence PopIn(CardButton btn, float hold)
        {
            PlaceAtCentre(btn);
            btn.transform.localScale = Vector3.zero;
            return DOTween
                .Sequence()
                .SetLink(gameObject)
                // Scale-in with overshoot (0 → 1.1 → 1.0)
                .Append(
                    btn.transform.DOScale(1.1f, _grantScaleInDuration * 0.8f).SetEase(Ease.Linear)
                )
                .Append(
                    btn.transform.DOScale(1f, _grantScaleInDuration * 0.2f).SetEase(Ease.Linear)
                )
                .AppendCallback(() =>
                {
                    GameLogger.LogInfo(
                        "Card",
                        $"Grant animation holding for '{btn.CardData?.CardName}'",
                        this
                    );
                })
                .AppendInterval(hold);
        }

        // Ends a show by flying the card to its zone while it shrinks (ease-in² = accelerates toward the zone).
        private void FlyToZone(Sequence show, CardButton btn, Transform targetZone, Action onArrival)
        {
            Vector3 endPos = targetZone != null ? targetZone.position : btn.transform.position;
            UITrail trail = null;
            show.AppendCallback(() => trail = StartTrail(btn.transform))
                .Append(MissileTo(btn.transform, endPos, _grantFlyDuration).SetEase(Ease.InQuad))
                .Join(btn.transform.DOScale(0f, _grantFlyDuration))
                .OnComplete(() =>
                {
                    trail?.Stop();
                    btn.gameObject.SetActive(false);
                    btn.transform.localScale = Vector3.one;
                    btn.transform.localRotation = Quaternion.identity;
                    btn.enabled = true;
                    if (btn.TryGetComponent<CanvasGroup>(out var cg))
                        cg.blocksRaycasts = true;
                    GameLogger.LogInfo(
                        "Card",
                        $"Grant animation complete for '{btn.CardData?.CardName}'",
                        this
                    );
                    onArrival?.Invoke();
                });
        }

        #endregion
    }
}
