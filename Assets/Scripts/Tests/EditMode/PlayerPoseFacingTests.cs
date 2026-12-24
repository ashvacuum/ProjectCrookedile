using Crookedile.Data;
using NUnit.Framework;

namespace Crookedile.Tests
{
    public class PlayerPoseFacingTests
    {
        [TestCase(PlayerPose.Idle, true)]
        [TestCase(PlayerPose.Talk, true)]
        [TestCase(PlayerPose.Attack, true)]
        [TestCase(PlayerPose.Persuade, false)]
        [TestCase(PlayerPose.Smug, true)]
        [TestCase(PlayerPose.Hit, false)]
        [TestCase(PlayerPose.Worried, false)]
        [TestCase(PlayerPose.Win, true)]
        [TestCase(PlayerPose.Lose, false)]
        public void CelebrityPoseFacingMatchesSourceArt(PlayerPose pose, bool shouldMirror)
        {
            Assert.That(OriginDatabase.Shared, Is.Not.Null);
            Assert.That(OriginDatabase.Shared.TryGet(OriginType.Actor, out var celebrity), Is.True);
            Assert.That(celebrity.Poses.IsMirrored(pose), Is.EqualTo(shouldMirror));
        }

        [TestCase(PlayerPose.Idle, false)]
        [TestCase(PlayerPose.Talk, false)]
        [TestCase(PlayerPose.Attack, false)]
        [TestCase(PlayerPose.Persuade, true)]
        [TestCase(PlayerPose.Smug, false)]
        [TestCase(PlayerPose.Hit, true)]
        [TestCase(PlayerPose.Worried, true)]
        [TestCase(PlayerPose.Win, false)]
        [TestCase(PlayerPose.Lose, false)]
        public void NepoBabyPoseFacingMatchesSourceArt(PlayerPose pose, bool shouldMirror)
        {
            Assert.That(OriginDatabase.Shared, Is.Not.Null);
            Assert.That(OriginDatabase.Shared.TryGet(OriginType.NepoBaby, out var nepoBaby), Is.True);
            Assert.That(nepoBaby.Poses.IsMirrored(pose), Is.EqualTo(shouldMirror));
        }
    }
}
