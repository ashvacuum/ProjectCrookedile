using Crookedile.Core;
using Crookedile.Data.Hints;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>A hint trigger fires on its moment only, and stops once disarmed.</summary>
    public class HintTriggerTests
    {
        [Test]
        public void EnergySpentFiresOnTheLastPointOnlyUntilDisarmed()
        {
            var trigger = new EnergySpentTrigger();
            int fired = 0;
            trigger.Arm(() => fired++);
            try
            {
                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 3, NewValue = 2 });
                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = false, OldValue = 1, NewValue = 0 });
                Assert.AreEqual(0, fired, "spending some energy, or an enemy's, is not the moment");

                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 1, NewValue = 0 });
                Assert.AreEqual(1, fired);
            }
            finally
            {
                trigger.Disarm();
            }
            EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 1, NewValue = 0 });
            Assert.AreEqual(1, fired, "a disarmed trigger stays quiet");
        }
    }
}
