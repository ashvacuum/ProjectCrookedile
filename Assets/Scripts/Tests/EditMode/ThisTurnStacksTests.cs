using Crookedile.Gameplay.Battle;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>Stacks given for this turn go when it ends, whatever else the status holds.</summary>
    public class ThisTurnStacksTests
    {
        private readonly StatusEffectManager _statuses = new("Player");

        [SetUp]
        public void SetUp() => _statuses.ClearAll();

        [Test]
        public void TheyFadeOffAStatusThatLasts()
        {
            Give(1, StatusDurationType.Permanent);
            Give(2, StatusDurationType.RemoveEndOfTurn);
            Assert.AreEqual(3, Conviction);
            EndTurn();
            Assert.AreEqual(1, Conviction);
            EndTurn();
            Assert.AreEqual(1, Conviction, "only once");
        }

        [Test]
        public void LastingStacksGivenAfterThemStay()
        {
            Give(2, StatusDurationType.RemoveEndOfTurn);
            Give(1, StatusDurationType.Permanent);
            Assert.AreEqual(3, Conviction);
            EndTurn();
            Assert.AreEqual(1, Conviction);
        }

        [Test]
        public void SpendingTakesThemFirst()
        {
            Give(1, StatusDurationType.Permanent);
            Give(2, StatusDurationType.RemoveEndOfTurn);
            _statuses.RemoveStacks<StrengthStatus>(2);
            EndTurn();
            Assert.AreEqual(1, Conviction);
        }

        [Test]
        public void AloneTheyLeaveNothing()
        {
            Give(2, StatusDurationType.RemoveEndOfTurn);
            Give(2, StatusDurationType.RemoveEndOfTurn);
            EndTurn();
            Assert.IsFalse(_statuses.HasStatus<StrengthStatus>());
        }

        private int Conviction => _statuses.GetStacks<StrengthStatus>();

        private void Give(int stacks, StatusDurationType duration) =>
            _statuses.ApplyStatus(new StrengthStatus(), stacks, duration);

        private void EndTurn() => _statuses.OnTurnEnd(null);
    }
}
