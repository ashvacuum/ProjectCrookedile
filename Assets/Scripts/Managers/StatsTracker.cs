using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;

namespace Crookedile.Managers
{
    /// <summary>
    /// Counts lifetime stats off battle events into the current run's counters, which
    /// <see cref="SaveSystem.EndRun"/> folds into the profile (and skips for a cheated run where
    /// cheats are enforced). Started once by Bootstrap. Bookkeeping only: it never changes a
    /// battle, so it may listen on the bus.
    /// ponytail: static, because it holds no state. Make it a component if it ever needs some
    /// (a Steam stat mirror).
    /// </summary>
    public static class StatsTracker
    {
        private static bool _running;

        public static void Start()
        {
            if (_running)
                return;
            _running = true;
            EventBus.Subscribe<CardPlayedEvent>(OnCardPlayed);
            EventBus.Subscribe<EnemyConvertedEvent>(OnEnemyConverted);
            EventBus.Subscribe<FanaticDisillusionedEvent>(OnFanaticDisillusioned);
        }

        public static void Stop()
        {
            _running = false;
            EventBus.Unsubscribe<CardPlayedEvent>(OnCardPlayed);
            EventBus.Unsubscribe<EnemyConvertedEvent>(OnEnemyConverted);
            EventBus.Unsubscribe<FanaticDisillusionedEvent>(OnFanaticDisillusioned);
        }

        private static void OnCardPlayed(CardPlayedEvent e)
        {
            if (e.IsPlayer)
                RunState.Current?.AddToRunCounter(ProfileCounters.CardsPlayed);
        }

        private static void OnEnemyConverted(EnemyConvertedEvent e)
        {
            if (!e.WasSilenced)
                RunState.Current?.AddToRunCounter(ProfileCounters.EnemiesConverted);
        }

        private static void OnFanaticDisillusioned(FanaticDisillusionedEvent e) =>
            RunState.Current?.AddToRunCounter(ProfileCounters.FanaticsDisillusioned);
    }
}
