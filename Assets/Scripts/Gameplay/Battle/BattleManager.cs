using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Save;
using Crookedile.Data.VFX;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Manages the flow of card battles using a state machine.
    /// The player uses a card deck; the opponent is a scripted enemy with preset moves.
    /// Orchestrates turns, card plays, enemy move execution, and victory conditions.
    /// Instantiated per-battle, not a singleton.
    /// </summary>
    [Debuggable("BattleManager", LogLevel.Info)]
    public class BattleManager : MonoBehaviour
    {
        [Header("Battle Settings")]
        [SerializeField]
        private int _startingHandSize = 5;

        [SerializeField]
        private int _cardsPerTurn = 5;

        [Tooltip("Seconds to wait after the opponent turn starts before enemies attack.")]
        [SerializeField]
        private float _opponentTurnDelay = 1.0f;

        [Tooltip("Seconds to wait between each individual enemy's attack.")]
        [SerializeField]
        private float _perEnemyAttackDelay = 0.5f;

        [Tooltip("Seconds after an enemy's action lands before the next one starts, so its effect reads on its own.")]
        [SerializeField, Min(0f)]
        private float _enemyActionGap = 0.6f;

        [Tooltip("Seconds after the player's turn ends (hand discarded) before the enemy turn starts.")]
        [SerializeField, Min(0f)]
        private float _afterPlayerTurnBeat = 0.5f;

        [Tooltip("Seconds after the enemy turn ends (Glamour pushes, statuses tick) before the player's hand is dealt.")]
        [SerializeField, Min(0f)]
        private float _afterEnemyTurnBeat = 0.9f;

        [Tooltip(
            "Opinion lost at the end of each player turn while the room is an echo chamber "
                + "(every enemy receptive). 0 disables decay."
        )]
        [SerializeField]
        private int _echoChamberDecayPerTurn = 5;

        [Tooltip(
            "Share of the Opinion meter needed to win when the turn limit ends the battle (judgment). "
                + "Above half, scraping past the voter is a loss. Filling the meter still wins outright and 0 still loses."
        )]
        [Range(1, 100)]
        [SerializeField]
        private int _judgmentWinPercent = 60;

        [Tooltip(
            "Cards drawn at the start of the player turn for each enemy that turned hostile since "
                + "the last one. Paid once per flip, never for staying hostile. 0 disables."
        )]
        [Min(0)]
        [SerializeField]
        private int _drawsOnBecomingHostile = 1;

        [Tooltip(
            "Support gained the moment an enemy turns receptive — the mirror to an enemy turning "
                + "hostile granting a draw. 0 disables."
        )]
        [SerializeField]
        private int _supportOnBecomingReceptive = 2;

        [Header("Turncoat (receptive → hostile betrayal)")]
        [Tooltip(
            "Turncoat stacks applied to a betrayer. Each stack adds bonus Opinion shift and fades 1/turn."
        )]
        [SerializeField]
        private int _turncoatStacks = 2;

        [Tooltip(
            "Opinion lost when an enemy turns coat (the crowd notices the betrayal). 0 disables."
        )]
        [SerializeField]
        private int _turncoatOpinionHit = 3;

        [Tooltip(
            "Hostility added to each immediate neighbour when an enemy turns coat. 0 disables contagion."
        )]
        [SerializeField]
        private int _turncoatAdjacentNudge = 1;

        // Allies for a battle started without a run; null = the origin's starting ally from
        // OriginDatabase. Set by ConfigureForSimulation.
        private IReadOnlyList<AllyData> _standaloneAllies;

        // State Machine
        private StateMachine<BattleState> _stateMachine;

        // Combatants
        private BattleStats _playerStats;
        private OriginType _playerOrigin;

        // Player deck
        private DeckManager _playerDeck;

        // Enemies — all active enemies; index 0 = first enemy in room
        private List<EnemyController> _enemies = new List<EnemyController>();
        private int _focusedEnemyIndex = 0;

        // Effect Resolver
        private EffectResolver _effectResolver;

        // Card-play pipeline — costs, VFX handshake, Confused/Momentum/Echo side-effects.
        private CardPlayController _cards;

        // Faith Leader conversion engine — pacify-threshold checks.
        private PacifyConversionEngine _pacify;

        // Faith Leader Fanatics — follow your plays, Silence on quiet conversion turns.
        private FanaticFollowers _fanatics;

        // Passive ability resolver — one per battle, origin-specific
        private PassiveResolver _passiveResolver;

        // Turn tracking
        private int _currentTurn = 0;
        private int _playerTurnNumber = 0; // counts only the player's turns (for Actor Improvise)
        private bool _isPlayerTurn = true;

        // Opinion Meter + session shields — single owner of the shared battle resources.
        private OpinionLedger _opinion;
        private int _maxTurns; // 0 = no limit
        private int _playerTurnsElapsed;

        // Crowd dynamics — hostility shifts from cards, the Echo Chamber rule, the Turncoat cascade.
        private CrowdReactions _crowd;

        // Battle result
        private BattleResult _battleResult;

        #region Properties

        public BattleState CurrentState =>
            _stateMachine?.CurrentStateType ?? BattleState.Initialize;
        public BattleStats PlayerStats => _playerStats;
        public DeckManager PlayerDeck => _playerDeck;
        public OriginType PlayerOrigin => _playerOrigin;

        /// <summary>
        /// The player class's modifiers on what its cards produce (Sway, Support). Identity
        /// for a class without any.
        /// </summary>
        public ClassModifiers PlayerClassModifiers =>
            _playerOrigin == OriginType.NepoBaby
                ? NepoBabyConfig.Current.Modifiers
                : ClassModifiers.Identity;

        /// <summary>The player's card-play pipeline: replays, extra plays and turn-scoped price breaks.</summary>
        public CardPlayController CardPlay => _cards;
        public int CurrentTurn => _currentTurn;
        public bool IsPlayerTurn => _isPlayerTurn;

        // Multi-enemy
        public IReadOnlyList<EnemyController> Enemies => _enemies;

        public BossController Boss { get; private set; }
        internal BossBrain BossBrain { get; private set; }

        /// <summary>Enemies still in the fight. (Currently always all of them — there is no HP/death.)</summary>
        private IEnumerable<EnemyController> LivingEnemies => _enemies.Where(e => !e.IsDefeated);

        public EnemyController FocusedEnemy =>
            _enemies.Count > 0 ? _enemies[_focusedEnemyIndex] : null;
        public BattleStats OpponentStats => FocusedEnemy?.Stats;
        public EnemyController EnemyController => FocusedEnemy; // backward compat
        public int FocusedEnemyIndex => _focusedEnemyIndex;

        /// <summary>The player's status effect manager. Used by HandPanel to compute effective card costs.</summary>
        public StatusEffectManager PlayerStatusEffects => _effectResolver?.PlayerStatusEffects;

        /// <summary>Maps hand index to randomized effect amounts while the player has Confused. Empty when not confused.</summary>
        public IReadOnlyDictionary<int, int[]> ConfusedOverrides =>
            _cards?.ConfusedOverrides ?? _emptyConfusedOverrides;

        private static readonly Dictionary<int, int[]> _emptyConfusedOverrides =
            new Dictionary<int, int[]>();

        // Internal collaborator accessors — for the owned battle subsystems (CardPlayController
        // et al.), not for the UI layer. UI goes through the public facade methods.
        internal EffectResolver Resolver => _effectResolver;
        internal CrowdReactions Crowd => _crowd;
        internal PassiveResolver Passives => _passiveResolver;

        // Opinion Meter + session shields — owned by OpinionLedger; these expose it read-only.
        /// <summary>The shared opinion/Support/Denial ledger. Effects call this directly for opinion pressure.</summary>
        public OpinionLedger Opinion => _opinion;

        /// <summary>Opinion needed to win at judgment (the turn limit): <c>_judgmentWinPercent</c> of the meter.</summary>
        public int JudgmentWinLine =>
            Mathf.CeilToInt((_opinion?.MaxOpinion ?? 100) * _judgmentWinPercent / 100f);
        public int CurrentOpinion => _opinion?.CurrentOpinion ?? 0;

        /// <summary>Opinion the last enemy turn took off the meter (Retribution, Daddy Will Fix It).</summary>
        public int OpinionLostLastEnemyTurn { get; private set; }
        private int _opinionLostBeforeEnemyTurn;

        /// <summary>Behind: Opinion is below <see cref="NepoBabyConfig.BehindBelowPercent"/> of the meter.</summary>
        public bool IsPlayerBehind =>
            _opinion != null
            && _opinion.CurrentOpinion * 100
                < _opinion.MaxOpinion * NepoBabyConfig.Current.BehindBelowPercent;
        public int MaxOpinion => _opinion?.MaxOpinion ?? 0;
        public int MaxTurns => _maxTurns;
        public int PlayerTurnsElapsed => _playerTurnsElapsed;
        public float OpinionPercentage => _opinion?.OpinionPercentage ?? 0f;
        public int CurrentSupport => _opinion?.CurrentSupport ?? 0;
        public int CurrentDenial => _opinion?.CurrentDenial ?? 0;

        /// <summary>True while every enemy is receptive — gains are halved and the meter decays.</summary>
        public bool IsEchoChamber => _crowd != null && _crowd.IsEchoChamber();

        #endregion

        #region Initialization

        /// <summary>The scene's battle; battle UI panels read it instead of being bound by hand.</summary>
        public static BattleManager Current { get; private set; }

        private void Awake()
        {
            Current = this;
            InitializeStateMachine();
            // Player input (end turn, play card) arrives as direct method calls
            // (RequestEndTurn / RequestPlayCard); VFX sequencing is a direct callback
            // handshake (ICardPlayFeedback). The bus is notification-only here.
        }

        private void OnDestroy()
        {
            if (Current == this)
                Current = null;
            BossBrain?.StopPlanning();
            _passiveResolver?.Dispose();
        }

        /// <summary>
        /// UI-layer VFX implementation for card plays. Registered by
        /// <c>BattleFeedbackController.OnEnable</c>. Null = effects resolve instantly
        /// with no animation (headless / tests / unwired scene).
        /// </summary>
        public ICardPlayFeedback CardPlayFeedback { get; set; }

        /// <summary>
        /// Answers card-choice prompts: the battle UI in play, a capture hook in tests and
        /// playtests. Whoever is assigned owns calling <see cref="CardChoiceRequest.OnConfirmed"/>.
        /// </summary>
        public Action<CardChoiceRequest> CardChoicePrompt { get; set; }

        /// <summary>Asks the player to pick cards; with nobody to ask, the choice is cancelled.</summary>
        public void RequestCardChoice(CardChoiceRequest request)
        {
            // Every answer is recorded, as indices into the offered cards.
            var confirm = request.OnConfirmed;
            request.OnConfirmed = picked =>
            {
                RecordInput(
                    new BattleInput
                    {
                        Kind = BattleInputKind.CardChoice,
                        Picks = PickIndices(request.Choices, picked),
                    }
                );
                confirm?.Invoke(picked);
            };

            if (TryReplayChoice(request))
                return;

            if (CardChoicePrompt != null)
            {
                CardChoicePrompt(request);
                return;
            }
            GameLogger.LogWarning<BattleManager>(
                $"No card-choice prompt assigned; cancelling '{request.Title}'"
            );
            request.OnConfirmed?.Invoke(new List<CardData>());
        }

        private void InitializeStateMachine()
        {
            _stateMachine = new StateMachine<BattleState>();
            _stateMachine.StateEntered += (previous, current) =>
                EventBus.Publish(
                    new BattleStateChangedEvent { Previous = previous, Current = current }
                );

            _stateMachine.RegisterState(BattleState.Initialize, new InitializeState(this));
            _stateMachine.RegisterState(BattleState.TurnStart, new TurnStartState(this));
            _stateMachine.RegisterState(BattleState.PlayerTurn, new PlayerTurnState(this));
            _stateMachine.RegisterState(BattleState.OpponentTurn, new OpponentTurnState(this));
            _stateMachine.RegisterState(BattleState.TurnEnd, new TurnEndState(this));
            _stateMachine.RegisterState(BattleState.BattleEnd, new BattleEndState(this));
        }

        #endregion

        #region Battle Control

        /// <summary>
        /// Starts a new battle. The player brings a card deck; the enemy is defined by EnemyData.
        /// </summary>
        public void StartBattle(BattleSetup setup)
        {
            // First, before anything rolls: the opening shuffle is part of the seeded battle.
            BattleRandom.Seed(setup.seed ?? BattleRandom.UnitySeed());
            _inputs.Clear();
            if (BossBrain != null)
            {
                BossBrain.StopPlanning();
                BossBrain.gameObject.SetActive(false);
                Destroy(BossBrain.gameObject);
            }
            BossBrain = null;
            Boss = setup.boss != null ? new BossController(setup.boss) : null;
            GameLogger.LogInfo<BattleManager>(
                $"Starting battle: {setup.playerOrigin} vs {setup.enemies.Count} enemies"
            );

            _playerStats = new BattleStats(setup.GetPlayerMaxActionPoints(), isPlayer: true);
            _playerOrigin = setup.playerOrigin;

            // Build enemy controllers — each owns its own BattleStats + StatusEffectManager
            _enemies.Clear();
            foreach (var enemyData in setup.enemies)
            {
                if (enemyData != null)
                    _enemies.Add(
                        new EnemyController(
                            enemyData,
                            () => _playerTurnNumber,
                            () => OpinionPercentage
                        )
                    );
            }
            // Each enemy stamps its hostility events with its roster index and runs the battle's rules.
            for (int i = 0; i < _enemies.Count; i++)
            {
                _enemies[i].Stats.SetOwnerEnemyIndex(i);
                _enemies[i].Stats.HostilityRules = ApplyHostilityRules;
            }
            _focusedEnemyIndex = 0;

            // Campaign choices can send the room in angrier (NextBattleHostilityOutcome).
            int bankedHostility = RunState.Current?.ConsumeNextBattleHostility() ?? 0;
            if (bankedHostility != 0)
            {
                foreach (var enemy in _enemies)
                    enemy.Stats.SetHostility(enemy.Stats.CurrentHostility + bankedHostility);
                GameLogger.LogInfo<BattleManager>(
                    $"Campaign choice: every enemy starts {bankedHostility:+#;-#} hostility."
                );
            }

            if (_enemies.Count == 0)
            {
                GameLogger.LogError<BattleManager>(
                    "StartBattle: setup contains no valid enemies — battle cannot proceed."
                );
                return;
            }

            // Player deck
            _playerDeck = new DeckManager(setup.playerDeck, "Player", 10);
            _playerDeck.OnOwedDiscard = card => _cards.PlayOwed(card);

            // Effect resolver — initially targets the first enemy; receives full enemy list for multi-target effects
            _effectResolver = new EffectResolver(
                _playerStats,
                FocusedEnemy.Stats,
                _playerDeck,
                _enemies,
                this
            );

            // Card-play pipeline — owns cost payment, VFX handshake, Confused/Momentum/Echo.
            _cards = new CardPlayController(this);

            // Ally passives — the run's allies, starting ally included. A battle with no run
            // (the playtest bot's standalone fights) uses the configured standalone allies, else
            // the origin's starting ally.
            List<BattlePassive> allyPassives = null;
            IReadOnlyList<AllyData> runAllies =
                RunState.Current?.Allies
                ?? _standaloneAllies
                ?? RunState.StartingAllies(_playerOrigin);
            if (runAllies != null && runAllies.Count > 0)
            {
                allyPassives = new List<BattlePassive>();
                foreach (var ally in runAllies)
                {
                    if (ally?.Passives == null)
                        continue;
                    foreach (var bp in ally.Passives)
                        if (bp != null)
                            allyPassives.Add(bp);
                }
                GameLogger.LogInfo<BattleManager>(
                    $"Registering {allyPassives.Count} ally passive(s) from {runAllies.Count} allies."
                );
            }

            // Dispose the previous run's resolver first, for the same reason _crowd is disposed
            // below: StartBattle is public and re-entrant. Called twice without a scene reload
            // in between, every fight would leave its passive subscriptions on the bus and
            // effects would fire once per battle ever started.
            _passiveResolver?.Dispose();
            _passiveResolver = new PassiveResolver(
                _playerStats,
                _effectResolver,
                _enemies,
                _effectResolver.PlayerStatusEffects,
                () => OpinionPercentage,
                this,
                allyPassives
            );
            // Event subscriptions are managed internally by PassiveResolver via EventBus

            if (_instantResolution)
                _effectResolver.EffectStepDelay = 0f;

            // Reset counters
            _currentTurn = 0;
            _playerTurnNumber = 0;
            _playerTurnsElapsed = 0;
            // Start as false so the first NextTurn() call (in TurnStartState) flips it to
            // true, making turn 1 the player's turn. Starting as true would give the opponent
            // the first move.
            _isPlayerTurn = false;

            // Crowd dynamics — created before the ledger because the ledger asks it whether the
            // room is an echo chamber. (Dispose any prior instance if a battle is restarted.)
            _crowd = new CrowdReactions(
                _enemies,
                _echoChamberDecayPerTurn,
                _turncoatStacks,
                _turncoatOpinionHit,
                _turncoatAdjacentNudge,
                _supportOnBecomingReceptive
            );

            // Opinion Meter + session shields
            int maxOpinion = setup.maxOpinion ?? 100;
            _maxTurns = setup.maxTurns ?? 0;
            _opinion = new OpinionLedger(
                maxOpinion,
                setup.startingOpinion ?? maxOpinion / 2,
                onOpinionMaxed: () => CheckAndEndBattleIfOver(),
                isEchoChamber: _crowd.IsEchoChamber,
                onOpinionZeroed: () => CheckAndEndBattleIfOver()
            );
            _crowd.AttachLedger(_opinion);
            if (Boss != null)
            {
                var brainObject = new GameObject("Boss planning");
                brainObject.SetActive(false);
                brainObject.transform.SetParent(transform, false);
                BossBrain = brainObject.AddComponent<BossBrain>();
                BossBrain.Bind(this, Boss);
                brainObject.SetActive(true);
            }
            // Faith Leader: conversion, and the Fanatics it makes (they move the meter via the ledger).
            _pacify = new PacifyConversionEngine(_playerStats);
            _fanatics = new FanaticFollowers(_opinion, _enemies);

            EventBus.Publish(new BattleStartedEvent { Setup = setup });
            TransitionToState(BattleState.Initialize);
        }

        /// <summary>
        /// Sets the player's focused target to the enemy at <paramref name="index"/>.
        /// All subsequent card damage and hostility effects will apply to that enemy.
        /// Silently ignored if the index is out of range or the enemy is already defeated.
        /// </summary>
        public void SetFocusedEnemy(int index)
        {
            if (index < 0 || index >= _enemies.Count)
            {
                GameLogger.LogWarning<BattleManager>(
                    $"SetFocusedEnemy: index {index} out of range (count: {_enemies.Count})"
                );
                return;
            }
            GameLogger.LogInfo<BattleManager>(
                $"SetFocusedEnemy: [{index}] of {_enemies.Count}, defeated={_enemies[index].IsDefeated}"
            );
            if (_enemies[index].IsDefeated)
                return;
            _focusedEnemyIndex = index;
            _effectResolver.SetFocusedOpponent(
                FocusedEnemy.Stats,
                FocusedEnemy.StatusEffects,
                index,
                FocusedEnemy.EnemyData.EnemyName
            );
            GameLogger.LogInfo<BattleManager>(
                $"Focused enemy: [{index}] {FocusedEnemy.EnemyData.EnemyName}"
            );
        }

        /// <summary>Transitions to the next state in the battle flow and notifies all listeners.</summary>
        public void TransitionToState(BattleState newState)
        {
            // The BattleStateChangedEvent is published by the state machine's StateEntered hook
            // (wired in setup) the moment the state becomes current — see ChangeState. Publishing
            // here instead would fire AFTER any nested transition inside the new state's OnEnter,
            // delivering a transient state (e.g. TurnStart) last and clobbering PlayerTurn.
            _stateMachine.ChangeState(newState);
        }

        /// <summary>
        /// Adds up to <paramref name="count"/> copies of <paramref name="data"/> to the enemy row
        /// (capped so total enemies never exceed 5). Used by enemy SummonMinion moves and
        /// SummonBodyEffect. Each new body immediately declares intent for next turn.
        /// </summary>
        /// <param name="initialHostility">
        /// Overrides the body's starting hostility when set — negative spawns it receptive, positive
        /// hostile. Null uses the EnemyData default.
        /// </param>
        public void SummonMinions(EnemyData data, int count, int? initialHostility = null)
        {
            if (data == null || count <= 0)
                return;

            int available = Mathf.Max(0, 5 - _enemies.Count);
            if (available == 0)
            {
                GameLogger.LogWarning<BattleManager>(
                    "SummonMinion: enemy cap (5) already reached."
                );
                return;
            }

            count = Mathf.Min(count, available);

            for (int i = 0; i < count; i++)
            {
                var controller = new EnemyController(
                    data,
                    () => _playerTurnNumber,
                    () => OpinionPercentage
                );
                int newIndex = _enemies.Count;
                _enemies.Add(controller);
                controller.Stats.SetOwnerEnemyIndex(newIndex);
                controller.Stats.HostilityRules = ApplyHostilityRules;

                // Player summons override the body's mood (receptive ally / hostile Plant).
                if (initialHostility.HasValue)
                    controller.Stats.SetHostility(initialHostility.Value);

                EventBus.Publish(
                    new EnemySummonedEvent { EnemyData = data, EnemyIndex = newIndex }
                );

                // Pre-declare intent so the player sees the threat on the next player turn
                var intent = controller.SelectNextMove(_enemies);
                if (intent != null)
                    EventBus.Publish(
                        new EnemyIntentDeclaredEvent { Move = intent, EnemyIndex = newIndex }
                    );

                GameLogger.LogInfo<BattleManager>($"Summoned enemy [{newIndex}]: {data.EnemyName}");
            }
        }

        #endregion

        #region Player Input (direct calls from BattleUI)

        /// <summary>
        /// Ends the player's turn. Called directly by the UI's End Turn button.
        /// Ignored while a card play is still resolving or outside the player turn.
        /// </summary>
        /// <summary>
        /// Headless setup for tools that play battles without a scene (the playtest bot, play-mode
        /// tests): every pacing delay goes to zero. <paramref name="standaloneAllies"/> are the
        /// allies a battle with no run fights with; null means the origin's starting ally, an
        /// empty list means none. A run's own allies always win. Call before <see cref="StartBattle"/>.
        /// </summary>
        public void ConfigureForSimulation(IReadOnlyList<AllyData> standaloneAllies)
        {
            _standaloneAllies = standaloneAllies;
            _opponentTurnDelay = 0f;
            _perEnemyAttackDelay = 0f;
            _enemyActionGap = 0f;
            _afterPlayerTurnBeat = 0f;
            _afterEnemyTurnBeat = 0f;
            _instantResolution = true;
        }

        private bool _instantResolution;

        /// <summary>True while a played card is still resolving; input is ignored until it clears.</summary>
        public bool IsCardResolving => _cards != null && _cards.IsResolving;

        /// <summary>
        /// Whether the player could play <paramref name="card"/> right now: costs and
        /// unplayability from the rules, plus Silenced blocking Rhetoric.
        /// </summary>
        // ponytail: Silenced is enforced here and in HandPanel, not in CardPlayController, so
        // RequestPlayCard still accepts a silenced Rhetoric card. Move the check into
        // CardPlayController.CanPlayCard if anything but the UI and the bot ever plays cards.
        public bool CanPlayCard(CardData card)
        {
            if (card == null || _cards == null || _playerStats == null)
                return false;
            if (InputGate != null && !InputGate.AllowsPlay(card, -1))
                return false;
            if (
                card.CardType == CardType.Rhetoric
                && (PlayerStatusEffects?.HasStatus<SilencedStatus>() ?? false)
            )
                return false;
            return _cards.CanPlayCard(card, _playerStats);
        }

        /// <summary>A guided lesson's restriction on plays and ending the turn; null = none.</summary>
        public IBattleInputGate InputGate { get; set; }

        public void RequestEndTurn()
        {
            if (_cards == null || _cards.IsResolving)
                return;
            if (InputGate != null && !InputGate.AllowsEndTurn())
                return;
            if (!_isPlayerTurn || CurrentState != BattleState.PlayerTurn)
            {
                GameLogger.LogWarning<BattleManager>("Cannot end player turn — not player's turn!");
                return;
            }
            RecordInput(new BattleInput { Kind = BattleInputKind.EndTurn });
            TransitionToState(BattleState.TurnEnd);
        }

        /// <summary>
        /// Plays a card from the player's hand. Called directly by the UI when a card is
        /// played. Validates turn state and rejects input while a previous play resolves.
        /// </summary>
        public void RequestPlayCard(CardData card, int handIndex)
        {
            GameLogger.LogInfo<BattleManager>(
                $"RequestPlayCard: '{card?.CardName}'  resolving={_cards?.IsResolving}  IsPlayerTurn={_isPlayerTurn}  State={CurrentState}"
            );
            if (_cards == null || _cards.IsResolving)
            {
                GameLogger.LogWarning<BattleManager>(
                    $"Card play blocked: no active battle or VFX still in flight"
                );
                return;
            }
            if (!_isPlayerTurn || CurrentState != BattleState.PlayerTurn)
            {
                GameLogger.LogWarning<BattleManager>(
                    $"Card play blocked: IsPlayerTurn={_isPlayerTurn}  State={CurrentState}"
                );
                return;
            }
            if (InputGate != null && !InputGate.AllowsPlay(card, _focusedEnemyIndex))
            {
                GameLogger.LogInfo<BattleManager>($"Card play held by the lesson: '{card?.CardName}' on [{_focusedEnemyIndex}]");
                return;
            }
            RecordInput(
                new BattleInput
                {
                    Kind = BattleInputKind.PlayCard,
                    HandIndex = handIndex,
                    TargetIndex = _focusedEnemyIndex,
                }
            );
            _cards.PlayCard(card, handIndex);
        }

        #endregion

        #region Input log and replay
        // A battle is deterministic from its seed (BattleRandom), so the player's decisions
        // alone rebuild it: the campaign saves them, and a resume replays them at full speed.

        private readonly List<BattleInput> _inputs = new List<BattleInput>();
        private IReadOnlyList<BattleInput> _replay;
        private int _replayCursor;
        private bool _fastForward;

        [Tooltip(
            "Frames a replay may wait for the battle to accept its next decision before it "
                + "gives up and hands the battle to the player as it stands."
        )]
        [SerializeField]
        private int _replayStallFrames = 1200;

        /// <summary>The player's decisions this battle, in order.</summary>
        public IReadOnlyList<BattleInput> Inputs => _inputs;

        /// <summary>Called after each decision is recorded (the campaign saves the log here).</summary>
        public Action InputRecorded { get; set; }

        /// <summary>True while saved decisions are being replayed.</summary>
        public bool IsReplaying => _replay != null;

        /// <summary>
        /// Drops every pacing delay and skips card VFX, so a replay runs in a few frames. The
        /// outcome is the same; only the waiting goes.
        /// </summary>
        public bool FastForward => _fastForward;

        private void RecordInput(BattleInput input)
        {
            _inputs.Add(input);
            if (!IsReplaying)
                InputRecorded?.Invoke();
        }

        private static List<int> PickIndices(IReadOnlyList<CardData> choices, List<CardData> picked)
        {
            var indices = new List<int>();
            if (choices == null || picked == null)
                return indices;
            foreach (var card in picked)
                for (int i = 0; i < choices.Count; i++)
                    if (ReferenceEquals(choices[i], card) && !indices.Contains(i))
                    {
                        indices.Add(i);
                        break;
                    }
            return indices;
        }

        private bool TryReplayChoice(CardChoiceRequest request)
        {
            if (
                !IsReplaying
                || _replayCursor >= _replay.Count
                || _replay[_replayCursor].Kind != BattleInputKind.CardChoice
            )
                return false;

            var picks = _replay[_replayCursor++].Picks;
            var cards = new List<CardData>();
            if (picks != null && request.Choices != null)
                foreach (int i in picks)
                    if (i >= 0 && i < request.Choices.Count)
                        cards.Add(request.Choices[i]);
            request.OnConfirmed?.Invoke(cards);
            return true;
        }

        private bool IsReadyForInput =>
            CurrentState == BattleState.PlayerTurn && _isPlayerTurn && !IsCardResolving;

        /// <summary>
        /// Starts the battle and replays <paramref name="inputs"/> into it, which must be the
        /// decisions recorded for this same setup and seed. Armed before the battle starts so a
        /// choice asked during setup (a mulligan) is answered too. Stops early, leaving the
        /// battle playable as it stands, if it ends or stops accepting the next decision
        /// (content changed since the save).
        /// </summary>
        public async UniTask StartBattleWithReplay(
            BattleSetup setup,
            IReadOnlyList<BattleInput> inputs
        )
        {
            if (inputs == null || inputs.Count == 0)
            {
                StartBattle(setup);
                return;
            }
            var ct = this.GetCancellationTokenOnDestroy();
            _replay = inputs;
            _replayCursor = 0;
            _fastForward = true;
            try
            {
                StartBattle(setup);
                int stalled = 0;
                while (_replayCursor < _replay.Count && CurrentState != BattleState.BattleEnd)
                {
                    var input = _replay[_replayCursor];
                    // A choice is answered when its prompt arrives (TryReplayChoice).
                    if (input.Kind != BattleInputKind.CardChoice && IsReadyForInput)
                    {
                        _replayCursor++;
                        stalled = 0;
                        ApplyReplayInput(input);
                    }
                    else if (++stalled > _replayStallFrames)
                    {
                        GameLogger.LogWarning<BattleManager>(
                            $"Replay stalled at decision {_replayCursor + 1}/{_replay.Count} ({input.Kind}); "
                                + "resuming from here."
                        );
                        break;
                    }
                    await UniTask.Yield(ct);
                }
                GameLogger.LogInfo<BattleManager>(
                    $"Replayed {_replayCursor}/{inputs.Count} saved decisions."
                );
            }
            finally
            {
                _replay = null;
                _fastForward = false;
            }
        }

        private void ApplyReplayInput(BattleInput input)
        {
            switch (input.Kind)
            {
                case BattleInputKind.PlayCard:
                    var hand = _playerDeck?.Hand;
                    if (hand == null || input.HandIndex < 0 || input.HandIndex >= hand.Count)
                        return;
                    if (
                        input.TargetIndex != _focusedEnemyIndex
                        && input.TargetIndex >= 0
                        && input.TargetIndex < _enemies.Count
                    )
                        SetFocusedEnemy(input.TargetIndex);
                    RequestPlayCard(hand[input.HandIndex], input.HandIndex);
                    break;
                case BattleInputKind.EndTurn:
                    RequestEndTurn();
                    break;
                case BattleInputKind.MediaTraining:
                    TryUseMediaTraining();
                    break;
            }
        }

        #endregion

        #region Opinion Meter / Support / Denial (delegates to OpinionLedger)

        /// <summary>Raises the Opinion Meter directly (bypassing Denial). Used by heal/rally effects.</summary>
        public void RaiseOpinion(int amount) => _opinion?.RaiseDirect(amount);

        /// <summary>Grants session Support (absorbs future opinion drops).</summary>
        public void GainSupport(int amount) => _opinion?.GainSupport(amount);

        /// <summary>Grants session Denial (absorbs future opinion rises).</summary>
        public void GainDenial(int amount) => _opinion?.GainDenial(amount);

        /// <summary>Drains session Support (used by "lose Support" effects). Returns amount removed.</summary>
        public int SpendSupport(int amount) => _opinion?.SpendSupport(amount) ?? 0;

        #endregion

        #region Celebrity — Glamour / Overpromise

        /// <summary>Celebrity's per-battle Glamour, owed Glamour and card-rule state.</summary>
        public CelebrityState Celebrity { get; } = new CelebrityState();

        /// <summary>Nepo Baby's per-battle escalation counters.</summary>
        public NepoBabyState NepoBaby { get; } = new NepoBabyState();

        public int CurrentGlamour => PlayerStatusEffects?.GetStacks<GlamourStatus>() ?? 0;

        /// <summary>
        /// True when any effect on <paramref name="card"/> has a condition that holds right now,
        /// read against the focused enemy. Drives the in-hand highlight; changes no state.
        /// </summary>
        public bool IsCardConditionMet(CardData card)
        {
            if (card?.Effects == null || _effectResolver == null)
                return false;
            var ctx = _effectResolver.CreateContext(isPlayerCard: true);
            foreach (var effect in card.Effects)
                if (effect != null && effect.IsConditionMet(ctx))
                    return true;
            return false;
        }

        /// <summary>The card's marked description with its scaled amounts as they stand now.</summary>
        public string DescribeCardNow(CardData card)
        {
            if (card == null || _effectResolver == null)
                return card?.MarkedDescription;
            var ctx = _effectResolver.CreateContext(isPlayerCard: true);
            ctx.OwnerCard = card;
            return card.MarkedDescriptionNow(ctx);
        }

        public bool CanUseMediaTraining =>
            _cards != null
            && _playerDeck != null
            && Celebrity.MediaTrainingCost > 0
            && Celebrity.MediaTrainingDraw > 0
            && CurrentState == BattleState.PlayerTurn
            && Celebrity.MediaTrainingAvailable
            && !_cards.IsResolving
            && CurrentGlamour >= Celebrity.MediaTrainingCost
            && !_playerDeck.IsHandFull
            && _playerDeck.DeckCount + _playerDeck.DiscardCount > 0;

        /// <summary>The draw window closes on the first card play or when the turn ends.</summary>
        public bool TryUseMediaTraining()
        {
            if (!CanUseMediaTraining)
                return false;

            RecordInput(new BattleInput { Kind = BattleInputKind.MediaTraining });
            Celebrity.MediaTrainingAvailable = false;
            SpendGlamour(Celebrity.MediaTrainingCost);
            _playerDeck.DrawCards(Celebrity.MediaTrainingDraw);
            return true;
        }

        /// <summary>
        /// Every enemy hostility rule, in order: turn tallies, the Dumbfounded payoff, the Turncoat
        /// cascade, then receptive Support. Runs after the change is announced; nested changes
        /// (Turncoat contagion) resolve fully inside it.
        /// </summary>
        private void ApplyHostilityRules(BattleStats stats, int oldValue, int newValue)
        {
            int index = stats.OwnerEnemyIndex;
            if (index < 0 || index >= _enemies.Count)
                return;

            _crowd?.RecordHostilityShift(oldValue, newValue);
            if (stats.IsHostile)
                _wasHostileThisTurn.Add(index);
            if (stats.BecameReceptive(oldValue, newValue))
            {
                _turnedReceptiveThisTurn.Add(index);
                TurnedReceptiveThisBattle++;
            }
            ResolveDumbfounded(index);
            if (stats.IsTurncoatShift(oldValue, newValue))
                _crowd?.ResolveTurncoat(index);
            if (stats.BecameReceptive(oldValue, newValue))
                _crowd?.PayReceptiveSupport();
        }

        private void ResolveDumbfounded(int index)
        {
            if (_effectResolver == null || CurrentState == BattleState.BattleEnd)
                return;

            var enemy = _enemies[index];
            if (
                !enemy.IsDefeated
                && enemy.Stats.IsHostile
                && enemy.StatusEffects.GetStacks<StarstruckStatus>() > 0
            )
                StarstruckStatus.ResolvePayoff(
                    _effectResolver.CreatePlayerContextAgainst(enemy, "Dumbfounded")
                );
        }

        /// <summary>
        /// End of the enemy turn, before the tick: if any enemy push got past Support this turn,
        /// Glamour loses the config's amount, once however many pushes leaked.
        /// </summary>
        // ponytail: applied at turn end, not on the first leaking hit; nothing reads Glamour mid
        // enemy turn, so only the read-out timing differs. Hook OpinionLedger.Lower if it must show on the hit.
        private void StripGlamourOnLeak()
        {
            int amount = Mathf.Min(CelebrityConfig.Current.GlamourLostOnLeak, CurrentGlamour);
            if (amount <= 0 || _opinion.OpinionLostThisBattle <= _opinionLostBeforeEnemyTurn)
                return;
            PlayerStatusEffects.RemoveStacksNotify<GlamourStatus>(amount);
            EventBus.Publish(new GlamourStrippedEvent { Amount = amount });
        }

        /// <summary>After the enemy turn: Glamour pushes Opinion up by its stacks, then decays.</summary>
        public void TickGlamour()
        {
            int glamour = CurrentGlamour;
            if (glamour <= 0)
                return;
            if (!Celebrity.GlamourNoTick)
            {
                int bonus =
                    Celebrity.TickBonus > 0 && glamour >= Celebrity.TickBonusThreshold
                        ? Celebrity.TickBonus
                        : 0;
                int before = CurrentOpinion;
                _opinion.RaiseDirect(glamour + bonus);
                EventBus.Publish(new GlamourTickedEvent { Opinion = CurrentOpinion - before });
            }
            if (!Celebrity.GlamourNoDecay)
                PlayerStatusEffects.RemoveStacks<GlamourStatus>(
                    CelebrityConfig.Current.GlamourDecayPerTick + Celebrity.ExtraGlamourDecay
                );
        }

        /// <summary>
        /// Spends Glamour (card costs, Pity Party, Iconic Line) and announces it, so spend
        /// payoffs (Reruns) fire. Returns the Glamour actually spent.
        /// </summary>
        public int SpendGlamour(int amount)
        {
            int spent = Mathf.Min(amount, CurrentGlamour);
            if (spent <= 0)
                return 0;
            PlayerStatusEffects.RemoveStacksNotify<GlamourStatus>(spent);
            Celebrity.NoteSpent(spent);
            EventBus.Publish(new GlamourSpentEvent { Amount = spent });
            return spent;
        }

        /// <summary>
        /// Overpromise repayment at the start of the player turn: owed Glamour comes out of the
        /// pile; each Glamour short costs Opinion on the Celebrity config's curve.
        /// </summary>
        private void RepayOwedGlamour()
        {
            int due = Celebrity.TakeRepaymentDue();
            if (due <= 0)
                return;
            int paid = Mathf.Min(due, CurrentGlamour);
            if (paid > 0)
                PlayerStatusEffects.RemoveStacksNotify<GlamourStatus>(paid);
            int missed = due - paid;
            if (missed <= 0)
                return;
            int cost = 0;
            if (Celebrity.NextShortfallFree)
                Celebrity.NextShortfallFree = false;
            else
            {
                cost = CelebrityConfig.Current.ShortfallCost(
                    Mathf.Max(0, missed - Celebrity.ShortfallStepReduction)
                );
                _opinion.DecayOpinion(cost);
            }
            EventBus.Publish(new RepaymentMissedEvent { Missed = missed, OpinionLost = cost });
            GameLogger.LogInfo<BattleManager>(
                $"Repayment short by {missed} Glamour: -{cost} Opinion"
            );
        }

        #endregion

        #region Faith Leader — Pacify Conversion (delegates to PacifyConversionEngine)

        /// <summary>Faith Leader pacify conversions made this player turn (Sermon harvest scaling).</summary>
        public int ConversionsThisTurn => _pacify?.ConversionsThisTurn ?? 0;

        /// <summary>Faith Leader pacify conversions made this battle.</summary>
        public int ConversionsThisBattle => _pacify?.ConversionsThisBattle ?? 0;

        /// <summary>The pacify statuses that count toward (and are consumed by) a conversion.</summary>
        public static bool IsPacifyStatus(StatusBehavior behavior) =>
            PacifyConversionEngine.IsPacifyStatus(behavior);

        /// <summary>
        /// Faith Leader conversion check — see <see cref="PacifyConversionEngine.TryConvert"/>.
        /// Kept as a facade because effects reach it via <c>ctx.BattleManager</c>.
        /// </summary>
        public PacifyConversionEngine.Outcome TryPacifyConvert(
            BattleStats enemyStats,
            StatusEffectManager mgr,
            System.Collections.Generic.IReadOnlyList<StatusBehavior> statuses,
            StatusBehavior bufferStatus,
            out int consumed
        )
        {
            consumed = 0;
            if (_pacify == null)
                return PacifyConversionEngine.Outcome.NotReady;
            // Read before converting: conversion consumes the fuel but leaves the buffer status.
            int threshold = PacifyConversionEngine.Threshold(mgr, bufferStatus);
            var outcome = _pacify.TryConvert(enemyStats, mgr, statuses, bufferStatus, out consumed);
            if (outcome == PacifyConversionEngine.Outcome.Converted)
                _fanatics?.RecordConversion(enemyStats, consumed - threshold);
            return outcome;
        }

        /// <summary>Fanatics follow a card the player just played (called by CardPlayController).</summary>
        internal void FanaticsFollow(EffectExecutionContext ctx) => _fanatics?.OnCardResolved(ctx);

        /// <summary>Archbishop's cost: every Soothe you play is this much lower.</summary>
        public int SootheReduction { get; set; }

        /// <summary>Faith Leader's Fanatic followers (null outside a battle).</summary>
        public FanaticFollowers Fanatics => _fanatics;

        // Per-enemy stance history this player turn (Welcome Home, Prodigal Return), plus the
        // battle's count of enemies turning receptive (Psalm).
        private readonly HashSet<int> _turnedReceptiveThisTurn = new HashSet<int>();
        private readonly HashSet<int> _wasHostileThisTurn = new HashSet<int>();
        public int TurnedReceptiveThisBattle { get; private set; }

        public bool EnemyTurnedReceptiveThisTurn(int index) =>
            _turnedReceptiveThisTurn.Contains(index);

        public bool EnemyWasHostileThisTurn(int index) => _wasHostileThisTurn.Contains(index);

        /// <summary>Command cards: every following Fanatic pushes and/or adds Support now.</summary>
        internal void CommandFanatics(bool attack, bool defend) =>
            _fanatics?.Follow(attack, defend);

        #endregion

        #region Card Playing (pipeline owned by CardPlayController)

        /// <summary>
        /// Called after each card resolves. If the focused enemy just died, publishes
        /// EnemyDefeatedEvent and auto-advances focus to the next living enemy.
        /// </summary>
        internal void CheckAndAdvanceFocusAfterCardPlay()
        {
            if (FocusedEnemy == null || !FocusedEnemy.IsDefeated)
                return;

            // Snapshot before publishing — a passive triggered by the defeat event
            // could change _focusedEnemyIndex, so we capture the reference first.
            var defeatedEnemy = FocusedEnemy;

            EventBus.Publish(
                new EnemyDefeatedEvent
                {
                    EnemyIndex = _focusedEnemyIndex,
                    EnemyName = defeatedEnemy.EnemyData.EnemyName,
                }
            );

            // Purge status effects now that all defeat-event passives have had a
            // chance to read them. Prevents stale buffs/debuffs living in memory
            // on a dead enemy and affecting any future queries.
            defeatedEnemy.StatusEffects.ClearAll();

            GameLogger.LogInfo<BattleManager>(
                $"Enemy [{_focusedEnemyIndex}] {defeatedEnemy.EnemyData.EnemyName} defeated — seeking next target"
            );

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (!_enemies[i].IsDefeated)
                {
                    SetFocusedEnemy(i);
                    return;
                }
            }
            // All defeated — CheckAndEndBattleIfOver will catch it after ApplyCardEffects returns
        }

        /// <summary>
        /// Effective AP cost of a card this battle — facade over
        /// <see cref="CardPlayController.GetEffectiveCardCost"/> for the UI layer
        /// (CardButton / HandPanel read it through the manager).
        /// </summary>
        public int GetEffectiveCardCost(CardData card) => _cards?.GetEffectiveCardCost(card) ?? 0;

        /// <summary>
        /// True if the player played at least one card of <paramref name="cardType"/> this turn.
        /// Read by OpponentTurnState to resolve Counter intents.
        /// </summary>
        public bool WasCardTypePlayedThisTurn(CardType cardType) =>
            _cards?.WasTypePlayedThisTurn(cardType) ?? false;

        /// <summary>How many cards of this type were played this turn (payoff scaling).</summary>
        public int CountPlayedThisTurn(CardType cardType) =>
            _cards?.CountPlayedThisTurn(cardType) ?? 0;

        /// <summary>Total cards played this turn, including the one currently resolving.</summary>
        public int CardsPlayedThisTurn => _cards?.CardsPlayedThisTurn ?? 0;

        /// <summary>Total enemy hostility gained this turn, any source (CrowdReactions tally).</summary>
        public int HostilityGainedThisTurn => _crowd?.HostilityGainedThisTurn ?? 0;

        /// <summary>Total enemy hostility lost this turn, any source (CrowdReactions tally).</summary>
        public int HostilityLostThisTurn => _crowd?.HostilityLostThisTurn ?? 0;

        #endregion

        #region Victory Conditions

        /// <summary>Checks if the battle has ended and caches the result.</summary>
        public bool CheckVictoryConditions()
        {
            bool opinionCollapsed = _opinion.CurrentOpinion <= 0;
            bool opinionMaxed = _opinion.CurrentOpinion >= _opinion.MaxOpinion;

            if (!opinionCollapsed && !opinionMaxed)
                return false;

            SetBattleResult(
                new BattleResult
                {
                    isVictory = opinionMaxed,
                    turnsToWin = _currentTurn,
                    finalPlayerSupport = _opinion.CurrentSupport,
                    finalPlayerHostility = _playerStats.CurrentHostility,
                    finalOpinion = _opinion.CurrentOpinion,
                    wasJudgmentVictory = false,
                    winLine = JudgmentWinLine,
                }
            );

            GameLogger.LogInfo(
                "BattleManager",
                $"Battle ended: {(_battleResult.isVictory ? "Victory" : "Defeat")} "
                    + $"(opinion={_opinion.CurrentOpinion}) in {_currentTurn} turns"
            );
            return true;
        }

        /// <summary>
        /// Convenience wrapper: checks victory conditions and, if the battle is over,
        /// immediately transitions to BattleEnd — bypassing TurnEnd cleanup.
        /// Returns true if the battle ended so callers can exit early.
        /// </summary>
        internal bool CheckAndEndBattleIfOver()
        {
            if (!CheckVictoryConditions())
                return false;
            TransitionToState(BattleState.BattleEnd);
            return true;
        }

        /// <summary>Returns the cached battle result.</summary>
        public BattleResult GetBattleResult() => _battleResult;

        #endregion

        #region Turn Management

        /// <summary>Advances the turn counter and toggles whose turn it is.</summary>
        public void NextTurn()
        {
            _currentTurn++;
            _isPlayerTurn = !_isPlayerTurn;
            GameLogger.LogInfo<BattleManager>(
                $"Turn {_currentTurn} — {(_isPlayerTurn ? "Player" : "Enemy")}"
            );
        }

        /// <summary>Runs start-of-turn effects for the current combatant(s).</summary>
        public void StartTurn()
        {
            // The current side's stale Support/Denial decays (Support at player turn start, Denial
            // at enemy turn start) so each protects through one full opposing turn.
            _opinion.DecaySupportAndDenial(_isPlayerTurn);

            if (_isPlayerTurn)
            {
                // Fresh tallies each player turn (conversion harvest + hostility-shift payoffs).
                _pacify?.ResetTurnTally();
                _fanatics?.ResetTurnTally();
                OpinionLostLastEnemyTurn =
                    _opinion.OpinionLostThisBattle - _opinionLostBeforeEnemyTurn;
                _turnedReceptiveThisTurn.Clear();
                _wasHostileThisTurn.Clear();
                foreach (var enemy in _enemies)
                    if (!enemy.IsDefeated && enemy.Stats.IsHostile)
                        _wasHostileThisTurn.Add(enemy.Stats.OwnerEnemyIndex);
                _crowd?.ResetTurnTallies();

                _playerStats.StartTurn();
                _effectResolver.PlayerStatusEffects.OnTurnStart(_playerStats);

                // Owed Glamour comes due after energy refreshes, before the player sees the turn.
                Celebrity.ResetTurn();
                RepayOwedGlamour();

                // Ritual grants Support each turn.
                int ritual = _effectResolver.PlayerStatusEffects.GetStacks<RitualStatus>();
                if (ritual > 0)
                    GainSupport(ritual);

                // Remove player-turn-start duration effects from all living enemies (e.g. Stunned).
                foreach (var enemy in LivingEnemies)
                    enemy.StatusEffects.OnPlayerTurnStart();

                // Confused: randomize card effect amounts for this turn (owned by CardPlayController)
                _cards.OnPlayerTurnStart();

                // "Next turn: X" cards (DelayedEffect) fire now.
                ResolveDueDelayedEffects();

                // "Until your next turn" passives have seen the enemy turn through; they end here.
                _passiveResolver?.ClearUntilNextTurnPassives();
            }
            else
            {
                _opinionLostBeforeEnemyTurn = _opinion.OpinionLostThisBattle;
                foreach (var enemy in LivingEnemies)
                {
                    enemy.Stats.StartTurn();
                    var dumbfounded = StarstruckStatus.Find(enemy.StatusEffects);
                    if (dumbfounded != null)
                        enemy.Stats.GainHostility(dumbfounded.HostilityPerTurn);
                    enemy.StatusEffects.OnTurnStart(enemy.Stats);

                    // Enemy Ritual grants Denial.
                    int ritual = enemy.StatusEffects.GetStacks<RitualStatus>();
                    if (ritual > 0)
                        GainDenial(ritual);
                }
            }

            // Surface the echo-chamber state at the top of each turn (enemy moves may have
            // changed the room; halving/decay always use the live IsEchoChamber() check).
            _crowd.RefreshEchoChamberState();
        }

        /// <summary>Runs end-of-turn effects for the current combatant(s).</summary>
        public void EndTurn()
        {
            if (_isPlayerTurn)
            {
                // Before enemy statuses tick, so the Silence lands on the coming enemy turn.
                _fanatics?.OnPlayerTurnEnd(ConversionsThisTurn);
                Celebrity.MediaTrainingAvailable = false;
                _playerStats.EndTurn();
                // Apply opinion-affecting statuses (read at current stacks) before OnTurnEnd decrements.
                ApplyTurnEndOpinionStatuses(_effectResolver.PlayerStatusEffects);
                _effectResolver.PlayerStatusEffects.OnTurnEnd(_playerStats);

                // Echo-chamber decay — bleeds sentiment while the whole room is receptive.
                // Checked after the player's full turn, so breaking the chamber this turn avoids it.
                _crowd.ApplyTurnEndDecay();

                // "This turn" passives (GrantTurnPassiveEffect) expire now.
                _passiveResolver?.ClearTemporaryPassives();

                _playerDeck.EndTurn();
            }
            else
            {
                StripGlamourOnLeak();
                TickGlamour();
                foreach (var enemy in LivingEnemies)
                {
                    enemy.Stats.EndTurn();
                    ApplyTurnEndOpinionStatuses(enemy.StatusEffects);
                    enemy.StatusEffects.OnTurnEnd(enemy.Stats);
                }
            }
        }

        /// <summary>
        /// Applies turn-end statuses that move the Opinion Meter, routed through the ledger directly
        /// (no EventBus round-trip). Mirrors the Ritual pattern in <see cref="StartTurn"/>:
        /// BattleManager owns opinion, so it reads the stacks and applies the change itself.
        /// Called before the manager's OnTurnEnd decrements the stacks.
        /// </summary>
        private void ApplyTurnEndOpinionStatuses(StatusEffectManager mgr)
        {
            int smear = mgr.GetStacks<SmearStatus>();
            if (smear > 0)
                _opinion.ApplyOpinionShift(
                    smear,
                    toPlayer: true,
                    attackerName: "Smear",
                    sourceEnemyIndex: -1,
                    targetEnemyIndex: -1
                );

            int regen = mgr.GetStacks<RegenerationStatus>();
            if (regen > 0)
                _opinion.RaiseDirect(regen);
        }

        #endregion

        #region Internal state-machine surface

        // The FSM states live in Battle/States/ as internal classes. They drive the battle
        // through the public API plus this narrow internal surface — keep it minimal; states
        // should not reach arbitrary private fields.

        /// <summary>Opening hand size (InitializeState).</summary>
        internal int StartingHandSize => _startingHandSize;

        /// <summary>Base card draw per player turn, before hostile-crowd bonus draws (TurnStartState).</summary>
        internal int CardsPerTurn => _cardsPerTurn;

        /// <summary>Bonus draws per enemy that turned hostile since the last player turn (TurnStartState).</summary>
        internal int DrawsOnBecomingHostile => _drawsOnBecomingHostile;

        /// <summary>The player's personal turn count (1 on the first player turn). Set by
        /// <see cref="FirePlayerTurnStartPassives"/>; read by TurnStartState to skip the
        /// turn-1 draw so the opening hand isn't doubled.</summary>
        internal int PlayerTurnNumber => _playerTurnNumber;

        /// <summary>Pause before the enemy side acts (OpponentTurnState).</summary>
        internal float OpponentTurnDelay => _fastForward ? 0f : _opponentTurnDelay;

        /// <summary>Pause between individual enemy actions (OpponentTurnState).</summary>
        internal float PerEnemyAttackDelay => _fastForward ? 0f : _perEnemyAttackDelay;

        /// <summary>Pause after one enemy's action lands, before the next acts (OpponentTurnState).</summary>
        internal float EnemyActionGap => _fastForward ? 0f : _enemyActionGap;

        /// <summary>Pause between a turn ending and the next one starting (TurnEndState).</summary>
        internal float TurnEndBeat => _fastForward ? 0f : _isPlayerTurn ? _afterPlayerTurnBeat : _afterEnemyTurnBeat;

        /// <summary>Resets per-battle session state: class state and the card-play pipeline (InitializeState).</summary>
        internal void ResetBattleSessionState()
        {
            Celebrity.ResetBattle();
            SootheReduction = 0;
            TurnedReceptiveThisBattle = 0;
            OpinionLostLastEnemyTurn = _opinionLostBeforeEnemyTurn = 0;
            _turnedReceptiveThisTurn.Clear();
            _wasHostileThisTurn.Clear();
            _cards.ResetForBattle();
            NepoBaby.Reset();
            _delayedEffects.Clear();
        }

        #region Delayed effects (DelayedEffect wrapper)

        private sealed class DelayedEntry
        {
            public int TurnsRemaining;
            public List<BattleEffect> Effects;
        }

        private readonly List<DelayedEntry> _delayedEffects = new List<DelayedEntry>();

        /// <summary>
        /// Queues effects to resolve at the start of a future player turn (1 = next turn).
        /// Called by <see cref="DelayedEffect"/>.
        /// </summary>
        public void QueueDelayedEffects(List<BattleEffect> effects, int turnsDelay)
        {
            _delayedEffects.Add(
                new DelayedEntry { TurnsRemaining = Mathf.Max(1, turnsDelay), Effects = effects }
            );
            GameLogger.LogInfo<BattleManager>(
                $"Queued {effects.Count} delayed effect(s), due in {turnsDelay} turn(s)"
            );
        }

        /// <summary>
        /// Ticks the delayed-effect queue at player turn start: due entries resolve with a
        /// fresh context (single-target effects hit the currently focused enemy).
        /// </summary>
        private void ResolveDueDelayedEffects()
        {
            for (int i = _delayedEffects.Count - 1; i >= 0; i--)
            {
                var entry = _delayedEffects[i];
                entry.TurnsRemaining--;
                if (entry.TurnsRemaining > 0)
                    continue;

                _delayedEffects.RemoveAt(i);
                var ctx = _effectResolver.CreateContext(isPlayerCard: true);
                foreach (var effect in entry.Effects)
                    effect?.Execute(ctx);
                GameLogger.LogInfo<BattleManager>(
                    $"Resolved {entry.Effects.Count} delayed effect(s)"
                );
            }
        }

        #endregion

        /// <summary>Advances the player-turn counter and fires per-player-turn passives (TurnStartState).</summary>
        internal void FirePlayerTurnStartPassives()
        {
            _playerTurnNumber++;
            _passiveResolver?.FireTurnStart(_playerTurnNumber);
        }

        /// <summary>Bumps the Judgment turn-limit counter (TurnEndState).</summary>
        internal void IncrementPlayerTurnsElapsed() => _playerTurnsElapsed++;

        /// <summary>Caches the battle result and stamps the end-of-battle crowd stats onto it.</summary>
        internal void SetBattleResult(BattleResult result)
        {
            result.converted = _pacify?.ConversionsThisBattle ?? 0;
            result.hostilesRemaining = LivingEnemies.Count(e => e.Stats.IsHostile);
            _battleResult = result;
        }

        #endregion
    }
}
