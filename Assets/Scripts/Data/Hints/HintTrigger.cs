using System;
using Crookedile.Core;
using Crookedile.Gameplay.Battle;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Hints
{
    /// <summary>
    /// The moment a hint shows. <see cref="Arm"/> starts listening on the EventBus and calls back the first time
    /// the moment happens; <see cref="Disarm"/> stops. Showing a hint is UI, which is what the bus is for. One
    /// mechanic per subclass.
    /// </summary>
    [Serializable]
    public abstract class HintTrigger
    {
        private Action _fire;

        public void Arm(Action fire)
        {
            Disarm();
            _fire = fire;
            Subscribe();
        }

        public void Disarm()
        {
            if (_fire == null)
                return;
            Unsubscribe();
            _fire = null;
        }

        protected void Fire() => _fire?.Invoke();

        protected abstract void Subscribe();
        protected abstract void Unsubscribe();
    }

    /// <summary>The player's first turn of a battle starts.</summary>
    [Serializable]
    public class PlayerTurnStartsTrigger : HintTrigger
    {
        private void OnTurn(TurnStartedEvent e)
        {
            if (e.IsPlayerTurn)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<TurnStartedEvent>(OnTurn);
        protected override void Unsubscribe() => EventBus.Unsubscribe<TurnStartedEvent>(OnTurn);
    }

    /// <summary>The player spends their last energy.</summary>
    [Serializable]
    public class EnergySpentTrigger : HintTrigger
    {
        private void OnEnergy(ActionPointsChangedEvent e)
        {
            if (e.IsPlayer && e.OldValue > 0 && e.NewValue <= 0)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<ActionPointsChangedEvent>(OnEnergy);
        protected override void Unsubscribe() => EventBus.Unsubscribe<ActionPointsChangedEvent>(OnEnergy);
    }

    /// <summary>An enemy's push reaches the meter (its intent landed).</summary>
    [Serializable]
    public class EnemyPushLandsTrigger : HintTrigger
    {
        private void OnPush(DamageDealtEvent e)
        {
            if (e.IsToPlayer)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<DamageDealtEvent>(OnPush);
        protected override void Unsubscribe() => EventBus.Unsubscribe<DamageDealtEvent>(OnPush);
    }

    /// <summary>An enemy turns Receptive.</summary>
    [Serializable]
    public class EnemyTurnsReceptiveTrigger : HintTrigger
    {
        private void OnReceptive(EnemyBecameReceptiveEvent e) => Fire();

        protected override void Subscribe() => EventBus.Subscribe<EnemyBecameReceptiveEvent>(OnReceptive);
        protected override void Unsubscribe() => EventBus.Unsubscribe<EnemyBecameReceptiveEvent>(OnReceptive);
    }

    /// <summary>An enemy turns Hostile.</summary>
    [Serializable]
    public class EnemyTurnsHostileTrigger : HintTrigger
    {
        private void OnHostile(EnemyBecameHostileEvent e) => Fire();

        protected override void Subscribe() => EventBus.Subscribe<EnemyBecameHostileEvent>(OnHostile);
        protected override void Unsubscribe() => EventBus.Unsubscribe<EnemyBecameHostileEvent>(OnHostile);
    }

    /// <summary>The whole room turns Receptive and the Echo Chamber starts.</summary>
    [Serializable]
    public class EchoChamberStartsTrigger : HintTrigger
    {
        private void OnChamber(EchoChamberChangedEvent e)
        {
            if (e.Active)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<EchoChamberChangedEvent>(OnChamber);
        protected override void Unsubscribe() => EventBus.Unsubscribe<EchoChamberChangedEvent>(OnChamber);
    }

    /// <summary>An enemy hit knocks Glamour off the player (Celebrity).</summary>
    [Serializable]
    public class GlamourKnockedOffTrigger : HintTrigger
    {
        private void OnStripped(GlamourStrippedEvent e) => Fire();

        protected override void Subscribe() => EventBus.Subscribe<GlamourStrippedEvent>(OnStripped);
        protected override void Unsubscribe() => EventBus.Unsubscribe<GlamourStrippedEvent>(OnStripped);
    }

    /// <summary>The player borrows Glamour and owes it back (Celebrity's Overpromise).</summary>
    [Serializable]
    public class GlamourBorrowedTrigger : HintTrigger
    {
        private void OnOwed(OwedGlamourChangedEvent e)
        {
            if (e.Owed + e.OwedLater > 0)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<OwedGlamourChangedEvent>(OnOwed);
        protected override void Unsubscribe() => EventBus.Unsubscribe<OwedGlamourChangedEvent>(OnOwed);
    }

    /// <summary>A discarded Owed card plays itself (Nepo Baby).</summary>
    [Serializable]
    public class OwedCardPlaysItselfTrigger : HintTrigger
    {
        private void OnOwed(OwedCardPlayedEvent e) => Fire();

        protected override void Subscribe() => EventBus.Subscribe<OwedCardPlayedEvent>(OnOwed);
        protected override void Unsubscribe() => EventBus.Unsubscribe<OwedCardPlayedEvent>(OnOwed);
    }

    /// <summary>A card's Allowance goes up or down in play (Nepo Baby).</summary>
    [Serializable]
    public class AllowanceChangesTrigger : HintTrigger
    {
        private void OnAllowance(AllowanceChangedEvent e) => Fire();

        protected override void Subscribe() => EventBus.Subscribe<AllowanceChangedEvent>(OnAllowance);
        protected override void Unsubscribe() => EventBus.Unsubscribe<AllowanceChangedEvent>(OnAllowance);
    }

    /// <summary>A passive of one ally fires, e.g. a class's starting relic.</summary>
    [Serializable]
    public class AllyPassiveFiresTrigger : HintTrigger
    {
        [Tooltip("The ally whose passive must fire.")]
        [Required]
        [SerializeField]
        private AllyData _ally;

        public AllyData Ally => _ally;

        private void OnFired(AllyPassiveFiredEvent e)
        {
            if (_ally != null && e.Ally == _ally)
                Fire();
        }

        protected override void Subscribe() => EventBus.Subscribe<AllyPassiveFiredEvent>(OnFired);
        protected override void Unsubscribe() => EventBus.Unsubscribe<AllyPassiveFiredEvent>(OnFired);
    }
}
