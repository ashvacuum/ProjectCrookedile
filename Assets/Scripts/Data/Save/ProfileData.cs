using System;
using System.Collections.Generic;
using System.IO;

namespace Crookedile.Data.Save
{
    /// <summary>
    /// Everything a player profile keeps across runs: lifetime counters, explicitly granted
    /// unlocks, the unlocks already revealed, and the dev unlock-all override. Plain data with
    /// its own binary format; <see cref="SaveSystem"/> owns where it lives.
    /// </summary>
    public class ProfileData
    {
        /// <summary>Schema version written with every profile. Bump it and add a migration on change.</summary>
        public const ushort SchemaVersion = 3; // v2: SeenHints, v3: Funds in pesos

        public string Id;
        public string DisplayName;
        public long CreatedUtcTicks;
        public long LastPlayedUtcTicks;

        /// <summary>Lifetime counters ("runs_won", "runs_won_nepobaby", …). Keys are <see cref="ProfileCounters"/> constants.</summary>
        public Dictionary<string, int> Counters = new Dictionary<string, int>();

        /// <summary>Content unlocked by an explicit grant (a campaign event), by content ID.</summary>
        public HashSet<string> GrantedUnlocks = new HashSet<string>();

        /// <summary>Unlocked content the player has already been shown, so a reveal happens once.</summary>
        public HashSet<string> SeenUnlocks = new HashSet<string>();

        /// <summary>First-time hints already shown, by <c>HintData</c> id, so each shows once (docs/ftue.md §5).</summary>
        public HashSet<string> SeenHints = new HashSet<string>();

        /// <summary>Dev override: everything counts as unlocked.</summary>
        public bool UnlockAll;

        public int GetCounter(string key) =>
            key != null && Counters.TryGetValue(key, out int value) ? value : 0;

        public void AddToCounter(string key, int amount)
        {
            if (string.IsNullOrEmpty(key) || amount == 0)
                return;
            Counters[key] = GetCounter(key) + amount;
        }

        /// <summary>Raises a best-ever counter to <paramref name="value"/> if it's higher.</summary>
        public void RaiseCounterTo(string key, int value)
        {
            if (!string.IsNullOrEmpty(key) && value > GetCounter(key))
                Counters[key] = value;
        }

        /// <summary>Lowers a best-ever counter where less is better to <paramref name="value"/>; unset (0) takes any value.</summary>
        public void LowerCounterTo(string key, int value)
        {
            if (string.IsNullOrEmpty(key) || value <= 0)
                return;
            int best = GetCounter(key);
            if (best == 0 || value < best)
                Counters[key] = value;
        }

        public byte[] ToBytes() =>
            SaveEnvelope.Wrap(SaveKind.Profile, SchemaVersion, SaveBinary.ToBytes(Write));

        public static ProfileData FromBytes(byte[] file)
        {
            byte[] payload = SaveEnvelope.Unwrap(file, SaveKind.Profile, out ushort version);
            if (version > SchemaVersion)
                throw new SaveCorruptException($"Profile written by a newer game (v{version}).");
            return SaveBinary.FromBytes(payload, r => Read(r, version));
        }

        private void Write(BinaryWriter w)
        {
            w.WriteNullableString(Id);
            w.WriteNullableString(DisplayName);
            w.Write(CreatedUtcTicks);
            w.Write(LastPlayedUtcTicks);
            w.WriteCounters(Counters);
            w.WriteStrings(GrantedUnlocks);
            w.WriteStrings(SeenUnlocks);
            w.Write(UnlockAll);
            w.WriteStrings(SeenHints);
        }

        private static ProfileData Read(BinaryReader r, ushort version)
        {
            var profile = new ProfileData
            {
                Id = r.ReadNullableString(),
                DisplayName = r.ReadNullableString(),
                CreatedUtcTicks = r.ReadInt64(),
                LastPlayedUtcTicks = r.ReadInt64(),
                Counters = r.ReadCounters(),
                GrantedUnlocks = r.ReadStringSet(),
                SeenUnlocks = r.ReadStringSet(),
                UnlockAll = r.ReadBoolean(),
            };
            // v2 appended the shown hints; a v1 profile has seen none.
            if (version >= 2)
                profile.SeenHints = r.ReadStringSet();
            if (version < 3)
                ProfileCounters.FundsToPesos(profile.Counters);
            return profile;
        }
    }

    /// <summary>The list of profiles on this machine and which one was used last.</summary>
    public class ProfileIndex
    {
        public const ushort SchemaVersion = 1;

        public struct Entry
        {
            public string Id;
            public string DisplayName;
        }

        public List<Entry> Profiles = new List<Entry>();
        public string ActiveProfileId;

        public byte[] ToBytes() =>
            SaveEnvelope.Wrap(
                SaveKind.ProfileIndex,
                SchemaVersion,
                SaveBinary.ToBytes(w =>
                {
                    w.Write(Profiles.Count);
                    foreach (var p in Profiles)
                    {
                        w.WriteNullableString(p.Id);
                        w.WriteNullableString(p.DisplayName);
                    }
                    w.WriteNullableString(ActiveProfileId);
                })
            );

        public static ProfileIndex FromBytes(byte[] file)
        {
            byte[] payload = SaveEnvelope.Unwrap(file, SaveKind.ProfileIndex, out ushort version);
            if (version > SchemaVersion)
                throw new SaveCorruptException($"Profile index written by a newer game (v{version}).");
            return SaveBinary.FromBytes(
                payload,
                r =>
                {
                    var index = new ProfileIndex();
                    int count = r.ReadCount();
                    for (int i = 0; i < count; i++)
                        index.Profiles.Add(
                            new Entry
                            {
                                Id = r.ReadNullableString(),
                                DisplayName = r.ReadNullableString(),
                            }
                        );
                    index.ActiveProfileId = r.ReadNullableString();
                    return index;
                }
            );
        }
    }

    /// <summary>Profile counter keys. Code increments them; unlock conditions read them.</summary>
    public static class ProfileCounters
    {
        public const string RunsStarted = "runs_started";
        public const string RunsWon = "runs_won";
        public const string RunsLost = "runs_lost";
        public const string BattlesFought = "battles_fought";
        public const string BattlesWon = "battles_won";
        public const string HighestDay = "highest_day";
        public const string CardsPlayed = "cards_played";
        public const string EnemiesConverted = "enemies_converted";
        public const string FanaticsDisillusioned = "fanatics_disillusioned";
        public const string ElitesBeaten = "elites_beaten";
        public const string BossesBeaten = "bosses_beaten";
        public const string Landslides = "landslides";
        public const string WholeRoomConversions = "whole_room_conversions";
        public const string EchoBreaks = "echo_breaks";
        public const string AlliesRecruited = "allies_recruited";
        public const string FundsSpent = "funds_spent";

        /// <summary>Every Fund that came in after the start: wins, events, kickbacks.</summary>
        public const string FundsEarned = "funds_earned";

        /// <summary>Every Fund that went out: what <see cref="FundsSpent"/> counts, plus event costs and daily upkeep.</summary>
        public const string FundsPaidOut = "funds_paid_out";
        public const string CommunityWork = "community_work";
        public const string DirtyMoves = "dirty_moves";

        /// <summary>An amount of Funds from a save older than pesos, when 1 stood for a thousand of them.</summary>
        public static int ToPesos(int oldFunds) => (int)Math.Min(int.MaxValue, oldFunds * 1000L);

        /// <summary>Converts the Funds counters of such a save.</summary>
        public static void FundsToPesos(IDictionary<string, int> counters)
        {
            if (counters.TryGetValue(FundsSpent, out int spent))
                counters[FundsSpent] = ToPesos(spent);
        }

        /// <summary>Best ever, lowest: fewest of the player's own turns in a won battle. Folded with <see cref="ProfileData.LowerCounterTo"/>.</summary>
        public const string FastestWinTurns = "fastest_win_turns";

        /// <summary>Best ever: the most runs won in a row.</summary>
        public const string RunWinStreak = "run_win_streak";

        /// <summary>Runs won in a row right now; a lost run clears it. Not offered to conditions.</summary>
        public const string CurrentRunWinStreak = "run_win_streak_now";

        /// <summary>Runs won as a specific origin, e.g. "runs_won_nepobaby".</summary>
        public static string RunsWonAs(OriginType origin) => ForClass(RunsWon, origin);

        /// <summary>Runs started as a specific origin, e.g. "runs_started_nepobaby".</summary>
        public static string RunsStartedAs(OriginType origin) => ForClass(RunsStarted, origin);

        /// <summary>The furthest day a run as a specific origin has reached, e.g. "highest_day_nepobaby". Best ever.</summary>
        public static string HighestDayAs(OriginType origin) => ForClass(HighestDay, origin);

        /// <summary>Boss debates won as a specific origin, e.g. "bosses_beaten_nepobaby".</summary>
        public static string BossesBeatenAs(OriginType origin) => ForClass(BossesBeaten, origin);

        /// <summary>The per-class key of a counter that is also counted per class.</summary>
        public static string ForClass(string key, OriginType origin) => key + "_" + origin.ToString().ToLowerInvariant();

        /// <summary>
        /// Every key a condition can pick, for inspector dropdowns. Lists only keys code bumps: the
        /// Unlocks audit treats any other key as never reached.
        /// </summary>
        public static IEnumerable<string> All()
        {
            yield return RunsStarted;
            yield return RunsWon;
            yield return RunsLost;
            yield return BattlesFought;
            yield return BattlesWon;
            yield return HighestDay;
            yield return CardsPlayed;
            yield return EnemiesConverted;
            yield return FanaticsDisillusioned;
            yield return ElitesBeaten;
            yield return BossesBeaten;
            yield return Landslides;
            yield return WholeRoomConversions;
            yield return EchoBreaks;
            yield return AlliesRecruited;
            yield return FundsSpent;
            yield return FundsEarned;
            yield return FundsPaidOut;
            yield return CommunityWork;
            yield return DirtyMoves;
            yield return FastestWinTurns;
            yield return RunWinStreak;
            foreach (OriginType origin in Enum.GetValues(typeof(OriginType)))
            {
                yield return RunsWonAs(origin);
                yield return RunsStartedAs(origin);
                yield return BossesBeatenAs(origin);
                yield return HighestDayAs(origin);
            }
        }
    }
}
