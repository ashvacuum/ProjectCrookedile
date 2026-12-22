using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Data.Localization;
using Crookedile.Data.VFX;
using Crookedile.Gameplay.Battle;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Enemy
{
    /// <summary>
    /// Enemy intent categories, used to drive the intent display (icon and colour) and give
    /// the player a quick read on what the enemy is about to do.
    /// Integer assignments are explicit to preserve existing .asset serialization.
    /// When adding new values, always append with the next integer — never reorder.
    /// </summary>
    public enum EnemyMoveType
    {
        Attack = 0, // Pure damage or debuffs to the player
        Defend = 1, // Gains Denial or heals itself
        Buff = 2, // Applies a self-buff only
        Debuff = 3, // Applies a debuff to the player without direct damage
        OffensiveBuff = 4, // Attacks AND buffs itself in the same move
        DebuffAttack = 5, // Debuffs the player AND deals damage
        SummonMinion = 6, // Spawns a new enemy mid-battle (enemy-exclusive)
        Idle = 7, // Does nothing this turn — waits or holds position
        DefendOpinion = 8, // Gains Denial to shield the opinion meter from the player's pressure
        RileOthers = 9, // Raises the other enemies' Hostility, amplifying their attacks
        Ward = 10, // Protector: applies Warded stacks to allies (guards them from hostility shifts / debuffs)
        Counter = 11, // Conditional punish: fires only if the player played CounterCardType this turn, else fizzles to Idle
        Calm = 12, // Lowers other enemies' Hostility; resolves before direct moves, like RileOthers
        Yield = 13, // Eases off or helps the player (gives Support, drops its own buffs)
    }

    /// <summary>
    /// Determines when a move is included in the selection pool.
    /// Checked each time SelectNextMove() is called, so conditions that change mid-battle
    /// (e.g. living minion count) are always evaluated on the latest state.
    /// </summary>
    public enum EnemyMoveCondition
    {
        None, // Default — move is always eligible
        OnlyIfNoMinionsAlive, // Skip if any living enemy already matches MinionToSummon
        OnTurnOrAfter, // Eligible from turn ConditionTurn onward (Escalator clocks)
        BeforeTurn, // Eligible only before turn ConditionTurn (opening behavior)
        EveryNTurns, // Eligible only on turns divisible by ConditionTurn (periodic moves)
        OpinionAtOrAbove, // Eligible while the opinion meter is at/above ConditionPercent (desperation moves, boss phases)
        OpinionAtOrBelow, // Eligible while the opinion meter is at/below ConditionPercent (finisher moves, boss phases)
        AnyAllyReceptive, // Eligible while another living enemy is Receptive (converters: "drag one back")
        AllAlliesReceptive, // Eligible while every other living enemy is Receptive (cornered moves, punish windows)
        AnyAllyHostile, // Eligible while another living enemy is Hostile (re-anoint, re-pacify)
        AlliesAtLeast, // Eligible while at least ConditionCount other enemies are alive (summoner payoffs)
    }

    /// <summary>
    /// One scripted move an enemy can perform on their turn.
    /// Effects use the polymorphic BattleEffect system — EffectResolver handles them
    /// with isPlayerCard=false (enemy is caster, player is target).
    ///
    /// Create via: Right-click → Crookedile / Enemy / Enemy Move
    /// </summary>
    [CreateAssetMenu(fileName = "New Enemy Move", menuName = "Crookedile/Enemy/Enemy Move")]
    public class EnemyMoveData : ScriptableObject
    {
        public const string LocKind = "enemy_move";

        #region Identity
        [Header("Identity")]
        [ReadOnly]
        [Tooltip("Unique identifier: the asset's own file GUID. Never edit by hand.")]
        [SerializeField]
        private string _id;

        [Tooltip("Internal name of this move, e.g. 'Aggressive Debate'")]
        [SerializeField]
        private string _moveName;

        [Tooltip("Broad category — used to colour-code the intent badge in the UI")]
        [SerializeField]
        private EnemyMoveType _moveType = EnemyMoveType.Attack;

        #endregion

        #region Intent Description
        [Header("Intent")]
        [Tooltip(
            "Hand-written description that replaces the generated one in the hover tooltip and battle log. "
                + "Leave blank unless the generated text reads badly. {0}, {1}... are the numbers in the "
                + "generated text, in order."
        )]
        [TextArea(2, 3)]
        [SerializeField]
        private string _intentDescription;

        [Tooltip(
            "What the enemy says in its speech bubble when this becomes its intent, e.g. "
                + "'Psst... between us lang, ha.' Empty = no bubble."
        )]
        [TextArea(1, 2)]
        [SerializeField]
        private string _line;

        #endregion

        #region Effects
        [Header("Effects")]
        [Tooltip("Polymorphic effect list. Avoid CardManipulation effects — enemies have no deck.")]
        [SerializeReference]
        [SerializeField]
        private List<BattleEffect> _effects = new List<BattleEffect>();

        #endregion

        #region VFX
        [Header("VFX")]
        [Tooltip(
            "Optional VFX to play on the player slot when this move executes. "
                + "Non-blocking — damage resolves alongside the animation."
        )]
        [SerializeField]
        private VFXEvent _moveVFX;

        #endregion

        #region Counter
        [Header("Counter")]
        [ShowIf("_moveType", EnemyMoveType.Counter)]
        [Tooltip(
            "The card type that triggers this counter. The move's effects only resolve if the "
                + "player played at least one card of this type during their turn; otherwise the "
                + "move fizzles (the enemy idles)."
        )]
        [SerializeField]
        private CardType _counterCardType = CardType.Rhetoric;

        #endregion

        #region Summon
        [Header("Summon")]
        [ShowIf("_moveType", EnemyMoveType.SummonMinion)]
        [Tooltip("The enemy definition to spawn when this move executes.")]
        [SerializeField]
        private EnemyData _minionToSummon;

        [ShowIf("_moveType", EnemyMoveType.SummonMinion)]
        [MinValue(1)]
        [Tooltip("How many copies of the minion to summon (capped to keep total enemies ≤ 5).")]
        [SerializeField]
        private int _minionCount = 1;

        #endregion

        #region Selection Condition
        [Header("Condition")]
        [Tooltip(
            "When this move is included in the selection pool.\n\n"
                + "None: always eligible.\n"
                + "OnlyIfNoMinionsAlive: only selected when no living enemy matches MinionToSummon "
                + "(boss re-summons minions only after they have all been killed).\n"
                + "OnTurnOrAfter / BeforeTurn / EveryNTurns: turn-gated — see Condition Turn below.\n"
                + "AnyAllyReceptive / AllAlliesReceptive / AnyAllyHostile: read the other enemies' stances.\n"
                + "AlliesAtLeast: needs Condition Count other living enemies."
        )]
        [SerializeField]
        private EnemyMoveCondition _condition = EnemyMoveCondition.None;

        [ShowIf(
            "@_condition == EnemyMoveCondition.OnTurnOrAfter || "
                + "_condition == EnemyMoveCondition.BeforeTurn || "
                + "_condition == EnemyMoveCondition.EveryNTurns"
        )]
        [MinValue(1)]
        [Tooltip(
            "Turn parameter for the selected condition.\n"
                + "OnTurnOrAfter: first turn the move becomes eligible.\n"
                + "BeforeTurn: last eligible turn is this turn minus one.\n"
                + "EveryNTurns: eligible on turns divisible by this value."
        )]
        [SerializeField]
        private int _conditionTurn = 1;

        [ShowIf(
            "@_condition == EnemyMoveCondition.OpinionAtOrAbove || "
                + "_condition == EnemyMoveCondition.OpinionAtOrBelow"
        )]
        [Range(0, 100)]
        [Tooltip(
            "Opinion-meter percentage for the selected condition.\n"
                + "OpinionAtOrAbove: eligible while the meter is at/above this percent.\n"
                + "OpinionAtOrBelow: eligible while the meter is at/below this percent."
        )]
        [SerializeField]
        private int _conditionPercent = 50;

        [ShowIf("@_condition == EnemyMoveCondition.AlliesAtLeast")]
        [MinValue(1)]
        [Tooltip("AlliesAtLeast: how many OTHER living enemies must be present.")]
        [SerializeField]
        private int _conditionCount = 1;

        #endregion

        #region Properties
        public string Id => _id;
        public string MoveName => _moveName;
        public EnemyMoveType MoveType => _moveType;

        /// <summary>The hand-written override; blank when the generated text is used.</summary>
        public string AuthoredDescription => _intentDescription;

        /// <summary>The enemy's spoken line for its speech bubble; empty when it says nothing.</summary>
        public string Line => _line;

        /// <summary>Polymorphic effect list for this enemy move.</summary>
        public List<BattleEffect> Effects => _effects;

        /// <summary>What the move does, as plain text: the override (or its translation), else the generated text.</summary>
        public string Description => KeywordGlossary.Strip(MarkedDescription);

        /// <summary><see cref="Description"/> with its keyword markers, for <see cref="KeywordGlossary"/> only.</summary>
        public string MarkedDescription =>
            EffectText.Describe(LocKind, _id, "desc", _intentDescription, BuildText);

        /// <summary>The text written from the effects, ignoring any override.</summary>
        public string AutoDescription => KeywordGlossary.Strip(BuildText());

        private string BuildText()
        {
            var parts = new List<string>();
            if (_moveType == EnemyMoveType.SummonMinion && _minionToSummon != null)
                parts.Add(
                    Loc.Get(
                        _minionCount == 1 ? "enemy_move.summon" : "enemy_move.summon_many",
                        ("count", _minionCount),
                        ("name", _minionToSummon.EnemyName)
                    )
                );
            if (_effects != null)
                foreach (var effect in _effects)
                    if (effect != null)
                        parts.Add(effect.GetEnemyDescription());
            if (parts.Count == 0)
                return Loc.Get("enemy_move.nothing");
            string text = EffectText.Sentences(parts);
            return _moveType == EnemyMoveType.Counter
                ? Loc.Get("enemy_move.counter", ("type", _counterCardType), ("effects", text))
                : text;
        }

        public VFXEvent MoveVFX => _moveVFX;
        public EnemyData MinionToSummon => _minionToSummon;
        public int MinionCount => _minionCount;
        public EnemyMoveCondition Condition => _condition;
        public int ConditionTurn => _conditionTurn;
        public int ConditionCount => _conditionCount;
        public int ConditionPercent => _conditionPercent;
        public CardType CounterCardType => _counterCardType;

        /// <summary>
        /// The player-facing intent word and what it means (naming-glossary.md section C). The
        /// enum stays as is so move assets keep their serialized values; only the label changes.
        /// </summary>
        public (string label, string meaning) Intent =>
            _moveType switch
            {
                EnemyMoveType.Attack or EnemyMoveType.OffensiveBuff or EnemyMoveType.DebuffAttack =>
                    ("Condemn", "Pushes the meter down."),
                EnemyMoveType.Defend or EnemyMoveType.DefendOpinion => (
                    "Rebuke",
                    "Puts up Denial to block your pushes."
                ),
                EnemyMoveType.RileOthers when _condition == EnemyMoveCondition.AnyAllyReceptive => (
                    "Win Back",
                    "Tries to turn a receptive enemy back to hostile."
                ),
                EnemyMoveType.Buff or EnemyMoveType.RileOthers => (
                    "Rally",
                    "Builds up itself or riles the enemies around it."
                ),
                EnemyMoveType.Debuff => ("Disrupt", "Weakens you or puts junk in your deck."),
                EnemyMoveType.Idle => ("Murmur", "Sits this turn out."),
                EnemyMoveType.SummonMinion => ("Recruit", "Brings someone new into the room."),
                EnemyMoveType.Ward => (
                    "Cover",
                    "Protects an ally from Hostility changes and debuffs."
                ),
                EnemyMoveType.Calm => ("Calm", "Makes the enemies around it more receptive."),
                EnemyMoveType.Yield => ("Yield", "Eases off or helps you."),
                EnemyMoveType.Counter => (
                    "Counter",
                    $"Punishes you if you play {_counterCardType} this turn."
                ),
                _ => (_moveType.ToString(), string.Empty),
            };

        /// <summary>The pose the enemy strikes making this move (enemy-visuals.md section 1). Idle = it stays at rest.</summary>
        public EnemyPose Pose =>
            _moveType switch
            {
                EnemyMoveType.Attack
                or EnemyMoveType.OffensiveBuff
                or EnemyMoveType.DebuffAttack
                or EnemyMoveType.Counter => EnemyPose.Condemn,
                EnemyMoveType.Defend or EnemyMoveType.DefendOpinion or EnemyMoveType.Ward =>
                    EnemyPose.Defend,
                EnemyMoveType.RileOthers when _condition == EnemyMoveCondition.AnyAllyReceptive =>
                    EnemyPose.Persuade,
                EnemyMoveType.Debuff => EnemyPose.Persuade,
                EnemyMoveType.Buff or EnemyMoveType.RileOthers => EnemyPose.Rally,
                EnemyMoveType.SummonMinion => EnemyPose.Recruit,
                EnemyMoveType.Calm or EnemyMoveType.Yield => EnemyPose.Soothe,
                _ => EnemyPose.Idle,
            };
        #endregion

#if UNITY_EDITOR
        private void OnValidate() => Crookedile.Utilities.AuthoringAssets.SyncId(this, ref _id);
#endif
    }
}
