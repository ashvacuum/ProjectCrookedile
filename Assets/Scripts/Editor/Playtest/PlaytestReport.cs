using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Crookedile.Data.Campaign;
using Crookedile.Data.Enemy;
using Crookedile.Utilities;
using UnityEditor;

namespace Crookedile.EditorTools.Playtest
{
    /// <summary>
    /// Turns bot runs into battles.csv, campaigns.csv and report.md. The report ranks what is
    /// most likely broken; every threshold here is a tripwire for a human to look at, not a verdict.
    /// </summary>
    public static class PlaytestReport
    {
        public static string Write(
            string folder,
            List<BattleRecord> battles,
            List<CampaignRecord> campaigns,
            EncounterPoolData pool,
            TimeSpan elapsed,
            string notes = null
        )
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "battles.csv"), BattlesCsv(battles));
            File.WriteAllText(Path.Combine(folder, "campaigns.csv"), CampaignsCsv(campaigns));
            File.WriteAllText(Path.Combine(folder, "turns.csv"), TurnsCsv(battles));
            File.WriteAllText(Path.Combine(folder, "card_plays.csv"), PlaysCsv(battles));
            string mdPath = Path.Combine(folder, "report.md");
            File.WriteAllText(mdPath, Markdown(battles, campaigns, pool, elapsed, notes));
            return mdPath;
        }

        #region CSV

        private static string BattlesCsv(List<BattleRecord> rows)
        {
            var sb = new StringBuilder(
                "context,bot,origin,encounter,enemies,seed,deck,win,judgment,timed_out,softlock,turns,"
                    + "start_opinion,final_opinion,cards_played,max_cards_one_turn,rejected_plays,damage_to_player,errors,warnings,"
                    + "glamour_tick_opinion,shortfall_opinion,glamour_starved,enemy_turns,leak_turns,glamour_stripped,relic_fires,owed_plays\n"
            );
            foreach (var r in rows)
                sb.AppendLine(
                    string.Join(
                        ",",
                        Q(r.Context),
                        Q(r.Bot),
                        Q(r.Origin),
                        Q(r.Encounter),
                        Q(r.Enemies),
                        r.Seed,
                        r.DeckSize,
                        B(r.Win),
                        B(r.Judgment),
                        B(r.TimedOut),
                        B(r.Softlock),
                        r.Turns,
                        r.StartOpinion,
                        r.FinalOpinion,
                        r.CardsPlayed,
                        r.MaxCardsOneTurn,
                        r.RejectedPlays,
                        r.DamageToPlayer,
                        r.Errors.Count,
                        r.Warnings.Count,
                        r.GlamourTickOpinion,
                        r.ShortfallOpinion,
                        r.GlamourStarved,
                        r.EnemyTurns,
                        r.LeakTurns,
                        r.GlamourStripped,
                        r.RelicFires,
                        r.OwedPlays
                    )
                );
            return sb.ToString();
        }

        private static string CampaignsCsv(List<CampaignRecord> rows)
        {
            var sb = new StringBuilder(
                "id,bot,origin,seed,end,day_reached,defeated_by,funds,credibility,deck,allies,battles,battles_won,events,idle_days,errors,credibility_by_day,route,ally_list,shop_visits,shop_spent,shop_list,shop_funds,ads,ad_spent,community_work,community_rewards,dirty_moves,scandals,skipped_debates,shakedowns,hush_money,stories_broken,deck_list\n"
            );
            foreach (var r in rows)
                sb.AppendLine(
                    string.Join(
                        ",",
                        Q(r.Id),
                        Q(r.Bot),
                        Q(r.Origin),
                        r.Seed,
                        Q(r.EndReason),
                        r.DayReached,
                        Q(r.DefeatedBy),
                        r.Funds,
                        r.Credibility,
                        r.DeckSize,
                        r.Allies,
                        r.Battles,
                        r.BattlesWon,
                        r.Events,
                        r.DaysWithNothingToDo,
                        r.Errors.Count,
                        Q(string.Join(" ", r.CredibilityByDay)),
                        Q(string.Join(" > ", r.Visited)),
                        Q(string.Join(" > ", r.AlliesGained.Select(g => $"D{g.day}:{g.ally}"))),
                        r.ShopVisits.Count,
                        r.Bought.Sum(b => b.price),
                        Q(string.Join(" > ", r.Bought.Select(b => $"D{b.day}:{b.item} {b.price}"))),
                        Q(
                            string.Join(
                                " > ",
                                r.ShopVisits.Select(v =>
                                    $"D{v.day}:{v.shop} {v.fundsIn}-{v.fundsOut}{(v.leftShort ? " short" : "")}"
                                )
                            )
                        ),
                        r.Ads.Count,
                        r.Ads.Sum(a => a.price),
                        r.CommunityWork.Count,
                        r.CommunityRewards,
                        Q(string.Join(" > ", r.DirtyMoves.Select(m => $"D{m.day}:{m.move}"))),
                        r.Scandals,
                        r.SkippedDebates,
                        r.Shakedowns,
                        r.HushMoneyPaid,
                        r.StoriesBroken,
                        Q(string.Join(" > ", r.FinalDeck))
                    )
                );
            return sb.ToString();
        }

        private static string TurnsCsv(List<BattleRecord> rows)
        {
            var sb = new StringBuilder(
                "context,bot,origin,encounter,seed,turn,opinion,max_opinion,avg_hostility,hostile,neutral,receptive,support,denial,echo_chamber,glamour\n"
            );
            foreach (var r in rows)
            foreach (var s in r.Snapshots)
                sb.AppendLine(
                    string.Join(
                        ",",
                        Q(r.Context),
                        Q(r.Bot),
                        Q(r.Origin),
                        Q(r.Encounter),
                        r.Seed,
                        s.Turn < 0 ? "end" : s.Turn.ToString(),
                        s.Opinion,
                        s.MaxOpinion,
                        F(s.AvgHostility),
                        s.Hostile,
                        s.Neutral,
                        s.Receptive,
                        s.Support,
                        s.Denial,
                        B(s.EchoChamber),
                        s.Glamour
                    )
                );
            return sb.ToString();
        }

        private static string PlaysCsv(List<BattleRecord> rows)
        {
            var sb = new StringBuilder(
                "context,bot,origin,encounter,seed,turn,card,cost,target_mood,target_hostility,room_hostility,opinion_delta,room_hostility_delta,won_battle,fanatics,setup_opinion,glamour,glamour_delta\n"
            );
            foreach (var r in rows)
            foreach (var p in r.Plays)
                sb.AppendLine(
                    string.Join(
                        ",",
                        Q(r.Context),
                        Q(r.Bot),
                        Q(r.Origin),
                        Q(r.Encounter),
                        r.Seed,
                        p.Turn,
                        Q(p.Card),
                        p.Cost,
                        p.TargetMood,
                        p.TargetHostility,
                        F(p.RoomHostility),
                        p.OpinionDelta,
                        p.RoomHostilityDelta,
                        B(r.Win),
                        p.Fanatics,
                        p.SetupOpinion,
                        p.Glamour,
                        p.GlamourDelta
                    )
                );
            return sb.ToString();
        }

        private static string F(float f) => f.ToString("0.00", CultureInfo.InvariantCulture);

        private static string Q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

        private static string B(bool b) => b ? "1" : "0";

        #endregion

        #region Markdown

        private static string Markdown(
            List<BattleRecord> battles,
            List<CampaignRecord> campaigns,
            EncounterPoolData pool,
            TimeSpan elapsed,
            string notes
        )
        {
            var md = new StringBuilder();
            md.AppendLine("# Playtest bot report");
            md.AppendLine();
            md.AppendLine(
                $"{DateTime.Now:yyyy-MM-dd HH:mm} · {battles.Count} battles · {campaigns.Count} campaign runs · took {elapsed:hh\\:mm\\:ss}"
            );
            md.AppendLine();
            md.AppendLine(
                "Heuristic bots, not optimal play: a flag means *look at this*, not *this is wrong*. "
                    + "Raw rows are in `battles.csv`, `campaigns.csv`, `turns.csv` and `card_plays.csv`."
            );
            if (!string.IsNullOrEmpty(notes))
                md.AppendLine().AppendLine(notes);

            Bugs(md, battles, campaigns);
            Encounters(md, battles);
            RoomOverTime(md, battles);
            CardsByHostility(md, battles);
            Cards(md, battles);
            Utility(md, battles);
            Glamour(md, battles);
            Enemies(md, battles);
            if (campaigns.Count > 0)
            {
                Campaigns(md, campaigns, pool);
                Progression(md, campaigns, battles);
            }
            Bosses(md, battles, campaigns);
            return md.ToString();
        }

        private static void Bugs(
            StringBuilder md,
            List<BattleRecord> battles,
            List<CampaignRecord> campaigns
        )
        {
            md.AppendLine().AppendLine("## Bugs and hangs");
            var errors = battles
                .SelectMany(b =>
                    b.Errors.Select(e => (e, where: $"{b.Encounter} ({b.Bot}, {b.Origin})"))
                )
                .Concat(campaigns.SelectMany(c => c.Errors.Select(e => (e, where: $"run {c.Id}"))))
                .GroupBy(x => x.e)
                .OrderByDescending(g => g.Count())
                .ToList();
            if (errors.Count == 0)
                md.AppendLine("No errors or exceptions logged.");
            else
            {
                md.AppendLine("| Count | Error | First seen in |").AppendLine("|---:|---|---|");
                foreach (var g in errors.Take(25))
                    md.AppendLine($"| {g.Count()} | {Cell(g.Key)} | {Cell(g.First().where)} |");
            }

            var hangs = battles.Where(b => b.Softlock || b.TimedOut).ToList();
            md.AppendLine();
            md.AppendLine(
                hangs.Count == 0
                    ? "No softlocks or timeouts."
                    : $"**{hangs.Count} battles hung** (softlock = stopped advancing outside your turn; timeout = frame budget):"
            );
            foreach (var g in hangs.GroupBy(h => (h.Encounter, h.Softlock)).Take(15))
                md.AppendLine(
                    $"- {g.Key.Encounter}: {g.Count()}× {(g.Key.Softlock ? "softlock" : "timeout")}"
                );

            var rejected = battles.Where(b => b.RejectedPlays > 0).ToList();
            if (rejected.Count > 0)
                md.AppendLine()
                    .AppendLine(
                        $"**{rejected.Sum(b => b.RejectedPlays)} rejected plays** in {rejected.Count} battles — "
                            + "the rules said a card was playable, then refused it."
                    );

            var combos = battles
                .Where(b => b.MaxCardsOneTurn >= 8)
                .OrderByDescending(b => b.MaxCardsOneTurn)
                .ToList();
            if (combos.Count > 0)
            {
                md.AppendLine()
                    .AppendLine(
                        "**Long turns** (8+ cards in one turn — possible infinite or free-card loop):"
                    );
                foreach (var b in combos.Take(10))
                    md.AppendLine(
                        $"- {b.MaxCardsOneTurn} cards: {b.Origin} vs {b.Encounter} ({b.Bot}, seed {b.Seed})"
                    );
            }

            var warnings = battles
                .SelectMany(b => b.Warnings)
                .GroupBy(w => w)
                .OrderByDescending(g => g.Count())
                .Take(10)
                .ToList();
            if (warnings.Count > 0)
            {
                md.AppendLine()
                    .AppendLine("<details><summary>Most frequent warnings</summary>")
                    .AppendLine();
                foreach (var g in warnings)
                    md.AppendLine($"- {g.Count()}× {Cell(g.Key)}");
                md.AppendLine().AppendLine("</details>");
            }
        }

        private static void Encounters(StringBuilder md, List<BattleRecord> all)
        {
            var battles = all.Where(b => b.Context == "battle").ToList();
            if (battles.Count == 0)
                return;
            md.AppendLine().AppendLine("## Encounter difficulty");
            md.AppendLine(
                "Win rate per bot, standalone battles with starter decks. **Too easy** = Random wins 60%+. "
                    + "**Too hard** = no bot reaches 20%. **Always goes the distance** = 90%+ end on the turn limit. "
                    + "**Skill gap** = best of Scored/Greedy/Convert (Faith Leader only) minus Random; **no skill gap** = under 10 pts, so careless play does as well as careful play. "
                    + "A flag ending in **?** could be noise: the 95% interval still reaches the other side of its threshold."
            );
            var bots = battles.Select(b => b.Bot).Distinct().OrderBy(b => b).ToList();
            md.AppendLine()
                .AppendLine(
                    $"| Encounter | {string.Join(" | ", bots)} | Skill gap | Avg turns | Flag |"
                )
                .AppendLine($"|---|{string.Concat(bots.Select(_ => "---:|"))}---:|---:|---|");
            foreach (var g in battles.GroupBy(b => b.Encounter).OrderBy(g => g.Key))
            {
                var rates = bots.ToDictionary(bot => bot, bot => Rate(g.Where(b => b.Bot == bot)));
                var bounds = bots.ToDictionary(
                    bot => bot,
                    bot => Wilson(g.Where(b => b.Bot == bot))
                );
                var flags = new List<string>();
                if (rates.TryGetValue("Random", out float r) && r >= 0.6f)
                    flags.Add(bounds["Random"].lo >= 0.6f ? "too easy" : "too easy?");
                if (rates.Values.All(v => v < 0.2f))
                    flags.Add(bounds.Values.All(b => b.hi < 0.2f) ? "too hard" : "too hard?");
                if (g.Count(b => b.Judgment) >= 0.9f * g.Count())
                    flags.Add("always goes the distance");
                float? gap = SkillGap(rates);
                if (gap < 0.1f)
                    flags.Add("no skill gap");
                md.AppendLine(
                    $"| {g.Key} | {string.Join(" | ", bots.Select(bot => Pct(rates[bot])))} | "
                        + $"{(gap.HasValue ? $"{gap.Value * 100:+0;-0;0} pts" : "—")} | "
                        + $"{g.Average(b => b.Turns):0.0} | {string.Join(", ", flags)} |"
                );
            }

            md.AppendLine()
                .AppendLine("Win rate by bot (all encounters and origins):")
                .AppendLine();
            foreach (var g in battles.GroupBy(b => b.Bot).OrderByDescending(g => Rate(g)))
                md.AppendLine(
                    $"- **{g.Key}**: {Pct(Rate(g))} {Range(Wilson(g))} over {g.Count()} battles"
                );

            md.AppendLine().AppendLine("Win rate by origin (all bots):").AppendLine();
            foreach (var g in battles.GroupBy(b => b.Origin))
                md.AppendLine(
                    $"- **{g.Key}**: {Pct(Rate(g))} {Range(Wilson(g))} over {g.Count()} battles, starter deck {g.First().DeckSize} cards"
                );

            md.AppendLine()
                .AppendLine(
                    "**Win margins** (share of battles). 80%+ earns the strong reward pool and a maxed meter the "
                        + "landslide one; a narrow loss ended within 10 points of the win line. Careful play should cluster at the top, "
                        + "careless play near the line."
                )
                .AppendLine()
                .AppendLine(
                    "| Bot | Won | Won at 80%+ | Maxed meter | Narrow loss | Collapsed to 0 |"
                )
                .AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (var g in battles.GroupBy(b => b.Bot).OrderByDescending(g => Rate(g)))
            {
                var list = g.ToList();
                float Share(Func<BattleRecord, bool> f) => (float)list.Count(f) / list.Count;
                md.AppendLine(
                    $"| {g.Key} | {Pct(Rate(list))} | {Pct(Share(b => b.Win && StrongWin(b)))} | "
                        + $"{Pct(Share(b => b.Win && b.FinalOpinion >= b.MaxOpinion))} | "
                        + $"{Pct(Share(b => !b.Win && b.FinalOpinion > 0 && b.FinalOpinion >= b.WinLine - 10))} | "
                        + $"{Pct(Share(b => !b.Win && b.FinalOpinion <= 0))} |"
                );
            }
        }

        // ponytail: mirrors CardDatabase's default 80% strong-win line; read CardDatabase.Shared if it gets retuned often.
        private static bool StrongWin(BattleRecord b) =>
            b.FinalOpinion * 100 >= 80 * Math.Max(1, b.MaxOpinion);

        /// <summary>Best careful bot (Scored/Greedy/Convert/Class) minus Random; null when either side didn't play.</summary>
        private static float? SkillGap(Dictionary<string, float> rates)
        {
            var careful = new[] { "Scored", "Greedy", "Convert", "Class" }
                .Where(rates.ContainsKey)
                .Select(b => rates[b])
                .ToList();
            if (careful.Count == 0 || !rates.TryGetValue("Random", out float random))
                return null;
            return careful.Max() - random;
        }

        private static void RoomOverTime(StringBuilder md, List<BattleRecord> all)
        {
            var battles = all.Where(b => b.Snapshots.Count > 0).ToList();
            if (battles.Count == 0)
                return;
            md.AppendLine().AppendLine("## Opinion and hostility over a battle");
            md.AppendLine(
                "Averaged at the start of each player turn across every battle. Opinion is % of the meter; "
                    + "room hostility is the average over living enemies (above 0 = hostile, below 0 = receptive). "
                    + "A healthy fight climbs while the room is managed — not a flat line, and not a cliff."
            );
            md.AppendLine()
                .AppendLine(
                    "| Turn | Battles | Opinion | Room hostility | Hostile / Neutral / Receptive | Echo chamber | Support | Denial |"
                )
                .AppendLine("|---:|---:|---:|---:|---|---:|---:|---:|");
            foreach (
                var g in battles
                    .SelectMany(b => b.Snapshots.Where(s => s.Turn > 0))
                    .GroupBy(s => s.Turn)
                    .OrderBy(g => g.Key)
                    .Take(12)
            )
                md.AppendLine(
                    $"| {g.Key} | {g.Count()} | {Pct(g.Average(OpinionPct))} | {g.Average(s => s.AvgHostility):+0.0;-0.0;0} | "
                        + $"{g.Average(s => s.Hostile):0.0} / {g.Average(s => s.Neutral):0.0} / {g.Average(s => s.Receptive):0.0} | "
                        + $"{Pct((float)g.Count(s => s.EchoChamber) / g.Count())} | {g.Average(s => s.Support):0} | {g.Average(s => s.Denial):0} |"
                );

            var standalone = battles.Where(b => b.Context == "battle").ToList();
            if (standalone.Count == 0)
                return;
            md.AppendLine()
                .AppendLine(
                    "Per encounter (standalone battles). **Opinion falls** = ends lower than it started; "
                        + "**room never calms** = ends at least as hostile as turn 1; **echo trap** = 30%+ of turns in the echo chamber."
                )
                .AppendLine()
                .AppendLine(
                    "| Encounter | Opinion T1 → T3 → end | Room hostility T1 → end | Echo turns | Flag |"
                )
                .AppendLine("|---|---|---|---:|---|");
            foreach (var g in standalone.GroupBy(b => b.Encounter).OrderBy(g => g.Key))
            {
                float o1 = AvgAt(g, 1, OpinionPct),
                    o3 = AvgAt(g, 3, OpinionPct),
                    oEnd = AvgAt(g, -1, OpinionPct);
                float h1 = AvgAt(g, 1, s => s.AvgHostility),
                    hEnd = AvgAt(g, -1, s => s.AvgHostility);
                var turns = g.SelectMany(b => b.Snapshots.Where(s => s.Turn > 0)).ToList();
                float echo =
                    turns.Count == 0 ? 0f : (float)turns.Count(s => s.EchoChamber) / turns.Count;
                var flags = new List<string>();
                if (oEnd < o1)
                    flags.Add("opinion falls");
                if (h1 > 0 && hEnd >= h1)
                    flags.Add("room never calms");
                if (echo >= 0.3f)
                    flags.Add("echo trap");
                md.AppendLine(
                    $"| {g.Key} | {Pct(o1)} → {Pct(o3)} → {Pct(oEnd)} | {h1:+0.0;-0.0;0} → {hEnd:+0.0;-0.0;0} | {Pct(echo)} | {string.Join(", ", flags)} |"
                );
            }
        }

        private static float OpinionPct(TurnSnapshot s) =>
            s.MaxOpinion > 0 ? (float)s.Opinion / s.MaxOpinion : 0f;

        /// <summary>Average of <paramref name="pick"/> over the snapshots taken on <paramref name="turn"/> (-1 = end of battle).</summary>
        private static float AvgAt(
            IEnumerable<BattleRecord> battles,
            int turn,
            Func<TurnSnapshot, float> pick
        )
        {
            var snaps = battles.SelectMany(b => b.Snapshots.Where(s => s.Turn == turn)).ToList();
            return snaps.Count == 0 ? 0f : snaps.Average(pick);
        }

        /// <summary>
        /// Card score = Opinion moved per AP spent (a 0-cost card counts as 1 AP), split by the
        /// target's mood when it was played. The overall score is the same ratio over every play,
        /// so moods are weighted by how often the card actually meets them.
        /// </summary>
        private static void CardsByHostility(StringBuilder md, List<BattleRecord> battles)
        {
            var plays = battles.SelectMany(b => b.Plays).ToList();
            if (plays.Count == 0)
                return;
            const int MinOverall = 10,
                MinBucket = 8;
            var moods = new[] { Mood.Hostile, Mood.Neutral, Mood.Receptive };

            float Score(IEnumerable<CardPlaySample> ps)
            {
                var list = ps.ToList();
                return list.Count == 0
                    ? float.NaN
                    : (float)list.Sum(p => p.TotalOpinion) / list.Sum(p => Math.Max(1, p.Cost));
            }
            string S(float f) =>
                float.IsNaN(f) ? "—" : f.ToString("+0.0;-0.0;0", CultureInfo.InvariantCulture);

            md.AppendLine().AppendLine("## Card scores by hostility");
            md.AppendLine(
                "**Score** = Opinion moved per AP spent (0-cost counts as 1), split by the target's mood when the card was played. "
                    + "Opinion includes setup credit: a share of the later pushes of every Fanatic the play put Guilt on or converted. "
                    + "**Calm** = average change in the room's total hostility per play (negative calms the room, positive riles it). "
                    + $"Mood columns need {MinBucket}+ plays to show."
            );
            md.AppendLine()
                .AppendLine(
                    "Plays went into: "
                        + string.Join(
                            ", ",
                            moods.Select(m =>
                                $"{m.ToString().ToLower()} {Pct((float)plays.Count(p => p.TargetMood == m) / plays.Count)}"
                            )
                        )
                );

            var cards = plays
                .GroupBy(p => p.Card)
                .Where(g => g.Count() >= MinOverall)
                .Select(g => new
                {
                    Card = g.Key,
                    N = g.Count(),
                    Overall = Score(g),
                    ByMood = moods.ToDictionary(
                        m => m,
                        m =>
                            g.Count(p => p.TargetMood == m) >= MinBucket
                                ? Score(g.Where(p => p.TargetMood == m))
                                : float.NaN
                    ),
                    Calm = (float)g.Average(p => p.RoomHostilityDelta),
                })
                .ToList();
            if (cards.Count == 0)
            {
                md.AppendLine().AppendLine($"No card reached {MinOverall} plays — run more seeds.");
                return;
            }

            md.AppendLine()
                .AppendLine(
                    "| Rank | Card | Score | vs Hostile | vs Neutral | vs Receptive | Calm | Plays | Best into |"
                )
                .AppendLine("|---:|---|---:|---:|---:|---:|---:|---:|---|");
            int rank = 0;
            foreach (var c in cards.OrderByDescending(c => c.Overall).Take(20))
            {
                var best =
                    c.ByMood.Where(kv => !float.IsNaN(kv.Value))
                        .OrderByDescending(kv => kv.Value)
                        .Select(kv => kv.Key.ToString().ToLower())
                        .FirstOrDefault()
                    ?? "—";
                md.AppendLine(
                    $"| {++rank} | {c.Card} | {S(c.Overall)} | {S(c.ByMood[Mood.Hostile])} | {S(c.ByMood[Mood.Neutral])} | "
                        + $"{S(c.ByMood[Mood.Receptive])} | {c.Calm:+0.00;-0.00;0} | {c.N} | {best} |"
                );
            }

            md.AppendLine().AppendLine("**Best card into each mood:**").AppendLine();
            foreach (var m in moods)
            {
                var top = cards
                    .Where(c => !float.IsNaN(c.ByMood[m]))
                    .OrderByDescending(c => c.ByMood[m])
                    .Take(5)
                    .ToList();
                if (top.Count > 0)
                    md.AppendLine(
                        $"- **{m}:** {string.Join(", ", top.Select(c => $"{c.Card} ({S(c.ByMood[m])})"))}"
                    );
            }

            var swingy = cards
                .Select(c =>
                    (c.Card, scores: c.ByMood.Where(kv => !float.IsNaN(kv.Value)).ToList())
                )
                .Where(x => x.scores.Count >= 2)
                .Select(x =>
                    (
                        x.Card,
                        gap: x.scores.Max(kv => kv.Value) - x.scores.Min(kv => kv.Value),
                        hi: x.scores.OrderByDescending(kv => kv.Value).First().Key,
                        lo: x.scores.OrderBy(kv => kv.Value).First().Key
                    )
                )
                .OrderByDescending(x => x.gap)
                .Take(8)
                .ToList();
            if (swingy.Count > 0)
            {
                md.AppendLine()
                    .AppendLine(
                        "**Most hostility-dependent** (biggest gap between best and worst mood — situational cards, or a mood bonus doing too much):"
                    )
                    .AppendLine();
                foreach (var x in swingy)
                    md.AppendLine(
                        $"- {x.Card}: {x.gap:0.0} per AP better into {x.hi.ToString().ToLower()} than {x.lo.ToString().ToLower()}"
                    );
            }

            md.AppendLine().AppendLine("**Room movers:**").AppendLine();
            md.AppendLine(
                $"- Calms the room most: {string.Join(", ", cards.Where(c => c.Calm < 0).OrderBy(c => c.Calm).Take(5).Select(c => $"{c.Card} ({c.Calm:0.00})"))}"
            );
            md.AppendLine(
                $"- Riles the room most: {string.Join(", ", cards.Where(c => c.Calm > 0).OrderByDescending(c => c.Calm).Take(5).Select(c => $"{c.Card} (+{c.Calm:0.00})"))}"
            );
        }

        private static void Cards(StringBuilder md, List<BattleRecord> battles)
        {
            md.AppendLine().AppendLine("## Cards");
            var plays = new Dictionary<string, int>();
            var delta = new Dictionary<string, int>();
            var best = new Dictionary<string, int>();
            var wonWhenPlayed = new Dictionary<string, (int won, int total)>();
            foreach (var b in battles)
            {
                foreach (var kv in b.CardPlays)
                {
                    plays[kv.Key] = plays.GetValueOrDefault(kv.Key) + kv.Value;
                    var w = wonWhenPlayed.GetValueOrDefault(kv.Key);
                    wonWhenPlayed[kv.Key] = (w.won + (b.Win ? 1 : 0), w.total + 1);
                }
                foreach (var kv in b.CardOpinionDelta)
                    delta[kv.Key] = delta.GetValueOrDefault(kv.Key) + kv.Value;
                foreach (var kv in b.CardBestPlay)
                    best[kv.Key] = Math.Max(best.GetValueOrDefault(kv.Key, int.MinValue), kv.Value);
            }
            if (plays.Count == 0)
            {
                md.AppendLine("No cards were played.");
                return;
            }
            float overall = Rate(battles);

            md.AppendLine("**Biggest single plays** — the most Opinion one card moved in one play:")
                .AppendLine();
            md.AppendLine("| Card | Best play | Avg per play | Plays | Win rate when played |")
                .AppendLine("|---|---:|---:|---:|---:|");
            foreach (
                var card in best.OrderByDescending(kv => kv.Value).Take(12).Select(kv => kv.Key)
            )
                md.AppendLine(
                    $"| {card} | {best[card]:+#;-#;0} | {(float)delta[card] / plays[card]:+0.0;-0.0;0} | {plays[card]} | "
                        + $"{Pct((float)wonWhenPlayed[card].won / wonWhenPlayed[card].total)} |"
                );

            md.AppendLine()
                .AppendLine(
                    $"**Win-rate swing** — win rate in battles where the card was played, vs {Pct(overall)} overall. "
                        + "Only cards whose 95% interval clears the overall rate, ranked by how far it clears it:"
                )
                .AppendLine();
            var swings = wonWhenPlayed
                .Select(kv =>
                {
                    var (lo, hi) = Wilson(kv.Value.won, kv.Value.total);
                    // Distance from the overall rate to the near edge of the interval: 0 = could be chance.
                    float margin =
                        lo > overall ? lo - overall
                        : hi < overall ? hi - overall
                        : 0f;
                    return (
                        card: kv.Key,
                        lift: (float)kv.Value.won / kv.Value.total - overall,
                        margin,
                        lo,
                        hi,
                        n: kv.Value.total
                    );
                })
                .Where(x => x.margin != 0f)
                .OrderByDescending(x => Math.Abs(x.margin))
                .Take(12)
                .ToList();
            if (swings.Count == 0)
                md.AppendLine(
                    "- No card's win rate differs from the overall rate by more than chance."
                );
            foreach (var s in swings)
                md.AppendLine(
                    $"- {s.card}: {(s.lift >= 0 ? "+" : "")}{s.lift * 100:0} pts, {Range((s.lo, s.hi))} ({s.n} battles)"
                );

            var dead = plays
                .Where(kv => kv.Value >= 10 && delta[kv.Key] <= 0)
                .Select(kv => kv.Key)
                .ToList();
            if (dead.Count > 0)
                md.AppendLine()
                    .AppendLine(
                        $"**Never moves the meter** (10+ plays, net Opinion ≤ 0 — fine for setup cards, suspicious otherwise): {string.Join(", ", dead)}"
                    );

            var inDecks = battles.SelectMany(b => b.DeckCards).Distinct();
            var neverPlayed = inDecks.Where(c => !plays.ContainsKey(c)).ToList();
            if (neverPlayed.Count > 0)
                md.AppendLine()
                    .AppendLine(
                        $"**In decks but never played** (unplayable, unaffordable, or no bot wanted it): {string.Join(", ", neverPlayed)}"
                    );
        }

        private static void Enemies(StringBuilder md, List<BattleRecord> battles)
        {
            md.AppendLine().AppendLine("## Enemies");
            var used = new HashSet<string>(battles.SelectMany(b => b.EnemyMoves.Keys));
            var enemyNames = new HashSet<string>(
                battles.SelectMany(b => (b.Enemies ?? "").Split(" + "))
            );
            var unused = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyData"))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyData>(
                    AssetDatabase.GUIDToAssetPath(guid)
                );
                if (enemy == null || !enemyNames.Contains(enemy.EnemyName))
                    continue;
                foreach (
                    var move in enemy
                        .AggressiveMoves.Concat(enemy.NeutralMoves)
                        .Concat(enemy.ReceptiveMoves)
                        .Distinct()
                )
                    if (move != null && !used.Contains(move.name))
                        unused.Add($"{enemy.EnemyName}: {move.name}");
            }
            md.AppendLine(
                unused.Count == 0
                    ? "Every move of every enemy that fought was used at least once."
                    : $"**Moves never used** (condition never met, stance never reached, or crowded out):\n\n- {string.Join("\n- ", unused.Distinct())}"
            );

            md.AppendLine()
                .AppendLine(
                    "**Hardest rosters to beat** (player win rate, ranked by the top of its 95% interval — surely hard first):"
                )
                .AppendLine();
            foreach (var g in battles.GroupBy(b => b.Enemies).OrderBy(g => Wilson(g).hi).Take(8))
                md.AppendLine(
                    $"- {g.Key}: {Pct(Rate(g))} {Range(Wilson(g))} ({g.Count()} battles, avg {g.Average(b => b.DamageToPlayer):0} Opinion taken)"
                );
        }

        private static void Campaigns(
            StringBuilder md,
            List<CampaignRecord> runs,
            EncounterPoolData pool
        )
        {
            md.AppendLine().AppendLine("## Campaign runs");
            md.AppendLine(
                    "| Bot | Origin | Runs | Completed | Defeated | Stuck | Avg day reached | Avg funds | Avg cred | Avg deck |"
                )
                .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var g in runs.GroupBy(r => (r.Bot, r.Origin)))
                md.AppendLine(
                    $"| {g.Key.Bot} | {g.Key.Origin} | {g.Count()} | {g.Count(r => r.EndReason == "Completed")} | "
                        + $"{g.Count(r => r.EndReason == "Defeated")} | {g.Count(r => r.EndReason == "Stuck")} | "
                        + $"{g.Average(r => r.DayReached):0.0} | {NumberText.Pesos((int)g.Average(r => r.Funds))} | {g.Average(r => r.Credibility):0} | {g.Average(r => r.DeckSize):0} |"
                );

            var killers = runs.Where(r => r.DefeatedBy != null)
                .GroupBy(r => r.DefeatedBy)
                .OrderByDescending(g => g.Count())
                .ToList();
            if (killers.Count > 0)
            {
                md.AppendLine().AppendLine("**What ends runs:**").AppendLine();
                foreach (var g in killers)
                    md.AppendLine($"- {g.Key}: {g.Count()} defeats");
            }

            CredibilityFlow(md, runs);

            if (pool != null)
            {
                var enders = new HashSet<string>(
                    pool.Entries.Where(e => CampaignHarness.IsDayEnder(e.Encounter))
                        .Select(e => e.Encounter.name)
                );
                var hqPicks = runs.SelectMany(r => r.OptionsChosen)
                    .Where(kv => enders.Contains(kv.Key.Split(" / ")[0]))
                    .GroupBy(kv => kv.Key)
                    .Select(g => $"{g.Key.Split(" / ")[1]} {g.Sum(kv => kv.Value)}")
                    .ToList();
                md.AppendLine()
                    .AppendLine(
                        $"**End of day:** {(hqPicks.Count == 0 ? "never stopped at HQ" : "HQ — " + string.Join(", ", hqPicks))}; "
                            + $"{runs.Sum(r => r.DaysEndedWithoutHq)} days ended without it (HQ not on the map)."
                    );
            }

            TravelAndTime(md, runs);
            Shops(md, runs);
            PollSpending(md, runs);
            Allies(md, runs);

            var idle = runs.Sum(r => r.DaysWithNothingToDo);
            if (idle > 0)
                md.AppendLine()
                    .AppendLine(
                        $"**{idle} days** across all runs had nothing enterable but the day still had time left."
                    );

            if (pool != null)
            {
                var offered = new HashSet<string>(runs.SelectMany(r => r.Offered));
                var entered = new HashSet<string>(
                    runs.SelectMany(r => r.Visited.Select(v => v.Substring(v.IndexOf(':') + 1)))
                );
                var neverOffered = pool
                    .Entries.Where(e => e.Encounter != null && !offered.Contains(e.Encounter.name))
                    .Select(e => e.Encounter.name)
                    .Distinct()
                    .ToList();
                var offeredNotTaken = offered.Where(o => !entered.Contains(o)).ToList();
                md.AppendLine();
                md.AppendLine(
                    neverOffered.Count == 0
                        ? "Every pool entry was offered at least once."
                        : $"**Pool entries never offered** (gate never passes, window too narrow, or weight crowded out): {string.Join(", ", neverOffered)}"
                );
                if (offeredNotTaken.Count > 0)
                    md.AppendLine()
                        .AppendLine(
                            $"**Offered but never entered:** {string.Join(", ", offeredNotTaken)}"
                        );
            }

            var lockedForever = runs.SelectMany(r => r.OptionsSeenLocked)
                .Distinct()
                .Where(o => !runs.Any(r => r.OptionsChosen.ContainsKey(o)))
                .ToList();
            if (lockedForever.Count > 0)
                md.AppendLine()
                    .AppendLine(
                        $"**Options that were locked every time they were seen:** {string.Join("; ", lockedForever)}"
                    );

            md.AppendLine()
                .AppendLine("**Most-picked options** (what the bots found worth taking):")
                .AppendLine();
            foreach (
                var kv in runs.SelectMany(r => r.OptionsChosen)
                    .GroupBy(kv => kv.Key)
                    .Select(g => (g.Key, n: g.Sum(kv => kv.Value)))
                    .OrderByDescending(x => x.n)
                    .Take(10)
            )
                md.AppendLine($"- {kv.Key}: {kv.n}");
        }

        /// <summary>What shops had, what the bots could pay for, and what they bought.</summary>
        private static void Shops(StringBuilder md, List<CampaignRecord> runs)
        {
            if (runs.All(r => r.ShopVisits.Count == 0))
                return;
            md.AppendLine().AppendLine("### Shops");
            md.AppendLine(
                    "| Bot | Origin | Visits per run | Funds on entry | Spent per visit | Visits with nothing bought | Left short |"
                )
                .AppendLine("|---|---|---:|---:|---:|---:|---:|");
            foreach (var g in runs.GroupBy(r => (r.Bot, r.Origin)))
            {
                var visits = g.SelectMany(r => r.ShopVisits).ToList();
                if (visits.Count == 0)
                    continue;
                int idle = g.Sum(r =>
                    r.ShopVisits.Count(v => !r.Bought.Any(b => b.shop == v.shop && b.day == v.day))
                );
                md.AppendLine(
                    $"| {g.Key.Bot} | {g.Key.Origin} | {(float)visits.Count / g.Count():0.0} | {NumberText.Pesos((int)visits.Average(v => v.fundsIn))} | "
                        + $"{NumberText.Pesos(g.Sum(r => r.Bought.Sum(b => b.price)) / visits.Count)} | {Pct((float)idle / visits.Count)} | "
                        + $"{Pct((float)visits.Count(v => v.leftShort) / visits.Count)} |"
                );
            }

            md.AppendLine()
                .AppendLine(
                    "**Left short** is the share of visits that ended with the bot still wanting something it couldn't pay for "
                        + "(RandomRun wants anything, so read it for the careful bots only). **Affordable** is the share of visits with the item in stock where the bot walked in able to pay for it."
                )
                .AppendLine()
                .AppendLine("| Item | Price | In stock | Affordable | Bought |")
                .AppendLine("|---|---:|---:|---:|---:|");
            var bought = runs.SelectMany(r => r.Bought).ToLookup(b => b.item);
            foreach (
                var g in runs.SelectMany(r => r.ShopStock)
                    .GroupBy(kv => kv.Key, kv => kv.Value)
                    .OrderByDescending(g => bought[g.Key].Count())
            )
            {
                int stocked = g.Sum(s => s.stocked),
                    low = g.Min(s => s.low),
                    high = g.Max(s => s.high);
                md.AppendLine(
                    $"| {Cell(g.Key)} | {NumberText.Pesos(low)}{(low == high ? "" : $"–{NumberText.Pesos(high)}")} | {stocked} | "
                        + $"{Pct((float)g.Sum(s => s.affordable) / stocked)} | {bought[g.Key].Count()} |"
                );
            }
        }

        /// <summary>What bots spent on Poll Ratings from the map.</summary>
        private static void PollSpending(StringBuilder md, List<CampaignRecord> runs)
        {
            if (runs.All(r => r.Ads.Count == 0 && r.CommunityWork.Count == 0 && r.CommunityRewards == 0 && r.DirtyMoves.Count == 0))
                return;
            md.AppendLine()
                .AppendLine("### Ads, community work and dirty moves")
                .AppendLine("| Bot | Origin | Ads per run | Funds on ads per run | Runs with an ad | Community work per run | Community rewards per run | Dirty moves per run | Scandals at the end |")
                .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var g in runs.GroupBy(r => (r.Bot, r.Origin)))
                md.AppendLine(
                    $"| {g.Key.Bot} | {g.Key.Origin} | {g.Average(r => r.Ads.Count):0.0} | "
                        + $"{NumberText.Pesos((int)g.Average(r => r.Ads.Sum(a => a.price)))} | {Pct((float)g.Count(r => r.Ads.Count > 0) / g.Count())} | "
                        + $"{g.Average(r => r.CommunityWork.Count):0.0} | {g.Average(r => r.CommunityRewards):0.0} | "
                        + $"{g.Average(r => r.DirtyMoves.Count):0.0} | {g.Average(r => r.Scandals):0.0} |"
                );
        }

        /// <summary>
        /// Which allies runs recruited, when and from where, and how runs holding one fared against
        /// runs of the same bot and origin without it.
        /// </summary>
        private static void Allies(StringBuilder md, List<CampaignRecord> runs)
        {
            var gains = runs.SelectMany(r =>
                    r.AlliesGained.Select(g => (run: r, g.ally, g.day, g.source))
                )
                .ToList();
            if (gains.Count == 0)
                return;
            static float WinRate(CampaignRecord r) =>
                r.Battles > 0 ? (float)r.BattlesWon / r.Battles : 0f;

            md.AppendLine().AppendLine("### Allies");
            var starting = gains
                .Where(g => g.day == 0)
                .GroupBy(g => (g.ally, g.run.Origin))
                .Select(g => $"{g.Key.ally} ({g.Key.Origin}, {g.Count()} runs)");
            md.AppendLine($"**Starting allies:** {string.Join(", ", starting)}.");

            var recruited = gains.Where(g => g.day > 0).GroupBy(g => g.ally).ToList();
            if (recruited.Count == 0)
            {
                md.AppendLine().AppendLine("No run recruited an ally beyond its starting one.");
                return;
            }
            md.AppendLine(
                "Recruited allies. **Battle win rate lift** compares runs holding the ally with runs of the same bot "
                    + "and origin without it (points, weighted by runs holding it). It is confounded by the route that "
                    + "led to the ally, so read it as a hint, not a measurement."
            );
            md.AppendLine()
                .AppendLine(
                    "| Ally | Runs | Share of runs | Avg day joined | Battle win rate lift | Main source |"
                )
                .AppendLine("|---|---:|---:|---:|---:|---|");
            foreach (var g in recruited.OrderByDescending(g => g.Count()))
            {
                var holders = new HashSet<CampaignRecord>(g.Select(x => x.run));
                float lift = 0f;
                int weight = 0;
                foreach (var group in runs.GroupBy(r => (r.Bot, r.Origin)))
                {
                    var with = group.Where(holders.Contains).ToList();
                    var without = group.Where(r => !holders.Contains(r)).ToList();
                    if (with.Count == 0 || without.Count == 0)
                        continue;
                    lift += (with.Average(WinRate) - without.Average(WinRate)) * with.Count;
                    weight += with.Count;
                }
                string liftText = weight > 0 ? $"{100f * lift / weight:+0;-0;0} pts" : "—";
                string source = g.GroupBy(x => x.source)
                    .OrderByDescending(s => s.Count())
                    .First()
                    .Key;
                md.AppendLine(
                    $"| {g.Key} | {holders.Count} | {100f * holders.Count / runs.Count:0}% | {g.Average(x => x.day):0.0} | {liftText} | {source} |"
                );
            }
        }

        /// <summary>Where the daily hours go, and what kept offered locations from being entered.</summary>
        private static void TravelAndTime(StringBuilder md, List<CampaignRecord> runs)
        {
            int visits = runs.Sum(r => r.PaidVisits);
            int days = runs.Sum(r => r.DaysEnded);
            if (visits == 0 || days == 0)
                return;
            float PerDay(Func<CampaignRecord, int> f) => (float)runs.Sum(f) / days;
            float PerVisit(Func<CampaignRecord, int> f) => (float)runs.Sum(f) / visits;

            md.AppendLine().AppendLine("### Travel and time");
            md.AppendLine(
                "Minutes per day (and per paid visit) across all runs. Traffic is travel beyond the clear-road time; "
                    + "waiting is arriving before an encounter opens. Chains and HQ are free and not counted."
            );
            md.AppendLine().AppendLine("| | Per day | Per visit |").AppendLine("|---|---:|---:|");
            md.AppendLine($"| Paid visits | {(float)visits / days:0.0} | |");
            md.AppendLine(
                $"| Encounter | {PerDay(r => r.EncounterMinutes):0} | {PerVisit(r => r.EncounterMinutes):0} |"
            );
            md.AppendLine(
                $"| Travel | {PerDay(r => r.TravelMinutes):0} | {PerVisit(r => r.TravelMinutes):0} |"
            );
            md.AppendLine(
                $"| of which traffic | {PerDay(r => r.TrafficMinutes):0} | {PerVisit(r => r.TrafficMinutes):0} |"
            );
            md.AppendLine(
                $"| Waiting | {PerDay(r => r.WaitMinutes):0} | {PerVisit(r => r.WaitMinutes):0} |"
            );
            md.AppendLine($"| Left unused at day end | {PerDay(r => r.MinutesLeftAtDayEnd):0} | |");
            md.AppendLine(
                $"\n**Late stops:** {runs.Sum(r => r.LateStopsAppeared)} appeared, {runs.Sum(r => r.LateStopsEntered)} entered."
            );

            var left = runs.SelectMany(r => r.LeftUnvisited)
                .GroupBy(kv => kv.Key)
                .Select(g => (reason: g.Key, n: g.Sum(kv => kv.Value)))
                .OrderByDescending(x => x.n)
                .ToList();
            if (left.Count == 0)
                return;
            md.AppendLine()
                .AppendLine(
                    $"**Offered but not entered when the day ended** ({left.Sum(x => x.n)} over {days} days):"
                )
                .AppendLine();
            foreach (var (reason, n) in left)
                md.AppendLine($"- {reason}: {n}");
            md.AppendLine()
                .AppendLine(
                    $"**Blocked by traffic:** {runs.Sum(r => r.BlockedByTraffic)} of those would have fit on clear roads."
                );
        }

        /// <summary>Credibility as run HP: where it drains, where it's restored, and how it trends by day.</summary>
        private static void CredibilityFlow(StringBuilder md, List<CampaignRecord> runs)
        {
            if (runs.All(r => r.CredibilityByDay.Count == 0))
                return;
            md.AppendLine().AppendLine("### Credibility (run HP)");
            md.AppendLine(
                "Average Credibility at the start of each day, over runs still alive that day (run count in brackets). "
                    + "A healthy run dips after losses and recovers at HQ. A steady slide means losses outpace heals."
            );

            var origins = runs.Select(r => r.Origin).Distinct().OrderBy(o => o).ToList();
            int days = runs.Max(r => r.CredibilityByDay.Count);
            md.AppendLine()
                .AppendLine($"| Day | {string.Join(" | ", origins)} |")
                .AppendLine($"|---:|{string.Concat(origins.Select(_ => "---:|"))}");
            for (int d = 0; d < days; d++)
                md.AppendLine(
                    $"| {d + 1} | "
                        + string.Join(
                            " | ",
                            origins.Select(o =>
                            {
                                var alive = runs.Where(r =>
                                        r.Origin == o && r.CredibilityByDay.Count > d
                                    )
                                    .ToList();
                                return alive.Count == 0
                                    ? "—"
                                    : $"{alive.Average(r => r.CredibilityByDay[d]):0} ({alive.Count})";
                            })
                        )
                        + " |"
                );

            static IEnumerable<(string source, int total, int times)> Sum(
                IEnumerable<Dictionary<string, (int total, int times)>> books
            ) =>
                books
                    .SelectMany(b => b)
                    .GroupBy(kv => kv.Key)
                    .Select(g => (g.Key, g.Sum(kv => kv.Value.total), g.Sum(kv => kv.Value.times)))
                    .OrderByDescending(x => x.Item2);

            var lost = Sum(runs.Select(r => r.CredibilityLost)).Take(10).ToList();
            if (lost.Count > 0)
            {
                md.AppendLine()
                    .AppendLine(
                        "**Biggest drains** (total Credibility lost, times it cost any, average per hit):"
                    )
                    .AppendLine();
                foreach (var (source, total, times) in lost)
                    md.AppendLine(
                        $"- {source}: {total} over {times}× (avg {(float)total / times:0.0})"
                    );
            }

            var gained = Sum(runs.Select(r => r.CredibilityGained)).Take(10).ToList();
            md.AppendLine()
                .AppendLine(
                    gained.Count == 0
                        ? "**Heals taken:** none — no run regained Credibility."
                        : "**Heals taken** (total Credibility regained, times taken, average per heal):"
                );
            if (gained.Count > 0)
            {
                md.AppendLine();
                foreach (var (source, total, times) in gained)
                    md.AppendLine(
                        $"- {source}: {total} over {times}× (avg {(float)total / times:0.0})"
                    );
            }
        }

        /// <summary>Does the run get stronger? Deck and Rares by day, wins by day, and the reward tiers earned.</summary>
        private static void Progression(
            StringBuilder md,
            List<CampaignRecord> runs,
            List<BattleRecord> battles
        )
        {
            if (runs.All(r => r.DeckByDay.Count == 0))
                return;
            md.AppendLine().AppendLine("### Progression");
            md.AppendLine(
                "Deck size and Rares at the start of each day (runs alive that day), and the campaign win rate on that "
                    + "day. Progression shows as decks and Rares growing while the win rate holds as fights get harder."
            );
            var origins = runs.Select(r => r.Origin).Distinct().OrderBy(o => o).ToList();
            var campaignFights = battles.Where(b => b.Context != "battle" && b.Day > 0).ToList();
            int days = runs.Max(r => r.DeckByDay.Count);
            md.AppendLine()
                .AppendLine(
                    $"| Day | {string.Join(" | ", origins.Select(o => o + " deck · Rares"))} | Campaign win rate |"
                )
                .AppendLine($"|---:|{string.Concat(origins.Select(_ => "---:|"))}---:|");
            for (int d = 0; d < days; d++)
            {
                var cells = origins.Select(o =>
                {
                    var alive = runs.Where(r => r.Origin == o && r.DeckByDay.Count > d).ToList();
                    return alive.Count == 0
                        ? "—"
                        : $"{alive.Average(r => r.DeckByDay[d]):0} · {alive.Average(r => r.RaresByDay[d]):0.0}";
                });
                var fights = campaignFights.Where(b => b.Day == d + 1).ToList();
                string winRate = fights.Count == 0 ? "—" : $"{Pct(Rate(fights))} of {fights.Count}";
                md.AppendLine($"| {d + 1} | {string.Join(" | ", cells)} | {winRate} |");
            }

            md.AppendLine().AppendLine("**Rewards earned per run** (averages):").AppendLine();
            md.AppendLine(
                    "| Bot | Origin | Battles won | Strong-pool offers | Landslide offers | Rares taken | Final deck |"
                )
                .AppendLine("|---|---|---:|---:|---:|---:|---:|");
            foreach (var g in runs.GroupBy(r => (r.Bot, r.Origin)))
                md.AppendLine(
                    $"| {g.Key.Bot} | {g.Key.Origin} | {g.Average(r => r.BattlesWon):0.0} | {g.Average(r => r.StrongOffers):0.0} | "
                        + $"{g.Average(r => r.LandslideOffers):0.0} | {g.Average(r => r.RaresTaken):0.0} | {g.Average(r => r.DeckSize):0} |"
                );
        }

        /// <summary>Boss debates: standalone results, the bundles the boss chose, and how campaign runs arrive and fare.</summary>
        private static void Bosses(
            StringBuilder md,
            List<BattleRecord> battles,
            List<CampaignRecord> runs
        )
        {
            var bossFights = battles.Where(b => !string.IsNullOrEmpty(b.Boss)).ToList();
            if (bossFights.Count == 0)
                return;
            md.AppendLine().AppendLine("## Bosses");
            var byRun = runs.ToDictionary(r => "campaign:" + r.Id);
            foreach (var boss in bossFights.GroupBy(b => b.Boss).OrderBy(g => g.Key))
            {
                md.AppendLine().AppendLine($"### {boss.Key}");
                var standalone = boss.Where(b => b.Context == "battle").ToList();
                if (standalone.Count > 0)
                {
                    md.AppendLine().AppendLine("Standalone (starter decks):").AppendLine();
                    foreach (
                        var g in standalone.GroupBy(b => b.Bot).OrderByDescending(g => Rate(g))
                    )
                        md.AppendLine(
                            $"- **{g.Key}**: {Pct(Rate(g))} over {g.Count()}, ends at {g.Average(b => b.FinalOpinion):0} Opinion, "
                                + $"took {g.Average(b => b.DamageToPlayer):0}"
                        );
                }

                var plans = boss.SelectMany(b => b.BossBundles)
                    .GroupBy(kv => kv.Key)
                    .Select(g => (name: g.Key, n: g.Sum(kv => kv.Value)))
                    .OrderByDescending(x => x.n)
                    .ToList();
                int planTotal = plans.Sum(p => p.n);
                if (planTotal > 0)
                    md.AppendLine()
                        .AppendLine(
                            "Bundles chosen: "
                                + string.Join(
                                    ", ",
                                    plans.Select(p => $"{p.name} {Pct((float)p.n / planTotal)}")
                                )
                                + ". A bundle that never shows up means its branch never fires."
                        );

                var campaign = boss.Where(b => b.Context != "battle").ToList();
                if (campaign.Count == 0)
                    continue;
                int OnDay(BattleRecord b, Func<CampaignRecord, List<int>> column)
                {
                    if (!byRun.TryGetValue(b.Context, out var run))
                        return 0;
                    var values = column(run);
                    return values.Count == 0 ? 0 : values[Math.Clamp(b.Day, 1, values.Count) - 1];
                }
                md.AppendLine()
                    .AppendLine("In campaign runs (the playthrough that reaches him):")
                    .AppendLine();
                md.AppendLine(
                        "| Bot | Origin | Runs | Reached him | Won | Credibility coming in | Deck coming in | Ends at Opinion |"
                    )
                    .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|");
                // Grouped by the campaign bot that owns the run (RandomRun fights as Tempo, so the battle bot won't do).
                foreach (
                    var g in campaign.GroupBy(b =>
                        (Bot: byRun.TryGetValue(b.Context, out var r) ? r.Bot : b.Bot, b.Origin)
                    )
                )
                {
                    var list = g.ToList();
                    var fought = new HashSet<string>(list.Select(b => b.Context));
                    var groupRuns = runs.Where(r => r.Origin == g.Key.Origin && r.Bot == g.Key.Bot)
                        .ToList();
                    md.AppendLine(
                        $"| {g.Key.Bot} | {g.Key.Origin} | {groupRuns.Count} | {fought.Count} | {Pct(Rate(list))} | "
                            + $"{list.Average(b => OnDay(b, r => r.CredibilityByDay)):0} | {list.Average(b => OnDay(b, r => r.DeckByDay)):0} | "
                            + $"{list.Average(b => b.FinalOpinion):0} |"
                    );
                }
            }
        }

        /// <summary>What cards do besides their own Opinion: shields, hits absorbed, energy and the plays it bought.</summary>
        /// <summary>Celebrity's Glamour: the tick against card Opinion, starved hands, and each card's net Glamour.</summary>
        private static void Glamour(StringBuilder md, List<BattleRecord> battles)
        {
            var glam = battles
                .Where(b =>
                    b.Snapshots.Any(s => s.Glamour > 0) || b.Plays.Any(p => p.GlamourDelta != 0)
                )
                .ToList();
            if (glam.Count == 0)
                return;
            md.AppendLine().AppendLine("## Glamour");
            md.AppendLine(
                "Battles where the player had any Glamour, per battle. **Tick** = Opinion the after-enemy-turn tick "
                    + "raised; **tick share** = the tick against all Opinion the cards pushed plus the tick. **Peak** = the "
                    + "biggest pile at a turn start. **Starved** = cards left in hand at turn end that energy could pay "
                    + "for but Glamour couldn't. **Shortfall** = Opinion lost to short Overpromise repayments. **Leaked** = enemy "
                    + "turns where a push got past Support; **stripped** = Glamour those hits took, per battle."
            );
            md.AppendLine()
                .AppendLine(
                    "| Bot | Origin | Battles | Won | Tick | Tick share | Peak | Starved | Shortfall | Leaked | Stripped |"
                )
                .AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            foreach (
                var g in glam.GroupBy(b => (b.Bot, b.Origin))
                    .OrderBy(g => g.Key.Origin)
                    .ThenBy(g => g.Key.Bot)
            )
            {
                int n = g.Count();
                float tick = g.Sum(b => b.GlamourTickOpinion);
                float pushed = g.Sum(b => b.Plays.Sum(p => Math.Max(0, p.OpinionDelta)));
                md.AppendLine(
                    $"| {g.Key.Bot} | {g.Key.Origin} | {n} | {Pct((float)g.Count(b => b.Win) / n)} | {tick / n:0.0} | "
                        + $"{Pct(tick / Math.Max(1f, tick + pushed))} | {g.Average(b => b.Snapshots.Select(s => s.Glamour).DefaultIfEmpty().Max()):0.0} | "
                        + $"{(float)g.Sum(b => b.GlamourStarved) / n:0.0} | {(float)g.Sum(b => b.ShortfallOpinion) / n:0.0} | "
                        + $"{Pct((float)g.Sum(b => b.LeakTurns) / Math.Max(1, g.Sum(b => b.EnemyTurns)))} | {(float)g.Sum(b => b.GlamourStripped) / n:0.0} |"
                );
            }

            var cards = glam.SelectMany(b => b.Plays)
                .GroupBy(p => p.Card)
                .Where(g => g.Any(p => p.GlamourDelta != 0))
                .OrderByDescending(g => g.Count())
                .ToList();
            if (cards.Count == 0)
                return;
            md.AppendLine()
                .AppendLine(
                    "**Glamour per card** (net per play: gains minus its cost and spends; **held** = the pile when played):"
                )
                .AppendLine()
                .AppendLine(
                    "| Card | Plays | Glamour per play | Held when played | Opinion per play | Opinion per Glamour spent |"
                )
                .AppendLine("|---|---:|---:|---:|---:|---:|");
            foreach (var g in cards.Take(30))
            {
                int n = g.Count();
                float spent = -g.Sum(p => Math.Min(0, p.GlamourDelta));
                float opinion = g.Sum(p => p.OpinionDelta);
                md.AppendLine(
                    $"| {Cell(g.Key)} | {n} | {(float)g.Sum(p => p.GlamourDelta) / n:+0.0;-0.0;0} | {g.Average(p => p.Glamour):0.0} | "
                        + $"{opinion / n:0.0} | {(spent > 0 ? (opinion / spent).ToString("0.0", CultureInfo.InvariantCulture) : "—")} |"
                );
            }
        }

        private static void Utility(StringBuilder md, List<BattleRecord> battles)
        {
            int Sum(Func<BattleRecord, Dictionary<string, int>> col, string card) =>
                battles.Sum(b => col(b).TryGetValue(card, out int v) ? v : 0);
            var cards = battles
                .SelectMany(b =>
                    b.SupportGained.Keys.Concat(b.EnergyGained.Keys).Concat(b.PassiveOpinion.Keys)
                )
                .Distinct()
                .Select(card =>
                    (
                        card,
                        plays: Math.Max(1, Sum(b => b.CardPlays, card)),
                        support: Sum(b => b.SupportGained, card),
                        prevented: Sum(b => b.DamagePrevented, card),
                        energy: Sum(b => b.EnergyGained, card),
                        enabled: Sum(b => b.CardsEnabled, card),
                        passive: Sum(b => b.PassiveOpinion, card)
                    )
                )
                .OrderByDescending(x => (float)(x.prevented + x.passive + 5 * x.enabled) / x.plays)
                .ToList();
            if (cards.Count == 0)
                return;
            md.AppendLine().AppendLine("## Utility");
            md.AppendLine(
                "What cards do besides their own Opinion, per play, including what their passives do later (a persistent "
                    + "Policy is played once, so its numbers are per battle). **Prevented** = its Support that absorbed an "
                    + "enemy hit; Support that expired unused counts as gained, not prevented. **Extra plays** = later cards "
                    + "paid for with the energy it gave. Ranked by prevented + passive Opinion + 5 per extra play, per play."
            );
            md.AppendLine()
                .AppendLine(
                    "| Card | Plays | Support gained | Prevented | Energy | Extra plays | Passive Opinion |"
                )
                .AppendLine("|---|---:|---:|---:|---:|---:|---:|");
            foreach (var x in cards.Take(30))
                md.AppendLine(
                    $"| {x.card} | {x.plays} | {(float)x.support / x.plays:0.0} | {(float)x.prevented / x.plays:0.0} | "
                        + $"{(float)x.energy / x.plays:0.0} | {(float)x.enabled / x.plays:0.00} | {(float)x.passive / x.plays:0.0} |"
                );
        }

        private static float Rate(IEnumerable<BattleRecord> rows)
        {
            var list = rows.ToList();
            return list.Count == 0 ? 0f : (float)list.Count(b => b.Win) / list.Count;
        }

        /// <summary>
        /// Wilson score interval for <paramref name="wins"/> out of <paramref name="total"/> at
        /// 95% confidence: where the true win rate plausibly lies. Unlike the plain ratio it stays
        /// honest at small samples — 3 of 3 gives roughly 44%–100%, not 100%.
        /// </summary>
        public static (float lo, float hi) Wilson(int wins, int total)
        {
            if (total <= 0)
                return (0f, 1f);
            const double z = 1.96;
            double p = (double)wins / total;
            double denom = 1 + z * z / total;
            double centre = p + z * z / (2 * total);
            double spread = z * Math.Sqrt(p * (1 - p) / total + z * z / (4.0 * total * total));
            return (
                (float)Math.Max(0, (centre - spread) / denom),
                (float)Math.Min(1, (centre + spread) / denom)
            );
        }

        private static (float lo, float hi) Wilson(IEnumerable<BattleRecord> rows)
        {
            var list = rows.ToList();
            return Wilson(list.Count(b => b.Win), list.Count);
        }

        private static string Range((float lo, float hi) b) => $"({Pct(b.lo)}–{Pct(b.hi)})";

        private static string Pct(float f) =>
            (f * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";

        private static string Cell(string s) => (s ?? "").Replace("|", "\\|").Replace("\n", " ");

        #endregion
    }
}
