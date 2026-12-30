using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Offers every battle event to the passives that listen for it: the run's allies', the player's cards' and the
    /// enemies'. Each <see cref="BattlePassive"/> decides for itself whether it fires. Call <see cref="Dispose"/> when
    /// the battle ends.
    /// </summary>
    public class PassiveResolver : IDisposable
    {
        private readonly IReadOnlyList<BattlePassive> _runPassives;
        private readonly IReadOnlyDictionary<BattlePassive, AllyData> _allyByPassive;
        private readonly BattleStats _playerStats;
        private DeckManager _deck;
        private Func<float> _getOpinionPercentage;

        private int _playerTurnNumber = 0;

        #region BattlePassive collection
        private readonly List<BattlePassive> _allPassives;

        // By the type of event their trigger listens for, so an event nothing listens for costs a lookup.
        private readonly Dictionary<Type, List<BattlePassive>> _passivesByEvent =
            new Dictionary<Type, List<BattlePassive>>();

        // The card each card passive is printed on, so its effects can act on it (MoveOwnerCardEffect).
        private readonly Dictionary<BattlePassive, CardData> _ownerByPassive =
            new Dictionary<BattlePassive, CardData>();

        // The enemy each enemy passive belongs to: it answers that enemy's events and acts as that enemy.
        // ponytail: two living copies of one enemy share its passives' fire counts. Clone EnemyData.Passives per
        // EnemyController if a minion that comes in pairs ever needs one.
        private readonly Dictionary<BattlePassive, EnemyController> _ownerEnemyByPassive =
            new Dictionary<BattlePassive, EnemyController>();

        private readonly EffectResolver _effectResolver;
        private IReadOnlyList<EnemyController> _enemies;
        private StatusEffectManager _playerStatusEffects;

        #endregion

        // One per EventBus subscription, for Dispose.
        private readonly List<Action> _unsubscribers = new List<Action>();

        private BattleManager _battleManager;

        #region Constructor

        /// <param name="runPassives">The allies' passives.</param>
        /// <param name="allyByPassive">The ally each run passive belongs to, for <see cref="AllyPassiveFiredEvent"/>.</param>
        public PassiveResolver(
            BattleStats playerStats,
            EffectResolver effectResolver,
            IReadOnlyList<EnemyController> enemies = null,
            StatusEffectManager playerStatusEffects = null,
            Func<float> getOpinionPercentage = null,
            BattleManager battleManager = null,
            IReadOnlyList<BattlePassive> runPassives = null,
            IReadOnlyDictionary<BattlePassive, AllyData> allyByPassive = null
        )
        {
            _playerStats = playerStats;
            _effectResolver = effectResolver;
            _enemies = enemies ?? Array.Empty<EnemyController>();
            _playerStatusEffects = playerStatusEffects;
            _getOpinionPercentage = getOpinionPercentage ?? (() => 0f);
            _battleManager = battleManager;
            _runPassives = runPassives;
            _allyByPassive = allyByPassive;
            _allPassives = new List<BattlePassive>();

            SubscribeToBattleEvents();
        }

        #endregion

        #region EventBus wiring

        private void Subscribe<T>()
            where T : struct, IGameEvent
        {
            Action<T> handler = e => DispatchEvent(e);
            EventBus.Subscribe(handler);
            _unsubscribers.Add(() => EventBus.Unsubscribe(handler));
        }

        /// <summary>
        /// A trigger can only hear an event listed here. <see cref="FireBattleStart"/> dispatches BattleStartedEvent itself,
        /// once the opening hand is dealt.
        /// </summary>
        private void SubscribeToBattleEvents()
        {
            Subscribe<TurnStartedEvent>();
            Subscribe<TurnEndedEvent>();
            Subscribe<BattleEndedEvent>();

            Subscribe<CardPlayedEvent>();
            Subscribe<CardPlayResolvedEvent>();
            Subscribe<CardReplayedEvent>();
            Subscribe<CardDrawnEvent>();
            Subscribe<CardDiscardedEvent>();
            Subscribe<CardExhaustedEvent>();
            Subscribe<CardRetainedEvent>();
            Subscribe<CardRecoveredEvent>();
            Subscribe<CardUpgradedEvent>();
            Subscribe<AllowanceRanOutEvent>();
            Subscribe<OwedCardPlayedEvent>();
            Subscribe<GlamourSpentEvent>();
            Subscribe<GlamourGainedEvent>();
            Subscribe<RepaymentMissedEvent>();
            Subscribe<RepaymentKeptEvent>();

            Subscribe<DamageDealtEvent>();
            Subscribe<OpinionLostEvent>();
            Subscribe<StatusEffectAppliedEvent>();
            Subscribe<SupportChangedEvent>();
            Subscribe<DenialChangedEvent>();

            Subscribe<EnemyDefeatedEvent>();
            Subscribe<EnemySummonedEvent>();
            Subscribe<EnemyActingEvent>();

            Subscribe<HostilityChangedEvent>();
            Subscribe<EnemyBecameHostileEvent>();
            Subscribe<EnemyBecameReceptiveEvent>();
            Subscribe<EnemyNeutralizedEvent>();
            Subscribe<EnemyMaxedHostilityEvent>();
            Subscribe<EnemyMaxedReceptiveEvent>();
            Subscribe<EnemyConvertedEvent>();
            Subscribe<FanaticDisillusionedEvent>();
        }

        /// <summary>Stops listening. Call when the battle ends.</summary>
        public void Dispose()
        {
            foreach (var unsubscribe in _unsubscribers)
                unsubscribe();
            _unsubscribers.Clear();
        }

        #endregion

        #region Registration

        /// <summary>Collects the battle's passives (allies', cards', enemies') and resets each for the battle.</summary>
        private void RegisterCardPassives(DeckManager deck)
        {
            _allPassives.Clear();
            _ownerByPassive.Clear();
            _ownerEnemyByPassive.Clear();
            _temporaryPassives.Clear();
            _untilNextTurnPassives.Clear();

            if (_runPassives != null)
            {
                foreach (var bp in _runPassives)
                    if (bp != null)
                        _allPassives.Add(bp);
            }

            if (deck != null)
            {
                var zones = new IReadOnlyList<CardData>[]
                {
                    deck.DrawPile,
                    deck.Hand,
                    deck.DiscardPile,
                };
                foreach (var zone in zones)
                {
                    foreach (var card in zone)
                    {
                        // A Policy's passives wait for it to be played (ActivateCardPassives).
                        if (card == null || card.IsActivatedPassive)
                            continue;
                        var cardPassives = card.GetPassives();
                        if (cardPassives == null)
                            continue;
                        foreach (var bp in cardPassives)
                        {
                            if (bp == null)
                                continue;
                            _allPassives.Add(bp);
                            _ownerByPassive[bp] = card;
                        }
                    }
                }
            }

            if (_enemies != null)
            {
                foreach (var enemy in _enemies)
                {
                    var enemyPassives = enemy?.EnemyData?.Passives;
                    if (enemyPassives == null)
                        continue;
                    foreach (var bp in enemyPassives)
                    {
                        if (bp == null)
                            continue;
                        _allPassives.Add(bp);
                        _ownerEnemyByPassive[bp] = enemy;
                    }
                }
            }

            _passivesByEvent.Clear();
            foreach (var bp in _allPassives)
                BucketPassive(bp);

            GameLogger.LogInfo<PassiveResolver>(
                $"Registered {_allPassives.Count} BattlePassive(s) for this battle."
            );
        }

        // Passives granted "this turn" by GrantTurnPassiveEffect — removed at player turn end.
        private readonly List<BattlePassive> _temporaryPassives = new List<BattlePassive>();

        // Passives granted "until your next turn" — they also cover the enemy turn, and are
        // removed at the start of the next player turn.
        private readonly List<BattlePassive> _untilNextTurnPassives = new List<BattlePassive>();

        /// <summary>
        /// Registers a passive until the end of the current player turn ("Whenever X this
        /// turn, do Y" cards), or with <paramref name="untilNextTurn"/> until the start of the
        /// next player turn, so it also sees the enemy turn. Playing the granting card again
        /// re-registers the same instance — it then fires once per registration per event.
        /// </summary>
        public void ActivateTemporaryPassive(
            BattlePassive bp,
            CardData ownerCard = null,
            bool untilNextTurn = false
        )
        {
            if (bp == null)
                return;
            (untilNextTurn ? _untilNextTurnPassives : _temporaryPassives).Add(bp);
            _allPassives.Add(bp);
            if (ownerCard != null)
                _ownerByPassive[bp] = ownerCard;
            BucketPassive(bp);
            GameLogger.LogInfo<PassiveResolver>($"Temporary passive active this turn: {bp.Name}");
        }

        /// <summary>Removes all this-turn passives. Called at player turn end.</summary>
        public void ClearTemporaryPassives() => Unregister(_temporaryPassives, "turn-scoped");

        /// <summary>Removes all until-your-next-turn passives. Called at player turn start.</summary>
        public void ClearUntilNextTurnPassives() =>
            Unregister(_untilNextTurnPassives, "until-next-turn");

        private void Unregister(List<BattlePassive> passives, string scope)
        {
            if (passives.Count == 0)
                return;
            foreach (var bp in passives)
            {
                _allPassives.Remove(bp);
                var eventType = bp.Trigger?.EventType;
                if (eventType != null && _passivesByEvent.TryGetValue(eventType, out var bucket))
                    bucket.Remove(bp);
            }
            GameLogger.LogInfo<PassiveResolver>($"Cleared {passives.Count} {scope} passive(s)");
            passives.Clear();
        }

        /// <summary>Resets a passive for this battle and files it under its trigger's event type.</summary>
        private void BucketPassive(BattlePassive bp)
        {
            bp.ResetForBattle();

            var eventType = bp.Trigger?.EventType;
            if (eventType == null)
                return; // a passive with no trigger can never fire — leave it unbucketed

            if (!_passivesByEvent.TryGetValue(eventType, out var bucket))
            {
                bucket = new List<BattlePassive>();
                _passivesByEvent[eventType] = bucket;
            }
            bucket.Add(bp);
        }

        /// <summary>Switches a played Policy's passives on for the rest of the battle.</summary>
        public void ActivateCardPassives(CardData card)
        {
            var passives = card?.GetPassives();
            if (passives == null)
                return;

            int added = 0;
            foreach (var bp in passives)
            {
                if (bp == null)
                    continue;
                _allPassives.Add(bp);
                _ownerByPassive[bp] = card;
                BucketPassive(bp);
                added++;
            }

            if (added > 0)
                GameLogger.LogInfo<PassiveResolver>(
                    $"Activated {added} passive(s) from '{card.CardName}'."
                );
        }

        #endregion

        #region Dispatch

        // Dispatches under way inside one another. The outermost one is a whole chain reaction: an event, the
        // passives it set off, the passives those set off, and so on.
        private int _dispatchDepth;

        /// <summary>
        /// Offers <paramref name="evt"/> to every passive that listens for it.
        /// A chain reaction that never ends is broken by <see cref="EventBus.MaxPublishDepth"/>.
        /// </summary>
        private void DispatchEvent<T>(T evt)
            where T : struct, IGameEvent
        {
            if (_effectResolver == null)
                return;

            if (
                !_passivesByEvent.TryGetValue(typeof(T), out var bucket)
                || bucket == null
                || bucket.Count == 0
            )
                return;

            var evtCtx = new PassiveEventContext(evt);
            var evalCtx = new PassiveEvaluationContext(
                _playerStats,
                _deck,
                _enemies,
                _playerStatusEffects,
                _playerTurnNumber,
                evtCtx,
                _getOpinionPercentage(),
                _battleManager
            );

            int eventEnemyIndex = ExtractEnemyIndex(evtCtx);

            if (_dispatchDepth++ == 0)
                _battleManager?.OnPassiveChainStarted();
            try
            {
                DispatchToBucket(bucket, evtCtx, evalCtx, eventEnemyIndex).Forget();
            }
            finally
            {
                if (--_dispatchDepth == 0)
                    _battleManager?.OnPassiveChainEnded();
            }
        }

        /// <summary>
        /// Runs every passive in <paramref name="bucket"/> against the event. Indexed (not foreach)
        /// because an effect can register a turn-scoped passive mid-dispatch
        /// (<c>ActivateTemporaryPassive</c>); appending to the list being enumerated would throw.
        /// A passive appended during this loop simply also fires for this event.
        ///
        /// At the battle's start and at a turn's start each passive waits for the card choice before it,
        /// so every choice offers the cards as the last answer left them. Any other event comes in the
        /// middle of something that goes on without waiting, so its passives fire straight through,
        /// except that effects listed after a passive's own card choice, and the passives behind it, wait.
        /// </summary>
        private async UniTaskVoid DispatchToBucket(
            List<BattlePassive> bucket,
            PassiveEventContext evtCtx,
            PassiveEvaluationContext evalCtx,
            int eventEnemyIndex
        )
        {
            bool waitsForChoices =
                _battleManager != null
                && (evtCtx.Is<BattleStartedEvent>() || evtCtx.Is<TurnStartedEvent>());

            for (int i = 0; i < bucket.Count; i++)
            {
                var passive = bucket[i];
                if (passive == null)
                    continue;

                if (_ownerEnemyByPassive.TryGetValue(passive, out var ownerEnemy))
                {
                    // Enemy-owned passive: self-filter to its own events when the event names an
                    // enemy at all (events with no EnemyIndex, e.g. CardPlayedEvent, fire for
                    // every enemy that listens for them).
                    if (eventEnemyIndex >= 0 && eventEnemyIndex != ownerEnemy.Stats.OwnerEnemyIndex)
                        continue;

                    var enemyExecCtx = _effectResolver.CreateEnemyPassiveContext(ownerEnemy);
                    EnrichContextFromEvent(evtCtx, enemyExecCtx);
                    enemyExecCtx.TriggeringEnemyIndex = eventEnemyIndex;
                    evalCtx.OwnerCard = null;
                    await passive.TryFire(evtCtx, evalCtx, enemyExecCtx);
                    if (waitsForChoices)
                        await _battleManager.CardChoiceAnswered();
                    continue;
                }

                // Fresh execution context per passive prevents state bleed between passives.
                // Enrich it with values from the triggering event so passive effects can use
                // AmountSource (e.g. LastDamageDealt for lifesteal-style passives).
                var execCtx = _effectResolver.CreateContext(isPlayerCard: true);
                EnrichContextFromEvent(evtCtx, execCtx);
                // Card-sourced passives know their owning card (null for origin/ally passives).
                _ownerByPassive.TryGetValue(passive, out var ownerCard);
                execCtx.OwnerCard = ownerCard;
                evalCtx.OwnerCard = ownerCard;
                // The enemy the event happened to — resolved by TargetType.TriggeringEnemy.
                execCtx.TriggeringEnemyIndex = eventEnemyIndex;
                // The card the event names — the target of TriggeringCard effects.
                execCtx.TriggeringCard = evtCtx.GetCard();
                // Bracket a card passive so listeners (the playtest report) can credit what it
                // does to the card that installed it. Notification only.
                if (ownerCard != null)
                    EventBus.Publish(
                        new CardPassiveFiringEvent { Card = ownerCard, Starting = true }
                    );
                bool fired = await passive.TryFire(evtCtx, evalCtx, execCtx);
                if (fired && _allyByPassive != null && _allyByPassive.TryGetValue(passive, out var ally))
                    EventBus.Publish(new AllyPassiveFiredEvent { Ally = ally });
                if (waitsForChoices)
                    await _battleManager.CardChoiceAnswered();
                // "Exhaust" in a card's own passive exhausts it from hand, as a play would
                // (ponytail: hand only; a card elsewhere stays put until a zone-aware exhaust exists).
                if (execCtx.ShouldExhaust && ownerCard != null && _deck != null && _deck.IsCardInHand(ownerCard))
                    _deck.ExhaustCard(ownerCard);
                if (ownerCard != null)
                    EventBus.Publish(
                        new CardPassiveFiringEvent { Card = ownerCard, Starting = false }
                    );
            }
        }

        // FieldInfo cache for the EnemyIndex probe — one reflection lookup per event TYPE, ever.
        private static readonly Dictionary<Type, System.Reflection.FieldInfo> _enemyIndexFields =
            new Dictionary<Type, System.Reflection.FieldInfo>();

        /// <summary>
        /// Reads the conventional <c>EnemyIndex</c> field off whatever event fired, so
        /// <see cref="TargetType.TriggeringEnemy"/> can hit the enemy the event happened to.
        /// Returns -1 when the event has no such field (or it points at the player).
        /// Reflection-by-convention: any current or future event with an EnemyIndex field is
        /// covered automatically — no per-event case to maintain.
        /// </summary>
        internal static int ExtractEnemyIndex(PassiveEventContext evtCtx)
        {
            if (!_enemyIndexFields.TryGetValue(evtCtx.EventType, out var field))
            {
                field = evtCtx.EventType.GetField("EnemyIndex");
                _enemyIndexFields[evtCtx.EventType] = field; // null cached too — probe once
            }

            if (field == null || field.FieldType != typeof(int))
                return -1;
            return (int)field.GetValue(evtCtx.RawEvent);
        }

        /// <summary>
        /// Populates the accumulated result fields on <paramref name="execCtx"/> from the
        /// data carried by the triggering event. This allows passive <see cref="BattleEffect"/>
        /// entries to use <see cref="EffectContextValue"/> sources such as
        /// <c>LastDamageDealt</c>, <c>LastSupportGained</c>, and
        /// <c>LastSupportLost</c> — mirroring the values card effects accumulate during
        /// in-resolution execution.
        /// </summary>
        private static void EnrichContextFromEvent(
            PassiveEventContext evtCtx,
            EffectExecutionContext execCtx
        )
        {
            if (evtCtx.Is<DamageDealtEvent>())
            {
                var e = evtCtx.As<DamageDealtEvent>();
                if (!e.IsToPlayer)
                    execCtx.LastDamageDealt = e.Amount;
                else
                    execCtx.LastDamageTaken = e.Applied;
            }
            else if (evtCtx.Is<SupportChangedEvent>())
            {
                var e = evtCtx.As<SupportChangedEvent>();
                int delta = e.NewValue - e.OldValue;
                if (delta > 0)
                    execCtx.LastSupportGained = delta;
                else if (delta < 0)
                    execCtx.LastSupportLost = -delta;
            }
            else if (evtCtx.Is<HostilityChangedEvent>())
            {
                var e = evtCtx.As<HostilityChangedEvent>();
                int delta = e.NewValue - e.OldValue;
                if (delta > 0)
                    execCtx.LastHostilityGained = delta;
                else if (delta < 0)
                    execCtx.LastHostilityLost = -delta;
            }
        }

        #endregion

        #region Direct-call hooks (invoked by BattleManager)
        /// <summary>
        /// Registers the battle's passives and fires the "at the start of battle" ones. Call once the opening hand is
        /// dealt, so they can act on it.
        /// </summary>
        public void FireBattleStart(DeckManager deck)
        {
            _deck = deck;
            RegisterCardPassives(deck);

            DispatchEvent(default(BattleStartedEvent));
        }

        /// <summary>Notes the player's turn number, for conditions and once-per-turn caps. Call before TurnStartedEvent.</summary>
        public void FireTurnStart(int playerTurnNumber) => _playerTurnNumber = playerTurnNumber;

        #endregion
    }
}
