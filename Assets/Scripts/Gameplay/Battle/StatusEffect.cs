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

        // How many of the stacks were given for this turn only, on a status that otherwise lasts longer.
        private int _thisTurnStacks;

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

        /// <summary>
        /// Adds stacks that keep their own lifetime when only one side is for this turn: the status takes the longer
        /// duration, and the this-turn stacks still go when the turn ends.
        /// </summary>
        public void AddStacks(int amount, StatusDurationType duration)
        {
            bool addedForThisTurn = duration == StatusDurationType.RemoveEndOfTurn;
            bool heldForThisTurn = _durationType == StatusDurationType.RemoveEndOfTurn;
            if (addedForThisTurn && !heldForThisTurn)
                _thisTurnStacks += amount;
            else if (!addedForThisTurn && heldForThisTurn)
            {
                _thisTurnStacks = _stacks;
                _durationType = duration;
            }
            _stacks += amount;
        }

        /// <summary>Takes the this-turn stacks off as the turn ends. True once none are left.</summary>
        public bool FadeThisTurnStacks()
        {
            if (_thisTurnStacks == 0)
                return false;
            _stacks -= _thisTurnStacks;
            _thisTurnStacks = 0;
            return _stacks == 0;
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
        /// Reduce stacks by specific amount, the this-turn ones first. Returns true if depleted.
        /// </summary>
        public bool ReduceStacks(int amount)
        {
            _stacks -= amount;
            _thisTurnStacks = Mathf.Max(0, _thisTurnStacks - amount);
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
