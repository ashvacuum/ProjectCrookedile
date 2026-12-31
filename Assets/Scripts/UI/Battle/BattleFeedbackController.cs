using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data.Audio;
using Crookedile.Data.Battle;
using Crookedile.Data.VFX;
using Crookedile.Gameplay.Battle;
using Crookedile.Managers;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Subscribes to all battle <see cref="EventBus"/> events and fires the matching
    /// audio + VFX pair from a <see cref="BattleSoundMap"/> ScriptableObject.
    ///
    /// Attach to a dedicated "BattleFeedbackController" GameObject in the battle scene.
    /// Wire <see cref="_soundMap"/> and <see cref="_battleUI"/> in the Inspector.
    ///
    /// All entries in the sound map are optional — a missing entry or null AudioEvent/VFXEvent
    /// is silently ignored, so the game runs without sound until assets are assigned.
    /// </summary>
    public class BattleFeedbackController : BattlePanel, ICardPlayFeedback
    {
        [Header("Data")]
        [Tooltip(
            "ScriptableObject that maps each BattleAudioTrigger to an AudioEvent + VFXEvent pair."
        )]
        [SerializeField]
        private BattleSoundMap _soundMap;

        [Header("Scene References")]
        [Tooltip("Needed to resolve VFX target positions (player slot, enemy slots).")]
        [SerializeField]
        private BattleUI _battleUI;

        [Tooltip("The gallery that throws heckles at the meter in an echo chamber. None = the loss shows without them.")]
        [SerializeField]
        private CrowdStripUI _crowd;

        [Tooltip("The hall behind the crowd, which reacts to every change of Opinion. None = it only shows the mood.")]
        [SerializeField]
        private BattleBackdropUI _backdrop;

        [Tooltip(
            "BattleManager to register card-play VFX callbacks with. "
                + "Found automatically if left unassigned."
        )]
        [SerializeField]
        private BattleManager _battleManager;

        [Header("Floating Text")]
        [Tooltip("Hostility rising / an enemy turning Hostile or Turncoat.")]
        [SerializeField]
        private Color _hostileColor = new Color(0.95f, 0.3f, 0.2f);

        [Tooltip("Hostility falling / an enemy turning Receptive.")]
        [SerializeField]
        private Color _receptiveColor = new Color(0.3f, 0.85f, 0.45f);

        [Tooltip("An enemy settling back into Neutral.")]
        [SerializeField]
        private Color _neutralColor = new Color(0.8f, 0.8f, 0.85f);

        [Tooltip("Color of the 'Blocked' text when Support/Denial fully absorbs a hit.")]
        [SerializeField]
        private Color _blockedColor = new Color(0.7f, 0.7f, 0.75f);

        [Header("Attack Lunge")]
        [Tooltip("How far (canvas units) an attacker's figure darts on a hit: enemies toward the player, the player and a boss toward the meter.")]
        [SerializeField]
        private float _lungeDistance = 60f;

        [Tooltip("Seconds for the whole dart out and back.")]
        [SerializeField]
        private float _lungeDuration = 0.3f;

        [Tooltip("Color of Support/Denial gain/loss numbers shown on the meter.")]
        [FormerlySerializedAs("_shieldColor")]
        [SerializeField]
        private Color _supportColor = new Color(0.4f, 0.6f, 0.9f);

        [Header("Card Play")]
        [Tooltip("Seconds a played card stays in the middle of the screen after its effects land, before it goes to the discard pile.")]
        [SerializeField, Min(0f)]
        private float _playedHoldSeconds = 0.55f;

        [Header("Callouts")]
        [Tooltip("Callout colour when a buff lands (\"+2 Confident\").")]
        [SerializeField]
        private Color _buffColor = new Color(0.45f, 0.9f, 0.5f);

        [Tooltip("Callout colour when a debuff lands (\"+2 Weakened\").")]
        [SerializeField]
        private Color _debuffColor = new Color(1f, 0.42f, 0.35f);

        [Tooltip("Canvas units each further callout on the same target in a burst sits above the last.")]
        [SerializeField, Min(0f)]
        private float _calloutStagger = 64f;

        [Header("Glamour")]
        [Tooltip("Colour of a missed Overpromise repayment's burst and callout.")]
        [SerializeField]
        private Color _overpromiseColor = new Color(0.62f, 0.32f, 0.85f);

        [Tooltip("Sparkles in a Glamour burst at the meter's edge.")]
        [SerializeField, Min(0)]
        private int _sparkles = 14;

        [Tooltip("Canvas units the sparkles fly out from the meter's edge.")]
        [SerializeField, Min(0f)]
        private float _sparkleReach = 130f;

        [Tooltip("Seconds a sparkle lives.")]
        [SerializeField, Min(0.05f)]
        private float _sparkleSeconds = 0.7f;

        [Tooltip("Canvas units across the soft glow that blooms at the meter's edge under a Glamour burst.")]
        [SerializeField, Min(0f)]
        private float _flareSize = 320f;

        private StatusEffectIconMapSO _iconMap;
        private readonly Dictionary<RectTransform, (float time, int count)> _recentCallouts =
            new Dictionary<RectTransform, (float, int)>();

        #region Lifecycle
        private void OnEnable()
        {
            // Register as the card-play VFX implementation — a direct callback handshake,
            // not bus events (game flow must never block on a missed message).
            if (_battleManager == null)
                _battleManager = FindFirstObjectByType<BattleManager>();
            if (_battleManager != null)
                _battleManager.CardPlayFeedback = this;

            On<BattleStartedEvent>(OnBattleStarted);
            On<BattleEndedEvent>(OnBattleEnded);
            On<TurnStartedEvent>(OnTurnStarted);
            On<TurnEndedEvent>(OnTurnEnded);
            On<CardPlayedEvent>(OnCardPlayed);
            On<CardDrawnEvent>(OnCardDrawn);
            On<HostilityCardLaunchedEvent>(OnHostilityCardLaunched);
            On<CardDiscardedEvent>(OnCardDiscarded);
            On<CardExhaustedEvent>(OnCardExhausted);
            On<DamageDealtEvent>(OnDamageDealt);
            On<StatusEffectAppliedEvent>(OnStatusApplied);
            On<EnemyDefeatedEvent>(OnEnemyDefeated);
            On<EnemyActingEvent>(OnEnemyActing);
            On<EnemyIntentDeclaredEvent>(OnEnemyIntentDeclared);
            On<SupportChangedEvent>(OnSupportChanged);
            On<DenialChangedEvent>(OnDenialChanged);
            On<HostilityChangedEvent>(OnHostilityChanged);
            On<OpinionChangedEvent>(OnOpinionChanged);
            On<ActionPointsChangedEvent>(OnAPChanged);
            On<GlamourTickedEvent>(OnGlamourTicked);
            On<RepaymentMissedEvent>(OnRepaymentMissed);
            On<EchoChamberHeckledEvent>(OnEchoChamberHeckled);
            On<CrowdMurmuredEvent>(OnCrowdMurmured);
            On<EnemyAnsweredEvent>(OnEnemyAnswered);
        }

        protected override void OnDisable()
        {
            if (_battleManager != null && ReferenceEquals(_battleManager.CardPlayFeedback, this))
                _battleManager.CardPlayFeedback = null;

            base.OnDisable();
        }

        #endregion

        #region Event Handlers
        private void OnBattleStarted(BattleStartedEvent _) => Play(BattleAudioTrigger.BattleStart);

        private void OnBattleEnded(BattleEndedEvent evt) =>
            Play(
                evt.Result.isVictory
                    ? BattleAudioTrigger.BattleVictory
                    : BattleAudioTrigger.BattleDefeat
            );

        private void OnTurnStarted(TurnStartedEvent evt) =>
            Play(
                evt.IsPlayerTurn
                    ? BattleAudioTrigger.PlayerTurnStart
                    : BattleAudioTrigger.OpponentTurnStart
            );

        private void OnTurnEnded(TurnEndedEvent _)
        {
            // No dedicated trigger for turn-end yet — add an entry to BattleAudioTrigger if needed.
        }

        private void OnCardPlayed(CardPlayedEvent _) => Play(BattleAudioTrigger.CardPlayed);

        private void OnCardDrawn(CardDrawnEvent _) => Play(BattleAudioTrigger.CardDrawn);

        /// <summary>The enemy that turned hostile pays its bonus card: say so on the enemy as the card leaves it.</summary>
        private void OnHostilityCardLaunched(HostilityCardLaunchedEvent evt)
        {
            var slot = _battleUI?.GetEnemySlotTransform(evt.EnemyIndex);
            if (slot == null)
                return;
            Play(BattleAudioTrigger.EnemyBecameHostile, slot);
            FloatingTextManager.Instance?.Show("Hostile: +1 card", slot, _hostileColor);
            ShakeEnemy(slot, 0.6f);
        }

        private void OnCardDiscarded(CardDiscardedEvent _) =>
            Play(BattleAudioTrigger.CardDiscarded);

        private void OnCardExhausted(CardExhaustedEvent _) =>
            Play(BattleAudioTrigger.CardExhausted);

        private void OnDamageDealt(DamageDealtEvent evt)
        {
            var trigger = evt.IsToPlayer
                ? BattleAudioTrigger.DamageDealtToPlayer
                : BattleAudioTrigger.DamageDealtToEnemy;

            // VFX source: attacker's position.
            // Enemy → player: VFX at the attacking enemy's slot.
            // Player → enemy: VFX at the player slot (source of the attack).
            var vfxSource = evt.IsToPlayer
                ? (
                    evt.IsBossSource
                        ? _battleUI?.BossTransform
                        : _battleUI?.GetEnemySlotTransform(evt.SourceEnemyIndex)
                )
                : _battleUI?.PlayerSlotTransform;
            Play(trigger, vfxSource);
            // An enemy at the desk goes for the player: a lunge up at the meter would lift its figure off the desk.
            if (evt.IsToPlayer && !evt.IsBossSource)
                Lunge(_battleUI?.GetEnemyFigure(evt.SourceEnemyIndex), _battleUI?.PlayerSlotTransform);
            else
                Lunge(vfxSource, _battleUI?.MeterTransform);

            // No damage number: nothing has HP. The meter's own motion (OnOpinionChanged) is the
            // readout; a player-targeted enemy just gets a light "you addressed me" tell.
            if (!evt.IsToPlayer)
                ReactOnEnemy(evt.TargetEnemyIndex);

            // The one case the meter can't show: Support/Denial ate the whole shift.
            if (evt.Applied == 0 && evt.Absorbed > 0)
                FloatingTextManager.Instance?.Show(
                    "Blocked",
                    _battleUI?.MeterTransform,
                    _blockedColor
                );
        }

        /// <summary>
        /// Every Opinion move, whatever caused it (cards, enemy moves, echo decay, conversion
        /// bursts): meter impact plus the OpinionRaised/Lowered cue sparking at the fill's edge.
        /// </summary>
        private void OnOpinionChanged(OpinionChangedEvent evt)
        {
            var meter = _battleUI?.OpinionMeter;
            if (meter == null || evt.NewValue == evt.OldValue)
                return;
            if (_heckledFrame == Time.frameCount && evt.NewValue < evt.OldValue)
            {
                // The audience's loss: HeckleLands shows it, one heckle at a time.
                _heckledFrame = -1;
                meter.HoldBack(evt.OldValue - evt.NewValue);
                return;
            }
            meter.Kick(evt.OldValue, evt.NewValue, evt.MaxValue);
            _backdrop?.React(evt.NewValue - evt.OldValue, evt.MaxValue);
            PlayAtWorld(
                evt.NewValue > evt.OldValue
                    ? BattleAudioTrigger.OpinionRaised
                    : BattleAudioTrigger.OpinionLowered,
                meter.EdgeWorldPosition(evt.NewValue, evt.MaxValue)
            );
        }

        /// <summary>
        /// Shows who attacked: the attacker's figure darts toward the target and snaps back.
        /// </summary>
        private void Lunge(RectTransform attacker, RectTransform target)
        {
            if (attacker == null || target == null || attacker.parent == null)
                return;
            var dir = (target.position - attacker.position).normalized;
            var offset = attacker.parent.InverseTransformVector(dir).normalized * _lungeDistance;
            attacker.DOComplete();
            attacker
                .DOPunchPosition(offset, _lungeDuration, vibrato: 0, elasticity: 0f)
                .SetLink(attacker.gameObject);
        }

        /// <summary>
        /// Light "you addressed me" tell on a player-targeted enemy — a small scale punch. The
        /// enemy isn't being depleted (the meter is), so this stays subtle, not a damage hit.
        /// </summary>
        private void ReactOnEnemy(int enemyIndex)
        {
            var slot = _battleUI?.GetEnemyFigure(enemyIndex);
            if (slot == null)
                return;
            slot.DOComplete();
            slot.DOPunchScale(Vector3.one * 0.08f, 0.2f, vibrato: 6, elasticity: 0.5f)
                .SetLink(slot.gameObject);
        }

        private void OnStatusApplied(StatusEffectAppliedEvent evt)
        {
            var target = evt.IsToPlayer ? _battleUI?.PlayerSlotTransform : _battleUI?.GetEnemySlotTransform(evt.EnemyIndex);
            Play(BattleAudioTrigger.StatusEffectApplied, evt.IsToPlayer ? target : null);
            // Name what landed on whom: "+2 Flustered" over the target, coloured buff or debuff.
            if (evt.Stacks <= 0 || evt.Behavior == null || target == null)
                return;
            Callout($"+{evt.Stacks} {evt.Behavior.DisplayName}", target, evt.Behavior.IsDebuff ? _debuffColor : _buffColor);
        }

        /// <summary>
        /// The turn-start Glamour push gets its own look, so the meter's jump reads as Glamour's: a burst of Glamour
        /// sparkles at the fill's edge and a "+N Glamour" callout.
        /// </summary>
        private void OnGlamourTicked(GlamourTickedEvent evt)
        {
            var meter = _battleUI?.OpinionMeter;
            if (evt.Opinion <= 0 || meter == null)
                return;
            Burst(meter.GlamourColor);
            Callout($"+{evt.Opinion} Glamour", meter.AnchorTransform, Color.white, AtFillEdge(), meter.GlamourColor);
        }

        /// <summary>A missed Overpromise repayment costs Opinion at turn start: its own burst and callout.</summary>
        private void OnRepaymentMissed(RepaymentMissedEvent evt)
        {
            if (evt.OpinionLost <= 0)
                return;
            Burst(_overpromiseColor);
            Callout($"-{evt.OpinionLost} Overpromise", _battleUI?.MeterTransform, Color.white, AtFillEdge(), _overpromiseColor);
        }

        // Canvas units a heckle's number drops below the other meter callouts, to clear the echo chamber tag.
        private const float BelowEchoTag = 50f;

        // The frame the audience heckled in: the Opinion lost right after is carried by their heckles.
        private int _heckledFrame = -1;

        // At the meter, not over the enemy: "+2 Crowd Murmurs" may still be showing there. The enemy just stirs.
        private void OnCrowdMurmured(CrowdMurmuredEvent evt)
        {
            var meter = _battleUI?.OpinionMeter;
            if (meter != null)
                Callout($"-{evt.Amount} Crowd Murmurs", meter.AnchorTransform, Color.white, AtFillEdge(), meter.MurmurColor);
            ReactOnEnemy(evt.EnemyIndex);
        }

        // At the meter like the murmurs, green for an enemy who agrees and red for one who doesn't.
        private void OnEnemyAnswered(EnemyAnsweredEvent evt)
        {
            bool agrees = evt.Amount > 0;
            Callout(
                agrees ? $"+{evt.Amount} Agreeable" : $"{evt.Amount} Disagreeable",
                _battleUI?.MeterTransform,
                Color.white,
                AtFillEdge(),
                agrees ? _receptiveColor : _hostileColor
            );
            ReactOnEnemy(evt.EnemyIndex);
        }

        private void OnEchoChamberHeckled(EchoChamberHeckledEvent evt)
        {
            var meter = _battleUI?.OpinionMeter;
            var battle = Battle;
            if (_crowd == null || meter == null || battle == null)
                return;
            _heckledFrame = Time.frameCount;
            _crowd.ThrowHeckles(meter.EdgeWorldPosition(battle.CurrentOpinion, battle.MaxOpinion), evt.Hits, HeckleLands);
        }

        private void HeckleLands(int hit)
        {
            var meter = _battleUI?.OpinionMeter;
            var battle = Battle;
            if (meter == null || battle == null)
                return;
            meter.Land(hit);
            _backdrop?.React(-hit, battle.MaxOpinion);
            PlayAtWorld(BattleAudioTrigger.OpinionLowered, meter.EdgeWorldPosition(battle.CurrentOpinion, battle.MaxOpinion));
            Callout($"-{hit}", _battleUI.MeterTransform, Color.white, AtFillEdge() + Vector2.down * BelowEchoTag, _hostileColor);
        }

        // Floating text over a target; a second callout on the same target in quick succession sits above the first.
        private void Callout(string text, RectTransform target, Color color, Vector2 offset = default, Color? glow = null)
        {
            if (target == null)
                return;
            int count = _recentCallouts.TryGetValue(target, out var recent) && Time.time - recent.time < 0.5f
                ? recent.count + 1
                : 0;
            _recentCallouts[target] = (Time.time, count);
            FloatingTextManager.Instance?.Show(text, target, color, offset + Vector2.up * (count * _calloutStagger), glow);
        }

        // From the meter's centre to just under the fill's edge, in canvas units, so a meter callout sits where the
        // fill moved and clear of the meter's title.
        private Vector2 AtFillEdge()
        {
            var meter = _battleUI?.OpinionMeter;
            var anchor = _battleUI?.MeterTransform;
            var battle = Battle;
            if (meter == null || anchor == null || anchor.parent == null || battle == null)
                return Vector2.zero;
            Vector3 edge = meter.EdgeWorldPosition(battle.CurrentOpinion, battle.MaxOpinion);
            Vector2 local = anchor.parent.InverseTransformVector(edge - anchor.position);
            return new Vector2(local.x, local.y - 90f);
        }

        // Glamour sparkles fly out from the meter fill's edge and fade.
        // ponytail: a dozen tweened Images per burst, once a turn; a pooled particle system if bursts get frequent.
        private void Burst(Color color)
        {
            var meter = _battleUI?.OpinionMeter;
            var battle = Battle;
            if (meter == null || battle == null || _sparkles <= 0)
                return;
            var canvas = meter.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null)
                return;
            Sprite sprite = IconMap() != null && _iconMap.TryGet("glamour", out Sprite icon, out _) ? icon : null;
            Vector3 edge = meter.EdgeWorldPosition(battle.CurrentOpinion, battle.MaxOpinion);
            Flare(canvas, edge, color);
            for (int i = 0; i < _sparkles; i++)
            {
                var go = new GameObject("Glamour Sparkle", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(canvas.transform, false);
                rect.position = edge;
                rect.sizeDelta = Vector2.one * Random.Range(18f, 34f);
                var image = go.GetComponent<UnityEngine.UI.Image>();
                image.sprite = sprite;
                // The Glamour gem keeps its own colours, tinted toward the burst's.
                image.color = sprite != null ? Color.Lerp(Color.white, color, 0.4f) : color;
                image.raycastTarget = false;
                float angle = (i / (float)_sparkles + Random.Range(-0.03f, 0.03f)) * Mathf.PI * 2f;
                Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _sparkleReach * Random.Range(0.6f, 1f);
                rect.localScale = Vector3.zero;
                DOTween
                    .Sequence()
                    .Join(rect.DOAnchorPos(rect.anchoredPosition + way, _sparkleSeconds).SetEase(Ease.OutCubic))
                    .Join(rect.DOScale(1f, _sparkleSeconds * 0.25f).SetEase(Ease.OutBack))
                    .Join(rect.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-180f, 180f)), _sparkleSeconds))
                    .Insert(_sparkleSeconds * 0.45f, image.DOFade(0f, _sparkleSeconds * 0.55f))
                    .SetLink(go)
                    .OnComplete(() => Destroy(go));
            }
        }

        // A soft glow that blooms at the fill's edge and fades, under the sparkles.
        private void Flare(Canvas canvas, Vector3 at, Color color)
        {
            var go = new GameObject("Glamour Flare", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.position = at;
            rect.sizeDelta = Vector2.one * _flareSize;
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = SoftDot();
            image.color = new Color(color.r, color.g, color.b, 0.9f);
            image.raycastTarget = false;
            rect.localScale = Vector3.one * 0.3f;
            DOTween
                .Sequence()
                .Join(rect.DOScale(1.4f, _sparkleSeconds).SetEase(Ease.OutCubic))
                .Join(image.DOFade(0f, _sparkleSeconds).SetEase(Ease.InQuad))
                .SetLink(go)
                .OnComplete(() => Destroy(go));
        }

        private static Sprite _softDot;

        // A white dot that fades smoothly to clear at its rim: the glow's shape.
        private static Sprite SoftDot()
        {
            if (_softDot != null)
                return _softDot;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(1f - d, 2f));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            _softDot = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return _softDot;
        }

        private StatusEffectIconMapSO IconMap() =>
            _iconMap != null ? _iconMap : _iconMap = Resources.Load<StatusEffectIconMapSO>("StatusEffectIconMap");

        private void OnEnemyDefeated(EnemyDefeatedEvent evt) =>
            Play(
                BattleAudioTrigger.EnemyDefeated,
                _battleUI?.GetEnemySlotTransform(evt.EnemyIndex)
            );

        private void OnEnemyActing(EnemyActingEvent evt)
        {
            // Non-blocking: the move resolves on the same frame.
            var vfx = evt.Move?.MoveVFX;
            if (vfx == null)
                return;
            foreach (var anchor in AnchorsFor(vfx, _battleUI?.PlayerSlotTransform))
                VFXManager.Instance?.Play(vfx, anchor);
        }

        /// <summary>
        /// Resolves a card/move VFX's <see cref="VFXAnchor"/> to the spots it plays at.
        /// A null entry plays at the VFX canvas root (screen center).
        /// </summary>
        private List<RectTransform> AnchorsFor(VFXEvent vfx, RectTransform target)
        {
            switch (vfx.Anchor)
            {
                case VFXAnchor.OpinionMeter:
                    return new List<RectTransform> { _battleUI?.MeterTransform };
                case VFXAnchor.Player:
                    return new List<RectTransform> { _battleUI?.PlayerSlotTransform };
                case VFXAnchor.ScreenCenter:
                    return new List<RectTransform> { null };
                case VFXAnchor.EveryEnemy:
                    var slots = new List<RectTransform>();
                    var enemies = _battleManager?.Enemies;
                    for (int i = 0; enemies != null && i < enemies.Count; i++)
                    {
                        var slot = enemies[i].IsDefeated
                            ? null
                            : _battleUI?.GetEnemySlotTransform(i);
                        if (slot != null)
                            slots.Add(slot);
                    }
                    return slots.Count > 0 ? slots : new List<RectTransform> { target };
                default:
                    return new List<RectTransform> { target };
            }
        }

        /// <summary>
        /// <see cref="ICardPlayFeedback"/> implementation — called directly by
        /// <c>BattleManager.PlayCard</c>. Spawns the card's VFX, fires the hit-frame
        /// callback through the animation, and completes the returned task when the
        /// animation ends. If the VFX fails to spawn, the callback fires and the task
        /// completes immediately so the battle is never left blocked.
        /// </summary>
        public async Cysharp.Threading.Tasks.UniTask PlayCardVFX(
            Crookedile.Data.Cards.CardData card,
            System.Action onApplyEffects
        )
        {
            // The card lands in the middle of the screen first, its effects play there, then it holds a beat before
            // it leaves for the discard pile.
            float present = CardFlyAnimator.Instance != null ? CardFlyAnimator.Instance.PresentDuration : 0f;
            if (present > 0f)
                await Cysharp.Threading.Tasks.UniTask.Delay(System.TimeSpan.FromSeconds(present), cancellationToken: destroyCancellationToken);
            await CardVFX(card, onApplyEffects);
            if (_playedHoldSeconds > 0f)
                await Cysharp.Threading.Tasks.UniTask.Delay(System.TimeSpan.FromSeconds(_playedHoldSeconds), cancellationToken: destroyCancellationToken);
        }

        // The card's VFX, firing its effects on the hit frame; with no VFX the effects land at once.
        private Cysharp.Threading.Tasks.UniTask CardVFX(Crookedile.Data.Cards.CardData card, System.Action onApplyEffects)
        {
            if (card.CardVFX == null)
            {
                onApplyEffects?.Invoke();
                return Cysharp.Threading.Tasks.UniTask.CompletedTask;
            }
            // Target anchor = the last-targeted enemy slot, else the card's origin rect.
            var anchors = AnchorsFor(
                card.CardVFX,
                EnemySlotUI.LastTargetedRect ?? CardButton.LastPlayedRect
            );

            // The first copy owns hit timing; any others (EveryEnemy) are cosmetic.
            var completion = new Cysharp.Threading.Tasks.UniTaskCompletionSource();
            var vfx = VFXManager.Instance?.PlayAndSetInstance(
                card.CardVFX,
                anchors[0],
                new BattleVFXContext
                {
                    OnApplyEffects = onApplyEffects,
                    OnComplete = () => completion.TrySetResult(),
                }
            );

            if (vfx == null)
            {
                onApplyEffects?.Invoke();
                completion.TrySetResult();
            }
            else
                for (int i = 1; i < anchors.Count; i++)
                    VFXManager.Instance.Play(card.CardVFX, anchors[i]);

            return completion.Task;
        }

        private void OnEnemyIntentDeclared(EnemyIntentDeclaredEvent evt) =>
            Play(
                BattleAudioTrigger.EnemyIntentDeclared,
                _battleUI?.GetEnemySlotTransform(evt.EnemyIndex)
            );

        // Support and Denial both live on the meter (rendered as bar segments), so their
        // gain/loss feedback anchors to the meter — not a player/enemy slot — just like the
        // Opinion numbers that move it.
        private void OnSupportChanged(SupportChangedEvent evt) =>
            SupportFeedback(evt.OldValue, evt.NewValue, evt.IsDecay);

        private void OnDenialChanged(DenialChangedEvent evt) =>
            SupportFeedback(evt.OldValue, evt.NewValue, evt.IsDecay);

        private void SupportFeedback(int oldValue, int newValue, bool isDecay)
        {
            // Ambient turn-start expiry is not an attack — no sting, no number.
            if (isDecay)
                return;
            var meter = _battleUI?.MeterTransform;
            Play(
                newValue > oldValue
                    ? BattleAudioTrigger.SupportGained
                    : BattleAudioTrigger.SupportLost,
                meter
            );
            int delta = newValue - oldValue;
            if (delta != 0)
                FloatingTextManager.Instance?.Show(
                    (delta > 0 ? "+" : "") + delta,
                    meter,
                    _supportColor
                );
        }

        private void OnHostilityChanged(HostilityChangedEvent evt)
        {
            // Player hostility (index -1) has no enemy slot to anchor the cue to.
            int delta = evt.NewValue - evt.OldValue;
            var enemies = _battleManager?.Enemies;
            if (evt.EnemyIndex < 0 || delta == 0 || enemies == null || evt.EnemyIndex >= enemies.Count)
                return;

            var slot = _battleUI?.GetEnemySlotTransform(evt.EnemyIndex);
            int zone = enemies[evt.EnemyIndex].Stats.NeutralZone;
            int was = Stance(evt.OldValue, zone);
            int now = Stance(evt.NewValue, zone);
            string amount = delta.ToString("+0;-0");

            if (was == now)
            {
                Play(BattleAudioTrigger.EnemyHostilityChanged, slot);
                FloatingTextManager.Instance?.Show(
                    amount,
                    slot,
                    delta > 0 ? _hostileColor : _receptiveColor
                );
                return;
            }

            // Stance flip — the moment the room changes. One label (word + amount) so a
            // Turncoat doesn't stack a second "Hostile!" on top of itself.
            var (trigger, word, color) =
                now > 0
                    ? was < 0
                        ? (BattleAudioTrigger.EnemyTurncoat, "Turncoat!", _hostileColor)
                        : (BattleAudioTrigger.EnemyBecameHostile, "Hostile!", _hostileColor)
                : now < 0 ? (BattleAudioTrigger.EnemyBecameReceptive, "Receptive!", _receptiveColor)
                : (BattleAudioTrigger.EnemyBecameNeutral, "Neutral", _neutralColor);
            Play(trigger, slot);
            FloatingTextManager.Instance?.Show($"{word} {amount}", slot, color);
            ShakeEnemy(_battleUI?.GetEnemyFigure(evt.EnemyIndex), trigger == BattleAudioTrigger.EnemyTurncoat ? 1f : 0.6f);
        }

        /// <summary>Same rule as <c>BattleStats.IsHostile/IsReceptive</c>: 1 / -1 / 0 (neutral).</summary>
        private static int Stance(int hostility, int neutralZone) =>
            hostility > neutralZone ? 1
            : hostility < -neutralZone ? -1
            : 0;

        /// <summary>Rotation shake and scale punch on the enemy's figure; its desk stays put.</summary>
        private static void ShakeEnemy(RectTransform figure, float strength)
        {
            if (figure == null)
                return;
            figure.DOComplete();
            figure
                .DOShakeRotation(0.45f, new Vector3(0f, 0f, 14f * strength), vibrato: 14)
                .SetLink(figure.gameObject);
            figure.DOPunchScale(Vector3.one * 0.18f * strength, 0.45f, vibrato: 8).SetLink(figure.gameObject);
        }

        private void OnAPChanged(ActionPointsChangedEvent evt)
        {
            // Only fire for player AP changes (enemies have 0 AP; filter noise).
            if (!evt.IsPlayer)
                return;
            Play(
                evt.NewValue > evt.OldValue
                    ? BattleAudioTrigger.APGained
                    : BattleAudioTrigger.APSpent
            );
        }

        #endregion

        #region Core Play Helper
        /// <summary>
        /// Looks up the trigger in the sound map and fires audio + VFX.
        /// All null checks are internal — safe to call when map or entries are unassigned.
        /// </summary>
        private void Play(BattleAudioTrigger trigger, RectTransform target = null)
        {
            if (_soundMap == null)
                return;
            if (!_soundMap.TryGet(trigger, out var entry))
                return;

            entry.Sound?.Play();

            if (entry.Visual != null)
            {
                if (target != null)
                    VFXManager.Instance?.Play(entry.Visual, target);
                else
                    VFXManager.Instance?.Play(entry.Visual, (RectTransform)null);
            }
        }

        /// <summary><see cref="Play"/> at a world point instead of a UI element.</summary>
        private void PlayAtWorld(BattleAudioTrigger trigger, Vector3 worldPos)
        {
            if (_soundMap == null || !_soundMap.TryGet(trigger, out var entry))
                return;
            entry.Sound?.Play();
            if (entry.Visual != null)
                VFXManager.Instance?.PlayAtWorld(entry.Visual, worldPos);
        }

        #endregion
    }
}
