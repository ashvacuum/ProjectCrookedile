# Playtest results

> **Kind:** Tracking · **Status:** Living · **Updated:** 2026-12-24
>
> **Summary:** Recorded playtest-bot baselines, newest first, so balance changes have something to compare against. Each entry names its run folder, commit, coverage and the outliers it raised.
>
> **Source of truth:** the run folders under `Playtests/` · **Related:** [`core-design.md`](core-design.md) · [`faith-leader-class.md`](faith-leader-class.md) · [`nepo-baby-class.md`](nepo-baby-class.md) · [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md)

## 2026-12-24: More line and debt cards for Celebrity

Celebrity's kit had one Basic payoff for lines and none for debt, so nine cards were added (list in
`celebrity-glamour-iou.md`) and Hype Train became Basic. Hot Take, No Comment and Smile and Wave were also marked as starter
cards, so rewards stopped offering them. Celebrity only, 100 campaigns per bot on seeds 50000 and again on seeds 900000,
pooled: 200 a cell, so gaps under about 10 points can be chance. A build is the careful bot drafting that build's cards first.

| Completed | Before the cards | With the cards |
|---|---:|---:|
| Normal picks, careful | 36% | **45%** |
| Normal picks, careless | 27% | **20%** |
| Lines build, careful | 47% | **67%** |
| Debt build, careful | 48% | **38%** |

Runs, seeds 50000 then 900000. Before: normal `20261224-223620`, `20261224-225142`; lines `20261224-224015`,
`20261224-225828`; debt `20261224-224348`, `20261224-230544`. After: normal `20261224-223352`, `20261224-225407`; lines
`20261224-224207`, `20261224-230203`; debt `20261224-224529`, `20261224-230923`.

- **Press Tour decides campaigns, on purpose.** Lines builds that found it completed 95% (87 runs), the rest 45% (113 runs).
  A rare combo that wins the run is wanted, so its 4 lines stay; it costs 3 energy (2 upgraded) instead of the 2 (1) these runs
  used. At 3 lines a turn it still completed 95%, at 2 lines 87% (`20261224-233416`, `20261224-234301`, `20261224-232958`,
  `20261224-233836`). Shock Value without it won as many fights as neither card (81% against 82%).
- **Marking the starters cost careful play:** 47% → 40% (`20261224-205800`, `20261224-210703` against `20261224-221518`, `20261224-222046`).
- **The careful bot changed too.** It now plays lines before the cards that count them, holds Double Down until it owes
  something, and plays Celebrity Policies first. Compare Celebrity's careful runs only from here on.
- **Tried and dropped:** more Sway on Box Office Smash, Last Impressions, Charity Gala and Hostile Takeover (47% → 48%), and
  more Support on Behind the Podium, Spin Cycle and Debt Consolidation (42% → 44% when drafted first).
- **Not applied:** No Comment at 4 (6) and Smile and Wave at 3 (5) Support. With the new cards: 36% careful, 16% careless.
- **Debt is unproven.** The bot borrows only what it can repay, so it can't show what Double Down is for.

## 2026-12-24: Harder hits and a week that ramps

The target is 50% of campaigns completed with careful play and 20% with careless play, with fights that start fair and get
harder through the week. Before this, a flat difficulty met a growing deck, so day 6 was the easiest day. Runs, all three
classes, 100 campaigns per class and bot: seeds 50000 (tuned on) `20261224-185916` → `20261224-205800`, seeds 900000 (never
tuned on) `20261224-185312` → `20261224-210703`. The tables pool both, so 200 campaigns per class and bot, ±4.

| | Completed, careful | Completed, careless | Gap |
|---|---:|---:|---:|
| Faith Leader | 75% → **58%** | 15% → **8%** | 60 → 50 |
| Nepo Baby | 70% → **60%** | 15% → **1%** | 56 → 59 |
| Celebrity | 67% → **47%** | 33% → **28%** | 34 → 19 |
| All | 70% → **55%** | 21% → **12%** | 50 → 42 |

| Change | Before | After |
|---|---|---|
| Enemy pushes | 1× | 2×, except The Incumbent and his crowd (Loyal Partisan, Swing Voter, Tandang, Devotee) |
| Turn limit | 10 | 8 normal, 10 elite, 12 The Incumbent |
| Normal meters | 140 | 120. The day 5–6 rooms keep 150 to 170 |
| Encounter days and weights | Merienda from day 1, Barangay Tanod from day 3 | Hard fights later, easy fights gone after day 3 or 4: see `campaign-encounters.md` §5 |

**By day, careful play.** Credibility is the mean at the start of the day, counting campaigns already over as 0. Fights won
is from seeds 50000; its last column is The Incumbent alone.

| | Day 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Fights won, before | 91% | 92% | 85% | 93% | 96% | 98% | 70% |
| Fights won, after | 94% | 84% | 79% | 80% | 71% | 79% | 74% |
| Credibility, before | 78 | 72 | 71 | 65 | 69 | 69 | 68 |
| Credibility, after | 78 | 77 | 74 | 69 | 57 | 41 | 34 |

**Tried and dropped:** 2× hits on the old schedule (day 1 fights won 59% of the time), The Incumbent's crowd at 1.5× (careful
play beat him 22% of the time), cheaper defeats (not needed once the hard fights moved) and 1.5× hits (63% careful, 13%
careless).

### Still open

- **Celebrity** finishes 11 to 13 points behind the other classes in careful play, and well ahead in careless play.
- **Careless play** is under the 20% target for Faith Leader and Nepo Baby.
- **Judgement:** 57% of careful normal talks reach the turn limit (32% before), and 78% of elites (65% before). Harder hits
  mean more blocking.

## 2026-12-24: Balance pass

Celebrity won too often when played carelessly, a few upgrades did nothing, and the elites were uneven. Every number
below was changed in its asset; no mechanic changed. Runs, all three classes, 100 campaigns per class and bot: seeds
50000 (tuned on) `20261224-180947` → `20261224-185916`, seeds 900000 (never tuned on) `20261224-184704` →
`20261224-185312`. The table pools both, so 200 campaigns a cell, ±3.

| | Completed, careful | Completed, careless | Gap |
|---|---:|---:|---:|
| Faith Leader | 67% → **75%** | 15% → 15% | 52 → 60 |
| Nepo Baby | 75% → **70%** | 15% → 15% | 60 → 56 |
| Celebrity | 63% → **67%** | 52% → **33%** | 11 → 34 |

| Change | Before | After | Why |
|---|---|---|---|
| No Comment (starter) | 7 Support, upgraded 12 | 5, upgraded 8 | The other classes' basic shield gives 4. Careless play leaned on it 7 times a boss fight, careful play twice |
| Living Large (Rare) | 14 Sway, upgraded 18 | 18, upgraded 24 | A Rare below the Basic rate without debt |
| Charm Offensive (Rare) | 3 per energy | 4, upgraded 5 | Paid about the same as a Basic |
| Prepared Remarks, upgraded | 4 Support, 2 lines | 8 Support, 4 lines | The upgrade was worse than the card (6 Support, 3 lines) |
| Preach, upgraded | 8 Sway | 11 Sway | The upgrade changed nothing |
| Damage Control, upgraded | 3 energy | 2 energy | The upgrade changed nothing |
| Sermon | 2 energy | 1 energy | 5 Sway for 2 energy, and it riles the room |
| Last Season, Behind | 10 Sway | 8 Sway | Behind pays 2× the base 4 |
| Merienda at Aling Corazon's | 140 meter | 125 meter | Hardest elite for its days: careful play 55% → 66% |
| The Dynast | Talon Memo 11, Old Money 5, Proxy push 4 | 14, 7, 5 | Easiest elite: careful play 98% → 94%, careless Nepo Baby 66% → 42% |

**Tried and dropped:** leaks stripping 2 or 3 Glamour, and starting with 4. Both cut careful Celebrity play about as much
as careless, because The Incumbent gets past Support on most turns whoever is playing.

### How often fights reach judgement

Data only; nothing was tuned for it. Share of careful-play fights decided at the turn limit, before → after:

| | All classes | Faith Leader | Nepo Baby | Celebrity | Won once judged |
|---|---:|---:|---:|---:|---:|
| Normal fights | 33% → 31% | 51 → 48% | 26 → 25% | 22 → 21% | 86% |
| Elites | 63% → 61% | 71 → 71% | 60 → 58% | 59 → 56% | 67% |
| The Incumbent | 64% → 61% | 73 → 72% | 54 → 53% | 66 → 58% | 53% |

Easy fights that still drag on (careful win rate after the pass): The Agitators 57% judged (99% won), You Started It 54%
(92%), Vlogger 51% (91%), Tambay 45% (99%), Tabloid Reporter 37% (94%).

### Still open

- **Celebrity's careless play** still completes twice as often as the other classes'.
- **Interview Battle** is Celebrity's worst normal fight: 45% → 51% careful, against 80% and 86% for the others.
- **Barangay Tanod** beats Faith Leader half the time (50% → 49%). The bot calms the room into the echo chamber there, so
  check it by hand before changing him.
- **The Comment Section** is an elite in the enemy bible, but its asset isn't tagged as one. Counted as an elite above.

## 2026-12-24: Funds are counted in pesos

Every Funds amount (starts, prices, rewards, event costs, upkeep) was multiplied by 1,000, so the balance is unchanged.
**Entries below this one use the old numbers: ₱1 there is ₱1,000 now.** Run `20261224-133514` repeats `20261224-131740`
(200 ClassRun and 200 RandomRun Nepo Baby campaigns, same seeds): all 400 took the same route, fights, purchases and
ending, with every amount exactly 1,000 times larger.

## 2026-12-24: Nepo Baby starts with less

Dearer shops (entry below) still never made Nepo Baby choose, so his starting Funds went from ₱600 to **₱400**. Runs
`20261224-131339`, `20261224-131740` and `20261224-132155`: 200 ClassRun and 200 RandomRun campaigns at each amount,
same seeds.

| Starting Funds | Completed, careful | Completed, careless | Left the Market short, careful | Funds on arriving at a shop, careful |
|---|---:|---:|---:|---:|
| ₱600 | 76% ±3 | 15% ±3 | 2% | ₱782 |
| **₱400** | 74% ±3 | 16% ±3 | 10% | ₱585 |
| ₱350 | 74% ±3 | 13% ±2 | 13% | ₱538 |

The lower start costs him nothing measurable. ₱400 keeps him clearly the rich class (Celebrity starts with ₱250), and he
is still the least pressed at shops: Celebrity leaves the Market short 34% of the time and Faith Leader 70%. ₱350 barely
tightens it further. No event costs more than ₱30 and the largest Funds gate is ₱80, so no choice closes to him.

## 2026-12-24: Dearer allies and upgrades

Prices were raised on what careful bots always bought and gained most from (entry below), so a shop visit is a choice.
Runs `20261224-130132` (before) and `20261224-130725` (after): ClassRun, 100 campaigns per class, same seeds.

| Item | Before | After |
|---|---:|---:|
| Ally for hire, by rarity (Market Arcade) | ₱75 / 90 / 110 | ₱120 / 150 / 190 |
| Copy edit: upgrade a card (Market Arcade) | ₱55 | ₱80 |
| Volunteer coaching: upgrade a card (Print Co-op) | ₱45 | ₱65 |
| Neighborhood commitment: 8 Credibility (Print Co-op) | ₱35 | ₱50 |

Stall cards, card removal, the print run and the Fixer's other services kept their prices: nothing showed them to be too
strong for what they cost.

| Careful bot | Completed | Left a shop short | Left the Market short | Funds left at the end |
|---|---:|---:|---:|---:|
| Faith Leader | 67% → 65% | 25% → 39% | 46% → 70% | ₱375 → ₱315 |
| Celebrity | 66% → 68% | 5% → 19% | 7% → 34% | ₱519 → ₱450 |
| Nepo Baby | 70% → 69% | 0% → 1% | 0% → 1% | ₱849 → ₱737 |

"Short" means it left still wanting something it couldn't pay for. Completion did not move (68% → 67%, ±3), so shops
are still worth about 11 points over not buying. The bots take about 18 fights a run; a player who takes fewer earns less
and will find these prices tighter than the table shows.

## 2026-12-24: What shops add to a run

The campaign bots now shop, through the same controller calls as the shop screen, so runs can be compared with and
without it (`PlaytestConfig.ShopFor`). Two gaps in the bots were closed at the same time: they collect the Funds a win
pays (₱25, or ₱40 for a strong win), which no earlier run did, and they remove a Scandal or a weak starter card instead
of their best card. **Funds and completions in earlier entries are therefore not comparable with these.**

ClassRun, all three classes together, same seeds in every row; runs `20261224-123906` to `20261224-125432` in
`Playtests/`. The margin is one standard error.

| The bot may buy | Campaigns | Completed | Fights won | Spent per run | Funds left at the end |
|---|---:|---:|---:|---:|---:|
| Nothing | 300 | 56% ±3 | 88.4% | ₱0 | ₱1,003 |
| Anything | 300 | 68% ±3 | 90.5% | ₱452 | ₱581 |
| Allies only | 180 | 61% ±4 | 88.9% | ₱96 | ₱907 |
| Services only | 180 | 62% ±4 | 89.0% | ₱245 | ₱768 |
| Card removal only | 180 | 58% ±4 | 88.3% | ₱88 | ₱904 |
| Stall cards only | 180 | 55% ±4 | 88.2% | ₱50 | ₱942 |

- **Shops help careful play.** Buying anything adds 12 points of completion, about three standard errors. No single kind
  of purchase is clear of chance on its own; allies and services lead.
- **Prices don't bind.** The bots could pay for any given item on 96 to 100% of the visits that stocked it. Careful ones
  left a shop empty-handed 1% of the time or less, and still finished with more than half their money. They arrive with
  ₱335 (Faith Leader), ₱459 (Celebrity) and ₱824 (Nepo Baby).
- **Careless play gains nothing** from shops: RandomRun completes 26% without and 27% with (300 campaigns each).

The bots spend as they go and never save for a later shop. They also take every fight they can reach, about 18 a run,
so they earn more than most players will.

## 2026-12-24: Late-week fights and the daily shop

Runs `Playtests/20261224-105916` (before) and `Playtests/20261224-112455` (after), on commit `9c3508974` plus this work:
six fights for Days 5–6 ([`enemy-design-bible.md`](enemy-design-bible.md) §4) and at most one shop a day, certain on
Day 2 and 65% on Days 3–6 ([`campaign-encounters.md`](campaign-encounters.md) §5.4). Same bots, seeds and 180 campaigns
as the entry below. No errors, softlocks or timeouts.

| Campaigns | Fights won, before | Fights won, after | Completed, before | Completed, after |
|---|---:|---:|---:|---:|
| Faith Leader, Class | 84% (433/518) | 85% (461/540) | 19 of 30 | 20 of 30 |
| Nepo Baby, Class | 87% (437/503) | 87% (464/533) | 13 of 30 | 11 of 30 |
| Celebrity, Class | 87% (443/511) | 90% (496/554) | 13 of 30 | 15 of 30 |
| Faith Leader, Random | 50% (105/210) | 44% (88/202) | 5 of 30 | 3 of 30 |
| Nepo Baby, Random | 61% (125/204) | 59% (120/204) | 3 of 30 | 2 of 30 |
| Celebrity, Random | 80% (159/200) | 81% (174/214) | 15 of 30 | 15 of 30 |

Completions moved by two or fewer in every row, which 30 runs can't tell from chance.

**Shops are not in these numbers.** The bots walk into a shop and leave without buying, so what its cards, hired allies
and shredder add to a run is missing (measured in the entry above). Hiring from the generic allies was added after
this run.

**What a day offers** (100 seeds, no fighting; "fighter" takes every fight it can reach first):

| | Before | After |
|---|---:|---:|
| Fights offered on Day 5 / Day 6, fighter | 0.8 / 0.0 | 3.0 / 3.0 |
| Fights offered on Day 5 / Day 6, quickest | 2.1 / 1.2 | 3.0 / 3.0 |
| Days 3–6 with a shop, quickest | 26–47% | 64–70% |
| Day 2 with a shop | 40% | 100% |

**The new fights** (wins, all classes together):

| Fight | Opinion | Class | Random |
|---|---:|---:|---:|
| The Press Scrum | 160 | 29 of 30 | 5 of 8 |
| The Price Hike | 170 | 59 of 59 | 8 of 10 |
| The Transport Strike | 150 | 47 of 51 | 8 of 13 |
| The Homeowners' Meeting | 150 | 4 of 5 | 4 of 10 |
| The Evening Procession | 170 | 42 of 42 | 12 of 15 |
| Miting de Avance | 170 | 13 of 13 | 4 of 5 |

The class bots win nearly every Normal room this often. Raising three of these to 190 (45 class campaigns,
`Playtests/20261224-111506`) made them two turns longer and no harder, so a harder Normal room needs stronger enemies,
not a bigger meter. The Homeowners' Meeting is a long trip that the bots seldom take, so its numbers are thin.

## 2026-12-24: Time-pressure stops

Runs `Playtests/20261224-081723` (before) and `Playtests/20261224-105916` (after), on commit `9194d9a03` plus the
time-pressure work ([`campaign-encounters.md`](campaign-encounters.md) §5.4): a fight minimum each morning, staggered
closing times, and one or two stops that appear later in the day. Campaigns only: Class and Random bots, 30 per class ×
bot on the same seeds, with the scripted Day 1 off. No errors, softlocks or timeouts.

| Campaigns | Fights won, before | Fights won, after | Completed, before | Completed, after |
|---|---:|---:|---:|---:|
| Faith Leader, Class | 78% (336/430) | 84% (433/518) | 16 of 30 | 19 of 30 |
| Nepo Baby, Class | 82% (334/408) | 87% (437/503) | 10 of 30 | 13 of 30 |
| Celebrity, Class | 86% (373/433) | 87% (443/511) | 14 of 30 | 13 of 30 |
| Faith Leader, Random | 44% (74/168) | 50% (105/210) | 3 of 30 | 5 of 30 |
| Nepo Baby, Random | 58% (90/154) | 61% (125/204) | 4 of 30 | 3 of 30 |
| Celebrity, Random | 78% (129/165) | 80% (159/200) | 16 of 30 | 15 of 30 |

Runs hold about a fifth more fights, and a careful run ends with about three more cards. Completions moved by three or
fewer in every row, which 30 runs can't tell from chance.

**What a day offers against what fits** (50 seeds, no fighting; Days 2–6; "quickest" always takes the stop it can finish
soonest, "random" any stop that fits):

| Per day | Before | After |
|---|---:|---:|
| Fights offered in the morning, quickest | 0.5–1.8 | 1.1–3.0 |
| Morning stops missed, quickest | 1.1–1.6 | 2.0–3.2 |
| Morning stops missed, random | 2.7–3.9 | 4.4–5.2 |
| Minutes left over, quickest | 71–147 | 77–105 |

**Fights run out late in the week.** Each is once per run, so a player who takes most of them is offered about two on
Day 5 and one on Day 6, short of the minimum of three. Fixed later the same day (entry above).

**Late stops:** 1119 appeared and the bots entered 306; they don't save hours for them. A player who goes for them
can still reach one on 93% of Days 2–6.

## 2026-12-24: Word of God retune and fresh class baseline

Runs `Playtests/20261224-081245` (before, campaigns only) and `Playtests/20261224-081723` (after, the baseline), on
commit `c71b593ee` plus the scripted Day 1 work. Class and Random bots, 5 seeds per encounter × class × bot, and 30
campaigns per class × bot on the same seeds in both runs, with the scripted Day 1 off. No errors, softlocks or timeouts.

**Word of God** went from 25 Sway (32 upgraded) to 14 (18), the numbers of the Celebrity's Big Spender, which has the
same shape (Rare, 3 energy, 1 less per stack).

| Faith Leader campaigns | Before | After |
|---|---:|---:|
| Word of God, Opinion per energy | 12.6 | 7.4 |
| Word of God, wins in battles it was played | 99% | 92% |
| ClassRun fights won | 79% (345/435) | 78% (336/430) |
| ClassRun campaigns completed | 19 of 30 | 16 of 30 |
| RandomRun fights won | 44% | 44% |

The other two classes' campaigns came out identical, so the change is the card's.

**It is still 2.5 times the Basic curve, not the 1.5 the ticket asked for.** The curve is the median Basic attack, and
the Faith Leader's is now 2.9 because many of her Basics trade Sway for calming. Reaching 1.5 would take about 8 Sway,
less per energy at full price than Parable, a 1-energy Basic. At 7.4 it sits below Choir Practice (9.7), Sacrificial
Lamb (8.2), Crown of Thorns (7.9) and Retribution (7.9), and she is the weakest class, so it stops here.

| Class | Class bot win | Random win | Gap | Turns (Class) | Damage taken (Class) | ClassRun completed | RandomRun completed |
|---|---:|---:|---:|---:|---:|---:|---:|
| Faith Leader | 61% | 19% | +42 | 9.6 | 53 | 16 of 30 | 3 of 30 |
| Nepo Baby | 66% | 36% | +30 | 9.4 | 73 | 10 of 30 | 4 of 30 |
| Celebrity (Actor) | 85% | 69% | +16 | 7.9 | 39 | 14 of 30 | 16 of 30 |

Standalone wins are starter decks over 720 battles, leaving out the scripted Day 1's rooms. The Celebrity's careless
play finishes as many campaigns as her careful play, which is the baseline's biggest open problem.

| Outlier | Opinion per energy | Times the class curve | Before (2026-12-15) |
|---|---:|---:|---:|
| Diva Moment (Celebrity Enhanced, 64 plays) | 15.4 | 5.7 | 2.7 |
| Last Season (Nepo Baby Basic, 210 plays) | 10.1 | 2.5 | 2.4 |
| Psalm (Faith Leader Basic, 217 plays) | 7.0 | 2.4 | 1.8 |
| Daddy's Money (Nepo Baby Rare, 29 plays) | 7.0 | 1.7 | 2.3 |

- **Psalm** is left alone: it grows over the battle, deals 1.3 times what Righteous Fury and Parable do, and is played in
  fewer won battles (66%) than any other card near it.
- **Diva Moment** and **Last Season** are the next two to look at. Last Season still needs a cap (see 2026-12-15).
- The Debate Stage is still 0 of 30.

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
