using Crookedile.Gameplay.Battle;
using NUnit.Framework;

namespace Crookedile.Tests
{
    public class StatusTextTests
    {
        [Test]
        public void EveryStatusHasTooltipText()
        {
            // A status chip's tooltip is exactly these two, so a missing one shows an id or an empty box.
            foreach (StatusBehavior status in StatusRegistry.All)
            {
                string text = status.Describe(2);
                Assert.AreNotEqual(status.Id, status.DisplayName, $"{status.Id} has no display name");
                Assert.IsFalse(string.IsNullOrWhiteSpace(text) || text == status.DisplayName, $"{status.Id} has no text");
            }
        }
    }
}
