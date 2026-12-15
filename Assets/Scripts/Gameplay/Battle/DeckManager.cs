using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using UnityEngine;
using EventBus = Crookedile.Core.EventBus;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Manages card zones (Deck, Hand, Discard) for a single combatant in battle.
    /// Handles drawing, discarding, shuffling, and card zone queries.
    /// </summary>
    [Serializable]
    public class DeckManager
    {
        [Header("Card Zones")]
        [SerializeField]
        private List<CardData> _deck = new List<CardData>();

        [SerializeField]
        private List<CardData> _hand = new List<CardData>();

        [SerializeField]
        private List<CardData> _discard = new List<CardData>();

        [SerializeField]
        private List<CardData> _exhaust = new List<CardData>();

        [Header("Settings")]
        [SerializeField]
        private int _maxHandSize = 10;

        private string _ownerName; // For logging purposes
        private bool _isPlayer; // True for the player's deck; false for enemies

        // Retain-mark bookkeeping (turn + battle scopes) — see RetainTracker for the rules.
        private readonly RetainTracker _retain = new RetainTracker();

        // Per-card AP cost reductions this battle (+ snapshot/restore for transient passes).
        private readonly CardCostOverrides _costOverrides = new CardCostOverrides();
        private readonly Dictionary<string, CardData> _tokenReplacements = new();
        private int _extraTokenCopies;
        private readonly List<CardData> _bookedCards = new();
        private readonly Dictionary<CardData, int> _discountOnArrival = new();

        /// <summary>Transforms current tokens in every zone and all future generated copies for this battle.</summary>
        public void InstallTokenReplacement(CardData source, CardData replacement)
        {
            if (source == null || replacement == null || source == replacement)
                return;

            _tokenReplacements[source.ID] = replacement;
            foreach (var zone in new[] { _deck, _hand, _discard, _exhaust, _bookedCards })
                for (int i = 0; i < zone.Count; i++)
                    zone[i] = ResolveToken(zone[i]);
        }

        /// <summary>
        /// Each time a generated token (Soundbite, Movie Quote; never junk) is created this battle,
        /// this many extra copies come with it.
        /// </summary>
        public void AddExtraTokenCopies(int extra) => _extraTokenCopies += extra;

        private int WithExtraTokens(CardData card, int count) =>
            count > 0 && card.IsGeneratedOnly && !card.IsJunk ? count + _extraTokenCopies : count;

        private CardData ResolveToken(CardData card) =>
            card != null && _tokenReplacements.TryGetValue(card.ID, out var replacement)
                ? replacement
                : card;

        /// <summary>Reserves the selected draw-pile copy so ordinary draws cannot take it before next turn.</summary>
        public bool BookForNextTurn(CardData card, int discountOnArrival = 0)
        {
            if (!_deck.Remove(card))
                return false;

            _bookedCards.Add(card);
            if (discountOnArrival != 0)
                _discountOnArrival[card] = discountOnArrival;
            return true;
        }

        /// <summary>Discounts a card until the turn ends: 0 = none, -1 = free, N = costs N less.</summary>
        public void DiscountThisTurn(CardData card, int discount)
        {
            if (discount < 0)
                MakeCardFreeThisTurn(card);
            else
                ReduceCostThisTurn(card, discount);
        }

        /// <summary>Delivers booked cards after normal draws; overflow goes to discard rather than being lost.</summary>
        public void DeliverBookedCards()
        {
            foreach (var card in _bookedCards)
            {
                if (!AddCardToHand(card))
                    AddCardToDiscard(card);
                else
                {
                    if (_discountOnArrival.TryGetValue(card, out int discount))
                        DiscountThisTurn(card, discount);
                    EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = _isPlayer });
                }
            }
            _bookedCards.Clear();
            _discountOnArrival.Clear();
        }

        public void ReduceCostThisTurn(CardData card, int amount)
        {
            if (card != null && amount > 0)
                _costOverrides.IncreaseThisTurn(card, -amount);
        }

        // Cached ReadOnlyCollection wrappers — live views of the underlying lists.
        // AsReadOnly() returns a wrapper that reflects the list directly, so we only
        // need to create it once and reuse the same instance on every property access.
        private ReadOnlyCollection<CardData> _handReadOnly;
        private ReadOnlyCollection<CardData> _discardReadOnly;
        private ReadOnlyCollection<CardData> _exhaustReadOnly;
        private ReadOnlyCollection<CardData> _deckReadOnly;

        #region Properties

        /// <summary>
        /// Number of cards remaining in the deck.
        /// </summary>
        public int DeckCount => _deck.Count;

        /// <summary>
        /// Number of cards currently in hand.
        /// </summary>
        public int HandCount => _hand.Count;

        // Scandals drawn since the start of the current turn — reset each StartTurn/StartBattle.
        private int _scandalsDrawnThisTurn;

        /// <summary>Number of Scandal cards drawn so far this turn (Celebrity on-draw payoffs).</summary>
        public int ScandalsDrawnThisTurn => _scandalsDrawnThisTurn;

        // Per-turn tallies — reset each StartTurn/StartBattle.
        private int _cardsPulledThisTurn;
        private int _cardsDiscardedThisTurn;

        /// <summary>Cards pulled from the draw pile into hand this turn (<see cref="PullFromDrawPile"/>).</summary>
        public int CardsPulledThisTurn => _cardsPulledThisTurn;

        /// <summary>
        /// Cards discarded from hand this turn by effects (<see cref="DiscardCard"/>). Played cards
        /// and the end-of-turn sweep don't count.
        /// </summary>
        public int CardsDiscardedThisTurn => _cardsDiscardedThisTurn;

        /// <summary>
        /// Number of cards in the discard pile.
        /// </summary>
        public int DiscardCount => _discard.Count;

        /// <summary>
        /// Number of cards in the exhaust pile.
        /// </summary>
        public int ExhaustCount => _exhaust.Count;

        /// <summary>
        /// Cards currently in hand (read-only live view).
        /// </summary>
        public IReadOnlyList<CardData> Hand => _handReadOnly;

        /// <summary>
        /// Is the hand full?
        /// </summary>
        public bool IsHandFull => _hand.Count >= _maxHandSize;

        /// <summary>Shrinks the hand limit for the battle (Talk Show Host's cost). Never below 1.</summary>
        public void ReduceMaxHandSize(int amount) =>
            _maxHandSize = Mathf.Max(1, _maxHandSize - amount);

        /// <summary>
        /// Is the deck empty?
        /// </summary>
        public bool IsDeckEmpty => _deck.Count == 0;

        /// <summary>
        /// Cards currently in the discard pile (read-only live view). Ordered oldest-to-newest.
        /// </summary>
        public IReadOnlyList<CardData> DiscardPile => _discardReadOnly;

        /// <summary>
        /// Cards currently in the exhaust pile (read-only live view). Ordered oldest-to-newest.
        /// </summary>
        public IReadOnlyList<CardData> ExhaustPile => _exhaustReadOnly;

        /// <summary>
        /// Cards currently in the draw pile (read-only live view). Order reflects the live shuffle.
        /// </summary>
        public IReadOnlyList<CardData> DrawPile => _deckReadOnly;

        /// <summary>
        /// All cards across every zone — draw pile, hand, discard, and exhaust (snapshot).
        /// Order: draw → hand → discard → exhaust → booked for next turn.
        /// Note: allocates a new list; use the individual zone properties for repeated access.
        /// </summary>
        public IReadOnlyList<CardData> AllCards =>
            _deck
                .Concat(_hand)
                .Concat(_discard)
                .Concat(_exhaust)
                .Concat(_bookedCards)
                .ToList()
                .AsReadOnly();

        #endregion

        #region Initialization

        /// <summary>
        /// Creates a new DeckManager with an initial deck of cards.
        /// </summary>
        public DeckManager(
            List<CardData> initialDeck,
            string ownerName = "Unknown",
            int maxHandSize = 10,
            bool isPlayer = true
        )
        {
            _ownerName = ownerName;
            _maxHandSize = maxHandSize;
            _isPlayer = isPlayer;

            // Create cached wrappers once — they track the underlying list by reference.
            _handReadOnly = _hand.AsReadOnly();
            _discardReadOnly = _discard.AsReadOnly();
            _exhaustReadOnly = _exhaust.AsReadOnly();
            _deckReadOnly = _deck.AsReadOnly();

            InitializeDeck(initialDeck);
        }

        /// <summary>
        /// Initializes the deck with cards and shuffles.
        /// </summary>
        public void InitializeDeck(List<CardData> cards)
        {
            _deck.Clear();
            _hand.Clear();
            _discard.Clear();
            _exhaust.Clear();
            _retain.Reset();
            _tokenReplacements.Clear();
            _extraTokenCopies = 0;
            _bookedCards.Clear();
            _discountOnArrival.Clear();

            // Allowance and Policy passives are per copy: each copy of such a card is its own
            // instance, so two copies of a once-per-turn Policy each fire every turn.
            // ponytail: Policies generated mid-battle stay the shared asset; clone in
            // AddCardsToDeck/hand generators if one ever creates a once-per-turn Policy.
            foreach (var card in cards)
                _deck.Add(
                    card != null && (card.BaseAllowance > 0 || card.IsActivatedPassive)
                        ? UnityEngine.Object.Instantiate(card)
                        : card
                );
            _allowance.Clear();
            Shuffle();

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} deck initialized with {_deck.Count} cards"
            );
        }

        #endregion

        #region Drawing Cards

        /// <summary>
        /// Draws a specified number of cards from the deck to hand.
        /// Automatically shuffles discard pile into deck if needed.
        /// </summary>
        /// <param name="count">Number of cards to draw</param>
        /// <returns>Number of cards actually drawn</returns>
        public int DrawCards(int count)
        {
            int cardsDrawn = 0;

            for (int i = 0; i < count; i++)
            {
                if (DrawCard())
                    cardsDrawn++;
                else
                    break; // Can't draw more cards
            }

            if (cardsDrawn > 0)
                GameLogger.LogInfo<DeckManager>(
                    $"{_ownerName} drew {cardsDrawn} card(s). Hand: {HandCount}/{_maxHandSize}"
                );

            return cardsDrawn;
        }

        /// <summary>
        /// Draws a single card from the deck.
        /// </summary>
        /// <returns>True if a card was drawn, false if hand is full or no cards available</returns>
        public bool DrawCard()
        {
            if (IsHandFull)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName} cannot draw - hand is full ({_maxHandSize})"
                );
                return false;
            }

            if (IsDeckEmpty)
            {
                if (_discard.Count > 0)
                    ShuffleDiscardIntoDeck();
                else
                {
                    GameLogger.LogWarning<DeckManager>(
                        $"{_ownerName} cannot draw - deck and discard are empty"
                    );
                    return false;
                }
            }

            // Draw from top of deck
            CardData drawnCard = _deck[0];
            _deck.RemoveAt(0);
            _hand.Add(drawnCard);

            // Track Scandals drawn this turn (Celebrity on-draw payoffs read this via the context).
            if (drawnCard != null && drawnCard.CardType == Crookedile.Data.CardType.Scandal)
                _scandalsDrawnThisTurn++;

            EventBus.Publish(new CardDrawnEvent { Card = drawnCard, IsPlayer = _isPlayer });
            return true;
        }

        #endregion

        #region Playing Cards

        /// <summary>
        /// Plays a card by index in hand (moves it to the discard pile).
        /// </summary>
        public bool PlayCardAtIndex(int index)
        {
            if (index < 0 || index >= _hand.Count)
            {
                GameLogger.LogWarning<DeckManager>($"{_ownerName} invalid card index: {index}");
                return false;
            }

            CardData card = _hand[index];
            _hand.RemoveAt(index);
            _discard.Add(card);
            _retain.ConsumeMark(card); //a retained copy leaving the hand uses up its mark

            GameLogger.LogInfo<DeckManager>($"{_ownerName} played card: {card.CardName}");
            return true;
        }

        #endregion

        #region Allowance

        private readonly Dictionary<CardData, int> _allowance = new Dictionary<CardData, int>();

        /// <summary>Extra Allowance cap from allies (Trustee).</summary>
        public int AllowanceCapBonus { get; set; }

        /// <summary>The first Allowance card each turn keeps its point (Old Money Talks).</summary>
        public bool FirstAllowanceFreeEachTurn { get; set; }
        private bool _allowanceFreeUsedThisTurn;

        /// <summary>Allowance never drops below this (Family Fortune).</summary>
        public int AllowanceFloor { get; set; }

        public int AllowanceCap => NepoBabyConfig.Current.AllowanceCap + AllowanceCapBonus;

        /// <summary>
        /// The most this copy refills to: its printed Allowance plus the Trustee's bonus, never above
        /// <see cref="AllowanceCap"/>. 0 for a card without Allowance.
        /// </summary>
        public int FullAllowance(CardData card) =>
            card == null || card.BaseAllowance <= 0
                ? 0
                : Mathf.Min(card.BaseAllowance + AllowanceCapBonus, AllowanceCap);

        /// <summary>Allowance left on this copy; a card never touched this battle has its printed amount.</summary>
        public int GetAllowance(CardData card)
        {
            if (card == null || card.BaseAllowance <= 0)
                return 0;
            return _allowance.TryGetValue(card, out int left)
                ? left
                : Mathf.Min(card.BaseAllowance, AllowanceCap);
        }

        /// <summary>Uses one point after a play. Publishes <see cref="AllowanceRanOutEvent"/> at 0.</summary>
        public void UseAllowance(CardData card, bool keepPoint = false)
        {
            int left = GetAllowance(card);
            if (left <= 0)
                return;
            if (keepPoint)
                return;
            if (FirstAllowanceFreeEachTurn && !_allowanceFreeUsedThisTurn)
            {
                _allowanceFreeUsedThisTurn = true;
                return;
            }
            int next = Mathf.Max(left - 1, AllowanceFloor);
            SetAllowance(card, next);
            if (next == 0)
                EventBus.Publish(new AllowanceRanOutEvent { Card = card });
        }

        /// <summary>Refills a copy's Allowance to <see cref="FullAllowance"/>. Returns the points added.</summary>
        public int TopUp(CardData card)
        {
            int full = FullAllowance(card);
            int left = GetAllowance(card);
            if (full <= left)
                return 0;
            SetAllowance(card, full);
            return full - left;
        }

        /// <summary>Empties a copy's Allowance (Splurge). Returns the points removed.</summary>
        public int EmptyAllowance(CardData card)
        {
            int left = GetAllowance(card);
            if (left > 0)
                SetAllowance(card, 0);
            return left;
        }

        private void SetAllowance(CardData card, int value)
        {
            int before = GetAllowance(card);
            _allowance[card] = value;
            if (value != before)
                EventBus.Publish(new AllowanceChangedEvent { Card = card, Allowance = value });
        }

        #endregion

        #region Discarding Cards

        /// <summary>
        /// Called for every card an effect discards (and, when <see cref="OwedOnEndTurnDiscard"/>,
        /// the end-of-turn discard too). BattleManager plays Owed cards from here.
        /// </summary>
        public Action<CardData> OnOwedDiscard;

        /// <summary>Debt Collector: the end-of-turn hand discard also triggers Owed.</summary>
        public bool OwedOnEndTurnDiscard { get; set; }

        private void NotifyDiscard(CardData card, bool byEffect)
        {
            if (_isPlayer && card != null && card.IsOwed && (byEffect || OwedOnEndTurnDiscard))
                OnOwedDiscard?.Invoke(card);
        }

        /// <summary>
        /// Discards a card from hand without playing it.
        /// </summary>
        public bool DiscardCard(CardData card)
        {
            int idx = _hand.IndexOf(card);
            if (idx < 0)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName} cannot discard card - not in hand"
                );
                return false;
            }

            _hand.RemoveAt(idx);
            _discard.Add(card);
            _retain.ConsumeMark(card); //forced discard consumes the copy's retain mark too
            _cardsDiscardedThisTurn++;

            EventBus.Publish(
                new CardDiscardedEvent
                {
                    Card = card,
                    IsPlayer = _isPlayer,
                    ByEffect = true,
                }
            );
            GameLogger.LogInfo<DeckManager>($"{_ownerName} discarded card: {card.CardName}");
            NotifyDiscard(card, byEffect: true);
            return true;
        }

        /// <summary>
        /// Discards the hand at end of turn, skipping retained cards.
        /// Retained cards stay in hand for the next turn; their retain flag is cleared so they
        /// discard normally next end-of-turn unless retained again.
        /// </summary>
        /// <param name="byEffect">True when a card effect discards the hand (it counts for Owed);
        /// false for the end-of-turn discard.</param>
        public List<CardData> DiscardHand(bool byEffect = false)
        {
            var discarded = new List<CardData>();

            // Per-pass allowances so each retain mark protects exactly one copy this sweep.
            var pass = _retain.BeginDiscardPass();

            for (int i = _hand.Count - 1; i >= 0; i--)
            {
                CardData card = _hand[i];
                if (card.GetInnateRetain() || pass.TryRetain(card))
                    continue; // skip — stays in hand
                _hand.RemoveAt(i);
                _discard.Add(card);
                discarded.Add(card);
                EventBus.Publish(
                    new CardDiscardedEvent
                    {
                        Card = card,
                        IsPlayer = _isPlayer,
                        ByEffect = byEffect,
                    }
                );
            }
            foreach (var card in discarded)
                NotifyDiscard(card, byEffect);
            _retain.ClearTurnMarks(); // one-turn retains expire; battle-long retains persist

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} discarded {discarded.Count} card(s). "
                    + $"Hand retained: {_hand.Count}"
            );
            return discarded;
        }

        #endregion

        #region Exhausting Cards

        /// <summary>
        /// Exhausts a card (removes it from play until end of battle).
        /// </summary>
        public bool ExhaustCard(CardData card)
        {
            int idx = _hand.IndexOf(card);
            if (idx < 0)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName} cannot exhaust card - not in hand"
                );
                return false;
            }

            _hand.RemoveAt(idx);
            _exhaust.Add(card);

            EventBus.Publish(new CardExhaustedEvent { Card = card, IsPlayer = _isPlayer });
            GameLogger.LogInfo<DeckManager>($"{_ownerName} exhausted card: {card.CardName}");
            return true;
        }

        /// <summary>
        /// Exhausts a just-played card. It sits in discard while its effects resolve, so a
        /// reshuffling draw or a take-from-discard effect may have moved it to the draw pile or hand.
        /// ponytail: played cards have no limbo zone; add one if more effects trip over this.
        /// </summary>
        public bool ExhaustPlayedCard(CardData card)
        {
            List<CardData> source =
                _discard.Contains(card) ? _discard
                : _deck.Contains(card) ? _deck
                : null;
            if (source == null && _hand.Contains(card))
                return ExhaustCard(card); // publishes CardExhaustedEvent so the hand view drops it
            if (source == null)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName} cannot exhaust {card.CardName} - not in discard, draw pile or hand"
                );
                return false;
            }

            source.Remove(card);
            _exhaust.Add(card);

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} exhausted card from discard: {card.CardName}"
            );
            return true;
        }

        /// <summary>
        /// Moves a specific card from the exhaust pile back into the hand.
        /// Returns false if the card is not in the exhaust pile or the hand is full.
        /// </summary>
        /// <summary>Moves a card from the exhaust pile onto a random spot in the draw pile.</summary>
        public bool MoveFromExhaustToDrawPile(CardData card)
        {
            if (card == null || !_exhaust.Remove(card))
                return false;
            _deck.Insert(BattleRandom.Range(0, _deck.Count + 1), card);
            return true;
        }

        public bool MoveFromExhaustToHand(CardData card)
        {
            if (card == null || IsHandFull)
                return false;
            if (!_exhaust.Remove(card))
                return false;
            _hand.Add(card);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: took {card.CardName} back from exhaust"
            );
            EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = _isPlayer });
            return true;
        }

        /// <summary>
        /// Moves a specific card from the discard pile directly into the hand.
        /// Used by ChooseFromDiscardToHand effects and card-choice confirm callbacks.
        /// Returns false if the card is not in discard or the hand is full.
        /// </summary>
        public bool MoveFromDiscardToHand(CardData card)
        {
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: MoveFromDiscardToHand — card is null"
                );
                return false;
            }
            int idx = _discard.IndexOf(card);
            if (idx < 0)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: MoveFromDiscardToHand — card not in discard"
                );
                return false;
            }
            if (IsHandFull)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: MoveFromDiscardToHand — hand is full"
                );
                return false;
            }
            _discard.RemoveAt(idx);
            _hand.Add(card);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: Moved {card.CardName} from discard to hand"
            );
            EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = _isPlayer });
            return true;
        }

        /// <summary>
        /// Moves a specific card from the discard pile to the TOP of the draw pile.
        /// Top of deck = index 0 (DrawCard pulls from _deck[0]).
        /// Returns false if the card is not in discard.
        /// </summary>
        public bool MoveFromDiscardToDeck(CardData card)
        {
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: MoveFromDiscardToDeck — card is null"
                );
                return false;
            }
            int idx = _discard.IndexOf(card);
            if (idx < 0)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: MoveFromDiscardToDeck — card not in discard"
                );
                return false;
            }
            _discard.RemoveAt(idx);
            _deck.Insert(0, card); // index 0 = top (DrawCard reads _deck[0])
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: Moved {card.CardName} from discard to top of draw pile"
            );
            return true;
        }

        /// <summary>
        /// Moves one copy of <paramref name="card"/> from the draw pile into the hand (a Pull).
        /// Counts toward <see cref="CardsPulledThisTurn"/>. Returns false if the card isn't in
        /// the draw pile or the hand is full.
        /// </summary>
        public bool PullFromDrawPile(CardData card)
        {
            if (card == null || IsHandFull)
                return false;
            if (!_deck.Remove(card))
                return false;
            _hand.Add(card);
            _cardsPulledThisTurn++;
            GameLogger.LogInfo<DeckManager>($"{_ownerName}: pulled {card.CardName} into hand");
            EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = _isPlayer });
            return true;
        }

        /// <summary>
        /// The top <paramref name="count"/> cards of the draw pile, top first, without moving
        /// them. Never reshuffles the discard: a short draw pile shows fewer cards.
        /// </summary>
        public List<CardData> PeekTop(int count) =>
            _deck.GetRange(0, Mathf.Clamp(count, 0, _deck.Count));

        /// <summary>
        /// Discards one copy of <paramref name="card"/> straight from the draw pile (Scry).
        /// Not a discard from hand, so it doesn't count toward <see cref="CardsDiscardedThisTurn"/>.
        /// </summary>
        public bool DiscardFromDrawPile(CardData card)
        {
            if (card == null || !_deck.Remove(card))
                return false;
            _discard.Add(card);
            EventBus.Publish(
                new CardDiscardedEvent
                {
                    Card = card,
                    IsPlayer = _isPlayer,
                    ByEffect = true,
                }
            );
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: discarded {card.CardName} from the draw pile"
            );
            NotifyDiscard(card, byEffect: true);
            return true;
        }

        /// <summary>
        /// Moves one copy of <paramref name="card"/> from the draw pile to its top (Scry reorder).
        /// </summary>
        public bool MoveToTopOfDrawPile(CardData card)
        {
            if (card == null || !_deck.Remove(card))
                return false;
            _deck.Insert(0, card); // index 0 = top (DrawCard reads _deck[0])
            return true;
        }

        /// <summary>
        /// Moves a card from the hand to the top of the draw pile (Stacked Deck). Consumes the
        /// copy's retain mark, like any other way of leaving the hand.
        /// </summary>
        public bool MoveFromHandToTopOfDrawPile(CardData card)
        {
            int idx = _hand.IndexOf(card);
            if (idx < 0)
                return false;
            _hand.RemoveAt(idx);
            _retain.ConsumeMark(card);
            _deck.Insert(0, card); // index 0 = top (DrawCard reads _deck[0])
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: put {card.CardName} from hand on top of the draw pile"
            );
            return true;
        }

        /// <summary>
        /// Swaps <paramref name="oldCard"/> for <paramref name="newCard"/> in hand in-place.
        /// Used for UpgradeCardThisBattle to swap in the upgraded version.
        /// Returns false if oldCard is not currently in hand.
        /// </summary>
        public bool SwapCardInHand(CardData oldCard, CardData newCard)
        {
            int idx = _hand.IndexOf(oldCard);
            if (idx < 0 || newCard == null)
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: SwapCardInHand — card not found in hand or newCard is null"
                );
                return false;
            }
            _hand[idx] = newCard;
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: Upgraded {oldCard.CardName} → {newCard.CardName} in hand"
            );
            EventBus.Publish(
                new CardUpgradedEvent
                {
                    OldCard = oldCard,
                    NewCard = newCard,
                    IsPlayer = _isPlayer,
                }
            );
            return true;
        }

        /// <summary>
        /// Marks a card currently in hand as retained — it is not discarded at end of turn.
        /// Default duration is one turn (flag clears after EndTurn); pass
        /// <paramref name="untilEndOfBattle"/> = true for a retain that persists every turn
        /// until the card is played or the battle ends.
        /// </summary>
        public bool RetainCard(CardData card, bool untilEndOfBattle = false)
        {
            if (!_hand.Contains(card))
            {
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: RetainCard — {card?.CardName} is not in hand"
                );
                return false;
            }

            int copiesInHand = 0;
            foreach (var c in _hand)
                if (c == card)
                    copiesInHand++;

            if (!_retain.TryMark(card, copiesInHand, untilEndOfBattle))
            {
                GameLogger.LogInfo<DeckManager>(
                    $"{_ownerName}: all copies of {card.CardName} already retained"
                );
                return false;
            }

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: {card.CardName} marked as retained"
                    + (untilEndOfBattle ? " (until end of battle)" : " (this turn)")
            );
            EventBus.Publish(new CardRetainedEvent { Card = card, IsPlayer = _isPlayer });
            return true;
        }

        #endregion

        #region Per-Card Cost Overrides

        /// <summary>
        /// Reduces this card's AP cost by <paramref name="reduction"/> for the rest of the battle.
        /// Reductions stack additively; the floor applied at play time is 0.
        /// </summary>
        public void ApplyCostReduction(CardData card, int reduction)
        {
            if (card == null)
                return;
            int total = _costOverrides.ApplyReduction(card, reduction);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: {card.CardName} cost −{reduction} (total reduction: {total})"
            );
        }

        /// <summary>
        /// Makes this card cost 0 AP for the rest of the battle.
        /// Uses int.MaxValue as a sentinel so <see cref="GetCardCostReduction"/> can signal "free".
        /// </summary>
        public void MakeCardFreeThisBattle(CardData card)
        {
            if (card == null)
                return;
            _costOverrides.MakeFree(card);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: {card.CardName} is now free (0 AP) this battle"
            );
        }

        /// <summary>
        /// Returns the AP cost reduction that has been applied to this specific card this battle.
        /// Returns 0 if none was applied. Returns <see cref="int.MaxValue"/> if the card was made free.
        /// </summary>
        public int GetCardCostReduction(CardData card) =>
            card == null ? 0 : _costOverrides.GetReduction(card);

        /// <summary>Raises this card's AP cost until the turn ends (the Return-lane brake).</summary>
        public void IncreaseCostThisTurn(CardData card, int increase)
        {
            if (card == null || increase <= 0)
                return;
            int total = _costOverrides.IncreaseThisTurn(card, increase);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: {card.CardName} costs +{total} for the rest of the turn"
            );
        }

        /// <summary>Makes this card's next play this turn cost 0 AP.</summary>
        public void MakeCardFreeThisTurn(CardData card)
        {
            if (card == null)
                return;
            _costOverrides.MakeFreeThisTurn(card);
            GameLogger.LogInfo<DeckManager>($"{_ownerName}: {card.CardName} is free this turn");
        }

        /// <summary>This card's turn-scoped AP increase (0 if none).</summary>
        public int GetCostIncreaseThisTurn(CardData card) =>
            card == null ? 0 : _costOverrides.GetIncreaseThisTurn(card);

        /// <summary>True if this card's next play this turn is free.</summary>
        public bool IsFreeThisTurn(CardData card) =>
            card != null && _costOverrides.IsFreeThisTurn(card);

        /// <summary>Uses up a free-this-turn price once the card is played.</summary>
        public void ConsumeFreeThisTurn(CardData card)
        {
            if (card != null)
                _costOverrides.ConsumeFreeThisTurn(card);
        }

        /// <summary>
        /// Captures a snapshot of all current cost reductions so they can be restored later.
        /// Called by <see cref="MakeAllCardsFreeNextPlayEffect"/> before applying its transient
        /// free-all pass, so any pre-existing permanent reductions survive the revert.
        /// Safe to call even if a snapshot is already active (overwrites the old one).
        /// </summary>
        public void SnapshotCostReductions()
        {
            int entries = _costOverrides.Snapshot();
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: Cost-reduction snapshot captured ({entries} entries)"
            );
        }

        /// <summary>
        /// Restores cost reductions to the previously captured snapshot, discarding any transient
        /// changes made after the snapshot was taken.
        /// Called by <see cref="MakeAllCardsFreeNextPlayEffect"/>'s one-shot revert handler
        /// after the next card is played. No-op if no snapshot exists.
        /// </summary>
        public void RestoreCostReductionSnapshot()
        {
            if (_costOverrides.RestoreSnapshot())
                GameLogger.LogInfo<DeckManager>(
                    $"{_ownerName}: Cost reductions restored from snapshot"
                );
        }

        #endregion

        #region Shuffling

        /// <summary>
        /// Shuffles the deck.
        /// </summary>
        public void Shuffle()
        {
            if (_deck.Count <= 1)
                return;

            // Fisher-Yates shuffle
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = BattleRandom.Range(0, i + 1);
                CardData temp = _deck[i];
                _deck[i] = _deck[j];
                _deck[j] = temp;
            }

            GameLogger.LogInfo<DeckManager>($"{_ownerName} shuffled deck ({_deck.Count} cards)");
        }

        /// <summary>
        /// Moves all cards from discard pile to deck and shuffles.
        /// </summary>
        public void ShuffleDiscardIntoDeck()
        {
            if (_discard.Count == 0)
                return;

            int count = _discard.Count;
            _deck.AddRange(_discard);
            _discard.Clear();
            Shuffle();

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} shuffled {count} cards from discard into deck"
            );
            EventBus.Publish(new DeckReshuffledEvent { Count = count, IsPlayer = _isPlayer });
        }

        /// <summary>Where <see cref="RepositionCard"/> sends a card.</summary>
        public enum CardDestination
        {
            TopOfDrawPile = 0,
            BottomOfDrawPile = 1,
            ShuffledIntoDrawPile = 2,
            Hand = 3,
            Discard = 4,
        }

        /// <summary>
        /// Moves one copy of <paramref name="card"/> from the draw pile or discard to the given
        /// destination. Used by passive effects that reposition their own card without it being
        /// played (MoveOwnerCardEffect).
        /// ponytail: hand and exhaust are deliberately NOT valid sources — pulling a card out of
        /// the hand mid-turn needs hand-UI choreography; add when a card actually wants it.
        /// </summary>
        public bool RepositionCard(CardData card, CardDestination destination)
        {
            if (card == null)
                return false;

            // Locate the card: draw pile first, then discard. Hand/exhaust are not sources.
            List<CardData> source =
                _deck.Contains(card) ? _deck
                : _discard.Contains(card) ? _discard
                : null;
            if (source == null)
            {
                GameLogger.LogInfo<DeckManager>(
                    $"{_ownerName}: RepositionCard — {card.CardName} not in draw/discard, skipped"
                );
                return false;
            }

            if (destination == CardDestination.Hand && IsHandFull)
            {
                GameLogger.LogInfo<DeckManager>(
                    $"{_ownerName}: RepositionCard — hand full, {card.CardName} stays put"
                );
                return false;
            }

            source.Remove(card);
            switch (destination)
            {
                case CardDestination.TopOfDrawPile:
                    _deck.Insert(0, card); // index 0 = top (DrawCard reads _deck[0])
                    break;
                case CardDestination.BottomOfDrawPile:
                    _deck.Add(card);
                    break;
                case CardDestination.ShuffledIntoDrawPile:
                    _deck.Insert(BattleRandom.Range(0, _deck.Count + 1), card);
                    break;
                case CardDestination.Hand:
                    _hand.Add(card);
                    EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = _isPlayer });
                    break;
                case CardDestination.Discard:
                    _discard.Add(card);
                    break;
            }

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName}: Repositioned {card.CardName} → {destination}"
            );
            return true;
        }

        #endregion

        #region Queries

        /// <summary>
        /// Gets a card from hand by index.
        /// </summary>
        public CardData GetCardInHand(int index)
        {
            if (index < 0 || index >= _hand.Count)
                return null;

            return _hand[index];
        }

        /// <summary>
        /// Checks if a specific card is in hand.
        /// </summary>
        public bool IsCardInHand(CardData card) => _hand.Contains(card);

        /// <summary>
        /// Gets all cards in hand of a specific type.
        /// </summary>
        public List<CardData> GetCardsOfType(CardType cardType) =>
            _hand.Where(c => c.CardType == cardType).ToList();

        /// <summary>
        /// Gets all cards in hand with a specific tag.
        /// </summary>
        public List<CardData> GetCardsWithTag(string tag) =>
            _hand.Where(c => c.HasTag(tag)).ToList();

        #endregion

        #region Battle Lifecycle

        /// <summary>
        /// Called at the start of battle - draws initial hand.
        /// </summary>
        public void StartBattle(int initialHandSize)
        {
            _scandalsDrawnThisTurn = 0;
            _cardsPulledThisTurn = 0;
            _cardsDiscardedThisTurn = 0;
            _costOverrides.ClearTurnModifiers();
            // Innate cards go to the top of the deck (index 0 = next draw), so the opening draw takes them.
            // ponytail: more Innate cards than the opening hand leaves the extras on top for turn 2.
            var innate = _deck.Where(c => c != null && c.GetInnate()).ToList();
            if (innate.Count > 0)
            {
                _deck.RemoveAll(c => c != null && c.GetInnate());
                _deck.InsertRange(0, innate);
            }
            int drawn = DrawCards(initialHandSize);
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} drew initial hand of {drawn} cards (requested {initialHandSize}, "
                    + $"deck {_deck.Count}, hand cap {_maxHandSize})"
            );
            if (initialHandSize <= 0)
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName}: initial hand size is {initialHandSize} — check "
                        + "BattleManager > Starting Hand Size in the Inspector (should be > 0)."
                );
        }

        /// <summary>
        /// Called at the start of each turn.
        /// </summary>
        public void StartTurn(int cardsToDraw)
        {
            _allowanceFreeUsedThisTurn = false;
            _scandalsDrawnThisTurn = 0;
            _cardsPulledThisTurn = 0;
            _cardsDiscardedThisTurn = 0;
            _costOverrides.ClearTurnModifiers();
            DrawCards(cardsToDraw);
        }

        /// <summary>
        /// Called at the end of each turn - discards hand.
        /// </summary>
        public void EndTurn() => DiscardHand();

        /// <summary>
        /// Called at the end of battle - cleanup.
        /// </summary>
        public void EndBattle()
        {
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} battle ended. Exhausted: {_exhaust.Count} cards"
            );
        }

        #endregion

        #region Card Generation

        /// <summary>Adds a card to the draw pile and shuffles.</summary>
        public void AddCardToDeck(CardData card) => AddCardsToDeck(card, 1);

        /// <summary>
        /// Adds multiple copies of a card to the draw pile and shuffles.
        /// </summary>
        public void AddCardsToDeck(CardData card, int count)
        {
            card = ResolveToken(card);
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>($"{_ownerName} cannot add null card to deck");
                return;
            }
            count = WithExtraTokens(card, count);

            for (int i = 0; i < count; i++)
                _deck.Add(card);

            Shuffle();
            GameLogger.LogInfo<DeckManager>($"{_ownerName} added {count}x {card.CardName} to deck");
            EventBus.Publish(
                new CardGrantedEvent
                {
                    Card = card,
                    IsPlayer = _isPlayer,
                    Count = count,
                    ToDiscard = false,
                }
            );
        }

        /// <summary>Adds a card directly to hand (if space available).</summary>
        public bool AddCardToHand(CardData card) => AddCardsToHand(card, 1) == 1;

        /// <summary>
        /// Adds multiple copies of a card directly to hand (up to hand limit).
        /// Returns the number of copies actually added.
        /// </summary>
        public int AddCardsToHand(CardData card, int count)
        {
            card = ResolveToken(card);
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>($"{_ownerName} cannot add null card to hand");
                return 0;
            }
            count = WithExtraTokens(card, count);

            int cardsAdded = 0;
            for (int i = 0; i < count && !IsHandFull; i++)
            {
                _hand.Add(card);
                cardsAdded++;
            }

            if (cardsAdded < count)
                GameLogger.LogWarning<DeckManager>(
                    $"{_ownerName} hand full — only {cardsAdded}/{count} copies added"
                );
            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} added {cardsAdded}x {card.CardName} to hand"
            );
            return cardsAdded;
        }

        /// <summary>
        /// Adds a card directly to the discard pile (e.g. a status or curse card granted by an enemy effect).
        /// </summary>
        public void AddCardToDiscard(CardData card) => AddCardsToDiscard(card, 1);

        /// <summary>
        /// Adds multiple copies of a card directly to the discard pile.
        /// </summary>
        public void AddCardsToDiscard(CardData card, int count)
        {
            card = ResolveToken(card);
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>($"{_ownerName} cannot add null card to discard");
                return;
            }
            count = WithExtraTokens(card, count);

            for (int i = 0; i < count; i++)
                _discard.Add(card);

            GameLogger.LogInfo<DeckManager>(
                $"{_ownerName} added {count}x {card.CardName} to discard"
            );
            EventBus.Publish(
                new CardGrantedEvent
                {
                    Card = card,
                    IsPlayer = _isPlayer,
                    Count = count,
                    ToDiscard = true,
                }
            );
        }

        #endregion

        #region Debugging

        /// <summary>
        /// Gets a summary of all card zones.
        /// </summary>
        public string GetStatusString() =>
            $"Deck: {DeckCount} | Hand: {HandCount}/{_maxHandSize} | Discard: {DiscardCount} | Exhaust: {ExhaustCount}";

        #endregion
    }
}
