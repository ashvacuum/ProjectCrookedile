using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay.Battle;

namespace Crookedile.EditorTools.Playtest
{
    /// <summary>
    /// A battle strategy. Deliberately dumb and cheap: each bot reads the board and the cards'
    /// own damage previews, never simulates ahead. The point is to find outliers across many
    /// runs, not to play well.
    /// </summary>
    public interface IBattleBot
    {
        string Name { get; }

        /// <summary>Hand index to play from <paramref name="playable"/>, or -1 to end the turn.</summary>
        int ChooseCard(BattleManager bm, List<int> playable, System.Random rng);

        /// <summary>Enemy index to focus before a play.</summary>
        int ChooseTarget(BattleManager bm, System.Random rng);

        List<CardData> AnswerChoice(CardChoiceRequest choice, System.Random rng);

        /// <summary>Whether this bot plays <paramref name="origin"/>; the runner skips the rest.</summary>
        bool Plays(OriginType origin) => true;
    }

    public static class BotMath
    {
        /// <summary>
        /// Rough worth of a card: its opinion preview where the effect has one, otherwise a flat
        /// 2 per effect. Good enough to rank a hand; not a balance number.
        /// </summary>
        public static int Value(CardData card)
        {
            int value = 0;
            if (card?.Effects == null)
                return 0;
            foreach (var effect in card.Effects)
                value +=
                    effect?.GetDamagePreview()?.Amount is int amount && amount > 0 ? amount : 2;
            return value;
        }

        public static int MostHostile(BattleManager bm)
        {
            int best = bm.FocusedEnemyIndex;
            int bestHostility = int.MinValue;
            for (int i = 0; i < bm.Enemies.Count; i++)
            {
                var e = bm.Enemies[i];
                if (e.IsDefeated || e.Stats.CurrentHostility <= bestHostility)
                    continue;
                best = i;
                bestHostility = e.Stats.CurrentHostility;
            }
            return best;
        }

        /// <summary>The living enemy closest to leaving the receptive side that an Aggravate can move, or -1.</summary>
        public static int EasiestToStir(IReadOnlyList<EnemyController> enemies)
        {
            int best = -1;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.IsDefeated || e.Stats.IsFanatic || !e.Stats.IsReceptive)
                    continue;
                if (best < 0 || Gap(e) < Gap(enemies[best]))
                    best = i;
            }
            return best;
        }

        // Hostility a receptive enemy is short of neutral.
        private static int Gap(EnemyController e) => -e.Stats.NeutralZone - e.Stats.CurrentHostility;

        /// <summary>
        /// Extra worth of a card's Aggravate in an echo chamber: what the heckles are about to take if it breaks the
        /// chamber, or its share of the way there. The heckles grow every turn the chamber stands, so this does too.
        /// </summary>
        public static int StirValue(IReadOnlyList<EnemyController> enemies, CardData card, int heckleDamage)
        {
            int raised = CardFacts.Aggravates(card);
            int target = raised > 0 ? EasiestToStir(enemies) : -1;
            if (target < 0)
                return 0;
            var stats = enemies[target].Stats;
            int gap = Gap(enemies[target]);
            int moved = stats.HostilityAfterGain(raised) - stats.CurrentHostility;
            return heckleDamage * System.Math.Clamp(moved, 0, gap) / gap;
        }

        public static int RandomLiving(BattleManager bm, System.Random rng)
        {
            var living = Enumerable
                .Range(0, bm.Enemies.Count)
                .Where(i => !bm.Enemies[i].IsDefeated)
                .ToList();
            return living.Count == 0 ? bm.FocusedEnemyIndex : living[rng.Next(living.Count)];
        }

        /// <summary>Picks exactly what a choice needs: the required count, or a random amount up to it.</summary>
        public static List<CardData> PickChoices(
            CardChoiceRequest choice,
            System.Random rng,
            bool best
        )
        {
            var pool = choice.Choices?.ToList() ?? new List<CardData>();
            int count = System.Math.Min(choice.RequiredCount, pool.Count);
            if (choice.AllowFewer)
                count = rng.Next(count + 1);
            var ordered = best
                ? pool.OrderByDescending(Value).ToList()
                : pool.OrderBy(_ => rng.Next()).ToList();
            return ordered.Take(count).ToList();
        }
    }

    /// <summary>
    /// Greedy, plus each class's new decision: the Celebrity ticks or spends (spends Glamour only
    /// above a held reserve unless a spent-this-turn payoff is in hand, then plays the payoff last;
    /// borrows only what it can repay; shields while a hit would strip Glamour), the Nepo Baby plays Allowance cards
    /// while charged, holds Owed cards while a discard from hand is playable and discards them first on Scry, the Faith
    /// Leader follows <see cref="ConvertBot"/>'s plan to convert and lead Fanatics, and
    /// any class sets up its Policies, plays Behind cards when Behind and Aggravates to break an echo chamber, more keenly the longer it
    /// stands. Without it a playtest shows basics-only play.
    /// </summary>
    public class ClassBot : IBattleBot
    {
        public string Name => "Class";

        /// <summary>Glamour kept back to tick each turn; spending only dips below it for big plays.</summary>
        private const int GlamourReserve = 3;

        // ponytail: the 2026-12-12 Actor run's average unprotected loss per enemy turn, not a read of
        // the enemies' intents. Sum the intents' pushes if the bot misjudges big or small hits.
        private const int ExpectedEnemyHit = 6;

        private int _target = -1;

        // The Faith Leader's conversion plan. It answers first; what it has no use for is scored like any card.
        private readonly ConvertBot _conversion = new ConvertBot();

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng)
        {
            if (playable.Count == 0)
                return -1;
            bool converts = bm.PlayerOrigin == OriginType.FaithLeader;
            if (converts && _conversion.Plan(bm, playable) is { } planned)
            {
                _target = planned >= 0 ? _conversion.ChooseTarget(bm, rng) : -1;
                return planned;
            }
            int best = -1;
            int bestScore = int.MinValue;
            foreach (int i in playable)
            {
                int score = Score(bm, bm.PlayerDeck.Hand[i]);
                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                }
            }
            if (bestScore <= 0)
                return -1;
            bool stirs = bm.IsEchoChamber && CardFacts.Aggravates(bm.PlayerDeck.Hand[best]) > 0;
            _target = stirs ? BotMath.EasiestToStir(bm.Enemies) : -1;
            if (converts)
                _conversion.Note(bm.PlayerDeck.Hand[best]);
            return best;
        }

        private int Score(BattleManager bm, CardData card)
        {
            // The conversion plan plays these once they do something.
            if (
                CardFacts.IsConversionPolicy(card)
                || CardFacts.NeedsFanatics(card)
                || CardFacts.MakesFanatic(card) && !CardFacts.IsAttackOrDefend(card)
                || CardFacts.ExtendsFanatics(card)
                || CardFacts.CommandsFanatics(card) && !CardFacts.IsAttackOrDefend(card)
            )
                return -1;
            // Guilt on its own waits for the conversion Policy: last pick until then.
            if (
                CardFacts.GuiltApplied(card) > 0
                && !CardFacts.IsAttackOrDefend(card)
                && bm.CardPrices.EnergyCost(card) > 0
            )
                return 1;
            if (!bm.IsPlayerBehind && CardFacts.OnlyWorksBehind(card))
                return -1;

            int score = BotMath.Value(card) + 1;
            var effects = CardFacts.Effects(card).ToList();
            var deck = bm.PlayerDeck;
            int glamour = bm.Celebrity.CurrentGlamour;

            // Tick or spend. A spent-this-turn payoff in hand lifts the reserve: spend freely, then
            // cash out with the payoff once nothing else in hand can spend.
            int glamourCost = bm.CardPrices.GlamourCost(card);
            bool payoffInHand = deck.Hand.Any(c => c != card && CardFacts.ScalesOnGlamourSpent(c));
            if (SpendsGlamour(bm, card))
                score += payoffInHand || glamour - glamourCost >= GlamourReserve ? 4 : -3;
            if (CardFacts.ScalesOnGlamourSpent(card))
            {
                // ponytail: keeps 1 energy back only by stopping spends at 1 energy left; plan the
                // whole turn's energy if the bot strands its payoff.
                bool moreToSpend =
                    glamour > 0
                    && bm.PlayerStats.CurrentActionPoints > 1
                    && deck.Hand.Any(c => c != card && SpendsGlamour(bm, c) && bm.CanPlayCard(c));
                return moreToSpend ? -1 : 3 * bm.Celebrity.SpentThisTurn; // nothing spent: hold it
            }
            if (effects.Any(e => e is OverpromiseGlamourEffect))
                score += bm.Celebrity.GlamourOwedTotal <= glamour ? 3 : -6;

            // Doubling a debt of nothing does nothing: hold it.
            if (CardFacts.OverpromisesWhatIsOwed(card) && bm.Celebrity.GlamourOwed == 0)
                return -1;

            // Lines first: what counts this turn's lines waits for every line, and line maker, still playable.
            int energy = bm.PlayerStats.CurrentActionPoints;
            bool CountsLines(CardData c) => c != card && CardFacts.CountsLinesThisTurn(c);
            if (CardFacts.CountsLinesThisTurn(card))
            {
                int after = energy - bm.CardPrices.EnergyCost(card);
                if (
                    deck.Hand.Any(c =>
                        c != card
                        && bm.CanPlayCard(c)
                        && (
                            CardFacts.IsLine(c)
                            || CardFacts.MakesLines(c)
                                && c.CardType != CardType.Policy
                                && bm.CardPrices.EnergyCost(c) <= after
                        )
                    )
                )
                    return -1;
                score += 3 * bm.Celebrity.LinesPlayedThisTurn;
                if (bm.Celebrity.LinesPlayedThisTurn == 0)
                    score -= 4;
            }
            else if (CardFacts.MakesLines(card) && deck.Hand.Any(CountsLines))
                score += 6;

            // ponytail: a Policy is worth setting up at any point; weigh the turns left if it stalls. One that pays per
            // Owed play is worth the Owed cards in the deck.
            if (card.CardType == CardType.Policy)
                score += CardFacts.PaysPerOwedPlay(card)
                    ? System.Math.Min(8, 2 * deck.AllCards.Count(c => c.IsOwed))
                    : 8;

            // Guard the pile: each enemy hit that lands strips Glamour, and one Support card stops about
            // one hit, so it is worth about that Glamour's tick until Support covers the expected loss.
            int strip = CelebrityConfig.Current.GlamourLostPerHit;
            if (
                strip > 0
                && glamour > 0
                && effects.Any(e => e is GainSupportEffect)
                && bm.CurrentSupport
                    < System.Math.Max(ExpectedEnemyHit, bm.OpinionLostLastEnemyTurn)
            )
                score += 3 * System.Math.Min(strip, glamour);

            // Allowance: play while charged, Top Up when cards ran low.
            if (card.BaseAllowance > 0)
                score += deck.Allowance.Left(card) * 2;
            if (effects.Any(e => e is TopUpEffect))
                score += deck
                    .Hand.Where(c => c.BaseAllowance > 0)
                    .Sum(c => deck.Allowance.Full(c) - deck.Allowance.Left(c));

            // Owed: a card that discards from hand plays these for free, so they wait while one is playable. Without
            // one they are ordinary cards: the end-of-turn discard doesn't play them, and Skim takes from the draw pile.
            bool Discards(CardData c) =>
                c != card
                && CardFacts.DiscardsFromHand(c)
                && (bm.IsPlayerBehind || !CardFacts.OnlyWorksBehind(c))
                && bm.CanPlayCard(c);
            bool discardFirst = deck.Hand.Any(Discards);
            if (card.IsOwed && discardFirst)
                return -1;
            if (CardFacts.DiscardsFromHand(card))
                score += 3 * deck.Hand.Count(c => c != card && (c.IsOwed || CardFacts.CountsDiscards(c)));

            // What counts this turn's discards (Spring Cleaning) waits for them.
            if (CardFacts.CountsDiscards(card))
            {
                if (discardFirst || deck.CardsDiscardedThisTurn == 0)
                    return -1;
                score += BotMath.Value(card) * (deck.CardsDiscardedThisTurn - 1);
            }

            if (bm.IsEchoChamber)
                score += BotMath.StirValue(bm.Enemies, card, bm.HeckleDamage);

            // Playing a Scandal gets it out of hand before the enemies latch onto it.
            if (card.Latch > 0)
                score += card.Latch * bm.Enemies.Count(Attacks);

            // Behind cards when Behind.
            if (bm.IsPlayerBehind && effects.OfType<IfContextValueEffect>().Any())
                score += 4;

            // Read counter intents: don't be the first card of a type an enemy shows it counters.
            if (!bm.WasCardTypePlayedThisTurn(card.CardType) && Countered(bm, card.CardType))
                score -= 8;
            return score;
        }

        private static bool Attacks(EnemyController e) =>
            !e.IsDefeated
            && e.CurrentIntent?.MoveType
                is EnemyMoveType.Attack
                    or EnemyMoveType.OffensiveBuff
                    or EnemyMoveType.DebuffAttack;

        private static bool Countered(BattleManager bm, CardType type) =>
            bm.Enemies.Any(e =>
                !e.IsDefeated
                && e.CurrentIntent != null
                && e.CurrentIntent.MoveType == EnemyMoveType.Counter
                && e.CurrentIntent.CounterCardType == type
            );

        private static bool SpendsGlamour(BattleManager bm, CardData card) =>
            bm.CardPrices.GlamourCost(card) > 0
            || CardFacts.Effects(card).Any(e => e is ConsumeGlamourForOpinionEffect);

        public int ChooseTarget(BattleManager bm, System.Random rng) =>
            _target >= 0 ? _target : BotMath.MostHostile(bm);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng)
        {
            bool discarding = c.Title != null && c.Title.ToLowerInvariant().Contains("discard");
            if (!discarding)
                return BotMath.PickChoices(c, rng, best: true);
            // Discard prompts (Scry, choose-to-discard): Owed cards first (they play themselves),
            // then junk, then the weakest.
            var pool = c.Choices?.ToList() ?? new List<CardData>();
            var ordered = pool.OrderByDescending(x => x.IsOwed)
                .ThenByDescending(x => x.IsJunk)
                .ThenBy(BotMath.Value)
                .ToList();
            int count = System.Math.Min(c.RequiredCount, pool.Count);
            if (c.AllowFewer)
                count = System.Math.Min(count, ordered.Count(x => x.IsOwed || x.IsJunk));
            return ordered.Take(count).ToList();
        }
    }

    /// <summary>Legal moves at random, and sometimes stops early. If this wins a fight, the fight is broken.</summary>
    public class RandomBot : IBattleBot
    {
        public string Name => "Random";

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng) =>
            playable.Count == 0 || rng.NextDouble() < 0.15
                ? -1
                : playable[rng.Next(playable.Count)];

        public int ChooseTarget(BattleManager bm, System.Random rng) =>
            BotMath.RandomLiving(bm, rng);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: false);
    }

    /// <summary>Plays the highest-value card it can afford, aiming at the most hostile enemy.</summary>
    public class GreedyBot : IBattleBot
    {
        public string Name => "Greedy";

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng) =>
            playable.Count == 0
                ? -1
                : playable.OrderByDescending(i => BotMath.Value(bm.PlayerDeck.Hand[i])).First();

        public int ChooseTarget(BattleManager bm, System.Random rng) => BotMath.MostHostile(bm);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: true);
    }

    /// <summary>Cheapest card first, until nothing is affordable — maximum cards per turn.</summary>
    public class TempoBot : IBattleBot
    {
        public string Name => "Tempo";

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng) =>
            playable.Count == 0
                ? -1
                : playable.OrderBy(i => bm.CardPrices.EnergyCost(bm.PlayerDeck.Hand[i])).First();

        public int ChooseTarget(BattleManager bm, System.Random rng) => BotMath.MostHostile(bm);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: true);
    }

    /// <summary>One card a turn, then passes. Finds wins that come from passives, stalls and the clock.</summary>
    public class HoarderBot : IBattleBot
    {
        public string Name => "Hoarder";

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng) =>
            playable.Count == 0 || bm.CardsPlayedThisTurn >= 1
                ? -1
                : playable.OrderByDescending(i => BotMath.Value(bm.PlayerDeck.Hand[i])).First();

        public int ChooseTarget(BattleManager bm, System.Random rng) => bm.FocusedEnemyIndex;

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: false);
    }

    /// <summary>
    /// Card scores learned from a previous run's card_plays.csv: Opinion per AP, per card, per
    /// target mood — the same numbers as the report's "Card scores by hostility". Opinion includes
    /// setup credit (the Fanatic follows a play set up), and each mood score is split again by
    /// whether Fanatics were following, so attacks rank higher once the room has followers.
    /// </summary>
    public class ScoreTable
    {
        private const int MinSamples = 5;

        private readonly Dictionary<
            (string card, Mood mood, bool fanatics),
            (int opinion, int ap, int n)
        > _byFanatics = new();
        private readonly Dictionary<
            (string card, Mood mood),
            (int opinion, int ap, int n)
        > _byMood = new();
        private readonly Dictionary<string, (int opinion, int ap, int n)> _overall = new();

        /// <summary>Where the scores came from, for the report header.</summary>
        public string Source { get; private set; } =
            "no previous run — fell back to damage previews";

        /// <summary>The newest Playtests/&lt;time&gt;/card_plays.csv, or an empty table when there is none.</summary>
        public static ScoreTable LoadLatest()
        {
            var table = new ScoreTable();
            string root = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath) ?? ".",
                "Playtests"
            );
            if (!System.IO.Directory.Exists(root))
                return table;
            string file = System
                .IO.Directory.GetDirectories(root)
                .OrderByDescending(d => d)
                .Select(d => System.IO.Path.Combine(d, "card_plays.csv"))
                .FirstOrDefault(System.IO.File.Exists);
            if (file != null)
                table.Load(file);
            return table;
        }

        private void Load(string file)
        {
            int rows = 0;
            var lines = System.IO.File.ReadLines(file).ToList();
            // Later columns by name: runs from before they existed have neither.
            var header = lines.Count > 0 ? SplitCsv(lines[0]) : new List<string>();
            int fanaticsCol = header.IndexOf("fanatics");
            int setupCol = header.IndexOf("setup_opinion");
            foreach (var line in lines.Skip(1))
            {
                var f = SplitCsv(line);
                // context,bot,origin,encounter,seed,turn,card,cost,target_mood,target_hostility,room_hostility,opinion_delta,...
                if (f.Count < 12 || f[1] == "Scored") // learn from the other bots, not from itself
                    continue;
                if (
                    !int.TryParse(f[7], out int cost)
                    || !int.TryParse(f[11], out int opinion)
                    || !System.Enum.TryParse(f[8], out Mood mood)
                )
                    continue;
                if (setupCol >= 0 && setupCol < f.Count && int.TryParse(f[setupCol], out int setup))
                    opinion += setup;
                int ap = System.Math.Max(1, cost);
                if (
                    fanaticsCol >= 0
                    && fanaticsCol < f.Count
                    && int.TryParse(f[fanaticsCol], out int fanatics)
                )
                    Add(_byFanatics, (f[6], mood, fanatics > 0), opinion, ap);
                Add(_byMood, (f[6], mood), opinion, ap);
                Add(_overall, f[6], opinion, ap);
                rows++;
            }
            Source =
                $"{rows} plays from {System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(file))}";
        }

        /// <summary>
        /// Expected Opinion per AP for <paramref name="card"/> into a target of <paramref name="mood"/>,
        /// with or without Fanatics following.
        /// </summary>
        public float Score(CardData card, int cost, Mood mood, bool fanatics)
        {
            if (
                _byFanatics.TryGetValue((card.CardName, mood, fanatics), out var f)
                && f.n >= MinSamples
            )
                return (float)f.opinion / f.ap;
            if (_byMood.TryGetValue((card.CardName, mood), out var m) && m.n >= MinSamples)
                return (float)m.opinion / m.ap;
            if (_overall.TryGetValue(card.CardName, out var o) && o.n >= MinSamples)
                return (float)o.opinion / o.ap;
            return (float)BotMath.Value(card) / System.Math.Max(1, cost); // never seen: trust its preview
        }

        private static void Add<TKey>(
            Dictionary<TKey, (int opinion, int ap, int n)> map,
            TKey key,
            int opinion,
            int ap
        )
        {
            var v = map.TryGetValue(key, out var x) ? x : default;
            map[key] = (v.opinion + opinion, v.ap + ap, v.n + 1);
        }

        private static List<string> SplitCsv(string line)
        {
            var fields = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else if (c == '"')
                        quoted = false;
                    else
                        sb.Append(c);
                }
                else if (c == '"')
                    quoted = true;
                else if (c == ',')
                {
                    fields.Add(sb.ToString());
                    sb.Clear();
                }
                else
                    sb.Append(c);
            }
            fields.Add(sb.ToString());
            return fields;
        }
    }

    /// <summary>
    /// Plays by the last run's card scores: every playable card against every living target, and
    /// the pair with the best expected Opinion per AP for that target's current mood wins. Its win
    /// rate against Greedy is the test of whether the scores mean anything.
    /// </summary>
    public class ScoredBot : IBattleBot
    {
        private ScoreTable _table;
        private int _target = -1;

        public string Name => "Scored";

        /// <summary>Loaded on first use, so opening the window doesn't read CSVs.</summary>
        public ScoreTable Table => _table ??= ScoreTable.LoadLatest();

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng)
        {
            _target = -1;
            float bestScore = float.NegativeInfinity;
            int bestCard = -1;
            bool fanatics = BattleHarness.FanaticCount(bm) > 0;
            foreach (int i in playable)
            {
                var card = bm.PlayerDeck.Hand[i];
                int cost = bm.CardPrices.EnergyCost(card);
                for (int t = 0; t < bm.Enemies.Count; t++)
                {
                    var enemy = bm.Enemies[t];
                    if (enemy.IsDefeated)
                        continue;
                    float score = Table.Score(card, cost, MoodOf(enemy), fanatics);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCard = i;
                        _target = t;
                    }
                }
            }
            // A card that historically loses Opinion is only worth it as setup; the bot can't tell,
            // so it keeps the AP rather than play a known loser.
            return bestScore < 0f ? -1 : bestCard;
        }

        public int ChooseTarget(BattleManager bm, System.Random rng) =>
            _target >= 0 ? _target : BotMath.MostHostile(bm);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: true);

        private static Mood MoodOf(EnemyController e) =>
            e.Stats.IsHostile ? Mood.Hostile
            : e.Stats.IsReceptive ? Mood.Receptive
            : Mood.Neutral;
    }

    /// <summary>
    /// Faith Leader only: plays the conversion build on purpose (core-design.md section 7). Gets the
    /// conversion Policy (Gospel) down, picks the cheapest enemy to convert and stacks Guilt on it,
    /// then leads its Fanatics with attacks, defends and command cards, extends a buff about to run
    /// out, and takes the quiet Silence turn when it has converted enough. Cards are recognised by
    /// their effects, not their names. Otherwise it plays like Greedy.
    /// ponytail: one plan, no lookahead; it never weighs converting against just pushing.
    /// </summary>
    public class ConvertBot : IBattleBot
    {
        public string Name => "Convert";

        public bool Plays(OriginType origin) => origin == OriginType.FaithLeader;

        private BattleManager _battle;
        private bool _engine; // a conversion Policy is in play this battle
        private int _turn = -1;
        private bool _attackedOrDefended; // this turn, so the quiet Silence turn is off
        private int _target = -1;

        public int ChooseCard(BattleManager bm, List<int> playable, System.Random rng)
        {
            if (Plan(bm, playable) is { } planned)
                return planned;
            // Otherwise play like Greedy.
            var hand = bm.PlayerDeck.Hand;
            int best = playable.OrderByDescending(i => BotMath.Value(hand[i])).First();
            Note(hand[best]);
            _target = BotMath.MostHostile(bm);
            return best;
        }

        /// <summary>Tells the plan a card it didn't choose is being played.</summary>
        public void Note(CardData card)
        {
            // ponytail: a Policy an ally puts in play (Megachurch Board) goes unseen; read the battle's passives if a
            // test hands out that ally often.
            if (CardFacts.IsConversionPolicy(card))
                _engine = true;
            if (CardFacts.IsAttackOrDefend(card))
                _attackedOrDefended = true;
        }

        /// <summary>
        /// The conversion plan's next card, -1 to end the turn, or null when it has no use for this hand.
        /// <see cref="ChooseTarget"/> then says who to play it on.
        /// </summary>
        public int? Plan(BattleManager bm, List<int> playable)
        {
            if (bm != _battle)
            {
                _battle = bm;
                _engine = false;
                _turn = -1;
            }
            if (bm.CurrentTurn != _turn)
            {
                _turn = bm.CurrentTurn;
                _attackedOrDefended = false;
            }
            _target = -1;
            if (playable.Count == 0)
                return -1;

            var hand = bm.PlayerDeck.Hand;
            var config = FaithLeaderConfig.Current;
            int Pick(int index, int target = -1)
            {
                _target = target;
                Note(hand[index]);
                return index;
            }
            bool hostileRoom =
                bm.Enemies.Count(e => !e.IsDefeated && e.Stats.IsHostile)
                > bm.Enemies.Count(e => !e.IsDefeated && e.Stats.IsReceptive);
            int First(System.Func<CardData, bool> match) =>
                playable
                    .Where(i => match(hand[i]) && (hostileRoom || !CardFacts.NeedsHostileRoom(hand[i])))
                    .OrderByDescending(i => BotMath.Value(hand[i]))
                    .DefaultIfEmpty(-1)
                    .First();

            // 1. The engine: without the Policy, Guilt never converts. A second copy adds nothing.
            int policy = _engine ? -1 : First(CardFacts.IsConversionPolicy);
            if (policy >= 0)
                return Pick(policy);

            int fanatics = BattleHarness.FanaticCount(bm);

            // Then the Policies that pay per conversion or per Fanatic.
            if (_engine || fanatics > 0)
            {
                int payoff = First(c => c.CardType == CardType.Policy && CardFacts.NeedsFanatics(c));
                if (payoff >= 0)
                    return Pick(payoff);
            }

            // 2. The quiet turn: enough conversions and no attack or defend yet, so Fanatics Silence.
            if (
                fanatics > 0
                && !_attackedOrDefended
                && bm.ConversionsThisTurn >= config.SilenceMinConversions
            )
            {
                int quiet = First(c => !CardFacts.IsAttackOrDefend(c));
                return quiet >= 0 ? Pick(quiet, ConvertTarget(bm)) : -1;
            }

            // 3. Keep followers following: extend a buff on its last turn.
            bool expiring = bm.Enemies.Any(e =>
                !e.IsDefeated && e.StatusEffects.GetStacks<FanaticStatus>() == 1
            );
            if (expiring)
            {
                int extend = First(CardFacts.ExtendsFanatics);
                if (extend >= 0)
                    return Pick(extend);
            }

            // 4. Finish a conversion this card can complete.
            int target = ConvertTarget(bm);
            if (_engine && target >= 0)
            {
                int need = GuiltNeeded(bm.Enemies[target], config);
                int finish = playable
                    .Where(i => CardFacts.GuiltApplied(hand[i]) >= need)
                    .OrderBy(i => bm.CardPrices.EnergyCost(hand[i]))
                    .DefaultIfEmpty(-1)
                    .First();
                if (finish >= 0)
                {
                    // What pays for this turn's conversions (Baptism by Fire) goes first, if both can be paid for.
                    int left = bm.PlayerStats.CurrentActionPoints - bm.CardPrices.EnergyCost(hand[finish]);
                    int before = First(c =>
                        c.CardType != CardType.Policy && CardFacts.NeedsFanatics(c) && bm.CardPrices.EnergyCost(c) <= left
                    );
                    return before >= 0 ? Pick(before) : Pick(finish, target);
                }
            }

            // Break an echo chamber once its heckles would take more than the best card here gains.
            if (bm.IsEchoChamber)
            {
                int Stir(int i) => BotMath.StirValue(bm.Enemies, hand[i], bm.HeckleDamage);
                int stir = playable.OrderByDescending(Stir).First();
                if (Stir(stir) > playable.Max(i => BotMath.Value(hand[i])))
                    return Pick(stir, BotMath.EasiestToStir(bm.Enemies));
            }

            // 5. Make a Fanatic directly where an enemy allows it, unless it would be gone before it follows anything.
            int FirstMaker(System.Func<CardData, bool> match) => First(c => match(c) && Follows(c));
            bool Follows(CardData maker)
            {
                int left = bm.PlayerStats.CurrentActionPoints - bm.CardPrices.EnergyCost(maker);
                return CardFacts.FanaticTurns(maker) > 1
                    || playable.Any(i =>
                        hand[i] != maker
                        && (CardFacts.IsAttackOrDefend(hand[i]) || CardFacts.CommandsFanatics(hand[i]))
                        && bm.CardPrices.EnergyCost(hand[i]) <= left
                    );
            }
            int receptive = Enumerable
                .Range(0, bm.Enemies.Count)
                .Where(i =>
                    !bm.Enemies[i].IsDefeated
                    && bm.Enemies[i].Stats.IsReceptive
                    && !bm.Enemies[i].StatusEffects.HasStatus<FanaticStatus>()
                )
                .DefaultIfEmpty(-1)
                .First();
            if (receptive >= 0)
            {
                int chosen = FirstMaker(c => CardFacts.MakesTargetFanatic(c) && CardFacts.NeedsReceptiveTarget(c));
                if (chosen >= 0)
                    return Pick(chosen, receptive);
            }
            // The angriest one is worth most where any enemy will do.
            int guilty = Enumerable
                .Range(0, bm.Enemies.Count)
                .Where(i => Takes(bm.Enemies[i]) && bm.Enemies[i].StatusEffects.HasStatus<GuiltStatus>())
                .DefaultIfEmpty(-1)
                .First();
            if (guilty >= 0)
            {
                int chosen = FirstMaker(CardFacts.MakesGuiltyFanatic);
                if (chosen >= 0)
                    return Pick(chosen, guilty);
            }
            int angriest = Enumerable
                .Range(0, bm.Enemies.Count)
                .Where(i => Takes(bm.Enemies[i]))
                .OrderByDescending(i => bm.Enemies[i].Stats.CurrentHostility)
                .DefaultIfEmpty(-1)
                .First();
            if (angriest >= 0)
            {
                int chosen = FirstMaker(c =>
                    CardFacts.MakesTargetFanatic(c)
                    && !CardFacts.NeedsReceptiveTarget(c)
                    && !CardFacts.MakesGuiltyFanatic(c)
                );
                if (chosen >= 0)
                    return Pick(chosen, angriest);
            }
            int unaimed = FirstMaker(c =>
                CardFacts.MakesFanatic(c)
                && !CardFacts.MakesTargetFanatic(c)
                && bm.Enemies.Any(e => Takes(e) && !(CardFacts.SparesHostile(c) && e.Stats.IsHostile))
            );
            if (unaimed >= 0)
                return Pick(unaimed);

            // 6. Lead the Fanatics: commands, then anything they copy.
            if (fanatics > 0)
            {
                int boost = First(CardFacts.BoostsPushes);
                if (boost >= 0)
                    return Pick(boost, BotMath.MostHostile(bm));
                int command = First(CardFacts.CommandsFanatics);
                if (command >= 0)
                    return Pick(command, BotMath.MostHostile(bm));
                int lead = First(CardFacts.IsAttackOrDefend);
                if (lead >= 0)
                    return Pick(lead, BotMath.MostHostile(bm));
            }

            // 7. Build toward the next conversion.
            if (_engine && target >= 0)
            {
                int stack = First(c => CardFacts.GuiltApplied(c) > 0);
                if (stack >= 0)
                    return Pick(stack, target);
            }

            return null;
        }

        // Living and not a Fanatic yet.
        private static bool Takes(EnemyController e) =>
            !e.IsDefeated
            && !e.StatusEffects.HasStatus<FanaticStatus>();

        public int ChooseTarget(BattleManager bm, System.Random rng) =>
            _target >= 0 ? _target : BotMath.MostHostile(bm);

        public List<CardData> AnswerChoice(CardChoiceRequest c, System.Random rng) =>
            BotMath.PickChoices(c, rng, best: true);

        /// <summary>The living, non-Hardened, non-Fanatic enemy that needs the least Guilt to convert; -1 if none.</summary>
        private static int ConvertTarget(BattleManager bm)
        {
            var config = FaithLeaderConfig.Current;
            int best = -1,
                bestNeed = int.MaxValue;
            for (int i = 0; i < bm.Enemies.Count; i++)
            {
                var e = bm.Enemies[i];
                if (
                    e.IsDefeated
                    || e.Stats.IsHardened
                    || e.StatusEffects.HasStatus<FanaticStatus>()
                )
                    continue;
                int need = GuiltNeeded(e, config);
                if (need < bestNeed)
                {
                    best = i;
                    bestNeed = need;
                }
            }
            return best;
        }

        private static int GuiltNeeded(EnemyController e, FaithLeaderConfig config) =>
            config.ConversionThreshold
            + e.StatusEffects.GetStacks<JadedStatus>()
            - e.StatusEffects.GetStacks<GuiltStatus>();
    }

    /// <summary>
    /// What a card does for the conversion build, read off its effects (nested ones and its passives
    /// included). Editor-only, so reading private fields by reflection is fine.
    /// </summary>
    public static class CardFacts
    {
        public static bool IsConversionPolicy(CardData card) =>
            card.CardType == CardType.Policy && Effects(card).Any(e => e is ConvertPacifiedEffect);

        /// <summary>Guilt (or any pacify status) the card applies at a fixed amount.</summary>
        public static int GuiltApplied(CardData card) =>
            Effects(card)
                .OfType<ApplyStatusBehaviorEffect>()
                .Where(e => Field<StatusBehavior>(e, "_behavior")?.CountsTowardPacify == true)
                .Sum(e => Field<int>(e, "_stacks"));

        /// <summary>
        /// Hostility the card itself adds to the enemy it is played on, less what it Soothes off the same enemy.
        /// </summary>
        // ponytail: fixed amounts printed directly on the card only; a conditional, scaled, delayed or random
        // Aggravate counts for nothing.
        public static int Aggravates(CardData card)
        {
            int total = 0;
            foreach (var effect in card.GetNewEffects())
            {
                int sign =
                    effect is ReduceHostilityEffect ? -1
                    : effect is RaiseTargetHostilityEffect or ShiftHostilityEffect or RaiseAllOpponentsHostilityEffect
                        ? 1
                    : 0;
                bool hitsTarget =
                    effect is RaiseAllOpponentsHostilityEffect
                    || Field<TargetType>(effect, "_target")
                        is TargetType.Opponent
                            or TargetType.AllOpponents
                            or TargetType.AllReceptive
                            or TargetType.Adjacent;
                if (
                    sign != 0
                    && hitsTarget
                    && Field<EffectContextValue>(effect, "_amountSource") == EffectContextValue.FixedAmount
                )
                    total += sign * Field<int>(effect, "_amount");
            }
            return total;
        }

        public static bool CommandsFanatics(CardData card) =>
            Effects(card).Any(e => e is FanaticsPushEffect || e is FanaticsSupportEffect || SpreadsFromFanatics(e))
            || ForEachFanatic(card).Any(inner => !AppliesFanatic(inner));

        private static bool SpreadsFromFanatics(BattleEffect e) =>
            e is SpreadStatusToNeighboursEffect && Field<StatusBehavior>(e, "_carrier") is FanaticStatus;

        /// <summary>Makes this turn's Fanatic pushes harder, so it goes before them (Holy Wrath).</summary>
        public static bool BoostsPushes(CardData card) =>
            card.CardType != CardType.Policy && Effects(card).Any(e => e is FanaticPushFlatBonusEffect);

        public static bool ExtendsFanatics(CardData card) =>
            ForEachFanatic(card).Any(AppliesFanatic);

        /// <summary>Scales on Glamour spent this turn (Last Impressions, Afterglow): a combo payoff.</summary>
        public static bool ScalesOnGlamourSpent(CardData card) =>
            Effects(card)
                .Any(e =>
                    Field<EffectContextValue>(e, "_amountSource")
                        is EffectContextValue.GlamourSpentThisTurn
                            or EffectContextValue.GlamourSpentThisTurnPer2
                );

        public static bool IsLine(CardData card) => card.HasTag(ReturnPlayedLinesEffect.LineTag);

        /// <summary>Puts lines in hand: adds one, or returns played ones.</summary>
        public static bool MakesLines(CardData card) =>
            Effects(card)
                .Any(e =>
                    e is ReturnPlayedLinesEffect
                    || e is AddCardToHandEffect && Field<CardData>(e, "_card") is { } made && IsLine(made)
                );

        /// <summary>Scales on lines played this turn (Broken Record, Ad Lib, Monologue).</summary>
        public static bool CountsLinesThisTurn(CardData card) =>
            Effects(card)
                .Any(e =>
                    Field<EffectContextValue>(e, "_perXSource") == EffectContextValue.LinesPlayedThisTurn
                    || Field<EffectContextValue>(e, "_amountSource") == EffectContextValue.LinesPlayedThisTurn
                );

        /// <summary>Borrows as much as is already owed (Double Down).</summary>
        public static bool OverpromisesWhatIsOwed(CardData card) =>
            Effects(card)
                .Any(e =>
                    e is OverpromiseGlamourEffect
                    && Field<EffectContextValue>(e, "_amountSource") == EffectContextValue.GlamourOwed
                );

        /// <summary>Applies Fanatic straight onto an enemy, outside any Fanatic loop and with no conversion needed.</summary>
        public static bool MakesFanatic(CardData card) =>
            !ExtendsFanatics(card) && !NeedsFanatics(card) && Effects(card).Any(AppliesFanatic);

        /// <summary>Turns the Fanatics this card makes will last.</summary>
        public static int FanaticTurns(CardData card) =>
            Effects(card).Where(AppliesFanatic).Select(e => Field<int>(e, "_stacks")).DefaultIfEmpty(0).Max();

        /// <summary>Makes the enemy it is played on a Fanatic (God's Chosen).</summary>
        public static bool MakesTargetFanatic(CardData card) =>
            MakesFanatic(card)
            && Effects(card).Any(e => AppliesFanatic(e) && Field<TargetType>(e, "_target") == TargetType.Opponent);

        /// <summary>Makes a guilty target a Fanatic and only Sways any other (Door to Door).</summary>
        public static bool MakesGuiltyFanatic(CardData card) =>
            MakesTargetFanatic(card)
            && Effects(card)
                .Any(e =>
                    e is IfContextValueEffect
                    && Field<EffectContextValue>(e, "_value") == EffectContextValue.TargetGuilt
                );

        /// <summary>Makes Fanatics of everyone but the Hostile enemies (Us or Nothing).</summary>
        public static bool SparesHostile(CardData card) =>
            Effects(card)
                .Any(e => AppliesFanatic(e) && Field<TargetType>(e, "_target") == TargetType.AllNonHostile);

        /// <summary>Only works on a receptive enemy (God's Chosen).</summary>
        public static bool NeedsReceptiveTarget(CardData card) =>
            card.GetNewEffects()
                ?.Any(e =>
                    e is HostilityGuardEffect
                    && Field<HostilityCondition>(e, "_condition") == HostilityCondition.TargetIsReceptive
                ) == true;

        /// <summary>Does nothing unless hostile enemies outnumber receptive ones (Us or Nothing).</summary>
        public static bool NeedsHostileRoom(CardData card) =>
            card.GetNewEffects()
                ?.Any(e =>
                    e is HostilityGuardEffect
                    && Field<HostilityCondition>(e, "_condition") == HostilityCondition.MoreHostileThanReceptive
                ) == true;

        /// <summary>Does nothing until an enemy converts or a Fanatic follows (Zealotry, Baptism by Fire, Fervor).</summary>
        public static bool NeedsFanatics(CardData card) =>
            HasTrigger<EnemyConvertedTrigger>(card)
            || HasTrigger<FanaticDisillusionedTrigger>(card)
            || card.CardType == CardType.Policy && Effects(card).Any(e => e is FanaticPushFlatBonusEffect)
            || Effects(card).Any(e => e is FanaticPushBonusEffect) && !Effects(card).Any(AppliesFanatic);

        /// <summary>Discards cards from hand, so it plays the Owed ones.</summary>
        public static bool DiscardsFromHand(CardData card) =>
            Effects(card).Any(e => e is ChooseToDiscardEffect || e is DiscardAnyEffect || e is RedrawHandEffect);

        /// <summary>Scales on the cards discarded this turn (Spring Cleaning).</summary>
        public static bool CountsDiscards(CardData card) =>
            Effects(card)
                .Any(e =>
                    Field<EffectContextValue>(e, "_perXSource") == EffectContextValue.CardsDiscardedThisTurn
                    || Field<EffectContextValue>(e, "_amountSource") == EffectContextValue.CardsDiscardedThisTurn
                );

        /// <summary>Pays for Owed cards playing themselves (Silver Spoon, Entitled, Expense It).</summary>
        public static bool PaysPerOwedPlay(CardData card) =>
            HasTrigger<OwedCardPlayedTrigger>(card) || Effects(card).Any(e => e is OwedPlaysUpgradedEffect);

        /// <summary>Does nothing at all unless the player is Behind (Blame the Help).</summary>
        public static bool OnlyWorksBehind(CardData card)
        {
            var effects = card.GetNewEffects();
            return effects != null
                && effects.Count > 0
                && effects.All(e =>
                    e is IfContextValueEffect
                    && Field<EffectContextValue>(e, "_value") == EffectContextValue.PlayerBehind
                    && !(Field<List<BattleEffect>>(e, "_else")?.Count > 0)
                );
        }

        /// <summary>Something Fanatics copy: the card pushes the meter or gains Support.</summary>
        public static bool IsAttackOrDefend(CardData card) =>
            Effects(card).Any(e => e is ApplyOpinionEffect || e is GainSupportEffect);

        private static bool AppliesFanatic(BattleEffect e) =>
            e is ApplyStatusBehaviorEffect
            && Field<StatusBehavior>(e, "_behavior") is FanaticStatus;

        private static IEnumerable<BattleEffect> ForEachFanatic(CardData card) =>
            Effects(card)
                .OfType<ForEachEnemyWithStatusEffect>()
                .Where(e => Field<StatusBehavior>(e, "_filterStatus") is FanaticStatus)
                .SelectMany(e =>
                    Field<List<BattleEffect>>(e, "_effects") ?? new List<BattleEffect>()
                );

        /// <summary>Every effect on the card's current side, its passives' effects, and every effect nested inside those.</summary>
        public static IEnumerable<BattleEffect> Effects(CardData card) => Parts(card).OfType<BattleEffect>();

        /// <summary>Whether one of the card's passives, or one it grants, fires on this trigger.</summary>
        private static bool HasTrigger<T>(CardData card) =>
            Parts(card).OfType<BattlePassive>().Any(p => Field<object>(p, "_trigger") is T);

        // The card's effects and passives, and every one nested inside those.
        private static List<object> Parts(CardData card)
        {
            var found = new List<object>();
            if (card == null)
                return found;
            var roots = new List<object>();
            var effects =
                card.IsUpgraded && card.UpgradedEffects?.Count > 0
                    ? card.UpgradedEffects
                    : card.Effects;
            if (effects != null)
                roots.AddRange(effects);
            if (card.GetPassives() != null)
                roots.AddRange(card.GetPassives());
            foreach (var root in roots)
                Walk(root, found, 0);
            return found;
        }

        private static void Walk(object node, List<object> found, int depth)
        {
            if (node == null || depth > 8)
                return;
            if (node is BattleEffect || node is BattlePassive)
                found.Add(node);
            for (
                var type = node.GetType();
                type != null && type != typeof(object);
                type = type.BaseType
            )
                foreach (
                    var f in type.GetFields(
                        BindingFlags.Instance
                            | BindingFlags.NonPublic
                            | BindingFlags.Public
                            | BindingFlags.DeclaredOnly
                    )
                )
                {
                    object value = f.GetValue(node);
                    if (value is BattleEffect || value is BattlePassive)
                        Walk(value, found, depth + 1);
                    else if (value is System.Collections.IEnumerable list && !(value is string))
                        foreach (var item in list)
                            if (item is BattleEffect || item is BattlePassive)
                                Walk(item, found, depth + 1);
                }
        }

        private static T Field<T>(object target, string name)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var f = type.GetField(
                    name,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
                );
                if (f != null)
                    return f.GetValue(target) is T value ? value : default;
            }
            return default;
        }
    }

    /// <summary>Greedy's map and event choices, but takes the conversion build's cards as rewards and fights with <see cref="ConvertBot"/>.</summary>
    public class ConvertCampaignBot : ICampaignBot
    {
        private readonly GreedyCampaignBot _greedy;

        public ConvertCampaignBot(PollPlan plan = null) => _greedy = new GreedyCampaignBot(plan);

        public string Name => "ConvertRun";
        public IBattleBot BattleBot { get; } = new ConvertBot();

        public bool Plays(OriginType origin) => origin == OriginType.FaithLeader;

        public EncounterData ChooseLocation(
            RunState s,
            List<EncounterData> enterable,
            System.Random rng
        ) => _greedy.ChooseLocation(s, enterable, rng);

        public EventOption ChooseOption(
            RunState s,
            List<EventOption> available,
            System.Random rng
        ) => _greedy.ChooseOption(s, available, rng);

        /// <summary>The engine first, then cards that convert or lead, then Greedy's pick.</summary>
        public CardData ChooseReward(List<CardData> offers, System.Random rng)
        {
            int Rank(CardData c) =>
                CardFacts.IsConversionPolicy(c) ? 4
                : CardFacts.GuiltApplied(c) > 0 ? 3
                : CardFacts.CommandsFanatics(c) || CardFacts.ExtendsFanatics(c) ? 2
                : 0;
            var best = offers.OrderByDescending(Rank).FirstOrDefault();
            return best != null && Rank(best) > 0 ? best : _greedy.ChooseReward(offers, rng);
        }

        public CardData ChooseFromDeck(
            List<CardData> candidates,
            RunState.CardChoiceKind kind,
            System.Random rng
        ) => _greedy.ChooseFromDeck(candidates, kind, rng);

        public ShopBuy ChooseBuy(RunState s, List<ShopBuy> affordable, System.Random rng) =>
            _greedy.ChooseBuy(s, affordable, rng);

        public PollSpend? ChoosePollSpend(RunState s, EncounterData next, List<PollSpend> open, System.Random rng) =>
            _greedy.ChoosePollSpend(s, next, open, rng);

        public DirtyMove ChooseDirtyMove(RunState s, List<DirtyMove> open, System.Random rng) =>
            _greedy.ChooseDirtyMove(s, open, rng);
    }

    /// <summary>A way to raise a district's Poll Rating from the map.</summary>
    public enum PollSpend
    {
        Ads, // in the next fight's district
        CommunityWork, // in the district the player is in
    }

    public enum ShopBuyKind
    {
        Card, // one of the stall's cards
        Ally, // hired from the ally counter
        Removal, // the shredder
        Service, // an authored offer
    }

    /// <summary>One thing the open shop has in stock.</summary>
    public class ShopBuy
    {
        public ShopBuyKind Kind;
        public string Name; // groups the report's rows: stock that differs only in what was rolled shares one
        public int Price;
        public CardData Card;
        public int Slot; // Card's index in RunState.ShopCards
        public AllyData Ally;
        public ShopOffer Offer;
    }

    /// <summary>A campaign strategy: which location, which option, which reward. Fights with <see cref="BattleBot"/>.</summary>
    public interface ICampaignBot
    {
        string Name { get; }
        IBattleBot BattleBot { get; }

        /// <summary>Where to go next from <paramref name="enterable"/>, or null to end the day.</summary>
        EncounterData ChooseLocation(
            RunState state,
            List<EncounterData> enterable,
            System.Random rng
        );

        EventOption ChooseOption(RunState state, List<EventOption> available, System.Random rng);

        /// <summary>What to tell someone holding the bot up over its Scandals.</summary>
        EventOption AnswerShakedown(RunState state, List<EventOption> available, System.Random rng) =>
            ChooseOption(state, available, rng);

        /// <summary>A reward card, or null to skip.</summary>
        CardData ChooseReward(List<CardData> offers, System.Random rng);

        /// <summary>The deck card to upgrade or remove.</summary>
        CardData ChooseFromDeck(
            List<CardData> candidates,
            RunState.CardChoiceKind kind,
            System.Random rng
        );

        /// <summary>What to buy next in the open shop, or null to leave. Asked again after each purchase.</summary>
        ShopBuy ChooseBuy(RunState state, List<ShopBuy> affordable, System.Random rng);

        /// <summary>
        /// What to spend on Poll Rating before heading to <paramref name="next"/> (null or HQ: the day is about to
        /// end), or null to go. Asked again after each; <paramref name="open"/> is never empty.
        /// </summary>
        PollSpend? ChoosePollSpend(RunState state, EncounterData next, List<PollSpend> open, System.Random rng);

        /// <summary>
        /// A dirty move to do where the bot stands, or null for none. Asked again after each; <paramref name="open"/>
        /// is never empty.
        /// </summary>
        DirtyMove ChooseDirtyMove(RunState state, List<DirtyMove> open, System.Random rng);

        /// <summary>
        /// Whether to skip a debate it has fixed. It keeps the skip for the late week, when debates start ending runs, or
        /// for low Credibility. An elite is fought for its ally unless Credibility is low.
        /// </summary>
        bool SkipsDebate(RunState state, BattleEncounterData debate) =>
            state.Credibility * 2 < state.MaxCredibility || (state.Day >= 4 && !debate.IsElite);

        /// <summary>Whether this bot plays <paramref name="origin"/>; the runner skips the rest.</summary>
        bool Plays(OriginType origin) => true;
    }

    /// <summary>Wanders: random places, random answers, random rewards.</summary>
    public class RandomCampaignBot : ICampaignBot
    {
        public string Name => "RandomRun";
        public IBattleBot BattleBot { get; } = new TempoBot();

        public EncounterData ChooseLocation(
            RunState s,
            List<EncounterData> enterable,
            System.Random rng
        ) =>
            enterable.Count == 0 || rng.NextDouble() < 0.1
                ? null
                : enterable[rng.Next(enterable.Count)];

        public EventOption ChooseOption(
            RunState s,
            List<EventOption> available,
            System.Random rng
        ) => available[rng.Next(available.Count)];

        public CardData ChooseReward(List<CardData> offers, System.Random rng) =>
            offers.Count == 0 || rng.NextDouble() < 0.2 ? null : offers[rng.Next(offers.Count)];

        public CardData ChooseFromDeck(
            List<CardData> candidates,
            RunState.CardChoiceKind kind,
            System.Random rng
        ) => candidates[rng.Next(candidates.Count)];

        public ShopBuy ChooseBuy(RunState s, List<ShopBuy> affordable, System.Random rng) =>
            affordable.Count == 0 || rng.NextDouble() < 0.3
                ? null
                : affordable[rng.Next(affordable.Count)];

        public PollSpend? ChoosePollSpend(RunState s, EncounterData next, List<PollSpend> open, System.Random rng) =>
            rng.NextDouble() < 0.7 ? null : open[rng.Next(open.Count)];

        public DirtyMove ChooseDirtyMove(RunState s, List<DirtyMove> open, System.Random rng) =>
            rng.NextDouble() < 0.9 ? null : open[rng.Next(open.Count)];
    }

    /// <summary>
    /// Min-maxes the meta economy: takes whichever option its outcome score likes best, fills
    /// the day with the cheapest visits, and always takes the strongest reward. Finds the
    /// exploits a player would find.
    /// </summary>
    /// <summary>The greedy campaign strategy, fighting with <see cref="ClassBot"/>.</summary>
    public class ClassCampaignBot : GreedyCampaignBot
    {
        public ClassCampaignBot(PollPlan plan = null)
            : base(plan)
        {
            _draftsForBuild = (plan ?? new PollPlan()).DraftForBuild;
        }

        private readonly bool _draftsForBuild;

        /// <summary>Owed or Guilt cards it wants in the deck before the cards that pay for them.</summary>
        private const int FuelWanted = 4;

        public override string Name => "ClassRun";
        public override IBattleBot BattleBot { get; } = new ClassBot();

        /// <summary>
        /// Drafts for the pillar its deck leans on: a key card first, then what its payoffs run on (Owed or Guilt cards),
        /// then any other card of it, the best rarity first. It passes on cards that need Fanatics it can't make.
        /// With no build yet, a key card of any pillar starts one. Otherwise it drafts the Celebrity's combo: a
        /// spent-this-turn payoff first, then Glamour spenders, then Greedy's pick. BotMath.Value can't see a card that
        /// scales on Glamour spent.
        /// </summary>
        public override CardData ChooseReward(List<CardData> offers, System.Random rng)
        {
            var builds =
                _draftsForBuild && PillarConfig.Current != null
                    ? PillarConfig.Current.LeadingIn(RunState.Current)
                    : new List<Pillar>();
            var deck = RunState.Current?.Deck ?? new List<CardData>();
            bool Held(CardData c) => deck.Exists(d => d.ID == c.ID);
            bool engine = deck.Exists(CardFacts.IsConversionPolicy);
            // A card that needs Fanatics is dead until the deck can make one.
            bool Dead(CardData c) =>
                CardFacts.NeedsFanatics(c) && !engine && !deck.Exists(CardFacts.MakesFanatic);
            // What the build's payoffs run on, until the deck has enough of it.
            bool Fuel(CardData c) =>
                c.IsOwed && deck.Count(d => d.IsOwed) < FuelWanted
                || engine
                    && CardFacts.GuiltApplied(c) > 0
                    && deck.Count(d => CardFacts.GuiltApplied(d) > 0) < FuelWanted;
            int Fit(CardData c)
            {
                bool spare = c.CardType == CardType.Policy && Held(c);
                if (Dead(c))
                    return 0;
                // By ID: an upgraded card is an instance of its own.
                if (!spare && builds.Exists(b => b.KeyCards.Any(key => key.ID == c.ID)))
                    return 3;
                if (builds.Count != 1 || !builds[0].Cards.Any(card => card.ID == c.ID))
                    return 0;
                return Fuel(c) ? 2 : 1;
            }
            // Key cards of several builds tie while there is no build yet; the draw decides, so every build gets tested.
            var fitting = offers
                .Where(c => Fit(c) > 0)
                .OrderByDescending(Fit)
                .ThenByDescending(c => c.Rarity)
                .ThenByDescending(c => builds.Count == 1 ? BotMath.Value(c) : 0)
                .ThenBy(_ => rng.Next())
                .FirstOrDefault();
            if (fitting != null)
                return fitting;

            int Rank(CardData c) =>
                CardFacts.ScalesOnGlamourSpent(c) ? 2
                : CardFacts.Effects(c).Any(e => e is ConsumeGlamourForOpinionEffect) ? 1
                : 0;
            var best = offers.OrderByDescending(Rank).FirstOrDefault();
            return best != null && Rank(best) > 0 ? best : base.ChooseReward(offers, rng);
        }
    }

    /// <summary>How a careful bot spends on Poll Ratings.</summary>
    [System.Serializable]
    public class PollPlan
    {
        /// <summary>Funds an ad never dips into. The default is about one shop visit's cheaper buys.</summary>
        public int FundsKept = 100000;

        /// <summary>The dearest ad it buys. At the day's first price, it runs one ad a day in a district.</summary>
        public int MostPerAd = int.MaxValue;

        /// <summary>Does community work before anything else while it can be the day's investment, not only with leftover hours.</summary>
        public bool InvestFirst;

        /// <summary>
        /// Plays dirty from the map and takes event options that add a Scandal, while its deck holds fewer than
        /// <see cref="MostScandals"/>. Off: it refuses every Scandal it can.
        /// </summary>
        public bool PlayDirty;

        /// <summary>Scandals in the deck at which a bot that plays dirty stops.</summary>
        public int MostScandals = 3;

        /// <summary>Drafts for the pillar its deck leans on, in clean and dirty runs alike. Off: it takes the biggest printed number.</summary>
        public bool DraftForBuild = true;

        /// <summary>
        /// The one dirty move it does, by name, to measure what that move is worth; it then refuses Scandals from events.
        /// Empty: any.
        /// </summary>
        public string OnlyMove = "";

        /// <summary>
        /// What a blackmailer's story breaking is worth to it, in <see cref="PollPlan"/> points where one point is
        /// ₱10,000 of hush money. A big number either way makes it always, or never, let the story run.
        /// </summary>
        public float StoryWorth = -2f;
    }

    public class GreedyCampaignBot : ICampaignBot
    {
        private readonly PollPlan _plan;

        public GreedyCampaignBot(PollPlan plan = null) => _plan = plan ?? new PollPlan();

        public virtual string Name => "GreedyRun";
        public virtual IBattleBot BattleBot { get; } = new GreedyBot();

        public EncounterData ChooseLocation(
            RunState s,
            List<EncounterData> enterable,
            System.Random rng
        )
        {
            // HQ ends the day, so it is the last resort; otherwise the shortest visit first,
            // which fits the most encounters into the hour budget.
            var real = enterable.Where(e => e.DurationMinutes > 0).ToList();
            if (real.Count == 0)
                return null;
            return real.OrderBy(e => s.PlanVisit(e).FinishMinute).ThenBy(_ => rng.Next()).First();
        }

        public EventOption ChooseOption(
            RunState s,
            List<EventOption> available,
            System.Random rng
        ) =>
            available
                .OrderByDescending(o => o.Outcomes.Sum(x => Score(x, s)))
                .ThenBy(_ => rng.Next())
                .First();

        /// <summary>The least costly way out: Funds count for little here, as a bot playing dirty ends its run with plenty.</summary>
        public EventOption AnswerShakedown(RunState s, List<EventOption> available, System.Random rng) =>
            available
                .OrderByDescending(o => o.Outcomes.Sum(x => ShakedownWorth(x, s)))
                .ThenBy(_ => rng.Next())
                .First();

        private float ShakedownWorth(RunOutcome outcome, RunState s) =>
            outcome switch
            {
                PayHushMoneyOutcome pay => -pay.PriceIn(s) / 10_000f,
                LosePollRatingOutcome here => -0.8f * here.Amount,
                LosePollRatingEverywhereOutcome everywhere => -3f * everywhere.Amount,
                LoseBlackmailingAllyOutcome => -AllyWorth,
                BreakStoryOutcome => _plan.StoryWorth,
                NextBattleCardOutcome => -2f,
                AddFavorOutcome => -4f,
                CoinFlipOutcome flip => flip.SuccessChance * flip.OnSuccess.Sum(x => ShakedownWorth(x, s))
                    + (1f - flip.SuccessChance) * flip.OnFailure.Sum(x => ShakedownWorth(x, s)),
                _ => Score(outcome, s),
            };

        public virtual CardData ChooseReward(List<CardData> offers, System.Random rng) =>
            offers
                .OrderByDescending(BotMath.Value)
                .ThenByDescending(c => c.Rarity)
                .FirstOrDefault();

        /// <summary>Upgrades its strongest card. Removes a Scandal, else its weakest starter, else its weakest card.</summary>
        public CardData ChooseFromDeck(
            List<CardData> candidates,
            RunState.CardChoiceKind kind,
            System.Random rng
        ) =>
            kind == RunState.CardChoiceKind.Upgrade
                ? candidates.OrderByDescending(BotMath.Value).First()
                : candidates
                    // A tied card takes another with it: keep both while there is anything else to lose.
                    .OrderBy(c => RunState.Current?.TiedTo(c) != null)
                    .ThenByDescending(c => c.CardType == CardType.Scandal)
                    .ThenByDescending(c => c.IsStarterCard)
                    .ThenBy(BotMath.Value)
                    .First();

        /// <summary>
        /// The most useful thing it can pay for, until nothing left is worth having: at most one stall card
        /// a visit, the one it would draft, and never a Basic, which any win gives away.
        /// </summary>
        // ponytail: spends as it goes and never saves for a dearer item at a later shop; plan ahead if
        // prices are ever tuned around saving up.
        public ShopBuy ChooseBuy(RunState s, List<ShopBuy> affordable, System.Random rng)
        {
            var drafted = s.ShopCards.Contains(null)
                ? null
                : ChooseReward(
                    affordable
                        .Where(b => b.Kind == ShopBuyKind.Card && b.Card.Rarity != CardRarity.Basic)
                        .Select(b => b.Card)
                        .ToList(),
                    rng
                );
            float Worth(ShopBuy buy) =>
                buy.Kind switch
                {
                    ShopBuyKind.Ally => AllyWorth,
                    ShopBuyKind.Removal => RemovalWorth,
                    ShopBuyKind.Card => buy.Card != drafted ? 0f
                        : buy.Card.Rarity >= CardRarity.Rare ? CardWorth + 1f
                        : CardWorth,
                    _ => buy.Offer.Outcomes.Sum(o => Score(o, s)),
                };
            return affordable
                .Where(b => Worth(b) > 0f)
                .OrderByDescending(Worth)
                .ThenBy(b => b.Price)
                .ThenBy(_ => rng.Next())
                .FirstOrDefault();
        }

        /// <summary>
        /// Ads while they still raise the start of the fight it is walking into and fit its <see cref="PollPlan"/>;
        /// community work with hours nothing else could use, or in the boss's own district.
        /// </summary>
        // ponytail: gives up a visit for community work only when told to invest first, and never buys an ad for tomorrow's fight. Weigh those if a
        // rival's ads ever make a district worth defending.
        public PollSpend? ChoosePollSpend(RunState s, EncounterData next, List<PollSpend> open, System.Random rng)
        {
            bool invests = open.Contains(PollSpend.CommunityWork) && s.CanInvestIn(s.CurrentDistrict);
            if (_plan.InvestFirst && invests)
                return PollSpend.CommunityWork;
            var cap = OutreachConfig.Current.StartingOpinionCap;
            if (next is BattleEncounterData fight)
            {
                if (s.OpinionFromPollRating(fight) >= cap.For(fight))
                    return null;
                if (fight.IsBoss && s.DistrictOf(fight) == s.CurrentDistrict && open.Contains(PollSpend.CommunityWork))
                    return PollSpend.CommunityWork;
                int price = s.AdPrice(s.DistrictOf(fight));
                return open.Contains(PollSpend.Ads) && price <= _plan.MostPerAd && s.Funds - price >= _plan.FundsKept
                    ? PollSpend.Ads
                    : null;
            }
            bool dayIsDone = next is null or EventEncounterData { EndsDay: true };
            return
                dayIsDone
                && open.Contains(PollSpend.CommunityWork)
                && (invests || s.OpinionFromPollRating(s.CurrentDistrict).Standard < cap.Standard)
                ? PollSpend.CommunityWork
                : null;
        }

        private bool TakesScandals(RunState s) => _plan.PlayDirty && s.ScandalCount < _plan.MostScandals;

        private bool TakesBribes(RunState s) => TakesScandals(s) && string.IsNullOrEmpty(_plan.OnlyMove);

        /// <summary>Free money whenever it is open; votes while they still raise a start here and the price fits its plan.</summary>
        public DirtyMove ChooseDirtyMove(RunState s, List<DirtyMove> open, System.Random rng)
        {
            if (!TakesScandals(s))
                return null;
            bool votesHelp =
                s.OpinionFromPollRating(s.CurrentDistrict).Standard < OutreachConfig.Current.StartingOpinionCap.Standard;
            // Capped, or a shakedown's cash would always beat a card or an ally.
            float Worth(DirtyMove move) => move.Outcomes.Sum(outcome =>
                outcome switch
                {
                    GainCardOutcome or GainTiedScandalOutcome => 0f,
                    StartTrollFarmOutcome or GainBoughtPollRatingOutcome => votesHelp ? 5f : 0f,
                    _ => System.Math.Min(Score(outcome, s), AllyWorth),
                }
            );
            return open.Where(move => move.Price == 0 || s.Funds - move.Price >= _plan.FundsKept)
                .Where(move => Worth(move) > 0f)
                .Where(move => string.IsNullOrEmpty(_plan.OnlyMove) || move.Name == _plan.OnlyMove)
                .OrderByDescending(Worth)
                .ThenBy(_ => rng.Next())
                .FirstOrDefault();
        }

        // What an outcome or a shop's stock is worth to the bot, on one scale.
        private const float AllyWorth = 12f;
        private const float CardWorth = 6f;
        private const float RemovalWorth = 5f;

        /// <summary>How much the bot likes an outcome. Reads private amounts; editor-only, so reflection is fine.</summary>
        private float Score(RunOutcome outcome, RunState s)
        {
            object Field(string name) =>
                outcome
                    .GetType()
                    .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.GetValue(outcome);
            int Amount() => Field("_amount") is int a ? a : 0;

            // Credibility is the run's HP: a heal is worth its points once losses have cut into it,
            // and nothing at the cap; a loss always costs its points. Percent changes scale off the
            // starting value.
            int baseline = OriginDatabase.Shared?.GetCampaignStart(s.Origin).credibility ?? 0;
            float need = s.MaxCredibility <= 0 || s.Credibility < s.MaxCredibility ? 1f : 0f;
            float Cred(float delta) => delta < 0f ? delta : delta * need;
            return outcome switch
            {
                AdjustFundsOutcome => Amount() / 2000f,
                AdjustCredibilityOutcome => Cred(Amount()),
                AdjustCredibilityPercentOutcome => Cred(
                    (Field("_percent") is float p ? p : 0f) / 100f * baseline
                ),
                GainCardOutcome { Card: { CardType: CardType.Scandal } } => TakesBribes(s) ? -CardWorth : -1000f,
                GainCardOutcome or GainRandomCardOutcome or GainCardFromPoolOutcome or OfferCardsOutcome => CardWorth,
                GainTiedScandalOutcome => TakesBribes(s) ? -2f * CardWorth : -1000f,
                OfferKeyCardsOutcome => 1.5f * CardWorth,
                OfferKeyAlliesOutcome => AllyWorth,
                FixDebateOutcome => 10f,
                UpgradeRandomCardOutcome or UpgradeChosenCardOutcome => 8f,
                RemoveChosenCardOutcome => RemovalWorth,
                RecruitAllyOutcome or OfferAlliesOutcome => AllyWorth,
                NextBattleHostilityOutcome => -3f * Amount(),
                SpendTimeOutcome => -4f,
                // ponytail: a fight is worth its card reward, ignoring the chance of losing it; weigh
                // in the bot's win rate on that encounter if the bots start walking into fights they lose.
                GoToEncounterOutcome go => go.Target is BattleEncounterData ? 6f : 0f,
                _ => 0f,
            };
        }
    }
}
