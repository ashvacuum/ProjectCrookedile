using System;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// A status effect (buff/debuff) applied to a combatant: a canonical <see cref="StatusBehavior"/>
    /// plus per-application stacks and duration. Stacks decrease by 1 each turn by default
    /// (Slay the Spire style). Can be marked as permanent (doesn't decrease) or removed at end of turn.
    /// </summary>
    [Serializable]
    public class StatusEffect
    {
        private readonly StatusBehavior _behavior;

        [SerializeField]
        private int _stacks;

        [SerializeField]
        private StatusDurationType _durationType;

        /// <summary>The canonical behavior defining this status's rules.</summary>
        public StatusBehavior Behavior => _behavior;

        /// <summary>Stable id of the underlying behavior (storage / visuals / events key).</summary>
        public string Id => _behavior.Id;

        public string DisplayName => _behavior.DisplayName;

        public int Stacks => _stacks;
        public StatusDurationType DurationType => _durationType;

        /// <summary>Human-readable description of this status at its current stack count.</summary>
        public string Description => _behavior.Describe(_stacks);

        public StatusEffect(
            StatusBehavior behavior,
            int stacks,
            StatusDurationType durationType = StatusDurationType.DecreasePerTurn
        )
        {
            _behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
            _stacks = stacks;
            _durationType = durationType;
        }

        public void AddStacks(int amount)
        {
            _stacks += amount;
        }

        /// <summary>When set, the next decay is skipped once (Penitence holds Guilt for a turn).</summary>
        public bool HoldNextDecay { get; set; }

        /// <summary>Moves the stacks one step toward 0, negative ones included. True once none are left.</summary>
        public bool DecrementStack()
        {
            if (HoldNextDecay)
            {
                HoldNextDecay = false;
                return false;
            }
            if (_durationType == StatusDurationType.Permanent)
                return false;
            if (_durationType == StatusDurationType.RemoveAtPlayerTurnStart)
                return false;

            if (_stacks > 0)
                _stacks--;
            else
                _stacks++;

            return _stacks == 0;
        }

        /// <summary>
        /// Reduce stacks by specific amount. Returns true if depleted.
        /// </summary>
        public bool ReduceStacks(int amount)
        {
            _stacks -= amount;
            return _stacks <= 0;
        }
    }

    /// <summary>
    /// How status effect stacks are managed over time.
    /// </summary>
    public enum StatusDurationType
    {
        DecreasePerTurn, // Default: Stacks reduce by 1 each turn (Slay the Spire)
        RemoveEndOfTurn, // Removed entirely at end of turn (like Focus, Intangible)
        Permanent, // Stacks never decrease (until manually removed)
        RemoveAtPlayerTurnStart, // Removed when the player's turn begins (e.g. Stunned)
    }

}
