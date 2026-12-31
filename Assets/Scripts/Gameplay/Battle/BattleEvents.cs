using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;

// Battle notifications, sent on the static EventBus (Core/EventBus.cs). Each summary says when an event is sent; search
// for its type to find who listens. Player input is not an event but a direct call on BattleManager (RequestEndTurn,
// RequestPlayCard).
//
// Every enemy index is a place in BattleManager.Enemies, or -1 for the player. IsPlayer is the side it happened to; only
// the player has a deck, so card events always say true.

namespace Crookedile.Gameplay.Battle
{
    /// <summary>The boss showed its plan for the coming turn.</summary>
    public struct BossIntentsDeclaredEvent : IGameEvent
    {
        public BossController Boss;
    }

    /// <summary>The boss is about to carry out one of the moves it showed.</summary>
    public struct BossActingEvent : IGameEvent
    {
        public BossController Boss;
        public EnemyMoveData Move;
        public int IntentIndex;
    }

    #region Battle Lifecycle Events

    /// <summary>
    /// The battle moved to another state. Panels, buttons and the hand show or hide on this one, not on the turn
    /// events.
    /// </summary>
    public struct BattleStateChangedEvent : IGameEvent
    {
        public BattleState Previous;
        public BattleState Current;
    }

    /// <summary>The battle is set up and <c>BattleManager</c> can be read. The opening hand isn't dealt yet.</summary>
    public struct BattleStartedEvent : IGameEvent
    {
        public BattleSetup Setup;
    }

    /// <summary>The battle was won or lost.</summary>
    public struct BattleEndedEvent : IGameEvent
    {
        public BattleResult Result;
    }

    #endregion

    #region Turn Events

    /// <summary>
    /// A turn began, the player's or the enemies'. The player's draw and the enemies' intents come before it.
    /// </summary>
    public struct TurnStartedEvent : IGameEvent
    {
        /// <summary>Counts both sides' turns, from 1.</summary>
        public int TurnNumber;

        public bool IsPlayerTurn;
    }

    /// <summary>A turn ended. Its end-of-turn effects have run; the player's hand isn't discarded yet.</summary>
    public struct TurnEndedEvent : IGameEvent
    {
        /// <summary>The <see cref="TurnStartedEvent.TurnNumber"/> it began with.</summary>
        public int TurnNumber;

        public bool WasPlayerTurn;
    }

    #endregion

    #region Card Events

    /// <summary>A card was drawn into the hand. One event per card.</summary>
    public struct CardDrawnEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;
    }

    /// <summary>
    /// The player is about to draw bonus cards for one enemy that turned hostile since the last turn. Comes after the
    /// normal draw; the <see cref="CardDrawnEvent"/>s follow at once.
    /// </summary>
    public struct HostilityDrawEvent : IGameEvent
    {
        public int EnemyIndex;

        /// <summary>A full hand can take fewer.</summary>
        public int Count;
    }

    /// <summary>
    /// The discard pile was shuffled into an empty draw pile. Comes inside the draw that needed it, before that
    /// card's <see cref="CardDrawnEvent"/>.
    /// </summary>
    public struct DeckReshuffledEvent : IGameEvent
    {
        public int Count;

        public bool IsPlayer;
    }

    /// <summary>
    /// A card was played: it is paid for and out of the hand, and its effects come next. An Owed card that plays
    /// itself counts; a replay doesn't (<see cref="CardReplayedEvent"/>).
    /// </summary>
    public struct CardPlayedEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;
    }

    /// <summary>
    /// A played card is done: its VFX is over and its effects have applied. The UI sends the card to its pile on
    /// this, so it leaves before the cards it drew appear.
    /// </summary>
    public struct CardPlayResolvedEvent : IGameEvent
    {
        public CardData Card;

        /// <summary>It left for the exhaust pile, not the discard pile.</summary>
        public bool Exhausted;
    }

    /// <summary>
    /// A card's effects ran again (Executive Privilege, Dynasty, Encore). No <see cref="CardPlayedEvent"/> goes with
    /// it.
    /// </summary>
    public struct CardReplayedEvent : IGameEvent
    {
        public CardData Card;

        /// <summary>1 = the card's second play in a row, 2 = its third.</summary>
        public int ReplayNumber;
    }

    /// <summary>A card went from the hand to the discard pile.</summary>
    public struct CardDiscardedEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;

        /// <summary>
        /// An effect discarded it (Scry, choose-to-discard, redraw), not the end of the turn. Owed plays only on
        /// these.
        /// </summary>
        public bool ByEffect;
    }

    /// <summary>A card left play for the rest of the battle.</summary>
    public struct CardExhaustedEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;
    }

    /// <summary>
    /// Sent before (<see cref="Starting"/> true) and after (false) a card's passive fires, so the playtest report can
    /// credit what it does to its card.
    /// </summary>
    public struct CardPassiveFiringEvent : IGameEvent
    {
        public CardData Card;
        public bool Starting;
    }

    /// <summary>An ally's passive fired. For hints and the playtest report.</summary>
    public struct AllyPassiveFiredEvent : IGameEvent
    {
        public AllyData Ally;
    }

    /// <summary>Copies of a card were added straight to the draw or discard pile.</summary>
    public struct CardGrantedEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;

        public int Count;

        /// <summary>True = the discard pile, false = the draw pile.</summary>
        public bool ToDiscard;
    }

    #endregion

    #region Effect Events

    /// <summary>Someone pushed Opinion up or down. Sent after the shields and the meter have changed.</summary>
    public struct DamageDealtEvent : IGameEvent
    {
        /// <summary>The push before Support or Denial took their share.</summary>
        public int Amount;

        /// <summary>What Support or Denial took.</summary>
        public int Absorbed;

        /// <summary>What the meter really moved. Show this one to the player.</summary>
        public int Applied;

        /// <summary>True = against the player, so Opinion fell.</summary>
        public bool IsToPlayer;

        /// <summary>"Player", "Fanatic" or the enemy's name.</summary>
        public string AttackerName;

        public int SourceEnemyIndex;
        public bool IsBossSource;

        public int TargetEnemyIndex;
    }

    /// <summary>A status was added to a combatant, or its stacks changed.</summary>
    public struct StatusEffectAppliedEvent : IGameEvent
    {
        public StatusBehavior Behavior;

        /// <summary>The status's stable id ("guilt"), or null.</summary>
        public string StatusId => Behavior?.Id;

        /// <summary>Below 0 when stacks were taken away.</summary>
        public int Stacks;

        public bool IsToPlayer;

        public int EnemyIndex;
    }

    #endregion

    #region Resource Events

    /// <summary>Energy was gained or spent.</summary>
    public struct ActionPointsChangedEvent : IGameEvent
    {
        public int OldValue;

        public int NewValue;

        public bool IsPlayer;
    }

    /// <summary>The player's Support changed. It absorbs Opinion drops.</summary>
    public struct SupportChangedEvent : IGameEvent
    {
        public int OldValue;
        public int NewValue;

        /// <summary>It wore off at the start of a turn, so the UI skips its "lost" sting.</summary>
        public bool IsDecay;
    }

    /// <summary>The enemies' shared Denial changed. It absorbs Opinion gains.</summary>
    public struct DenialChangedEvent : IGameEvent
    {
        public int OldValue;
        public int NewValue;

        /// <summary>It wore off at the start of a turn, so the UI skips its "lost" sting.</summary>
        public bool IsDecay;
    }

    /// <summary>An enemy's Hostility changed, whatever the source. Below 0 leans receptive, above 0 hostile.</summary>
    public struct HostilityChangedEvent : IGameEvent
    {
        public int OldValue;

        public int NewValue;

        public bool IsPlayer;

        public int EnemyIndex;
    }

    /// <summary>An enemy reached its highest Hostility.</summary>
    public struct EnemyMaxedHostilityEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>An enemy reached its lowest Hostility.</summary>
    public struct EnemyMaxedReceptiveEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>An enemy crossed the top of its neutral zone.</summary>
    public struct EnemyBecameHostileEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>An enemy crossed the bottom of its neutral zone.</summary>
    public struct EnemyBecameReceptiveEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>An enemy came back to exactly 0 Hostility, not just into its neutral zone.</summary>
    public struct EnemyNeutralizedEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>
    /// An enemy went from receptive to hostile in one shift. <see cref="EnemyBecameHostileEvent"/> comes with it.
    /// </summary>
    public struct EnemyTurncoatEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    /// <summary>
    /// An enemy's Guilt reached the threshold and was used up. It went neutral and took the conversion card's awards,
    /// usually Fanatic. A Hardened enemy can't convert and is silenced instead.
    /// </summary>
    public struct EnemyConvertedEvent : IGameEvent
    {
        public int EnemyIndex;

        /// <summary>It was Hardened.</summary>
        public bool WasSilenced;
    }

    /// <summary>
    /// A Fanatic's buff ran out. Sent once it is neutral again, so passives see the enemy as it now stands.
    /// </summary>
    public struct FanaticDisillusionedEvent : IGameEvent
    {
        public int EnemyIndex;
    }

    #endregion

    #region Opinion Meter Events

    /// <summary>The Opinion Meter moved.</summary>
    public struct OpinionChangedEvent : IGameEvent
    {
        public int OldValue;

        public int NewValue;

        public int MaxValue;
    }

    /// <summary>
    /// Opinion dropped, whatever the source. Comes after <see cref="OpinionChangedEvent"/> and before the battle is
    /// lost at 0.
    /// </summary>
    public struct OpinionLostEvent : IGameEvent { }

    /// <summary>The turn limit ran out and the battle was judged. It ends right after.</summary>
    public struct JudgmentEvent : IGameEvent
    {
        public int FinalOpinion;

        /// <summary>The Opinion that wins (<c>BattleManager.JudgmentWinLine</c>).</summary>
        public int Threshold;

        public bool IsVictory;
    }

    /// <summary>The room became an echo chamber (every living enemy receptive) or stopped being one.</summary>
    public struct EchoChamberChangedEvent : IGameEvent
    {
        public bool Active;
    }

    /// <summary>
    /// An echo chamber is about to cost Opinion at the end of a player turn, so the UI can throw the heckles first.
    /// </summary>
    public struct EchoChamberHeckledEvent : IGameEvent
    {
        /// <summary>What each heckle takes, in the order they land. They add up to the whole loss.</summary>
        public int[] Hits;
    }

    /// <summary>An enemy's Crowd Murmurs are about to cost Opinion, as the enemy turn ends.</summary>
    public struct CrowdMurmuredEvent : IGameEvent
    {
        public int EnemyIndex;
        public int Amount;
    }

    /// <summary>An Agreeable or Disagreeable enemy is about to answer a card that pushed the meter.</summary>
    public struct EnemyAnsweredEvent : IGameEvent
    {
        public int EnemyIndex;

        /// <summary>Above 0 it agrees and adds this Opinion; below 0 it disagrees and takes it, before Support.</summary>
        public int Amount;
    }

    /// <summary>A player turn ended, for the countdown.</summary>
    public struct TurnLimitUpdatedEvent : IGameEvent
    {
        /// <summary>Player turns finished.</summary>
        public int PlayerTurnsElapsed;

        /// <summary>0 = no limit.</summary>
        public int MaxTurns;

        public int TurnsRemaining;
    }

    /// <summary>
    /// An enemy passed on its action: a Fanatic, a receptive enemy holding back, or a Counter nobody set off. A
    /// Stunned or Silenced enemy skips without this.
    /// </summary>
    public struct EnemySkippedTurnEvent : IGameEvent
    {
        public int EnemyIndex;

        public string EnemyName;
    }

    #endregion

    #region Enemy Events

    /// <summary>
    /// An enemy showed its next move: at the start of the player's turn, and again when something changes it.
    /// </summary>
    public struct EnemyIntentDeclaredEvent : IGameEvent
    {
        public EnemyMoveData Move;

        public int EnemyIndex;
    }

    /// <summary>The focused enemy was out of the fight once a card had resolved.</summary>
    public struct EnemyDefeatedEvent : IGameEvent
    {
        public int EnemyIndex;

        public string EnemyName;
    }

    /// <summary>An enemy joined the fight.</summary>
    public struct EnemySummonedEvent : IGameEvent
    {
        public EnemyData EnemyData;

        public int EnemyIndex;
    }

    /// <summary>An enemy is about to carry out the move it showed.</summary>
    public struct EnemyActingEvent : IGameEvent
    {
        public int EnemyIndex;

        public EnemyMoveData Move;
    }

    #endregion

    #region Cards Changed During Battle

    /// <summary>A card in hand was swapped for its upgraded copy for this battle.</summary>
    public struct CardUpgradedEvent : IGameEvent
    {
        public CardData OldCard;

        public CardData NewCard;

        public bool IsPlayer;
    }

    /// <summary>A card in hand was marked to stay there at the end of the turn.</summary>
    public struct CardRetainedEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;
    }

    /// <summary>A card came back from the discard pile to the hand.</summary>
    public struct CardRecoveredEvent : IGameEvent
    {
        public CardData Card;

        public bool IsPlayer;
    }

    #endregion

    #region Allowance and Glamour

    /// <summary>A card's Allowance changed (use, Top Up, Splurge), for read-outs.</summary>
    public struct AllowanceChangedEvent : IGameEvent
    {
        public CardData Card;

        /// <summary>What that copy has left.</summary>
        public int Allowance;
    }

    /// <summary>A card's Allowance dropped to 0 (Cut Off draws on it).</summary>
    public struct AllowanceRanOutEvent : IGameEvent
    {
        public CardData Card;
    }

    /// <summary>A card or ally effect gave the player Glamour (Paparazzi, Signature Look).</summary>
    public struct GlamourGainedEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>The player spent Glamour on a card's cost or effect. Repayments and losses don't count.</summary>
    public struct GlamourSpentEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>Glamour ticked into the meter, for read-outs and playtests.</summary>
    public struct GlamourTickedEvent : IGameEvent
    {
        /// <summary>What the meter really rose: 0 under a no-tick rule or on a full meter.</summary>
        public int Opinion;
    }

    /// <summary>An enemy push lowered Opinion and took Glamour. Not a spend, so Reruns ignores it.</summary>
    public struct GlamourStrippedEvent : IGameEvent
    {
        public int Amount;
    }

    /// <summary>An Overpromise repayment was paid in full.</summary>
    public struct RepaymentKeptEvent : IGameEvent { }

    /// <summary>An Overpromise repayment came up short.</summary>
    public struct RepaymentMissedEvent : IGameEvent
    {
        /// <summary>Glamour that could not be repaid.</summary>
        public int Missed;

        /// <summary>0 when Too Big to Fail covered it.</summary>
        public int OpinionLost;
    }

    /// <summary>The Glamour owed to Overpromise changed (owed, cancelled, delayed or repaid), for read-outs.</summary>
    public struct OwedGlamourChangedEvent : IGameEvent
    {
        /// <summary>Due at the start of the next player turn.</summary>
        public int Owed;

        /// <summary>Due a turn after that (Payment Holiday).</summary>
        public int OwedLater;
    }

    /// <summary>An Owed card played itself when an effect discarded it.</summary>
    public struct OwedCardPlayedEvent : IGameEvent
    {
        public CardData Card;
    }

    #endregion
}
