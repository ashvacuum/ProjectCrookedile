using Crookedile.Core;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;

// ═══════════════════════════════════════════════════════════════════════════════
// BATTLE EVENTS — quick reference
//
// All events flow through the static EventBus (Assets/Scripts/Core/EventBus.cs).
//   Subscribe:   EventBus.Subscribe<FooEvent>(OnFoo);       // call in OnEnable
//   Unsubscribe: EventBus.Unsubscribe<FooEvent>(OnFoo);     // call in OnDisable
//   Publish:     EventBus.Publish(new FooEvent { ... });
//
#region Lifecycle
//   BattleStartedEvent       Publisher: BattleManager.StartBattle
//                            Subscribers: BattleUI, EnemyController
//
//   BattleEndedEvent         Publisher: BattleManager (BattleEndState)
//                            Subscribers: BattleUI, CampaignManager
//
#endregion

#region Turns
//   TurnStartedEvent         Publisher: BattleManager (TurnStartState)
//                            Subscribers: BattleUI, EnemyController
//
//   TurnEndedEvent           Publisher: BattleManager (TurnEndState)
//                            Subscribers: BattleUI
//
#endregion

#region Cards
//   CardDrawnEvent           Publisher: DeckManager.DrawCards
//                            Subscribers: BattleUI, PassiveResolver (future)
//
//   CardPlayedEvent          Publisher: BattleManager.PlayCard
//                            Subscribers: BattleUI
//
//   CardDiscardedEvent       Publisher: DeckManager.DiscardCard
//                            Subscribers: BattleUI
//
//   CardExhaustedEvent       Publisher: DeckManager.ExhaustCard
//                            Subscribers: BattleUI
//
#endregion

#region Effects
//   DamageDealtEvent         Publisher: EffectResolver
//                            Subscribers: BattleUI combat log
//
//   HealingAppliedEvent      Publisher: EffectResolver
//                            Subscribers: BattleUI combat log
//
//   StatusEffectAppliedEvent Publisher: EffectResolver
//                            Subscribers: BattleUI status icons
//
#endregion

#region Resources
//   ActionPointsChangedEvent Publisher: BattleStats (GainActionPoints / PayCost)
//                            Subscribers: BattleUI AP display
//
//   SupportChangedEvent      Publisher: OpinionLedger (gain / absorb / decay)
//                            Subscribers: BattleUI Support display
//   DenialChangedEvent       Publisher: OpinionLedger (gain / absorb / decay)
//                            Subscribers: BattleUI Denial display
//
//   HostilityChangedEvent      Publisher: BattleStats (any hostility change)
//                              Subscribers: BattleUI hostility bar, EnemySlotUI
//
//   EnemyMaxedHostilityEvent   Publisher: BattleStats (below-max → max)
//                              Subscribers: PassiveResolver (EnemyMaxedHostilityTrigger)
//   EnemyMaxedReceptiveEvent   Publisher: BattleStats (above-min → min)
//                              Subscribers: PassiveResolver (EnemyMaxedReceptiveTrigger)
//   EnemyBecameHostileEvent    Publisher: BattleStats (≤0 → >0 crossing)
//                              Subscribers: PassiveResolver (EnemyBecameHostileTrigger)
//   EnemyBecameReceptiveEvent  Publisher: BattleStats (≥0 → <0 crossing)
//                              Subscribers: PassiveResolver (EnemyBecameReceptiveTrigger)
//   EnemyNeutralizedEvent      Publisher: BattleStats (non-zero → 0)
//                              Subscribers: PassiveResolver (EnemyNeutralizedTrigger)
//
//   GlamourGainedEvent / GlamourSpentEvent / GlamourTickedEvent / GlamourStrippedEvent
//                              Publisher: BattleManager, Glamour effects
//                              Subscribers: BattlePanel refresh, playtests, passives
//   OwedGlamourChangedEvent    Publisher: CelebrityState (every owed Glamour change)
//                              Subscribers: BattlePanel refresh
//   AllowanceChangedEvent      Publisher: DeckManager (use / Top Up / Splurge)
//                              Subscribers: BattlePanel refresh
//
#endregion

#region Opinion Meter
//   OpinionChangedEvent        Publisher: OpinionLedger (Raise / Lower)
//                              Subscribers: BattleUI (OpinionMeterUI)
//
//   JudgmentEvent              Publisher: BattleManager (TurnEndState — turn limit reached)
//                              Subscribers: BattleUI (result log)
//
//   TurnLimitUpdatedEvent      Publisher: BattleManager (TurnEndState — each player turn)
//                              Subscribers: BattleUI (OpinionMeterUI countdown)
//
//   EnemySkippedTurnEvent      Publisher: BattleManager (OpponentTurnState — receptive skip)
//                              Subscribers: BattleUI (battle log)
//
#endregion

#region Enemy
//   EnemyIntentDeclaredEvent   Publisher: EnemyController (at start of player turn)
//                              Subscribers: BattleUI (EnemySlotUI)
//
//   (Hostility changes flow through HostilityChangedEvent — see Resources section above.)
//
//   EnemyDefeatedEvent         Publisher: BattleManager
//                              Subscribers: BattleUI, BattleManager (focus auto-advance)
//
//   EnemySummonedEvent         Publisher: BattleManager.SummonMinions
//                              Subscribers: BattleUI (spawns new enemy slot)
//
#endregion

//   (Player input — end turn, play card — is a DIRECT METHOD CALL on BattleManager
//    (RequestEndTurn / RequestPlayCard), not an event. The bus carries notifications
//    only; commands go through references.)
//
// ═══════════════════════════════════════════════════════════════════════════════

namespace Crookedile.Gameplay.Battle
{
    public struct BossIntentsDeclaredEvent : IGameEvent
    {
        public BossController Boss;
    }

    public struct BossActingEvent : IGameEvent
    {
        public BossController Boss;
        public EnemyMoveData Move;
        public int IntentIndex;
    }

    #region Battle Lifecycle Events

    /// <summary>
    /// Published by <c>BattleManager</c> whenever it transitions between states.
    /// This is the single authoritative event for driving structural UI changes — panels,
    /// buttons, and hand visibility should all be gated on this rather than on individual
    /// turn/battle events.
    /// </summary>
    public struct BattleStateChangedEvent : IGameEvent
    {
        public BattleState Previous;
        public BattleState Current;
    }

    /// Published by <c>BattleManager.StartBattle()</c> once the battle is fully initialized.
    /// Subscribers should use this to do any first-frame setup that requires a live BattleManager.
    /// </summary>
    public struct BattleStartedEvent : IGameEvent
    {
        /// <summary>
        /// The full setup snapshot used to initialize this battle —
        /// includes player origin, enemy roster, and starting deck configuration.
        /// </summary>
        public BattleSetup Setup;
    }

    /// <summary>
    /// Published by <c>BattleManager</c> when the battle concludes (victory or defeat).
    /// Subscribers should clean up battle-only state and transition to post-battle screens.
    /// </summary>
    public struct BattleEndedEvent : IGameEvent
    {
        /// <summary>
        /// Outcome of the battle. Check <c>Result.isVictory</c> to branch on win/loss.
        /// May contain post-battle reward data for the campaign layer.
        /// </summary>
        public BattleResult Result;
    }

    #endregion

    #region Turn Events

    /// <summary>
    /// Published at the start of each turn (player and enemy alike) by <c>BattleManager</c>.
    /// Use <see cref="IsPlayerTurn"/> to distinguish whose turn is beginning.
    /// </summary>
    public struct TurnStartedEvent : IGameEvent
    {
        /// <summary>1-based total turn count across the entire battle (increments every turn, not just player turns).</summary>
        public int TurnNumber;

        /// <summary>True if the player acts this turn; false if an enemy acts.</summary>
        public bool IsPlayerTurn;
    }

    /// <summary>
    /// Published at the end of each turn by <c>BattleManager</c>, after all end-of-turn cleanup runs.
    /// </summary>
    public struct TurnEndedEvent : IGameEvent
    {
        /// <summary>The turn number that just ended (matches the <see cref="TurnStartedEvent.TurnNumber"/> that opened this turn).</summary>
        public int TurnNumber;

        /// <summary>True if it was the player's turn that just ended; false if it was an enemy turn.</summary>
        public bool WasPlayerTurn;
    }

    #endregion

    #region Card Events

    /// <summary>
    /// Published by <c>DeckManager.DrawCards()</c> once per card successfully drawn into hand.
    /// </summary>
    public struct CardDrawnEvent : IGameEvent
    {
        /// <summary>The card data that was drawn.</summary>
        public CardData Card;

        /// <summary>True = drawn by the player; false = drawn by an enemy.</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Published when the discard pile is shuffled back into an empty draw pile. Fires inside
    /// the draw that triggered it, before that card's <see cref="CardDrawnEvent"/>.
    /// </summary>
    public struct DeckReshuffledEvent : IGameEvent
    {
        /// <summary>Cards moved from discard into the draw pile.</summary>
        public int Count;

        /// <summary>True = the player's deck; false = an enemy's.</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Published by <c>BattleManager.PlayCard()</c> after a card is removed from hand and its effects begin resolving.
    /// </summary>
    public struct CardPlayedEvent : IGameEvent
    {
        /// <summary>The card data that was played.</summary>
        public CardData Card;

        /// <summary>True = played by the player; false = played by an enemy.</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Notification published ONLY by <c>BattleManager</c> once a played card has fully
    /// resolved — VFX finished (or none) and effects applied. <c>BattleUI</c> subscribes
    /// to begin the card discard animation, ensuring the sequence is always:
    /// VFX resolves → card flies to discard → new draws appear.
    /// The VFX sequencing itself is a direct callback handshake via
    /// <see cref="ICardPlayFeedback"/>, not bus events.
    /// </summary>
    public struct CardPlayResolvedEvent : IGameEvent
    {
        /// <summary>The card whose play sequence just finished.</summary>
        public CardData Card;
    }

    /// <summary>
    /// Published by <c>CardPlayController.ReplayCard</c> after a card's effects resolve again
    /// (Executive Privilege, Dynasty, Encore). A replay is not a play: no
    /// <see cref="CardPlayedEvent"/> accompanies it.
    /// </summary>
    public struct CardReplayedEvent : IGameEvent
    {
        /// <summary>The card that replayed.</summary>
        public CardData Card;

        /// <summary>Extra plays of this card in a row: 1 = its second play, 2 = its third.</summary>
        public int ReplayNumber;
    }

    /// <summary>
    /// Published by <c>DeckManager.DiscardCard()</c> when a card moves from hand to the discard pile.
    /// </summary>
    public struct CardDiscardedEvent : IGameEvent
    {
        /// <summary>The card data that was discarded.</summary>
        public CardData Card;

        /// <summary>True = discarded from the player's hand; false = from an enemy's hand.</summary>
        public bool IsPlayer;

        /// <summary>
        /// True when an effect discarded it (Scry, choose-to-discard, discard-and-draw, redraw);
        /// false for the end-of-turn hand discard. Owed fires only on effect discards.
        /// </summary>
        public bool ByEffect;
    }

    /// <summary>
    /// Published by <c>DeckManager.ExhaustCard()</c> when a card is permanently removed from play for the battle.
    /// Exhausted cards go to the exhaust pile and cannot be reshuffled.
    /// </summary>
    public struct CardExhaustedEvent : IGameEvent
    {
        /// <summary>The card data that was exhausted.</summary>
        public CardData Card;

        /// <summary>True = exhausted from the player's deck; false = from an enemy's deck.</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Published by <c>PassiveResolver</c> before (<see cref="Starting"/> true) and after (false) a
    /// card-owned passive fires, so listeners can credit what it does to the card that installed it.
    /// Notification only: nothing in the game rules reads it.
    /// </summary>
    public struct CardPassiveFiringEvent : IGameEvent
    {
        public CardData Card;
        public bool Starting;
    }

    /// <summary>
    /// Published by <c>DeckManager.AddCardToDeck()</c>, <c>AddCardsToDeck()</c>,
    /// <c>AddCardToDiscard()</c>, and <c>AddCardsToDiscard()</c> when a card is granted
    /// directly into the draw pile or discard pile during battle.
    /// Not fired for normal draws, hand additions, or discards from hand.
    /// </summary>
    public struct CardGrantedEvent : IGameEvent
    {
        /// <summary>The card data that was granted.</summary>
        public CardData Card;

        /// <summary>True = granted to the player; false = to an enemy.</summary>
        public bool IsPlayer;

        /// <summary>Number of copies that were added.</summary>
        public int Count;

        /// <summary>True = card landed in the discard pile; false = draw pile.</summary>
        public bool ToDiscard;
    }

    #endregion

    #region Effect Events


    /// <summary>
    /// Published by <c>OpinionLedger.ApplyOpinionShift</c> whenever an Opinion shift resolves
    /// (after Support/Denial absorption and meter mutation, so the payload carries the honest
    /// outcome). Only fires when <c>Amount &gt; 0</c>.
    /// </summary>
    public struct DamageDealtEvent : IGameEvent
    {
        /// <summary>Opinion pressure applied after modifiers/hostility, before session-shield absorption.</summary>
        public int Amount;

        /// <summary>Portion of <see cref="Amount"/> eaten by the session shield (Support/Denial).</summary>
        public int Absorbed;

        /// <summary>Delta the opinion meter actually moved (post echo-halving and 0/max clamping).
        /// Show THIS to the player — <see cref="Amount"/> overstates the hit when shields absorb.</summary>
        public int Applied;

        /// <summary>True = player is the damage target; false = an enemy is the target.</summary>
        public bool IsToPlayer;

        /// <summary>Display name of the attacker ("Player" or the enemy's name).</summary>
        public string AttackerName;

        /// <summary>Zero-based index of the attacking enemy in BattleManager.Enemies.
        /// -1 when the player is the attacker.</summary>
        public int SourceEnemyIndex;
        public bool IsBossSource;

        /// <summary>Zero-based index of the enemy that received the damage.
        /// -1 when the player is the damage target (use <see cref="IsToPlayer"/> to confirm).</summary>
        public int TargetEnemyIndex;
    }

    /// <summary>
    /// Published when Opinion is raised directly (bypassing the Denial pipeline).
    /// Only fires when <c>Amount &gt; 0</c>.
    /// </summary>
    public struct HealingAppliedEvent : IGameEvent
    {
        /// <summary>Amount of Opinion restored directly.</summary>
        public int Amount;

        /// <summary>True = player received the healing; false = an enemy received it.</summary>
        public bool IsToPlayer;
    }

    /// <summary>
    /// Published by <c>EffectResolver</c> when a status effect is applied or refreshed on a combatant.
    /// </summary>
    public struct StatusEffectAppliedEvent : IGameEvent
    {
        /// <summary>The status applied (canonical behavior instance from the registry).</summary>
        public StatusBehavior Behavior;

        /// <summary>Stable id of the applied status (e.g. "guilt"), or null.</summary>
        public string StatusId => Behavior?.Id;

        /// <summary>Number of stacks applied (positive = added; negative = removed).</summary>
        public int Stacks;

        /// <summary>True = applied to the player; false = applied to an enemy.</summary>
        public bool IsToPlayer;

        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> the status was applied to,
        /// or -1 for the player. Lets the UI refresh the correct enemy slot.</summary>
        public int EnemyIndex;
    }

    #endregion

    #region Resource Events

    /// <summary>
    /// Published by <c>BattleStats</c> whenever Action Points change (gain or spend).
    /// Used by the UI to refresh the AP display without polling every frame.
    /// </summary>
    public struct ActionPointsChangedEvent : IGameEvent
    {
        /// <summary>AP value before the change.</summary>
        public int OldValue;

        /// <summary>AP value after the change.</summary>
        public int NewValue;

        /// <summary>True = the player's AP changed; false = an enemy's AP changed.</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Published by <c>BattleManager</c> whenever the session's Support buffer changes.
    /// Support absorbs opinion drops before they reach the opinion meter.
    /// </summary>
    public struct SupportChangedEvent : IGameEvent
    {
        public int OldValue;
        public int NewValue;

        /// <summary>True when the change is ambient turn-start expiry (DecaySupportAndDenial), not
        /// an attack or spend — feedback layers skip the "lost" sting for decay.</summary>
        public bool IsDecay;
    }

    /// <summary>
    /// Published by <c>BattleManager</c> whenever the session's Denial buffer changes.
    /// Denial absorbs opinion rises before they reach the opinion meter.
    /// </summary>
    public struct DenialChangedEvent : IGameEvent
    {
        public int OldValue;
        public int NewValue;

        /// <summary>True when the change is ambient turn-start expiry (DecaySupportAndDenial), not
        /// an attack or spend — feedback layers skip the "lost" sting for decay.</summary>
        public bool IsDecay;
    }

    /// <summary>
    /// Published by <c>BattleStats</c> whenever an <em>enemy's</em> Hostility number changes.
    /// Hostility is an enemy-only stat — negative = receptive, zero = neutral, positive = hostile.
    /// Hostility decides an enemy's stance (which move list it uses) — it never scales damage.
    /// The player does not have a Hostility value.
    /// </summary>
    public struct HostilityChangedEvent : IGameEvent
    {
        /// <summary>Hostility value before the change.</summary>
        public int OldValue;

        /// <summary>Hostility value after the change.</summary>
        public int NewValue;

        /// <summary>True = the player's hostility changed; false = an enemy's hostility changed.
        /// Note: in current design the player's hostility stays 0 — this flag is reserved for symmetry.</summary>
        public bool IsPlayer;

        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> whose hostility changed, or -1 for the player.
        /// This is the single authoritative hostility event — every hostility change (cards, enemy moves,
        /// policy shifts, mood effects) flows through it, so the UI can refresh the correct enemy slot.</summary>
        public int EnemyIndex;
    }

    /// <summary>Published when an enemy's hostility crosses from below-max to max. Does not re-fire if already at max.</summary>
    public struct EnemyMaxedHostilityEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that maxed out.</summary>
        public int EnemyIndex;
    }

    /// <summary>Published when an enemy's hostility crosses from above-min to min. Does not re-fire if already at min.</summary>
    public struct EnemyMaxedReceptiveEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that bottomed out.</summary>
        public int EnemyIndex;
    }

    /// <summary>Published when an enemy's hostility crosses from ≤0 to >0 (first step into hostile territory).</summary>
    public struct EnemyBecameHostileEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that became hostile.</summary>
        public int EnemyIndex;
    }

    /// <summary>Published when an enemy's hostility crosses from ≥0 to &lt;0 (first step into receptive territory).</summary>
    public struct EnemyBecameReceptiveEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that became receptive.</summary>
        public int EnemyIndex;
    }

    /// <summary>Published when Celebrity Debt comes due and the energy on hand cannot cover it.</summary>
    public struct DebtUnpaidEvent : IGameEvent
    {
        /// <summary>Opinion lost to the unpaid part of the bill.</summary>
        public int OpinionLost;
    }

    /// <summary>Published when an enemy's hostility returns to exactly 0 from any non-zero value.</summary>
    public struct EnemyNeutralizedEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that was neutralized.</summary>
        public int EnemyIndex;
    }

    /// <summary>
    /// Published when an enemy crosses from receptive (&lt;0) straight to hostile (&gt;0) — a betrayal.
    /// <c>BattleManager</c> reacts with the Turncoat cascade (status, opinion hit, adjacency nudge,
    /// forced-aggressive intent). Distinct from <see cref="EnemyBecameHostileEvent"/>, which also fires
    /// for a neutral enemy turning hostile.
    /// </summary>
    public struct EnemyTurncoatEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that turned coat.</summary>
        public int EnemyIndex;
    }

    /// <summary>
    /// Published by the Faith Leader pacify-conversion engine when an enemy's stacked pacify statuses
    /// reach the threshold and are consumed. A normal enemy reverts to neutral and takes the
    /// conversion card's awards, usually Fanatic (<see cref="WasSilenced"/> = false); a Hardened
    /// enemy can't be converted and is silenced instead (<see cref="WasSilenced"/> = true).
    /// </summary>
    public struct EnemyConvertedEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that was converted/silenced.</summary>
        public int EnemyIndex;

        /// <summary>True when the enemy was Hardened and got silenced instead of converted.</summary>
        public bool WasSilenced;
    }

    /// <summary>
    /// A Fanatic's buff ran out and it reverted to neutral (<c>FanaticStatus.OnDepleted</c>).
    /// Published after the revert, so passives see the enemy as it now stands.
    /// </summary>
    public struct FanaticDisillusionedEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> of the former Fanatic.</summary>
        public int EnemyIndex;
    }

    #endregion

    #region Opinion Meter Events

    /// <summary>
    /// Published by <c>BattleManager</c> whenever the shared Opinion Meter changes.
    /// Fired by both <c>RaiseOpinion</c> (player deals damage) and <c>LowerOpinion</c> (enemy deals damage).
    /// </summary>
    public struct OpinionChangedEvent : IGameEvent
    {
        /// <summary>Opinion value before the change.</summary>
        public int OldValue;

        /// <summary>Opinion value after the change (clamped to [0, MaxValue]).</summary>
        public int NewValue;

        /// <summary>Maximum possible opinion value for this battle.</summary>
        public int MaxValue;

        /// <summary>True = player's action raised opinion; false = enemy attack lowered it.</summary>
        public bool WasRaisedByPlayer;
    }

    /// <summary>
    /// Published by <c>BattleManager.TurnEndState</c> when the turn limit expires.
    /// The battle transitions to BattleEnd immediately after this fires.
    /// </summary>
    public struct JudgmentEvent : IGameEvent
    {
        /// <summary>Opinion value at the moment judgment was called.</summary>
        public int FinalOpinion;

        /// <summary>The Opinion needed for a victory (BattleManager.JudgmentWinLine).</summary>
        public int Threshold;

        /// <summary>True = opinion exceeded the threshold (player wins); false = player loses.</summary>
        public bool IsVictory;
    }

    /// <summary>
    /// Published by <c>BattleManager</c> when the room enters or leaves an echo chamber
    /// (every living enemy is receptive). While active, opinion gains are halved and the meter
    /// decays each player turn until a non-receptive enemy is present. UI should warn the player.
    /// </summary>
    public struct EchoChamberChangedEvent : IGameEvent
    {
        /// <summary>True = the room just became an echo chamber; false = it was just broken.</summary>
        public bool Active;
    }

    /// <summary>
    /// Published by <c>BattleManager.TurnEndState</c> each time a player turn ends,
    /// so the UI countdown always reflects the latest turn count.
    /// </summary>
    public struct TurnLimitUpdatedEvent : IGameEvent
    {
        /// <summary>Number of player turns that have fully completed.</summary>
        public int PlayerTurnsElapsed;

        /// <summary>Total player turns allowed this battle (0 = no limit).</summary>
        public int MaxTurns;

        /// <summary>How many player turns remain before Judgment (0 when limit is reached).</summary>
        public int TurnsRemaining;
    }

    /// <summary>
    /// Published by <c>BattleManager.OpponentTurnState</c> when a receptive enemy
    /// rolls to skip their action this turn.
    /// </summary>
    public struct EnemySkippedTurnEvent : IGameEvent
    {
        /// <summary>Zero-based index of the skipping enemy in <c>BattleManager.Enemies</c>.</summary>
        public int EnemyIndex;

        /// <summary>Display name of the skipping enemy (for battle log).</summary>
        public string EnemyName;
    }

    #endregion

    #region Enemy Events

    /// <summary>
    /// Published by <c>EnemyController</c> at the start of the player's turn, after the enemy
    /// selects their next move. The UI displays this intent so the player can react before acting.
    /// Timing mirrors Slay the Spire: intent is revealed at the top of the player's turn.
    /// </summary>
    public struct EnemyIntentDeclaredEvent : IGameEvent
    {
        /// <summary>The move the enemy intends to execute on their upcoming turn.</summary>
        public EnemyMoveData Move;

        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that declared this intent.</summary>
        public int EnemyIndex;
    }

    /// <summary>
    /// Published by <c>BattleManager</c> when an enemy is removed from active combat.
    /// In the opinion-meter model this fires on explicit defeat conditions, not HP reaching zero.
    /// </summary>
    public struct EnemyDefeatedEvent : IGameEvent
    {
        /// <summary>Zero-based index of the defeated enemy in <c>BattleManager.Enemies</c>.</summary>
        public int EnemyIndex;

        /// <summary>Display name of the defeated enemy (for battle log and UI feedback).</summary>
        public string EnemyName;
    }

    /// <summary>
    /// Published by <c>BattleManager.SummonMinions()</c> each time a new enemy is added
    /// to the fight via a <c>SummonMinion</c> move. Subscribers should spawn a new enemy
    /// slot UI for the given index.
    /// </summary>
    public struct EnemySummonedEvent : IGameEvent
    {
        /// <summary>The data asset describing the summoned enemy.</summary>
        public EnemyData EnemyData;

        /// <summary>Zero-based index of the new enemy in <c>BattleManager.Enemies</c>.</summary>
        public int EnemyIndex;
    }

    /// <summary>
    /// Published by <c>BattleManager.OpponentTurnState</c> just before an enemy resolves
    /// its declared move. Used by the UI to shake that enemy's intent panel and signal
    /// which enemy is about to attack.
    /// </summary>
    public struct EnemyActingEvent : IGameEvent
    {
        /// <summary>Zero-based index into <c>BattleManager.Enemies</c> that is about to act.</summary>
        public int EnemyIndex;

        /// <summary>The move this enemy is about to execute. Used by <c>BattleFeedbackController</c>
        /// to play <see cref="EnemyMoveData.MoveVFX"/> on the player slot.</summary>
        public EnemyMoveData Move;
    }

    #endregion

    #region Card Choice Events

    /// <summary>
    /// Published by <c>DeckManager.SwapCardInHand()</c> when a card is upgraded in-battle.
    /// </summary>
    public struct CardUpgradedEvent : IGameEvent
    {
        /// <summary>The original (non-upgraded) card that was swapped out.</summary>
        public CardData OldCard;

        /// <summary>The upgraded card that replaced it in hand.</summary>
        public CardData NewCard;

        /// <summary>True if the player's card was upgraded (false for an enemy upgrade).</summary>
        public bool IsPlayer;
    }

    #endregion

    #region Card Retention / Recovery
    /// <summary>
    /// Published by <c>DeckManager.RetainCard()</c> when a card in hand is marked to be
    /// retained at end of turn instead of being discarded.
    /// </summary>
    public struct CardRetainedEvent : IGameEvent
    {
        /// <summary>The card that was marked as retained.</summary>
        public CardData Card;

        /// <summary>True if the player's card was retained (always true in current usage).</summary>
        public bool IsPlayer;
    }

    /// <summary>
    /// Published by <c>DeckManager.MoveFromDiscardToHand()</c> when a card is successfully
    /// moved from the discard pile back into the player's hand.
    /// </summary>
    public struct CardRecoveredEvent : IGameEvent
    {
        /// <summary>The card that was moved from discard to hand.</summary>
        public CardData Card;

        /// <summary>True if the player's card was recovered (always true in current usage).</summary>
        public bool IsPlayer;
    }

    /// <summary>Published whenever a card's Allowance changes (use, Top Up, Splurge), for read-outs.</summary>
    public struct AllowanceChangedEvent : IGameEvent
    {
        public CardData Card;

        /// <summary>Allowance left on that copy after the change.</summary>
        public int Allowance;
    }

    /// <summary>Published when a card's Allowance drops to 0 (Cut Off draws on it).</summary>
    public struct AllowanceRanOutEvent : IGameEvent
    {
        public CardData Card;
    }

    /// <summary>Published when a card or ally effect gains the player Glamour (Paparazzi, Signature Look).</summary>
    public struct GlamourGainedEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>Published when the player spends Glamour (card costs and spend effects; not repayments or decay).</summary>
    public struct GlamourSpentEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>Published after the Glamour tick (BattleManager.TickGlamour), for read-outs and playtests.</summary>
    public struct GlamourTickedEvent : IGameEvent
    {
        /// <summary>Opinion the tick actually raised (0 under a no-tick rule or a full meter).</summary>
        public int Opinion;
    }

    /// <summary>Published when an enemy turn got past Support and took Glamour (not a spend: Reruns ignores it).</summary>
    public struct GlamourStrippedEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>Published when an Overpromise repayment comes up short.</summary>
    public struct RepaymentMissedEvent : IGameEvent
    {
        /// <summary>Glamour that could not be repaid.</summary>
        public int Missed;

        /// <summary>Opinion it cost (0 when Too Big to Fail covered it).</summary>
        public int OpinionLost;
    }

    /// <summary>
    /// Published whenever owed Overpromise Glamour changes (owed, cancelled, delayed, repaid), for
    /// read-outs.
    /// </summary>
    public struct OwedGlamourChangedEvent : IGameEvent
    {
        /// <summary>Glamour due at the start of the next player turn.</summary>
        public int Owed;

        /// <summary>Glamour due a turn after that (Payment Holiday).</summary>
        public int OwedLater;
    }

    /// <summary>Published after an Owed card played itself on an effect discard.</summary>
    public struct OwedCardPlayedEvent : IGameEvent
    {
        public CardData Card;
    }

    #endregion
}
