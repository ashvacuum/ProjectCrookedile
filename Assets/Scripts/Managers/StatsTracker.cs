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
            EventBus.Subscribe<EchoChamberChangedEvent>(OnEchoChamberChanged);
            EventBus.Subscribe<BattleEndedEvent>(OnBattleEnded);
        }

        public static void Stop()
        {
            _running = false;
            EventBus.Unsubscribe<CardPlayedEvent>(OnCardPlayed);
            EventBus.Unsubscribe<EnemyConvertedEvent>(OnEnemyConverted);
            EventBus.Unsubscribe<FanaticDisillusionedEvent>(OnFanaticDisillusioned);
            EventBus.Unsubscribe<EchoChamberChangedEvent>(OnEchoChamberChanged);
            EventBus.Unsubscribe<BattleEndedEvent>(OnBattleEnded);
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

        // Only a chamber broken on the player's own turn is their doing; an enemy can stir the room up too.
        private static void OnEchoChamberChanged(EchoChamberChangedEvent e)
        {
            if (!e.Active && BattleManager.Current is not { IsPlayerTurn: false })
                RunState.Current?.AddToRunCounter(ProfileCounters.EchoBreaks);
        }

        private static void OnBattleEnded(BattleEndedEvent e)
        {
            var run = RunState.Current;
            if (run == null || e.Result == null)
                return;
            if (e.Result.wholeRoomConverted)
                run.AddToRunCounter(ProfileCounters.WholeRoomConversions);
            if (!e.Result.isVictory)
                return;
            if (e.Result.finalOpinion >= e.Result.maxOpinion)
                run.AddToRunCounter(ProfileCounters.Landslides);
            run.LowerRunCounterTo(ProfileCounters.FastestWinTurns, e.Result.playerTurns);
        }
    }
}
