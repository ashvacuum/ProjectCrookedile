using System;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using UnityEngine;

namespace Crookedile.Data.Tutorials
{
    /// <summary>
    /// What ends a tutorial step and what the player may do meanwhile. While a step runs its gate is the battle's
    /// <see cref="IBattleInputGate"/>: by default nothing may be played and the turn can't end. One mechanic per gate.
    /// </summary>
    [Serializable]
    public abstract class TutorialGate : IBattleInputGate
    {
        /// <summary>True once the step's action happened (or it was skipped).</summary>
        public bool Done { get; protected set; }

        /// <summary>The step shows a Continue button that completes it.</summary>
        public virtual bool ShowsContinue => false;

        /// <summary>Enemy the step points at and plays must land on; -1 = none.</summary>
        public virtual int TargetEnemy => -1;

        /// <summary>Cards the step lights in the hand; null = none.</summary>
        public virtual bool LightsCard(CardData card) => false;

        public virtual void Begin(BattleManager battle) => Done = false;

        public virtual void End() { }

        public void Continue()
        {
            if (ShowsContinue)
                Done = true;
        }

        public virtual bool AllowsPlay(CardData card, int targetIndex) => false;

        public virtual bool AllowsEndTurn() => false;

        public abstract string Describe();
    }

    /// <summary>Holds everything until the player presses Continue.</summary>
    [Serializable]
    public class ContinueGate : TutorialGate
    {
        public override bool ShowsContinue => true;

        public override string Describe() => "Press Continue";
    }

    /// <summary>Holds everything but End Turn until the player ends the turn.</summary>
    [Serializable]
    public class EndTurnGate : TutorialGate
    {
        public override void Begin(BattleManager battle)
        {
            base.Begin(battle);
            EventBus.Subscribe<TurnEndedEvent>(OnTurnEnded);
        }

        public override void End() => EventBus.Unsubscribe<TurnEndedEvent>(OnTurnEnded);

        private void OnTurnEnded(TurnEndedEvent e)
        {
            if (e.WasPlayerTurn)
                Done = true;
        }

        public override bool AllowsEndTurn() => true;

        public override string Describe() => "End the turn";
    }

    /// <summary>
    /// Holds the battle to one kind of card played on one enemy. On start it makes sure such a card is in hand,
    /// pulling one from the draw or discard pile; with none anywhere it skips itself, or waits if Skip If Missing
    /// is off.
    /// </summary>
    [Serializable]
    public abstract class PlayCardGate : TutorialGate
    {
        [Tooltip("Enemy slot (0 = leftmost) the card must be played on.")]
        [SerializeField, Min(0)]
        private int _enemy;

        [Tooltip("With no such card in the deck, skip this step instead of waiting.")]
        [SerializeField]
        private bool _skipIfMissing = true;

        public override int TargetEnemy => _enemy;

        protected abstract bool Matches(CardData card);

        public override bool LightsCard(CardData card) => Matches(card);

        public override void Begin(BattleManager battle)
        {
            base.Begin(battle);
            EventBus.Subscribe<CardPlayedEvent>(OnPlayed);
            var deck = battle?.PlayerDeck;
            if (deck == null || deck.Hand.Any(Matches))
                return;
            var fromDraw = deck.DrawPile.FirstOrDefault(Matches);
            if (fromDraw != null && deck.MoveToTopOfDrawPile(fromDraw) && deck.DrawCard())
                return;
            var fromDiscard = deck.DiscardPile.FirstOrDefault(Matches);
            if (fromDiscard != null && deck.MoveFromDiscardToHand(fromDiscard))
                return;
            if (_skipIfMissing)
                Done = true;
        }

        public override void End() => EventBus.Unsubscribe<CardPlayedEvent>(OnPlayed);

        private void OnPlayed(CardPlayedEvent e)
        {
            if (e.IsPlayer && Matches(e.Card))
                Done = true;
        }

        public override bool AllowsPlay(CardData card, int targetIndex) =>
            Matches(card) && (targetIndex < 0 || targetIndex == _enemy);

        protected static bool Has<T>(CardData card)
            where T : BattleEffect =>
            card != null && (card.IsUpgraded ? card.UpgradedEffects : card.Effects).Any(e => e is T); // the version in hand
    }

    /// <summary>Play a card that raises an enemy's Hostility.</summary>
    [Serializable]
    public class PlayRilingCardGate : PlayCardGate
    {
        protected override bool Matches(CardData card) => Has<RaiseTargetHostilityEffect>(card);

        public override string Describe() => "Play a card that raises Hostility";
    }

    /// <summary>Play a card that lowers an enemy's Hostility.</summary>
    [Serializable]
    public class PlayCalmingCardGate : PlayCardGate
    {
        protected override bool Matches(CardData card) =>
            Has<ReduceHostilityEffect>(card) || Has<SootheReductionEffect>(card);

        public override string Describe() => "Play a card that lowers Hostility";
    }
}
