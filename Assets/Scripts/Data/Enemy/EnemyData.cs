using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Enemy
{
    /// <summary>
    /// Controls the order in which an enemy cycles through their moves.
    /// </summary>
    public enum EnemyMovePattern
    {
        /// <summary>Cycles through moves in order: 0 → 1 → 2 → 0 → 1 → 2 …</summary>
        Sequential,

        /// <summary>Picks any move at random each turn.</summary>
        Random,

        /// <summary>Like Sequential but picks a random starting offset — then cycles in order from there.</summary>
        RandomSequential,
    }

    /// <summary>
    /// The enemy's behavioural stance, derived from its current hostility versus its
    /// <see cref="EnemyData.NeutralZone"/>. Each stance maps to its own move list on
    /// <see cref="EnemyData"/>, so an enemy's available moves are driven entirely by how it
    /// currently feels about the player.
    /// </summary>
    public enum EnemyStance
    {
        /// <summary>Hostility &gt; NeutralZone — uses the aggressive move list.</summary>
        Aggressive,

        /// <summary>Hostility within ±NeutralZone of 0 — uses the neutral move list.</summary>
        Neutral,

        /// <summary>Hostility &lt; -NeutralZone — uses the receptive move list.</summary>
        Receptive,
    }

    /// <summary>
    /// Defines an enemy — their stats and the set of moves they can perform.
    /// Enemies do not have a card deck or Action Points; they execute scripted moves
    /// from their move list each turn.
    ///
    /// Create via: Right-click → Crookedile / Enemy / Enemy Data
    /// </summary>
    [CreateAssetMenu(fileName = "New Enemy", menuName = "Crookedile/Enemy/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        #region Identity
        [Header("Identity")]
        [HorizontalGroup("ID")]
        [ReadOnly]
        [HideLabel]
        [Tooltip("Unique identifier for this enemy. Auto-generated GUID.")]
        [SerializeField]
        private string _id;

        [Tooltip("Display name shown in the battle UI")]
        [SerializeField]
        private string _enemyName = "Unknown Enemy";

        [Tooltip(
            "The enemy at rest and Neutral: its Idle pose, and the picture used everywhere else."
        )]
        [InlineButton("AssignRandomPortrait", "Random")]
        [SerializeField]
        private Sprite _portrait;

        [Tooltip(
            "Its other poses at the panel. An empty one falls back to a stance pose, then to the portrait."
        )]
        [SerializeField]
        private EnemyPoses _poses = new EnemyPoses();

#if UNITY_EDITOR
        private const string PlaceholderArtFolder =
            "Assets/Art/2D_Fantasy_characters_png/transparent";

        // ponytail: placeholder art from the fantasy pack; replace with authored portraits per enemy.
        private void AssignRandomPortrait()
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets(
                "t:Sprite",
                new[] { PlaceholderArtFolder }
            );
            if (guids.Length == 0)
                return;
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(
                guids[UnityEngine.Random.Range(0, guids.Length)]
            );
            UnityEditor.Undo.RecordObject(this, "Random Portrait");
            _portrait = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        #endregion

        #region Hostility
        [Header("Hostility")]
        [Tooltip(
            "Starting position on the hostility number line. "
                + "Negative = receptive (open to persuasion), 0 = neutral/guarded, positive = hostile."
        )]
        [SerializeField]
        private int _startingHostility = 0;

        [Tooltip("Maximum hostile level this enemy can reach (positive). Default 5.")]
        [SerializeField]
        private int _maxHostility = 5;

        [Tooltip("Maximum receptive level this enemy can reach (negative). Default -3.")]
        [SerializeField]
        private int _minHostility = -3;

        [Tooltip(
            "Buffer around 0 the enemy must be pushed past before it's truly Hostile or Receptive "
                + "— needs convincing before it commits to a side. E.g. 2 means hostility must exceed "
                + "+2 to go Aggressive or drop below -2 to go Receptive; -2 to +2 all count as Neutral. "
                + "0 reproduces the old behavior (any nonzero value picks a side)."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _neutralZone = 0;

        #endregion

        #region Starting Status Effects
        [Header("Starting Effects")]
        [Tooltip(
            "Status effects (buffs or debuffs) applied to this enemy at the start of every battle."
        )]
        [SerializeField]
        private List<StartingStatusEntry> _startingEffects = new List<StartingStatusEntry>();

        #endregion

        #region Passives
        [Header("Passives")]
        [Tooltip(
            "Reactive abilities that fire off this enemy's own battle events — hostility rising/"
                + "falling, maxing out, crossing into receptive/hostile, etc. Reuses the same "
                + "trigger/condition/effect system as card and origin passives; TargetType.Self "
                + "and .AllAllies resolve relative to this enemy."
        )]
        [SerializeReference]
        [SerializeField]
        private List<BattlePassive> _passives = new List<BattlePassive>();

        #endregion

        #region Move Set
        [Header("Move Set")]
        [Tooltip("How the enemy selects their move each turn.")]
        [SerializeField]
        private EnemyMovePattern _movePattern = EnemyMovePattern.Sequential;

        [Tooltip(
            "Moves used while the enemy is Aggressive (Hostility > Neutral Zone). "
                + "For Sequential pattern, moves play in order 0 → 1 → 2 → 0 …"
        )]
#if UNITY_EDITOR
        [ListDrawerSettings(CustomAddFunction = nameof(CreateAggressiveMove))]
#endif
        [InlineEditor(InlineEditorObjectFieldModes.Foldout)]
        [SerializeField]
        private List<EnemyMoveData> _aggressiveMoves = new List<EnemyMoveData>();

        [Tooltip(
            "Moves used while the enemy is Neutral (Hostility within ± Neutral Zone of 0). "
                + "For Sequential pattern, moves play in order 0 → 1 → 2 → 0 …"
        )]
#if UNITY_EDITOR
        [ListDrawerSettings(CustomAddFunction = nameof(CreateNeutralMove))]
#endif
        [InlineEditor(InlineEditorObjectFieldModes.Foldout)]
        [SerializeField]
        private List<EnemyMoveData> _neutralMoves = new List<EnemyMoveData>();

        [Tooltip(
            "Moves used while the enemy is Receptive (Hostility < -Neutral Zone). "
                + "For Sequential pattern, moves play in order 0 → 1 → 2 → 0 …"
        )]
#if UNITY_EDITOR
        [ListDrawerSettings(CustomAddFunction = nameof(CreateReceptiveMove))]
#endif
        [InlineEditor(InlineEditorObjectFieldModes.Foldout)]
        [SerializeField]
        private List<EnemyMoveData> _receptiveMoves = new List<EnemyMoveData>();

        #endregion

        #region Properties
        /// <summary>Unique identifier for this enemy. Auto-generated GUID.</summary>
        public string ID => _id;
        public string EnemyName => _enemyName;
        public Sprite Portrait => _portrait;
        public EnemyPoses Poses => _poses;

        /// <summary>The sprite to show for a pose: the authored one, its stand-in, or the portrait.</summary>
        public Sprite GetPose(EnemyPose pose)
        {
            Sprite sprite = _poses?.Get(pose);
            return sprite != null ? sprite : _portrait;
        }

        public int StartingHostility => _startingHostility;
        public int MaxHostility => _maxHostility;
        public int MinHostility => _minHostility;
        public int NeutralZone => _neutralZone;
        public EnemyMovePattern MovePattern => _movePattern;

        /// <summary>Moves used while Aggressive (Hostility &gt; NeutralZone).</summary>
        public IReadOnlyList<EnemyMoveData> AggressiveMoves => _aggressiveMoves;

        /// <summary>Moves used while Neutral (Hostility within ±NeutralZone of 0).</summary>
        public IReadOnlyList<EnemyMoveData> NeutralMoves => _neutralMoves;

        /// <summary>Moves used while Receptive (Hostility &lt; -NeutralZone).</summary>
        public IReadOnlyList<EnemyMoveData> ReceptiveMoves => _receptiveMoves;

        /// <summary>
        /// Every authored move across all three stance lists. Allocates a new list each call —
        /// intended for editor tooling and validation, not per-frame gameplay use.
        /// </summary>
        public IReadOnlyList<EnemyMoveData> Moves =>
            _aggressiveMoves.Concat(_neutralMoves).Concat(_receptiveMoves).ToList();

        public IReadOnlyList<StartingStatusEntry> StartingEffects => _startingEffects;

        /// <summary>Reactive passives that fire off this enemy's own battle events.</summary>
        public IReadOnlyList<BattlePassive> Passives => _passives;

        /// <summary>
        /// Returns the move list that backs the given <paramref name="stance"/>.
        /// </summary>
        public IReadOnlyList<EnemyMoveData> GetMovesForStance(EnemyStance stance) =>
            stance switch
            {
                EnemyStance.Aggressive => _aggressiveMoves,
                EnemyStance.Receptive => _receptiveMoves,
                _ => _neutralMoves,
            };

        /// <summary>Copies the enemy ID to the clipboard.</summary>
        [Button("Copy ID", ButtonSizes.Small)]
        [HorizontalGroup("ID", Width = 80)]
        private void CopyIDToClipboard()
        {
            GUIUtility.systemCopyBuffer = _id;
            Debug.Log($"Copied enemy ID to clipboard: {_id}");
        }

#if UNITY_EDITOR
        /// <summary>
        /// Keeps <see cref="_id"/> equal to the asset's file GUID — the key
        /// <see cref="EnemyDatabase"/> looks enemies up by, so it must exist and must be unique.
        /// </summary>
        private void OnValidate() => AuthoringAssets.SyncId(this, ref _id);

        private void Reset()
        {
            _id = System.Guid.NewGuid().ToString();
        }

        // The "+" on each move list makes the asset instead of leaving a blank slot to fill
        // from the Project window. Beside the enemy, so two enemies can share a move.
        private EnemyMoveData CreateAggressiveMove() => CreateMove("Aggressive");

        private EnemyMoveData CreateNeutralMove() => CreateMove("Neutral");

        private EnemyMoveData CreateReceptiveMove() => CreateMove("Receptive");

        private EnemyMoveData CreateMove(string stance) =>
            AuthoringAssets.CreateBeside<EnemyMoveData>(this, $"{name} {stance} Move");
#endif
    }

    /// <summary>
    /// Authoring entry for a status applied at battle start: a polymorphic
    /// <see cref="StatusBehavior"/> (inspector type dropdown) plus stacks and duration.
    /// </summary>
    [System.Serializable]
    public class StartingStatusEntry
    {
        [Tooltip("The status to apply — pick a StatusBehavior subclass from the type dropdown.")]
        [SerializeReference]
        private StatusBehavior _behavior;

        [Tooltip("Number of stacks applied at battle start.")]
        [SerializeField]
        private int _stacks = 1;

        [Tooltip("How the status duration is tracked.")]
        [SerializeField]
        private StatusDurationType _duration = StatusDurationType.Permanent;

        public StatusBehavior Behavior => _behavior;
        public int Stacks => _stacks;
        public StatusDurationType Duration => _duration;
        #endregion
    }
}
