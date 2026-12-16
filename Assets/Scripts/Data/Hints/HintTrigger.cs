using System;
using Crookedile.Core;
using Crookedile.Gameplay.Battle;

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

        public abstract string Describe();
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
        public override string Describe() => "Your turn starts";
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
        public override string Describe() => "You run out of energy";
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
        public override string Describe() => "An enemy's push lands";
    }
}
