using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using UnityEngine;
using EventBus = Crookedile.Core.EventBus;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// The player's cards in battle: the draw pile, hand, discard and exhaust piles, and every way a card moves between
    /// them. What a card costs is <see cref="Costs"/>; its Allowance is <see cref="Allowance"/>.
    ///
    /// Every copy of a card is its own <see cref="CardData"/> object here (<see cref="NewCopy"/>), so a reference means
    /// one copy: the one the player clicked or picked, kept, or made cheaper. To ask whether two cards are the same card,
    /// compare their IDs.
    /// </summary>
    public class DeckManager
    {
        /// <summary>Where <see cref="RepositionCard"/> sends a card.</summary>
        public enum CardDestination
        {
            TopOfDrawPile = 0,
            BottomOfDrawPile = 1,
            ShuffledIntoDrawPile = 2,
            Hand = 3,
            Discard = 4,
        }

        // Index 0 is the top of the draw pile. The other piles run oldest to newest.
        private readonly List<CardData> _deck = new List<CardData>();
        private readonly List<CardData> _hand = new List<CardData>();
        private readonly List<CardData> _discard = new List<CardData>();
        private readonly List<CardData> _exhaust = new List<CardData>();
        private int _maxHandSize = 10;

        private readonly RetainTracker _retain = new RetainTracker();
        private readonly Dictionary<string, CardData> _tokenReplacements = new();
        private int _extraTokenCopies;

        // Every card object that has been in this battle, whether or not it still is.
        private readonly HashSet<CardData> _seen = new HashSet<CardData>();

        /// <summary>
        /// An Allowance card or Policy in the deck is never the asset itself, even as the only copy: an effect can put
        /// the asset's passives in play next to it (<see cref="PutPolicyInPlayEffect"/>).
        /// ponytail: a Policy generated mid-battle can be the asset; instantiate it too if one ever has a once-per-turn
        /// passive.
        /// </summary>
        public DeckManager(IEnumerable<CardData> cards)
        {
            Hand = _hand.AsReadOnly();
            DiscardPile = _discard.AsReadOnly();
            ExhaustPile = _exhaust.AsReadOnly();
            DrawPile = _deck.AsReadOnly();

            foreach (var card in cards)
                _deck.Add(
                    NewCopy(
                        card != null && (card.BaseAllowance > 0 || card.IsActivatedPassive)
                            ? UnityEngine.Object.Instantiate(card)
                            : card
                    )
                );
            Shuffle();
        }

        /// <summary>
        /// The object for one more copy of <paramref name="card"/>: the card itself the first time it comes into the
        /// battle, an instance of it every time after.
        /// </summary>
        private CardData NewCopy(CardData card)
        {
            if (card == null || _seen.Add(card))
                return card;
            CardData copy = UnityEngine.Object.Instantiate(card);
            _seen.Add(copy);
            return copy;
        }

        #region State

        /// <summary>What card effects have done to each card's energy cost.</summary>
        public CardCostOverrides Costs { get; } = new CardCostOverrides();

        public CardAllowance Allowance { get; } = new CardAllowance();

        // Live views: they follow the piles.
        public IReadOnlyList<CardData> Hand { get; }
        public IReadOnlyList<CardData> DiscardPile { get; }
        public IReadOnlyList<CardData> ExhaustPile { get; }

        /// <summary>The draw pile, top card first.</summary>
        public IReadOnlyList<CardData> DrawPile { get; }

        public int DeckCount => _deck.Count;
        public int HandCount => _hand.Count;
        public int DiscardCount => _discard.Count;
        public int ExhaustCount => _exhaust.Count;

        /// <summary>A copy of every pile in one list: draw pile, hand, discard, exhaust.</summary>
        public IReadOnlyList<CardData> AllCards =>
            _deck.Concat(_hand).Concat(_discard).Concat(_exhaust).ToList();

        public bool IsHandFull => _hand.Count >= _maxHandSize;

        /// <summary>Shrinks the hand limit for the battle (Talk Show Host's cost). Never below 1.</summary>
        public void ReduceMaxHandSize(int amount) =>
            _maxHandSize = Mathf.Max(1, _maxHandSize - amount);

        public bool IsCardInHand(CardData card) => _hand.Contains(card);

        /// <summary>The Latch of every card in hand, added up.</summary>
        public int LatchInHand => _hand.Sum(card => card != null ? card.Latch : 0);

        /// <summary>Scandals drawn this turn (Celebrity on-draw payoffs).</summary>
        public int ScandalsDrawnThisTurn { get; private set; }

        /// <summary>Cards pulled from the draw pile into hand this turn (<see cref="PullFromDrawPile"/>).</summary>
        public int CardsPulledThisTurn { get; private set; }

        /// <summary>
        /// Cards discarded from hand this turn by effects (<see cref="DiscardCard"/>). Played cards and the end-of-turn
        /// sweep don't count.
        /// </summary>
        public int CardsDiscardedThisTurn { get; private set; }

        #endregion

        #region Turns

        /// <summary>Deals the opening hand. Innate cards go on top first, so the deal takes them.</summary>
        // ponytail: more Innate cards than the opening hand leaves the extras on top for turn 2.
        public void StartBattle(int openingHand)
        {
            ResetTurnState();
            var innate = _deck.Where(card => card != null && card.GetInnate()).ToList();
            _deck.RemoveAll(card => card != null && card.GetInnate());
            _deck.InsertRange(0, innate);

            DrawCards(openingHand);
            if (openingHand <= 0)
                GameLogger.LogWarning<DeckManager>(
                    $"Opening hand size is {openingHand}: check BattleManager > Starting Hand Size."
                );
        }

        public void StartTurn(int cardsToDraw)
        {
            ResetTurnState();
            DrawCards(cardsToDraw);
        }

        public void EndTurn() => DiscardHand();

        private void ResetTurnState()
        {
            ScandalsDrawnThisTurn = 0;
            CardsPulledThisTurn = 0;
            CardsDiscardedThisTurn = 0;
            Costs.ClearTurnModifiers();
            Allowance.StartTurn();
        }

        #endregion

        #region Draw pile

        /// <summary>
        /// Draws up to <paramref name="count"/> cards, shuffling the discard back in when the draw pile runs out. Stops
        /// at a full hand or when no cards are left. Returns the number drawn.
        /// </summary>
        public int DrawCards(int count)
        {
            int drawn = 0;
            while (drawn < count && DrawCard())
                drawn++;
            if (drawn > 0)
                GameLogger.LogInfo<DeckManager>($"Drew {drawn} card(s). Hand: {HandCount}/{_maxHandSize}");
            return drawn;
        }

        /// <summary>Draws one card. False when the hand is full or no cards are left to draw.</summary>
        public bool DrawCard()
        {
            if (IsHandFull)
                return false;
            if (_deck.Count == 0)
                ShuffleDiscardIntoDeck();
            if (_deck.Count == 0)
                return false;

            CardData card = _deck[0];
            _deck.RemoveAt(0);
            _hand.Add(card);
            if (card != null && card.CardType == CardType.Scandal)
                ScandalsDrawnThisTurn++;
            EventBus.Publish(new CardDrawnEvent { Card = card, IsPlayer = true });
            return true;
        }

        /// <summary>
        /// The top <paramref name="count"/> cards of the draw pile, top first, without moving them. Never reshuffles the
        /// discard: a short draw pile shows fewer cards.
        /// </summary>
        public List<CardData> PeekTop(int count) =>
            _deck.GetRange(0, Mathf.Clamp(count, 0, _deck.Count));

        private void Shuffle()
        {
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = BattleRandom.Range(0, i + 1);
                (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
            }
        }

        private void ShuffleDiscardIntoDeck()
        {
            if (_discard.Count == 0)
                return;

            int count = _discard.Count;
            _deck.AddRange(_discard);
            _discard.Clear();
            Shuffle();
            GameLogger.LogInfo<DeckManager>($"Shuffled {count} cards from the discard into the draw pile");
            EventBus.Publish(new DeckReshuffledEvent { Count = count, IsPlayer = true });
        }

        private void InsertAtRandom(CardData card) =>
            _deck.Insert(BattleRandom.Range(0, _deck.Count + 1), card);

        #endregion

        #region Leaving the hand

        /// <summary>
        /// Moves the played card at <paramref name="index"/> from the hand to the discard, where it waits while its
        /// effects resolve.
        /// </summary>
        public bool PlayCardAtIndex(int index)
        {
            if (index < 0 || index >= _hand.Count)
            {
                GameLogger.LogWarning<DeckManager>($"Invalid hand index: {index}");
                return false;
            }

            CardData card = _hand[index];
            _hand.RemoveAt(index);
            _discard.Add(card);
            _retain.Unmark(card);
            return true;
        }

        /// <summary>
        /// Called for each Owed card an effect discards, and for those in the end-of-turn discard when
        /// <see cref="OwedOnEndTurnDiscard"/>. BattleManager plays them from here.
        /// </summary>
        public Action<CardData> OnOwedDiscard;

        /// <summary>Debt Collector: the end-of-turn discard also triggers Owed.</summary>
        public bool OwedOnEndTurnDiscard { get; set; }

        /// <summary>An effect discards <paramref name="card"/> from the hand.</summary>
        public bool DiscardCard(CardData card)
        {
            if (!_hand.Remove(card))
            {
                GameLogger.LogWarning<DeckManager>("Cannot discard card - not in hand");
                return false;
            }

            _discard.Add(card);
            _retain.Unmark(card);
            CardsDiscardedThisTurn++;
            GameLogger.LogInfo<DeckManager>($"Discarded {card.CardName}");
            PublishDiscarded(card, byEffect: true);
            NotifyOwed(card, byEffect: true);
            return true;
        }

        /// <summary>
        /// Discards every card in hand that isn't retained. One-turn retains are used up; battle-long ones stay.
        /// Returns the cards discarded.
        /// </summary>
        /// <param name="byEffect">True when a card effect discards the hand, which counts for Owed; false for the
        /// end-of-turn discard.</param>
        public List<CardData> DiscardHand(bool byEffect = false)
        {
            var discarded = new List<CardData>();
            for (int i = _hand.Count - 1; i >= 0; i--)
            {
                CardData card = _hand[i];
                if (card.GetInnateRetain() || _retain.IsMarked(card))
                    continue;
                _hand.RemoveAt(i);
                _discard.Add(card);
                discarded.Add(card);
                PublishDiscarded(card, byEffect);
            }
            foreach (var card in discarded)
                NotifyOwed(card, byEffect);
            _retain.ClearTurnMarks();

            GameLogger.LogInfo<DeckManager>($"Discarded {discarded.Count} card(s), kept {_hand.Count}");
            return discarded;
        }

        /// <summary>Discards <paramref name="card"/> straight from the draw pile (Scry).</summary>
        public bool DiscardFromDrawPile(CardData card)
        {
            if (!Take(card, _deck))
                return false;
            _discard.Add(card);
            GameLogger.LogInfo<DeckManager>($"Discarded {card.CardName} from the draw pile");
            PublishDiscarded(card, byEffect: true);
            NotifyOwed(card, byEffect: true);
            return true;
        }

        private static void PublishDiscarded(CardData card, bool byEffect) =>
            EventBus.Publish(
                new CardDiscardedEvent
                {
                    Card = card,
                    IsPlayer = true,
                    ByEffect = byEffect,
                }
            );

        private void NotifyOwed(CardData card, bool byEffect)
        {
            if (card != null && card.IsOwed && (byEffect || OwedOnEndTurnDiscard))
                OnOwedDiscard?.Invoke(card);
        }

        /// <summary>Takes <paramref name="card"/> in hand out of play until the battle ends.</summary>
        public bool ExhaustCard(CardData card)
        {
            if (!_hand.Remove(card))
            {
                GameLogger.LogWarning<DeckManager>("Cannot exhaust card - not in hand");
                return false;
            }

            _exhaust.Add(card);
            _retain.Unmark(card);
            GameLogger.LogInfo<DeckManager>($"Exhausted {card.CardName}");
            EventBus.Publish(new CardExhaustedEvent { Card = card, IsPlayer = true });
            return true;
        }

        /// <summary>
        /// Exhausts a just-played card. It sits in the discard while its effects resolve, so a reshuffling draw or a
        /// take-from-discard effect may have moved it to the draw pile or hand.
        /// ponytail: played cards have no limbo zone; add one if more effects trip over this.
        /// </summary>
        public bool ExhaustPlayedCard(CardData card)
        {
            if (!Take(card, _discard, _deck))
                return ExhaustCard(card); // publishes CardExhaustedEvent so the hand view drops it
            _exhaust.Add(card);
            GameLogger.LogInfo<DeckManager>($"Exhausted {card.CardName} after its play");
            return true;
        }

        /// <summary>Puts a card from the hand on top of the draw pile (Stacked Deck).</summary>
        public bool MoveFromHandToTopOfDrawPile(CardData card)
        {
            if (!Take(card, _hand))
                return false;
            _retain.Unmark(card);
            _deck.Insert(0, card);
            return true;
        }

        #endregion

        #region Between piles

        /// <summary>Takes the card out of whichever of these piles has it.</summary>
        private static bool Take(CardData card, params List<CardData>[] piles)
        {
            if (card == null)
                return false;
            foreach (var pile in piles)
                if (pile.Remove(card))
                    return true;
            return false;
        }

        /// <summary>Puts a card taken from another pile in the hand. Not a draw.</summary>
        private void Recover(CardData card)
        {
            _hand.Add(card);
            GameLogger.LogInfo<DeckManager>($"Took {card.CardName} into the hand");
            EventBus.Publish(new CardRecoveredEvent { Card = card, IsPlayer = true });
        }

        /// <summary>False if the card isn't exhausted or the hand is full.</summary>
        public bool MoveFromExhaustToHand(CardData card)
        {
            if (IsHandFull || !Take(card, _exhaust))
                return false;
            Recover(card);
            return true;
        }

        /// <summary>Moves an exhausted card to a random place in the draw pile.</summary>
        public bool MoveFromExhaustToDrawPile(CardData card)
        {
            if (!Take(card, _exhaust))
                return false;
            InsertAtRandom(card);
            return true;
        }

        /// <summary>False if the card isn't in the discard or the hand is full.</summary>
        public bool MoveFromDiscardToHand(CardData card)
        {
            if (IsHandFull || !Take(card, _discard))
                return false;
            Recover(card);
            return true;
        }

        public bool MoveFromDiscardToTopOfDrawPile(CardData card)
        {
            if (!Take(card, _discard))
                return false;
            _deck.Insert(0, card);
            return true;
        }

        /// <summary>
        /// Takes <paramref name="card"/> from the draw pile into the hand (a Pull). Counts toward
        /// <see cref="CardsPulledThisTurn"/>. False if it isn't in the draw pile or the hand is full.
        /// </summary>
        public bool PullFromDrawPile(CardData card)
        {
            if (IsHandFull || !Take(card, _deck))
                return false;
            CardsPulledThisTurn++;
            Recover(card);
            return true;
        }

        /// <summary>Moves <paramref name="card"/> in the draw pile to its top (Scry reorder).</summary>
        public bool MoveToTopOfDrawPile(CardData card)
        {
            if (!Take(card, _deck))
                return false;
            _deck.Insert(0, card);
            return true;
        }

        /// <summary>
        /// Moves <paramref name="card"/> from the draw pile or the discard to
        /// <paramref name="destination"/>. False if it is in neither, or the hand it should go to is full.
        /// ponytail: the hand is not a source, because taking a card out of it mid-turn needs hand UI choreography.
        /// </summary>
        public bool RepositionCard(CardData card, CardDestination destination)
        {
            if (destination == CardDestination.Hand && IsHandFull)
                return false;
            if (!Take(card, _deck, _discard))
                return false;
            switch (destination)
            {
                case CardDestination.TopOfDrawPile:
                    _deck.Insert(0, card);
                    break;
                case CardDestination.BottomOfDrawPile:
                    _deck.Add(card);
                    break;
                case CardDestination.ShuffledIntoDrawPile:
                    InsertAtRandom(card);
                    break;
                case CardDestination.Hand:
                    Recover(card);
                    break;
                case CardDestination.Discard:
                    _discard.Add(card);
                    break;
            }
            return true;
        }

        #endregion

        #region Cards in hand

        /// <summary>Swaps a card in hand for its upgraded version, in the same place and still retained if it was.</summary>
        public bool SwapCardInHand(CardData oldCard, CardData newCard)
        {
            int idx = _hand.IndexOf(oldCard);
            if (idx < 0 || newCard == null)
            {
                GameLogger.LogWarning<DeckManager>("SwapCardInHand: card not in hand, or no card to swap in");
                return false;
            }
            newCard = NewCopy(newCard);
            _hand[idx] = newCard;
            _retain.TransferMark(oldCard, newCard);
            GameLogger.LogInfo<DeckManager>($"Upgraded {oldCard.CardName} in hand");
            EventBus.Publish(
                new CardUpgradedEvent
                {
                    OldCard = oldCard,
                    NewCard = newCard,
                    IsPlayer = true,
                }
            );
            return true;
        }

        /// <summary>
        /// Keeps a card in hand through the end-of-turn discard: this turn's, or every turn's until it leaves the hand.
        /// False if it isn't in hand or is already kept that long.
        /// </summary>
        public bool RetainCard(CardData card, bool untilEndOfBattle = false)
        {
            if (!_hand.Contains(card) || !_retain.TryMark(card, untilEndOfBattle))
                return false;
            GameLogger.LogInfo<DeckManager>(
                $"Retained {card.CardName} {(untilEndOfBattle ? "until it is played" : "this turn")}"
            );
            EventBus.Publish(new CardRetainedEvent { Card = card, IsPlayer = true });
            return true;
        }

        #endregion

        #region Cards made in battle

        /// <summary>
        /// Turns one token into another for this battle: every copy now, and every copy made later. Copies kept in hand
        /// stay kept.
        /// </summary>
        public void InstallTokenReplacement(CardData source, CardData replacement)
        {
            if (source == null || replacement == null || source == replacement)
                return;

            _tokenReplacements[source.ID] = replacement;
            foreach (var pile in new[] { _deck, _hand, _discard, _exhaust })
                for (int i = 0; i < pile.Count; i++)
                {
                    CardData token = ResolveToken(pile[i]);
                    if (token == pile[i])
                        continue;
                    token = NewCopy(token);
                    if (pile == _hand)
                        _retain.TransferMark(pile[i], token);
                    pile[i] = token;
                }
        }

        /// <summary>Each token made this battle (Soundbite, Movie Quote; never junk) brings this many more copies.</summary>
        public void AddExtraTokenCopies(int extra) => _extraTokenCopies += extra;

        public void AddCardToDeck(CardData card) => AddCardsToDeck(card, 1);

        /// <summary>Adds copies of a card to the draw pile and shuffles it.</summary>
        public void AddCardsToDeck(CardData card, int count)
        {
            if (!ResolveGrant(ref card, ref count))
                return;
            for (int i = 0; i < count; i++)
                _deck.Add(NewCopy(card));
            Shuffle();
            PublishGranted(card, count, toDiscard: false);
        }

        public void AddCardsToDiscard(CardData card, int count)
        {
            if (!ResolveGrant(ref card, ref count))
                return;
            for (int i = 0; i < count; i++)
                _discard.Add(NewCopy(card));
            PublishGranted(card, count, toDiscard: true);
        }

        public bool AddCardToHand(CardData card) => AddCardsToHand(card, 1) == 1;

        /// <summary>Adds copies of a card to the hand until it is full. Returns the number added.</summary>
        public int AddCardsToHand(CardData card, int count)
        {
            if (!ResolveGrant(ref card, ref count))
                return 0;
            int added = 0;
            for (; added < count && !IsHandFull; added++)
                _hand.Add(NewCopy(card));
            GameLogger.LogInfo<DeckManager>($"Added {added}/{count}x {card.CardName} to the hand");
            return added;
        }

        private CardData ResolveToken(CardData card) =>
            card != null && _tokenReplacements.TryGetValue(card.ID, out var replacement)
                ? replacement
                : card;

        /// <summary>The card and number of copies a grant really makes, after token rules. False without a card.</summary>
        private bool ResolveGrant(ref CardData card, ref int count)
        {
            card = ResolveToken(card);
            if (card == null)
            {
                GameLogger.LogWarning<DeckManager>("Cannot add a missing card");
                return false;
            }
            if (count > 0 && card.IsGeneratedOnly && !card.IsJunk)
                count += _extraTokenCopies;
            return true;
        }

        private static void PublishGranted(CardData card, int count, bool toDiscard)
        {
            GameLogger.LogInfo<DeckManager>(
                $"Added {count}x {card.CardName} to the {(toDiscard ? "discard" : "draw pile")}"
            );
            EventBus.Publish(
                new CardGrantedEvent
                {
                    Card = card,
                    IsPlayer = true,
                    Count = count,
                    ToDiscard = toDiscard,
                }
            );
        }

        #endregion
    }
}
