# Playtest results

> **Kind:** Tracking · **Status:** Living · **Updated:** 2026-12-15
>
> **Summary:** Recorded playtest-bot baselines, newest first, so balance changes have something to compare against. Each entry names its run folder, commit, coverage and the outliers it raised.
>
> **Source of truth:** the run folders under `Playtests/` · **Related:** [`core-design.md`](core-design.md) · [`faith-leader-class.md`](faith-leader-class.md) · [`nepo-baby-class.md`](nepo-baby-class.md) · [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md)

## 2026-12-15: Nepo Baby burst fix

Runs `Playtests/20261215-194137` (new Daddy's Money) and `Playtests/20261215-194657` (plus Pull Rank and Last Season),
Class and Random bots, 8 seeds per standalone cell, 10 campaigns per class and bot. Daddy's Money is now a 1-energy
discard-any card (5 Sway and 1 Hostility on a random enemy per card discarded); Pull Rank is a Rhetoric that plays your
next card twice and keeps its Aggravate; Last Season scales +1 per 5 Opinion lost (was +2). Numbers in
[`nepo-baby-class.md`](nepo-baby-class.md).

| Nepo Baby | Before | After |
|---|---:|---:|
| Standalone, Class bot (starter deck) | 82% | 70% |
| Standalone, Random bot | 47% | 37% |
| Campaign fights, ClassRun | 94% | 83% |
| Campaign fights, RandomRun | 71% | 59% |
| Biggest single turn in a campaign | 74 (turn 1, Daddy's Money free) | 53 (late, Last Season) |
| Average turns per campaign fight, ClassRun | 6.8 | 8.5 |

Nepo Baby now sits between Faith Leader (82% / 50% in campaign fights) and Celebrity (90% / 70%). Caveats: the bots
discard nothing on an "any number" pick, so the new Daddy's Money reads as 0 Opinion a play, and they don't plan around
Pull Rank's replay (its value lands on the doubled card). **Last Season still spikes** (19 a play, up to 52) because
"Opinion lost this battle" counts every enemy push over a long fight; it needs a cap, not just a lower rate.

## 2026-12-15: toughened elites

Runs `Playtests/20261215-190809` through `Playtests/20261215-192006` (Class and Random bots, 8 seeds per standalone
cell, 10 campaigns per class and bot in the last run) after tuning the elite rosters so each asks its own question:
Barangay Tanod "who do you flip first?" (the Carabao starts at Hostility 3 and gains 2 Conviction per Patrol), The
Televangelist "can you fight someone forcing you to win?" (a calm flock feeds Bro's Denial and Sermon of Shame), The
Dynast "can you hold the row?" (summons twice as often, 2-stack wards, harder proxies and Talon Memo). Numbers in
[`enemy-design-bible.md`](enemy-design-bible.md) §8.

| Elite | Campaign fights, ClassRun | RandomRun | Gap | Before (ClassRun / RandomRun) |
|---|---:|---:|---:|---|
| Barangay Tanod | 83% (15/18) | 25% (3/12) | +58 | 3/3 / 2/3 |
| The Televangelist | 100% (16/16) | 50% (6/12) | +50 | 6/6 / 6/6 |
| The Dynast | 88% (21/24) | 50% (3/6) | +38 | 8/9 / 3/3 |
| Merienda at Aling Corazon's (unchanged) | 79% (19/24) | 33% (5/15) | +46 | 8/10 / 3/9 |

Careful play still wins most elites because Nepo Baby campaign decks burst them in 4-5 turns (+60 Opinion in a turn
against a 170 meter); Faith Leader and Celebrity careful play loses some. That burst is the Last Season / Daddy's Money
outlier below, not the elite rosters. With starter decks the elites are now very hard (Tanod 16% careful), which is
fine for fights that first appear on day 2-4.

## 2026-12-15: post-overhaul class baseline

Run `Playtests/20261215-182950`, commit `cb0cb8458` (after the 2026-12-11 overhaul and the 2026-12-15 spec fixes).
Bots: the class-aware Class / ClassRun against Random / RandomRun (RandomRun's battles are played by Tempo). Three
seeds per encounter × class × bot (432 standalone battles, starter decks) and six campaign runs per class × bot
(272 campaign battles). Three-battle cells are noisy (about ±25 points), so read encounters in aggregate. No errors,
softlocks or timeouts; one 11-card turn (Actor vs The Incumbent).

### Per class

| Class | Class bot win | Random win | Gap | Turns (Class) | Damage taken (Class) | ClassRun campaigns completed | RandomRun completed | ClassRun Credibility at end |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Faith Leader | 75% | 35% | +40 | 9.7 | 46 | 4 of 6 | 1 of 6 | 79 |
| Nepo Baby | 88% | 60% | +28 | 8.7 | 75 | 6 of 6 | 2 of 6 | 63 |
| Celebrity (Actor) | 83% | 71% | +12 | 8.9 | 47 | 5 of 6 | 1 of 6 | 74 |

Campaigns separate careful from careless play for every class (ClassRun completes 15 of 18, RandomRun 4 of 18). In
standalone fights only the Faith Leader reaches the 40-point gap target; the Celebrity's starter wins for careless
play almost as often as for careful play.

**Most played (Class bot):** Faith Leader: Pressure, Call Out Sin, Common Ground, Stir the Flock. Nepo Baby: Name Drop,
Pull Rank, Blow the Allowance, Ghostwritten. Celebrity: Hot Take, Callout, No Comment, Smile and Wave.

**Never played** (not offered or never picked in these runs): 28 Faith Leader, 23 Nepo Baby and 29 Celebrity cards,
listed by `.claude/skills/playtest-analysis/scripts/analyze.py`. Among them are the class pillars' payoffs (Gospel,
Entitled, Talk Is Cheap, Silver Spoon), so the pillar decks barely formed in a 7-day run.

### Top outliers (follow-ups for the balance pass)

1. **Word of God** (Faith Leader, Rare Pressure 3e): 11.6 Opinion per energy, 2.7 times the Faith Leader Basic curve,
   and decisive in 15 of 15 wins it appeared in (one +32 play).
2. **Last Season** (Nepo Baby, Basic Pressure 1e): 14.2 Opinion per energy, 2.4 times the Nepo Baby curve, and the
   decisive play in all three Incumbent wins it was in. A Basic every run sees.
3. **The Debate Stage** (boss): 0 of 18 for every bot and class. The room is all hostile from turn 1 and Opinion falls
   every turn from turn 3, so the audience's moves win the fight whatever the deck does. The Incumbent sits at 0%
   standalone with starter decks but is won 19 of 54 times in campaigns.

Also worth a look: Psalm (Faith Leader Basic, 1.8 times the curve), Diva Moment (Celebrity Enhanced, 2.7 times) and
Daddy's Money (Nepo Baby Rare, 2.3 times); Charm Offensive and Sermon sit below their class's Basic curve.
