using System;
using Crookedile.Core;
using Crookedile.Gameplay.Battle;
using UnityEngine;

namespace Crookedile.Gameplay
{
    /// <summary>
    /// Tracks per-combatant battle stats.
    /// Opinion-meter model — there is no HP. Session-level buffers (Support, Denial) live on BattleManager.
    ///   Hostility  — enemy-only bidirectional axis: positive = hostile, negative = receptive.
    ///   Action Points — player-only energy to play cards.
    ///   Hardened   — flag: ReduceHostility is a no-op (won't listen to reason).
    ///   Fanatic    — flag: GainHostility is a no-op (can't be riled up).
    /// </summary>
    [Serializable]
    public class BattleStats
    {
        [Header("Hostility")]
        [Tooltip("Bidirectional hostility axis. >0 = hostile, <0 = receptive, 0 = neutral.")]
        [SerializeField]
        private int _currentHostility;

        private int _maxHostility = 10;
        private int _minHostility = -10;

        // Buffer around 0 the enemy must be pushed past before it's truly Hostile/Receptive —
        // 0 reproduces the old snap-at-zero behavior. Set per-enemy via SetNeutralZone.
        private int _neutralZone = 0;

        [Header("Turn Resources")]
        [SerializeField]
        private int _currentActionPoints;

        [SerializeField]
        private int _maxActionPoints = 3;

        [SerializeField]
        private int _actionPointsNextTurn;

        private bool _isPlayer;

        // Index into BattleManager.Enemies, set by BattleManager once this enemy joins the
        // roster. -1 for the player (and for an enemy mid-construction, before it's registered).
        private int _ownerEnemyIndex = -1;

        // Devotion resist — hostility gains are reduced by this much (synced from Devotion stacks).
        private int _devotionResist;

        // Warded (Protector) — registered by StatusEffectManager; returns true if a ward stack
        // was consumed to absorb the incoming hostility change.
        private Func<bool> _tryConsumeWard;

        #region Properties

        /// <summary>ReduceHostility is a no-op while true (won't listen to reason).</summary>
        public bool IsHardened { get; private set; }

        /// <summary>GainHostility is a no-op while true (can't be riled up).</summary>
        public bool IsFanatic { get; private set; }
        public int CurrentHostility => _currentHostility;
        public int CurrentActionPoints => _currentActionPoints;
        public int MaxActionPoints => _maxActionPoints;
        public int ActionPointsNextTurn => _actionPointsNextTurn;

        /// <summary>
        /// Enemies are never "defeated" in the resolve sense — they persist until they leave
        /// the debate or the opinion meter resolves the battle.
        /// Always false; retained so existing guard code compiles without changes.
        /// </summary>
        public bool IsDefeated => false;

        public int MaxHostility => _maxHostility;
        public int MinHostility => _minHostility;

        /// <summary>
        /// Buffer around 0 the enemy must be pushed past before it's truly Hostile/Receptive.
        /// 0 = old behavior (any positive/negative value counts).
        /// </summary>
        public int NeutralZone => _neutralZone;

        /// <summary>Index into BattleManager.Enemies for this combatant, or -1 for the player.</summary>
        public int OwnerEnemyIndex => _ownerEnemyIndex;

        /// <summary>True when the enemy has been pushed past the neutral zone into hostile territory.</summary>
        public bool IsHostile => _currentHostility > _neutralZone;

        /// <summary>True when the enemy has been pushed past the neutral zone into receptive territory.</summary>
        public bool IsReceptive => _currentHostility < -_neutralZone;

        #endregion

        #region Constructors

        public BattleStats() { }

        /// <summary>Creates stats for a player combatant.</summary>
        public BattleStats(int maxActionPoints, bool isPlayer = true)
        {
            _maxActionPoints = maxActionPoints;
            _currentActionPoints = maxActionPoints;
            _currentHostility = 0;
            _actionPointsNextTurn = 0;
            _isPlayer = isPlayer;
        }

        #endregion

        #region Hardened / Fanatic

        /// <summary>Sets whether this combatant ignores hostility reductions (Hardened status).</summary>
        public void SetHardened(bool value) => IsHardened = value;

        /// <summary>Sets whether this combatant ignores hostility gains (Fanatic status).</summary>
        public void SetFanatic(bool value) => IsFanatic = value;

        /// <summary>Sets how much each hostility gain is reduced (Devotion status — steadfast loyalty).</summary>
        public void SetDevotionResist(int value) => _devotionResist = Mathf.Max(0, value);

        /// <summary>
        /// Registers the Warded consumer (StatusEffectManager). Invoked before a hostility
        /// change lands; returning true means a ward stack absorbed it.
        /// </summary>
        public void SetWardConsumer(Func<bool> tryConsumeWard) => _tryConsumeWard = tryConsumeWard;

        #endregion

        #region Hostility Management

        /// <summary>Registers this combatant's index into BattleManager.Enemies. Called once the enemy joins the roster.</summary>
        public void SetOwnerEnemyIndex(int index) => _ownerEnemyIndex = index;

        /// <summary>
        /// The battle's hostility rules, called with (this, old, new) after every change has been
        /// announced on the EventBus. BattleManager assigns it when the enemy joins the roster.
        /// </summary>
        public Action<BattleStats, int, int> HostilityRules { get; set; }

        /// <summary>A shift from below the neutral zone's top edge to above it.</summary>
        public bool BecameHostile(int oldValue, int newValue) =>
            oldValue <= _neutralZone && newValue > _neutralZone;

        /// <summary>A shift from above the neutral zone's bottom edge to below it.</summary>
        public bool BecameReceptive(int oldValue, int newValue) =>
            oldValue >= -_neutralZone && newValue < -_neutralZone;

        /// <summary>Receptive to hostile in one shift: a betrayal.</summary>
        public bool IsTurncoatShift(int oldValue, int newValue) =>
            oldValue < -_neutralZone && newValue > _neutralZone;

        /// <summary>Sets per-enemy hostility clamps. Called by EnemyController after construction.</summary>
        public void SetHostilityLimits(int min, int max)
        {
            _minHostility = min;
            _maxHostility = max;
        }

        /// <summary>Sets the per-enemy neutral zone. Called by EnemyController after construction.</summary>
        public void SetNeutralZone(int zone) => _neutralZone = Mathf.Max(0, zone);

        /// <summary>
        /// Shifts hostility upward (more hostile). No-op when Fanatic; reduced by Devotion resist.
        /// Returns the hostility actually applied (0 when blocked/clamped away).
        /// </summary>
        public int GainHostility(int amount)
        {
            if (IsFanatic)
                return 0;
            // Devotion (steadfast) softens incoming riling.
            amount = Mathf.Max(0, amount - _devotionResist);
            if (amount <= 0)
                return 0;
            // Warded absorbs the change that would otherwise land (checked after the free
            // no-op gates so flags don't waste a ward stack).
            if (_tryConsumeWard?.Invoke() == true)
                return 0;
            int old = _currentHostility;
            _currentHostility = Mathf.Min(_maxHostility, _currentHostility + amount);
            PublishHostilityEvents(old, _currentHostility);
            return _currentHostility - old;
        }

        /// <summary>Shifts hostility downward (more receptive). No-op when Hardened.</summary>
        public int ReduceHostility(int amount)
        {
            if (IsHardened)
                return 0;
            if (_tryConsumeWard?.Invoke() == true)
                return 0;
            int old = _currentHostility;
            _currentHostility = Mathf.Max(_minHostility, _currentHostility - amount);
            PublishHostilityEvents(old, _currentHostility);
            return old - _currentHostility;
        }

        /// <summary>Where <see cref="ReduceHostility"/> would leave hostility, Warded aside. Changes nothing.</summary>
        public int HostilityAfterReduce(int amount) =>
            IsHardened ? _currentHostility : Mathf.Max(_minHostility, _currentHostility - amount);

        /// <summary>Where <see cref="GainHostility"/> would leave hostility, Warded aside. Changes nothing.</summary>
        public int HostilityAfterGain(int amount) =>
            IsFanatic
                ? _currentHostility
                : Mathf.Min(_maxHostility, _currentHostility + Mathf.Max(0, amount - _devotionResist));

        /// <summary>
        /// Sets hostility to an exact value, bypassing Hardened/Fanatic/Warded.
        /// Used for initialisation and direct mood-setting effects.
        /// </summary>
        public void SetHostility(int value)
        {
            int old = _currentHostility;
            _currentHostility = Mathf.Clamp(value, _minHostility, _maxHostility);
            if (old != _currentHostility)
                PublishHostilityEvents(old, _currentHostility);
        }

        /// <summary>Announces the change and its threshold crossings, then runs the hostility rules.</summary>
        private void PublishHostilityEvents(int oldValue, int newValue)
        {
            EventBus.Publish(
                new HostilityChangedEvent
                {
                    OldValue = oldValue,
                    NewValue = newValue,
                    IsPlayer = _isPlayer,
                    EnemyIndex = _ownerEnemyIndex,
                }
            );

            if (oldValue < _maxHostility && newValue == _maxHostility)
                EventBus.Publish(new EnemyMaxedHostilityEvent { EnemyIndex = _ownerEnemyIndex });
            if (oldValue > _minHostility && newValue == _minHostility)
                EventBus.Publish(new EnemyMaxedReceptiveEvent { EnemyIndex = _ownerEnemyIndex });
            // "Became" thresholds respect the neutral zone — an enemy needs convincing past the
            // buffer, not just a single point, before it's genuinely Hostile/Receptive.
            if (BecameHostile(oldValue, newValue))
                EventBus.Publish(new EnemyBecameHostileEvent { EnemyIndex = _ownerEnemyIndex });
            // Turncoat: a receptive enemy (past the zone into <0) flipping all the way to hostile
            // (past the zone into >0) in one shift is a betrayal.
            if (IsTurncoatShift(oldValue, newValue))
                EventBus.Publish(new EnemyTurncoatEvent { EnemyIndex = _ownerEnemyIndex });
            if (BecameReceptive(oldValue, newValue))
                EventBus.Publish(new EnemyBecameReceptiveEvent { EnemyIndex = _ownerEnemyIndex });
            // Neutralized stays keyed to literal 0 — "returned to dead center" is still a distinct,
            // narrower signal from merely re-entering the (possibly wider) neutral zone.
            if (oldValue != 0 && newValue == 0)
                EventBus.Publish(new EnemyNeutralizedEvent { EnemyIndex = _ownerEnemyIndex });

            HostilityRules?.Invoke(this, oldValue, newValue);
        }

        #endregion

        #region Action Points Management

        /// <summary>Spends Action Points to play a card.</summary>
        public bool SpendActionPoints(int cost)
        {
            if (_currentActionPoints < cost)
                return false;
            int old = _currentActionPoints;
            _currentActionPoints -= cost;
            EventBus.Publish(
                new ActionPointsChangedEvent
                {
                    OldValue = old,
                    NewValue = _currentActionPoints,
                    IsPlayer = _isPlayer,
                }
            );
            return true;
        }

        /// <summary>Gains extra Action Points this turn.</summary>
        public void GainActionPoints(int amount)
        {
            int old = _currentActionPoints;
            _currentActionPoints = Mathf.Max(0, _currentActionPoints + amount);
            EventBus.Publish(
                new ActionPointsChangedEvent
                {
                    OldValue = old,
                    NewValue = _currentActionPoints,
                    IsPlayer = _isPlayer,
                }
            );
        }

        /// <summary>Banks Action Points to gain at the start of next turn.</summary>
        public void GainActionPointsNextTurn(int amount) => _actionPointsNextTurn += amount;

        /// <summary>Refreshes Action Points to max at the start of a new turn.</summary>
        public void RefreshActionPoints()
        {
            int old = _currentActionPoints;
            _currentActionPoints = Mathf.Max(0, _maxActionPoints + _actionPointsNextTurn);
            _actionPointsNextTurn = 0;
            EventBus.Publish(
                new ActionPointsChangedEvent
                {
                    OldValue = old,
                    NewValue = _currentActionPoints,
                    IsPlayer = _isPlayer,
                }
            );
        }

        #endregion

        #region Turn Management

        /// <summary>Called at the start of a turn to refresh resources.</summary>
        public void StartTurn()
        {
            if (_maxActionPoints > 0)
                RefreshActionPoints();
        }

        /// <summary>Called at the end of a turn.</summary>
        public void EndTurn() { }

        #endregion
    }
}
