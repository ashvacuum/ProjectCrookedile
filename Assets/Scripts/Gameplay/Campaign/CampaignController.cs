using System;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.Utilities;

namespace Crookedile.Gameplay.Campaign
{
    /// <summary>
    /// The campaign map's rules with no UI: drawing the day, entering encounters, event choices,
    /// chains, ending the day, the save checkpoint and the end of the run. A view reads
    /// <see cref="RunState.Current"/> and this, and forwards clicks; it never changes the run itself.
    /// The playtest harness drives the same calls with <c>saves</c> off, so a bot never writes the
    /// player's save.
    /// </summary>
    [Debuggable("Campaign", LogLevel.Info)]
    public sealed class CampaignController
    {
        private readonly EncounterPoolData _pool;
        private readonly int _locationsPerDay;
        private readonly bool _saves;
        private readonly Action<BattleEncounterData> _startBattle;

        /// <param name="startBattle">Leaves for the battle once it's set up and saved (a scene load in play).</param>
        /// <param name="saves">Checkpoint and end runs through <see cref="SaveSystem"/>. Off for the bot harness.</param>
        public CampaignController(
            EncounterPoolData pool,
            int locationsPerDay,
            Action<BattleEncounterData> startBattle,
            bool saves = true
        )
        {
            _pool = pool;
            _locationsPerDay = locationsPerDay;
            _startBattle = startBattle;
            _saves = saves;
        }

        public EncounterPoolData Pool => _pool;

        /// <summary>Non-null while an event is open. The map stays visible behind it.</summary>
        public EventEncounterData OpenEvent { get; private set; }

        /// <summary>The chosen option's result text, held until the event closes; null until a choice.</summary>
        public string ResultText { get; private set; }

        /// <summary>True once the run has outlived the pool's last day: surviving every day wins.</summary>
        public bool IsComplete => _pool != null && RunState.Current is { } run && run.Day > _pool.Days;

        /// <summary>
        /// Makes sure there is a run: the one in memory (back from a battle), else the active
        /// profile's saved run (reopening its open event), else a new one.
        /// </summary>
        public void EnsureRun(OriginType origin, int seed, int maxHours)
        {
            if (RunState.Current == null)
            {
                if (SaveSystem.HasRunInProgress && SaveSystem.ContinueRun(_pool, out var openEvent) != null)
                    Open(openEvent);
                else
                    SaveSystem.StartNewRun(origin, seed, maxHours);
            }
            RunState.Current.ConfigureTravel(_pool != null ? _pool.Travel : null);
        }

        /// <summary>
        /// Entering the map: a run saved on the way into a battle restarts that round (keeping the
        /// rounds already won); otherwise a chain from the last encounter resolves, or the day draws.
        /// </summary>
        public void Arrive()
        {
            var battle = RunState.Current?.PendingBattle;
            if (battle != null)
                StartBattle(battle, resume: true);
            else
                Advance();
        }

        /// <summary>
        /// After anything resolves: a chained encounter is entered for free (a consequence, not a
        /// choice); otherwise today's locations are drawn if they haven't been.
        /// </summary>
        public void Advance()
        {
            var state = RunState.Current;
            if (state?.NextEncounter != null)
            {
                var chained = state.NextEncounter;
                state.ClearNextEncounter();
                GameLogger.LogInfo<CampaignController>($"Chaining into '{chained.name}'.");
                Enter(chained, chargeHours: false);
                return;
            }
            DrawToday();
        }

        /// <summary>Draws today's locations once per day and keeps them on the run, so a return from battle restores them.</summary>
        public void DrawToday()
        {
            var state = RunState.Current;
            if (state == null || _pool == null || state.TodaysLocationsDay == state.Day)
                return;
            state.SetTodaysLocations(
                state.Day,
                _pool.DrawForDay(state.Day, _locationsPerDay, state.Seed, state.VisitedLocationIds, state)
            );
            GameLogger.LogInfo<CampaignController>(
                $"Day {state.Day}: drew {state.TodaysLocations.Count} location(s) from '{_pool.name}'."
            );
        }

        /// <summary>
        /// Commits to an encounter: marks it visited, spends its time unless
        /// <paramref name="chargeHours"/> is false (a chain, HQ, the boss), then starts the battle or
        /// opens the event. A free encounter still counts as visited, or once-per-run entries reached
        /// by a chain would be redrawn. False when it can't be entered.
        /// </summary>
        public bool Enter(EncounterData encounter, bool chargeHours = true)
        {
            var state = RunState.Current;
            if (state == null || encounter == null)
                return false;
            if (encounter is not EventEncounterData && encounter is not BattleEncounterData)
            {
                GameLogger.LogWarning<CampaignController>($"Unsupported encounter '{encounter.name}'.");
                return false;
            }
            if (encounter is BattleEncounterData { Session: null })
            {
                GameLogger.LogWarning<CampaignController>($"'{encounter.name}' has no battle session.");
                return false;
            }

            if (chargeHours)
            {
                if (!state.TryVisit(encounter))
                {
                    GameLogger.LogWarning<CampaignController>(
                        $"Cannot enter '{encounter.name}': {state.PlanVisit(encounter).BlockedReason}"
                    );
                    return false;
                }
            }
            else
            {
                state.MarkVisited(encounter.ID);
                state.RemoveTodaysLocation(encounter);
            }

            if (encounter is BattleEncounterData battle)
                StartBattle(battle);
            else
                Open((EventEncounterData)encounter);
            return true;
        }

        /// <summary>
        /// Sets up the battle's rounds (keeping the rounds already won on a resume), saves on the way
        /// in so quitting mid-battle restarts it, then leaves for it.
        /// </summary>
        public void StartBattle(BattleEncounterData battle, bool resume = false)
        {
            var state = RunState.Current;
            if (!resume || state.BattleQueue == null)
            {
                state.StartEncounter(battle.Session.BuildBattleQueue());
                if (_saves)
                    SaveSystem.ClearBattleLog(); // a fresh battle has no decisions to replay
            }
            state.SetPendingBattle(battle);
            Checkpoint();
            GameLogger.LogInfo<CampaignController>($"Entering battle '{battle.name}'.");
            _startBattle?.Invoke(battle);
        }

        /// <summary>
        /// Applies an option of the open event and holds its result text. Refuses a locked option:
        /// its outcomes would apply silently and can't be undone. False when refused.
        /// </summary>
        public bool ChooseOption(EventOption option)
        {
            var state = RunState.Current;
            if (OpenEvent == null || ResultText != null || option == null || !option.IsAvailable(state))
            {
                GameLogger.LogWarning<CampaignController>(
                    $"Blocked option '{option?.Label}' — needs {option?.DescribeRequirements()}."
                );
                return false;
            }
            option.Apply(state);
            ResultText = string.IsNullOrEmpty(option.ResultText) ? "(no result text authored)" : option.ResultText;
            GameLogger.LogInfo<CampaignController>($"Chose '{option.Label}' — {option.DescribeOutcomes()}");
            return true;
        }

        /// <summary>
        /// Closes the open event. A choice that left Credibility at 0 ends the run, the same as a
        /// lost battle. Call <see cref="Advance"/> after, to follow a chain the choice set up.
        /// </summary>
        public void CloseEvent()
        {
            OpenEvent = null;
            ResultText = null;
            if (_saves && RunState.Current is { Credibility: <= 0 })
                SaveSystem.EndRun(victory: false);
        }

        /// <summary>Ends the day. On a boss day that is facing the boss instead, which <see cref="Advance"/> enters.</summary>
        public void EndDay()
        {
            RunState.Current?.AdvanceDay();
            GameLogger.LogInfo<CampaignController>($"Day advanced to {RunState.Current?.Day}.");
            Advance();
        }

        /// <summary>Burns clock time on the map.</summary>
        public void Wait(int minutes) => RunState.Current?.TrySpendMinutes(minutes);

        /// <summary>
        /// Ends the run as a win once every day is survived. Returns true when it did; the run
        /// is gone afterwards.
        /// </summary>
        public bool FinishIfComplete()
        {
            if (!IsComplete)
                return false;
            if (_saves)
                SaveSystem.EndRun(victory: true);
            return true;
        }

        /// <summary>
        /// Saves the run. An event that is open but unanswered is saved to reopen; once answered it
        /// isn't, or a resume could choose again.
        /// </summary>
        public void Checkpoint()
        {
            if (_saves)
                SaveSystem.Checkpoint(OpenEvent != null && ResultText == null ? OpenEvent.ID : null);
        }

        private void Open(EventEncounterData evt)
        {
            OpenEvent = evt;
            ResultText = null;
        }
    }
}
