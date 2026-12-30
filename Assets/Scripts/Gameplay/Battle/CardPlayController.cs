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
    /// Plays the player's cards: pays for one, takes it out of the hand, lands its effects with the VFX, then settles
    /// what a play sets off (Policies, Fanatics, Momentum, Echo, replays, Owed cards playing themselves).
    /// BattleManager decides when a card may be played; <see cref="CardPrices"/> decides what it costs.
    /// </summary>
    [Debuggable("CardPlay", LogLevel.Info)]
    public class CardPlayController
    {
        private readonly BattleManager _mgr;
        private readonly CardPrices _prices;
        private readonly ConfusedHand _confused = new ConfusedHand();

        // True while a card's VFX is in flight or its effects wait for a card choice; blocks card plays
        // and End Turn.
        private bool _vfxInFlight;

        private readonly Dictionary<CardType, int> _typeCountsThisTurn =
            new Dictionary<CardType, int>();

        // Cards played from hand this turn — gates once-per-turn cards (OncePerTurnTag).
        private readonly HashSet<CardData> _playedThisTurn = new HashSet<CardData>();

        // The next non-Policy card played from hand this turn resolves this many extra times.
        private int _pendingReplays;

        // The card the latest play started with and how many times it has replayed since —
        // CardReplayedEvent.ReplayNumber (1 = its second play, 2 = its third).
        private CardData _chainCard;
        private int _chainReplays;

        // Replays resolving inside other replays right now. A replay whose effects replay again
        // (Encore replaying an earlier Encore) would otherwise recurse forever.
        private int _replayDepth;
        private const int MaxReplayDepth = 3;

        /// <summary>Tag for cards that can be played at most once per turn (Not My Problem).</summary>
        public const string OncePerTurnTag = "onceperturn";

        public CardPlayController(BattleManager manager, CardPrices prices)
        {
            _mgr = manager;
            _prices = prices;
        }

        /// <summary>AP actually paid for the latest card play (0 for free plays and replays).</summary>
        public int LastEnergyPaid { get; private set; }

        /// <summary>The latest non-Policy card to finish resolving this battle (Encore's target).</summary>
        public CardData LastNonPolicyPlayed { get; private set; }

        /// <summary>The latest Rhetoric card to finish resolving this battle (I Know a Guy's target).</summary>
        public CardData LastRhetoricPlayed { get; private set; }

        /// <summary>True while a card play (VFX) is still resolving — input should be blocked.</summary>
        public bool IsResolving => _vfxInFlight;

        /// <summary>How many cards of this type the player has played this turn.</summary>
        public int CountPlayedThisTurn(CardType cardType) =>
            _typeCountsThisTurn.TryGetValue(cardType, out int n) ? n : 0;

        /// <summary>Cards played this turn, the one resolving now included.</summary>
        public int CardsPlayedThisTurn { get; private set; }

        public void OnPlayerTurnStart()
        {
            _typeCountsThisTurn.Clear();
            CardsPlayedThisTurn = 0;
            _playedThisTurn.Clear();
            _pendingReplays = 0;
            _prices.StartTurn();

            if (_mgr.PlayerStatusEffects.HasStatus<ConfusedStatus>())
                _confused.Roll(_mgr.PlayerDeck.Hand);
            else
                _confused.Clear();
        }

        #region Play pipeline

        public bool CanPlayCard(CardData card) =>
            !card.IsUnplayable
            && !(card.HasTag(OncePerTurnTag) && _playedThisTurn.Contains(card))
            && _prices.CanAfford(card);

        /// <summary>Plays a card from the player's hand. Caller has already validated turn state.</summary>
        public void PlayCard(CardData card, int handIndex)
        {
            if (!CanPlayCard(card))
            {
                GameLogger.LogWarning<CardPlayController>($"Cannot play card: {card.CardName}");
                return;
            }

            CountPlay(card);
            _playedThisTurn.Add(card);
            LastEnergyPaid = _prices.EnergyCost(card);
            _prices.Pay(card);

            int[] amountOverrides = _confused.AmountsAt(handIndex);
            if (!_mgr.PlayerDeck.PlayCardAtIndex(handIndex))
            {
                GameLogger.LogError<CardPlayController>("Failed to play card from hand");
                return;
            }
            _confused.OnPlayedFrom(handIndex);

            CountLine(card);
            EventBus.Publish(new CardPlayedEvent { Card = card, IsPlayer = true });
            GameLogger.LogInfo<CardPlayController>(
                $"Player played: {card.CardName}  hasVFX={(card.CardVFX != null)}"
            );

            ResolveCardPlay(card, amountOverrides).Forget();
        }

        /// <summary>
        /// Counts a play and starts its replay chain. Comes before the effects, so "per Policy played this turn" includes
        /// the card being played.
        /// </summary>
        private void CountPlay(CardData card)
        {
            _typeCountsThisTurn[card.CardType] = CountPlayedThisTurn(card.CardType) + 1;
            CardsPlayedThisTurn++;
            _chainCard = card;
            _chainReplays = 0;
        }

        private async UniTaskVoid ResolveCardPlay(CardData card, int[] amountOverrides)
        {
            // The UI shows the card and its VFX, and calls back once when the effects should land, even if its
            // animation fails. With no UI, or in fast-forward, they land at once.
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
                // Even if the UI threw mid-animation, or input would stay blocked.
                CompleteCardPlay(card);
            }
        }

        // Set when the play in flight exhausted its card.
        private bool _playExhausted;

        /// <summary>Unblocks input and tells the UI the card can leave the table.</summary>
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

            if (card.IsActivatedPassive)
                _mgr.Passives?.ActivateCardPassives(card);

            if (ctx.ShouldExhaust || card.IsActivatedPassive)
                _playExhausted |= _mgr.PlayerDeck.ExhaustPlayedCard(card);

            _mgr.Crowd.RefreshEchoChamberState();
            foreach (var enemy in _mgr.Enemies)
                enemy.CheckBecameHostile();
            _mgr.CheckAndAdvanceFocusAfterCardPlay();
            TriggerMomentum();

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
            // Echo's stack is spent before the replay, so the replay can't echo again.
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

            // Armed replays are spent before replaying, so a replay can't re-arm itself.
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
        /// Plays a card that is no longer in hand (an Owed card an effect discarded) for free. It is a play: counted, and
        /// published as <see cref="CardPlayedEvent"/>. The card stays in whatever pile it is in.
        /// It runs inside the effect that discarded it, so the outer card's energy paid and replay chain are restored
        /// afterwards: the outer card's later effects read its own values, not the nested play's.
        /// </summary>
        private async UniTask PlayOutOfHand(CardData card)
        {
            if (card == null || _mgr.CheckAndEndBattleIfOver())
                return;

            var outerChainCard = _chainCard;
            int outerChainReplays = _chainReplays;
            int outerEnergyPaid = LastEnergyPaid;

            CountPlay(card);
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

        /// <summary>Checks what extra effects changed: stances, the echo chamber, the focused enemy, the battle's end.</summary>
        private void SettleAfterResolution()
        {
            foreach (var enemy in _mgr.Enemies)
                enemy.CheckBecameHostile();
            _mgr.Crowd.RefreshEchoChamberState();
            _mgr.CheckAndAdvanceFocusAfterCardPlay();
            _mgr.CheckAndEndBattleIfOver();
        }

        #endregion

        #region Momentum

        /// <summary>
        /// Momentum presses the opinion meter by its stacks against a random living enemy, once per card played.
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

        #endregion
    }
}
