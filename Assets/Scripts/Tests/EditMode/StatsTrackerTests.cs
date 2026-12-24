using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;
using Crookedile.Managers;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>StatsTracker counts battle events into the run's counters.</summary>
    public class StatsTrackerTests
    {
        private RunState _run;

        [SetUp]
        public void SetUp()
        {
            _run = RunState.Create(OriginType.FaithLeader, null);
            StatsTracker.Start();
        }

        [TearDown]
        public void TearDown()
        {
            StatsTracker.Stop();
            RunState.Clear();
        }

        private int Count(string key) => _run.RunCounters.TryGetValue(key, out int n) ? n : 0;

        [Test]
        public void CountsPlayerCardsConversionsAndDisillusions()
        {
            EventBus.Publish(new CardPlayedEvent { IsPlayer = true });
            EventBus.Publish(new CardPlayedEvent { IsPlayer = false });
            EventBus.Publish(new EnemyConvertedEvent { WasSilenced = false });
            EventBus.Publish(new EnemyConvertedEvent { WasSilenced = true });
            EventBus.Publish(new FanaticDisillusionedEvent());

            Assert.AreEqual(1, Count(ProfileCounters.CardsPlayed), "enemy plays don't count");
            Assert.AreEqual(1, Count(ProfileCounters.EnemiesConverted), "a silenced Hardened enemy isn't a conversion");
            Assert.AreEqual(1, Count(ProfileCounters.FanaticsDisillusioned));
        }

        [Test]
        public void ABattlesEndCountsLandslidesWholeRoomsAndTheFastestWin()
        {
            End(new BattleResult { isVictory = true, finalOpinion = 120, maxOpinion = 120, playerTurns = 5, wholeRoomConverted = true });
            End(new BattleResult { isVictory = true, finalOpinion = 90, maxOpinion = 120, playerTurns = 3 });
            End(new BattleResult { isVictory = false, finalOpinion = 0, maxOpinion = 120, playerTurns = 1 });

            Assert.AreEqual(1, Count(ProfileCounters.Landslides), "only a full meter is a landslide");
            Assert.AreEqual(1, Count(ProfileCounters.WholeRoomConversions));
            Assert.AreEqual(3, Count(ProfileCounters.FastestWinTurns), "the quickest win, and a loss is no win");
        }

        [Test]
        public void OnlyABrokenEchoChamberCounts()
        {
            EventBus.Publish(new EchoChamberChangedEvent { Active = true });
            Assert.AreEqual(0, Count(ProfileCounters.EchoBreaks));

            EventBus.Publish(new EchoChamberChangedEvent { Active = false });
            Assert.AreEqual(1, Count(ProfileCounters.EchoBreaks));
        }

        private static void End(BattleResult result) => EventBus.Publish(new BattleEndedEvent { Result = result });

        [Test]
        public void StartingTwiceCountsOnce()
        {
            StatsTracker.Start();
            EventBus.Publish(new CardPlayedEvent { IsPlayer = true });

            Assert.AreEqual(1, Count(ProfileCounters.CardsPlayed));
        }
    }
}
