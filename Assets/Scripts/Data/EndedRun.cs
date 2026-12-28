using System.Collections.Generic;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;

namespace Crookedile.Data
{
    /// <summary>What ended a campaign run.</summary>
    public enum RunEnding
    {
        /// <summary>Every day was survived.</summary>
        Won,

        /// <summary>A lost battle: the boss debate, or the one that took the last Credibility.</summary>
        LostBattle,

        /// <summary>An event took the last Credibility.</summary>
        LostCredibility,

        /// <summary>The player called it off. Counts as a loss.</summary>
        Abandoned,
    }

    /// <summary>A campaign run that is over, for its summary. The run itself no longer changes.</summary>
    public sealed class EndedRun
    {
        public readonly RunState Run;
        public readonly RunEnding Ending;

        /// <summary>The battle or event it ended at; null when it was won or abandoned.</summary>
        public readonly EncounterData At;

        /// <summary>Cards this run unlocked for the profile.</summary>
        public readonly IReadOnlyList<CardData> UnlockedCards;

        public EndedRun(RunState run, RunEnding ending, EncounterData at, IReadOnlyList<CardData> unlockedCards)
        {
            Run = run;
            Ending = ending;
            At = at;
            UnlockedCards = unlockedCards;
        }

        public bool Won => Ending == RunEnding.Won;

        /// <summary>One of the run's counters (<see cref="Save.ProfileCounters"/>), 0 when it never moved.</summary>
        public int Count(string counter) => Run.RunCounters.TryGetValue(counter, out int value) ? value : 0;
    }
}
