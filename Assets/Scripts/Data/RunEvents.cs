using Crookedile.Core;

// Run-state notifications for the campaign UI, published by RunState's mutators. Notification-only:
// nothing that changes game rules subscribes. Loading a save (RunState.Restore, AddAlly) publishes none.

namespace Crookedile.Data
{
    /// <summary>Credibility or its cap changed.</summary>
    public struct RunCredibilityChangedEvent : IGameEvent
    {
        public int Previous;
        public int Current;

        /// <summary>The cap after the change; 0 = no cap.</summary>
        public int Max;
    }

    /// <summary>Funds changed (an event choice, a battle effect such as Tithe Collector).</summary>
    public struct RunFundsChangedEvent : IGameEvent
    {
        public int Previous;
        public int Current;
    }

    /// <summary>Today's remaining time changed: spent on travel, waiting or an encounter, or refilled at day start.</summary>
    public struct RunHoursChangedEvent : IGameEvent
    {
        public int MinutesRemaining;
    }

    /// <summary>A card joined or left the run's deck.</summary>
    public struct RunDeckChangedEvent : IGameEvent
    {
        public int Count;
    }

    /// <summary>A new campaign day began.</summary>
    public struct DayStartedEvent : IGameEvent
    {
        public int Day;
    }

    /// <summary>A stop drawn for later today is now on the map (<c>EncounterPoolEntry.Late</c>).</summary>
    public struct LateStopAppearedEvent : IGameEvent
    {
        public Campaign.EncounterData Encounter;
    }

    /// <summary>An ally joined the run as a reward (not on load).</summary>
    public struct AllyRecruitedEvent : IGameEvent
    {
        public AllyData Ally;
    }

    /// <summary>
    /// A campaign run ended, published by <c>SaveSystem.EndRun</c> after the profile is saved
    /// (a cheated run where cheats are enforced saves nothing, but still publishes).
    /// </summary>
    public struct RunEndedEvent : IGameEvent
    {
        public bool Victory;
        public OriginType Origin;

        /// <summary>Cards this run unlocked for the profile; empty for a cheated run.</summary>
        public System.Collections.Generic.List<Cards.CardData> UnlockedCards;
        public bool Cheated;
    }

    /// <summary>An ally left the run.</summary>
    public struct AllyLostEvent : IGameEvent
    {
        public AllyData Ally;
    }
}
