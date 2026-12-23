using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Owns the player card-play pipeline, extracted from BattleManager: cost
    /// validation/payment, the Celebrity first-card-upgraded passive, the VFX handshake,
    /// effect resolution side-effects (echo-chamber refresh, Momentum, Echo replay), and the
    /// Confused hand-override bookkeeping.
    ///
    /// BattleManager owns the battle flow and decides WHEN a card may be played
    /// (turn/state gates in RequestPlayCard); this class owns HOW a play resolves.
    /// </summary>
    [Debuggable("CardPlay", LogLevel.Info)]
    public class CardPlayController
    {
        private readonly BattleManager _mgr;

        // True while a card's VFX is in flight or its effects wait for a card choice; blocks card plays
        // and End Turn.
        private bool _vfxInFlight;

        // Confused status — maps hand index → randomized effect amounts (one per effect on the card)
        private readonly Dictionary<int, int[]> _confusedOverrides = new Dictionary<int, int[]>();

        // Per-type play counts this turn — Counter intents read presence; payoff effects read
        // counts via EffectContextValue (e.g. "X per Policy played this turn").
        private readonly Dictionary<CardType, int> _typeCountsThisTurn =
            new Dictionary<CardType, int>();
        private int _cardsPlayedThisTurn;

        // Cards played from hand this turn — gates once-per-turn cards (OncePerTurnTag).
        private readonly HashSet<CardData> _playedThisTurn = new HashSet<CardData>();

        // Turn-scoped arming, cleared at player turn start. Replays: the next non-Policy card
        // played from hand resolves this many extra times. Free plays: the next N cards cost 0.
        // Discount: the next card costs this much less.
        private int _pendingReplays;
        private int _freePlays;
        private int _nextCardDiscount;

        // The card the latest play started with and how many times it has replayed since —
        // CardReplayedEvent.ReplayNumber (1 = its second play, 2 = its third).
        private CardData _chainCard;
        private int _chainReplays;

        // Replays resolving inside other replays right now. A replay whose effects replay again
        // (Encore replaying an earlier Encore) would otherwise recurse forever.
        private int _replayDepth;
        private const int MaxReplayDepth = 3;

        /// <summary>
        /// Tag for cards that can be played at most once per turn ("Not My Problem"). A card
        /// property expressed as a tag.
        /// </summary>
        public const string OncePerTurnTag = "onceperturn";

        public CardPlayController(BattleManager manager) => _mgr = manager;

        /// <summary>AP actually paid for the latest card play (0 for free plays and replays).</summary>
        public int LastEnergyPaid { get; private set; }

        /// <summary>The latest non-Policy card to finish resolving this battle (Encore's target).</summary>
        public CardData LastNonPolicyPlayed { get; private set; }

        /// <summary>The latest Rhetoric card to finish resolving this battle (I Know a Guy's target).</summary>
        public CardData LastRhetoricPlayed { get; private set; }

        /// <summary>True while a card play (VFX) is still resolving — input should be blocked.</summary>
        public bool IsResolving => _vfxInFlight;

        /// <summary>Resets per-battle state. Call from battle initialization.</summary>
        public void ResetForBattle()
        {
            OwedPlaysUpgraded = false;
            _vfxInFlight = false;
            _confusedOverrides.Clear();
            _typeCountsThisTurn.Clear();
            _cardsPlayedThisTurn = 0;
            ResetTurnArming();
            _chainCard = null;
            _chainReplays = 0;
            LastEnergyPaid = 0;
            LastNonPolicyPlayed = null;
            LastRhetoricPlayed = null;
        }

        private void ResetTurnArming()
        {
            _playedThisTurn.Clear();
            _pendingReplays = 0;
            _freePlays = 0;
            _nextCardDiscount = 0;
        }

        /// <summary>True if the player played at least one card of this type this turn.</summary>
        public bool WasTypePlayedThisTurn(CardType cardType) =>
            _typeCountsThisTurn.TryGetValue(cardType, out int n) && n > 0;

        /// <summary>How many cards of this type the player has played this turn.</summary>
        public int CountPlayedThisTurn(CardType cardType) =>
            _typeCountsThisTurn.TryGetValue(cardType, out int n) ? n : 0;

        /// <summary>Total cards played this turn (includes the one currently resolving).</summary>
        public int CardsPlayedThisTurn => _cardsPlayedThisTurn;

        /// <summary>
        /// Per-player-turn upkeep: randomizes hand amounts while Confused, clears stale
        /// overrides otherwise.
        /// </summary>
        public void OnPlayerTurnStart()
        {
            _typeCountsThisTurn.Clear();
            _cardsPlayedThisTurn = 0;
            ResetTurnArming();

            if (_mgr.PlayerStatusEffects.HasStatus<ConfusedStatus>())
                ApplyConfusedOverrides();
            else
                _confusedOverrides.Clear();
        }

        #region Play pipeline

        /// <summary>Plays a card from the player's hand. Caller has already validated turn state.</summary>
        public void PlayCard(CardData card, int handIndex)
        {
            BattleStats stats = _mgr.PlayerStats;

            if (!CanPlayCard(card, stats))
            {
                GameLogger.LogWarning<CardPlayController>($"Cannot play card: {card.CardName}");
                return;
            }

            // Counter intents check presence; payoff effects read counts. Incremented before
            // effects resolve, so "per Policy played this turn" INCLUDES the card being played.
            _typeCountsThisTurn.TryGetValue(card.CardType, out int played);
            _typeCountsThisTurn[card.CardType] = played + 1;
            _cardsPlayedThisTurn++;
            _playedThisTurn.Add(card);
            _chainCard = card;
            _chainReplays = 0;

            PayCardCosts(card, stats);

            // Capture Confused overrides before the card leaves the hand (indices are stable here)
            _confusedOverrides.TryGetValue(handIndex, out int[] amountOverrides);

            if (!_mgr.PlayerDeck.PlayCardAtIndex(handIndex))
            {
                GameLogger.LogError<CardPlayController>("Failed to play card from hand");
                return;
            }

            // Shift Confused override indices — the played card is gone, so subsequent indices move down
            ShiftConfusedOverridesAfterPlay(handIndex);

            CountLine(card);
            EventBus.Publish(new CardPlayedEvent { Card = card, IsPlayer = true });
            // PassiveResolver listens to CardPlayedEvent via EventBus — no direct call needed

            GameLogger.LogInfo<CardPlayController>(
                $"Player played: {card.CardName}  hasVFX={(card.CardVFX != null)}"
            );

            ResolveCardPlay(card, amountOverrides).Forget();
        }

        private async UniTaskVoid ResolveCardPlay(CardData card, int[] amountOverrides)
        {
            // Feedback path: the UI shows the card and its VFX, if any, and calls back when the effects should
            // land. The implementation guarantees
            // the hit-frame callback fires and the task completes exactly once, including
            // on failure paths, so the battle can never be left blocked.
            // With no feedback layer (or fast-forward) the effects land immediately.
            var feedback = _mgr.InputLog.FastForward ? null : _mgr.CardPlayFeedback;
            _vfxInFlight = true;
            UniTask effects = UniTask.CompletedTask;
            void ApplyEffects() => effects = ApplyCardEffects(card, amountOverrides);
            try
            {
                if (feedback != null)
                    await feedback.PlayCardVFX(card, onApplyEffects: ApplyEffects);
                else
                    ApplyEffects();
                // Still open only when an effect waits for the player to answer a card choice.
                await effects;
            }
            finally
            {
                // Always unblock input and publish the resolved notification, even if the
                // feedback implementation faulted mid-animation.
                CompleteCardPlay(card);
            }
        }

        /// <summary>
        /// Finalises a card play: unblocks input and publishes the
        /// <see cref="CardPlayResolvedEvent"/> notification (BattleUI starts the discard
        /// animation on it). Sole publisher of that event.
        /// </summary>
        // Set when the play in flight exhausted its card; read and cleared by CompleteCardPlay.
        private bool _playExhausted;

        private void CompleteCardPlay(CardData card)
        {
            _vfxInFlight = false;
            bool exhausted = _playExhausted;
            _playExhausted = false;
            EventBus.Publish(new CardPlayResolvedEvent { Card = card, Exhausted = exhausted });
        }

        /// <summary>Updates the "last card played" trackers once a card has resolved.</summary>
        private void RecordResolved(CardData card)
        {
            if (card == null)
                return;
            if (card.CardType != CardType.Policy)
                LastNonPolicyPlayed = card;
            if (card.CardType == CardType.Rhetoric)
                LastRhetoricPlayed = card;
        }

        /// <summary>
        /// Resolves all gameplay effects for a played card — damage, policy shifts, Momentum, Echo.
        /// Called either immediately (no VFX) or from the VFX animation's ApplyEffects event (with VFX).
        /// </summary>
        private async UniTask ApplyCardEffects(CardData card, int[] amountOverrides)
        {
            var landing = _mgr.Resolver.ResolveCardEffects(card, isPlayerCard: true, amountOverrides);
            // With effects still to come after a card choice, the card counts as played now: one the
            // answer plays (Owed) comes after it.
            bool recorded = landing.Status == UniTaskStatus.Pending;
            if (recorded)
                RecordResolved(card);
            var ctx = await landing;
            _mgr.FanaticsFollow(ctx);

            // Activated passive (Policy card): its effects resolved above; now switch on its
            // passives for the rest of the battle. The card is exhausted below so it leaves play.
            if (card.IsActivatedPassive)
                _mgr.Passives?.ActivateCardPassives(card);

            // If any effect flagged exhaust — or this is an activated-passive card — move it to
            // the exhaust pile now (PlayCardAtIndex moved it hand → discard; effects may have moved it on).
            if (ctx.ShouldExhaust || card.IsActivatedPassive)
                _playExhausted |= _mgr.PlayerDeck.ExhaustPlayedCard(card);

            _mgr.Crowd.RefreshEchoChamberState();
            foreach (var enemy in _mgr.Enemies)
                enemy.CheckBecameHostile();
            _mgr.CheckAndAdvanceFocusAfterCardPlay();
            TriggerMomentum();

            // Immediately end the battle if the meter maxed/zeroed during resolution.
            if (_mgr.CheckAndEndBattleIfOver())
                return;

            FinishCard(card, recorded).Forget();
        }

        /// <summary>
        /// Repeats a card whose effects have landed (Echo, armed replays), then records it as the last one
        /// played. A repeat waits for the card choice the play before it asked for, so its own choice offers
        /// the cards as that answer left them.
        /// </summary>
        /// <param name="recorded">Already recorded as played; a repeat records it again.</param>
        private async UniTaskVoid FinishCard(CardData card, bool recorded)
        {
            // Echo — replay the card a second time; consume the stack BEFORE the replay to
            // prevent a second Echo stack (if any) from triggering an infinite chain.
            int echoStacks = _mgr.PlayerStatusEffects.GetStacks<EchoStatus>();
            if (echoStacks > 0)
            {
                _mgr.PlayerStatusEffects.RemoveStacksNotify<EchoStatus>(1);
                GameLogger.LogInfo<CardPlayController>(
                    $"Echo triggered — replaying {card.CardName}"
                );
                await _mgr.CardChoiceAnswered();
                if (_mgr.CheckAndEndBattleIfOver())
                    return;
                recorded = false;
                await _mgr.Resolver.ResolveCardEffects(card, isPlayerCard: true);
                _mgr.CheckAndAdvanceFocusAfterCardPlay();
                _mgr.CheckAndEndBattleIfOver();
            }

            // Armed replays ("play your next card twice") — consumed by the next non-Policy card.
            // Consumed before replaying so a replay can never re-arm itself.
            if (_pendingReplays > 0 && card.CardType != CardType.Policy)
            {
                int replays = _pendingReplays;
                _pendingReplays = 0;
                for (int i = 0; i < replays; i++)
                {
                    await _mgr.CardChoiceAnswered();
                    if (!await ReplayCard(card))
                        break;
                    recorded = false;
                }
            }

            if (!recorded)
                RecordResolved(card);
        }

        #endregion

        #region Replays and extra plays

        /// <summary>Arms a replay: the next non-Policy card played from hand this turn resolves once more.</summary>
        public void ArmReplayOfNextCard(int count = 1)
        {
            if (count <= 0)
                return;
            _pendingReplays += count;
            GameLogger.LogInfo<CardPlayController>(
                $"Next card this turn plays {_pendingReplays + 1} times"
            );
        }

        /// <summary>The next <paramref name="count"/> cards played this turn cost 0.</summary>
        public void GrantFreePlays(int count)
        {
            if (count > 0)
                _freePlays += count;
        }

        /// <summary>The next card played this turn costs <paramref name="amount"/> less (stacks).</summary>
        public void DiscountNextCard(int amount)
        {
            if (amount > 0)
                _nextCardDiscount += amount;
        }

        /// <summary>
        /// Resolves <paramref name="card"/>'s effects again without it leaving its pile — a
        /// replay. Not a play: it publishes <see cref="CardReplayedEvent"/>, never
        /// <see cref="CardPlayedEvent"/>, so "first card each turn" effects ignore it. Policies
        /// never replay (their passives would re-activate).
        /// Returns false when nothing replayed (no card, a Policy, or the battle ended).
        /// </summary>
        public async UniTask<bool> ReplayCard(CardData card)
        {
            if (card == null || card.CardType == CardType.Policy || _mgr.CheckAndEndBattleIfOver())
                return false;
            if (_replayDepth >= MaxReplayDepth)
            {
                GameLogger.LogWarning<CardPlayController>(
                    $"Replay of {card.CardName} refused: replays nested {_replayDepth} deep"
                );
                return false;
            }

            if (card == _chainCard)
                _chainReplays++;
            else
            {
                _chainCard = card;
                _chainReplays = 1;
            }
            int replayNumber = _chainReplays;

            GameLogger.LogInfo<CardPlayController>(
                $"Replaying {card.CardName} (extra play #{replayNumber})"
            );
            _replayDepth++;
            try
            {
                await _mgr.Resolver.ResolveCardEffects(card, isPlayerCard: true);
            }
            finally
            {
                _replayDepth--;
            }

            int replayHostility = NepoBabyConfig.Current.ReplayHostilityPerEnemy;
            if (_mgr.PlayerOrigin == OriginType.NepoBaby && replayHostility > 0)
                foreach (var enemy in _mgr.Enemies)
                    if (!enemy.IsDefeated)
                        enemy.Stats.GainHostility(replayHostility);

            SettleAfterResolution();
            EventBus.Publish(new CardReplayedEvent { Card = card, ReplayNumber = replayNumber });
            return true;
        }

        /// <summary>
        /// Plays a card that is no longer in hand (an Owed card an effect discarded) for free. It
        /// IS a play — counted, and published as <see cref="CardPlayedEvent"/> so play triggers
        /// fire — but it pays no energy. The card stays in
        /// whatever pile it is in.
        /// It runs inside the effect that discarded it, so the outer card's
        /// energy paid and replay chain are restored afterwards: the outer card's later effects
        /// read its own values, not the nested play's.
        /// </summary>
        private async UniTask PlayOutOfHand(CardData card)
        {
            if (card == null || _mgr.CheckAndEndBattleIfOver())
                return;

            var outerChainCard = _chainCard;
            int outerChainReplays = _chainReplays;
            int outerEnergyPaid = LastEnergyPaid;

            _typeCountsThisTurn.TryGetValue(card.CardType, out int played);
            _typeCountsThisTurn[card.CardType] = played + 1;
            _cardsPlayedThisTurn++;
            _chainCard = card;
            _chainReplays = 0;
            LastEnergyPaid = 0;

            try
            {
                CountLine(card);
                EventBus.Publish(new CardPlayedEvent { Card = card, IsPlayer = true });
                GameLogger.LogInfo<CardPlayController>(
                    $"Played {card.CardName} out of hand, free"
                );

                _mgr.FanaticsFollow(await _mgr.Resolver.ResolveCardEffects(card, isPlayerCard: true));
                SettleAfterResolution();
                TriggerMomentum();
                _mgr.CheckAndEndBattleIfOver();
                RecordResolved(card);
            }
            finally
            {
                _chainCard = outerChainCard;
                _chainReplays = outerChainReplays;
                LastEnergyPaid = outerEnergyPaid;
            }
        }

        private void CountLine(CardData card)
        {
            if (card == null || !card.HasTag(ReturnPlayedLinesEffect.LineTag))
                return;
            _mgr.Celebrity.LinesPlayedThisTurn++;
            _mgr.Celebrity.LinesPlayedThisBattle++;
        }

        /// <summary>Owed cards play upgraded (Entitled).</summary>
        public bool OwedPlaysUpgraded { get; set; }

        /// <summary>True while an Owed card is playing itself: it keeps its Allowance point.</summary>
        public bool IsOwedPlay { get; private set; }

        /// <summary>
        /// Owed: an effect discarded <paramref name="card"/>, so it plays itself for free. Called
        /// directly by the deck's discard hook, in the middle of whatever effect discarded it. While a
        /// card choice is open it waits its turn, so two plays never interleave.
        /// </summary>
        public async UniTaskVoid PlayOwed(CardData card)
        {
            await _mgr.CardChoiceAnswered();
            if (card == null || card.IsUnplayable || _mgr.CheckAndEndBattleIfOver())
                return;
            var played =
                OwedPlaysUpgraded && !card.IsUpgraded && card.CanUpgrade
                    ? card.CreateUpgradedInstance()
                    : card;
            bool outer = IsOwedPlay;
            IsOwedPlay = true;
            UniTask play;
            try
            {
                play = PlayOutOfHand(played);
            }
            finally
            {
                IsOwedPlay = outer;
            }
            await play;
            EventBus.Publish(new OwedCardPlayedEvent { Card = card });
        }

        /// <summary>
        /// The room settles after extra effects resolve: stance transitions, echo chamber,
        /// focus.
        /// </summary>
        private void SettleAfterResolution()
        {
            foreach (var enemy in _mgr.Enemies)
                enemy.CheckBecameHostile();
            _mgr.Crowd.RefreshEchoChamberState();
            _mgr.CheckAndAdvanceFocusAfterCardPlay();
            _mgr.CheckAndEndBattleIfOver();
        }

        #endregion

        #region Costs

        public bool CanPlayCard(CardData card, BattleStats stats)
        {
            // Scandals and flagged Status cards are never playable
            if (card.IsUnplayable)
                return false;

            if (card.HasTag(OncePerTurnTag) && _playedThisTurn.Contains(card))
                return false;

            foreach (var cost in card.GetCosts())
            {
                if (cost.CostType == CostType.ActionPoints)
                {
                    if (stats.CurrentActionPoints < GetEffectiveCardCost(card))
                        return false;
                }
            }
            return _mgr.Celebrity.CurrentGlamour >= GetEffectiveGlamourCost(card);
        }

        /// <summary>
        /// Glamour a card costs right now: its Glamour cost entry, less Talent Agent's discount
        /// on the first Glamour-cost card each turn. 0 for cards with no Glamour cost.
        /// </summary>
        public int GetEffectiveGlamourCost(CardData card)
        {
            var costs = card?.GetCosts();
            if (costs == null)
                return 0;
            foreach (var cost in costs)
                if (cost != null && cost.CostType == CostType.Glamour)
                {
                    int amount = cost.CurrentAmount;
                    var celebrity = _mgr.Celebrity;
                    if (amount > 0 && !celebrity.GlamourDiscountUsedThisTurn)
                        amount = Mathf.Max(0, amount - celebrity.FirstGlamourCostDiscount);
                    return amount;
                }
            return 0;
        }

        private void PayCardCosts(CardData card, BattleStats stats)
        {
            int paid = 0;
            foreach (var cost in card.GetCosts())
            {
                if (cost.CostType == CostType.ActionPoints)
                {
                    int effective = GetEffectiveCardCost(card);
                    stats.SpendActionPoints(effective);
                    paid += effective;
                    GameLogger.LogInfo<CardPlayController>(
                        $"Paid {effective} AP for {card.CardName}"
                    );
                }
            }
            LastEnergyPaid = paid;
            _mgr.PlayerDeck?.ConsumeFreeThisTurn(card);

            int glamour = GetEffectiveGlamourCost(card);
            bool hasGlamourCost = card.GetCosts()
                .Exists(c => c != null && c.CostType == CostType.Glamour);
            if (hasGlamourCost)
                _mgr.Celebrity.GlamourDiscountUsedThisTurn = true;
            if (glamour > 0)
                _mgr.Celebrity.SpendGlamour(glamour);

            // Turn-scoped price breaks apply to the next card played, whatever it costs.
            if (_freePlays > 0)
                _freePlays--;
            else
                _nextCardDiscount = 0;
        }

        /// <summary>
        /// Single source of truth for the effective AP cost of a card this battle.
        /// Applies (in order): status effect modifiers (Focus, Energized, Entangled),
        /// per-card battle overrides (ReduceCardCost / MakeCardFree effects), the dynamic
        /// printed discount, then this turn's changes (Return-lane increases, the next-card
        /// discount; a free play or a made-free-this-turn card costs 0 outright).
        /// Result is floored at 0. Reads the upgraded cost list on upgraded cards.
        /// </summary>
        public int GetEffectiveCardCost(CardData card)
        {
            var costs = card?.GetCosts();
            if (costs == null || costs.Count == 0)
                return 0;
            // Find the AP cost wherever it sits in the list rather than assuming Costs[0].
            CardCost cost = null;
            foreach (var c in costs)
                if (c.CostType == CostType.ActionPoints)
                {
                    cost = c;
                    break;
                }
            if (cost == null)
                return 0;

            if (cost.IsXCost)
                return _mgr.PlayerStats.CurrentActionPoints;

            StatusEffectManager statusMgr = _mgr.PlayerStatusEffects;
            int baseCost =
                statusMgr != null
                    ? statusMgr.ModifyCardCost(cost.CurrentAmount)
                    : cost.CurrentAmount;

            // Per-card battle override (ReduceCardCost / MakeCardFree)
            int reduction = _mgr.PlayerDeck?.GetCardCostReduction(card) ?? 0;
            if (reduction == int.MaxValue)
                return 0; // MakeCardFree sentinel

            // Dynamic printed discount ("costs 1 less per X") — live board read each query.
            int dynamic = GetDynamicCostReduction(card);

            // This turn: a free play or a made-free card wins outright; otherwise the Return
            // lane's increase and the next-card discount adjust the price.
            if (
                _freePlays > 0
                || (_mgr.PlayerDeck?.IsFreeThisTurn(card) ?? false)
                || IsFreeWhile(card)
            )
                return 0;
            int increase = _mgr.PlayerDeck?.GetCostIncreaseThisTurn(card) ?? 0;

            return Mathf.Max(0, baseCost - reduction - dynamic + increase - _nextCardDiscount);
        }

        /// <summary>True while the card's <see cref="CardData.FreeWhile"/> value holds.</summary>
        private bool IsFreeWhile(CardData card)
        {
            var value = card.FreeWhile;
            if (
                value == EffectContextValue.None
                || value == EffectContextValue.FixedAmount
                || _mgr.Resolver == null
            )
                return false;
            var ctx = _mgr.Resolver.CreateContext(isPlayerCard: true);
            ctx.OwnerCard = card;
            return ctx.GetValue(value) >= 1;
        }

        /// <summary>
        /// Live "costs 1 less per X" discount from <see cref="CardData.CostReductionPerX"/>.
        /// Sentinels (None/FixedAmount) mean no discount, matching the per-X scaling convention.
        /// </summary>
        private int GetDynamicCostReduction(CardData card)
        {
            var perX = card.CostReductionPerX;
            if (perX == EffectContextValue.None || perX == EffectContextValue.FixedAmount)
                return 0;
            if (_mgr.Resolver == null)
                return 0;
            // ponytail: fresh context per query (a few per hand per repaint) — pool if profiling
            // ever cares.
            var ctx = _mgr.Resolver.CreateContext(isPlayerCard: true);
            ctx.OwnerCard = card;
            return Mathf.Max(0, ctx.GetValue(perX));
        }

        #endregion

        #region Confused / Momentum

        /// <summary>
        /// Randomizes the displayed/resolved amounts for each card currently in the player's hand.
        /// Called at turn start while the player has the Confused status. Values are [0, 3] inclusive.
        /// </summary>
        private void ApplyConfusedOverrides()
        {
            _confusedOverrides.Clear();
            var hand = _mgr.PlayerDeck.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                var effects = hand[i].Effects;
                if (effects == null || effects.Count == 0)
                    continue;
                var overrides = new int[effects.Count];
                for (int j = 0; j < effects.Count; j++)
                    overrides[j] = BattleRandom.Range(0, 4); // [0, 3] inclusive
                _confusedOverrides[i] = overrides;
            }
            GameLogger.LogInfo<CardPlayController>(
                $"Confused: randomized amounts for {_confusedOverrides.Count} cards in hand"
            );
        }

        /// <summary>
        /// If the player has Momentum stacks, presses the opinion meter by stacks against a
        /// random living enemy. Called once per card play (before Echo replay).
        /// </summary>
        private void TriggerMomentum()
        {
            int stacks = _mgr.PlayerStatusEffects?.GetStacks<MomentumStatus>() ?? 0;
            if (stacks <= 0)
                return;

            var living = new List<int>();
            for (int i = 0; i < _mgr.Enemies.Count; i++)
                if (!_mgr.Enemies[i].IsDefeated)
                    living.Add(i);
            if (living.Count == 0)
                return;

            int targetIndex = living[BattleRandom.Range(0, living.Count)];
            // Momentum presses the opinion meter through the ledger (absorbs once, then raises opinion).
            GameLogger.LogInfo<CardPlayController>(
                $"Momentum pressing opinion by {stacks} vs {_mgr.Enemies[targetIndex].EnemyData.EnemyName}"
            );
            _mgr.Opinion.ApplyOpinionShift(
                stacks,
                toPlayer: false,
                attackerName: "Player",
                sourceEnemyIndex: -1,
                targetEnemyIndex: targetIndex
            );
        }

        /// <summary>
        /// After a card is removed from the hand, all hand indices above the played index shift
        /// down by 1. This keeps the Confused overrides aligned with the updated hand layout.
        /// </summary>
        private void ShiftConfusedOverridesAfterPlay(int playedIndex)
        {
            if (_confusedOverrides.Count == 0)
                return;
            var shifted = new Dictionary<int, int[]>(_confusedOverrides.Count);
            foreach (var kvp in _confusedOverrides)
            {
                if (kvp.Key == playedIndex)
                    continue; // this entry is now gone
                int newKey = kvp.Key > playedIndex ? kvp.Key - 1 : kvp.Key;
                shifted[newKey] = kvp.Value;
            }
            _confusedOverrides.Clear();
            foreach (var kvp in shifted)
                _confusedOverrides[kvp.Key] = kvp.Value;
        }

        #endregion
    }
}
