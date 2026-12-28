# First-Time User Experience (FTUE)

> **Kind:** Design · **Status:** Partly built · **Updated:** 2026-12-29
>
> **Summary:** How a first-timer learns Crookedile: a scripted Day 1 as the Faith Leader that teaches battle basics through three teaching fights, the other classes opening on his Days 3 and 6 and teaching only their own mechanics, one-time contextual hints for every system the first time it appears, and the per-day pacing that Day 2 opens into.
>
> **Source of truth:** this doc · **Related:** [`core-design.md`](core-design.md) · [`metagame-campaign.md`](metagame-campaign.md) · [`campaign-encounters.md`](campaign-encounters.md) · [`meta-progression.md`](meta-progression.md)

## 1. What the FTUE is for

**Goal:** by the end of their first Day 1, a player can win a battle *because they read the room*, not by
luck: they know what fills the meter, what the enemies are about to do, why a hostile enemy is useful, why
converting everyone backfires, and what their class's relic does. From Day 2 they play the real game.

**What it is not:**
- Not a separate tutorial scene. The first campaign day *is* the tutorial.
- ~~Not guided steps.~~ **Changed 2026-12-16:** Hostility is taught on rails. A guided lesson in the first battle
  holds the battle to one action per step (forced input), because stances were not landing from hints alone.
  Everything else is still learned by doing, with one-time hints.
- Not a tour of the campaign. Day 1 teaches battles only. Time, travel, the market, rewards and allies are
  taught where they first appear, from Day 2 on (§6).

## 2. Decisions (2026-12-15)

| Question | Decided |
|---|---|
| Scope | A scripted Day 1 for first-timers; Days 2–7 use the normal draw |
| Teaching | Learn by doing; one-time hints label what is happening. Hostility gets a guided lesson with forced input (2026-12-16) |
| Who teaches the basics | **The Faith Leader, alone** (2026-12-29, was the first run per class). He is the only class open on a new profile, so everyone learns Hostility from the class built on it |
| When the others open | **Nepo Baby** when a Faith Leader run reaches **Day 3**, **Celebrity** when one reaches **Day 6**. At once, won or lost |
| What the others teach | Only their own mechanics (§4.2). No Hostility lesson and no scripted Day 1 |
| Skipping | Allowed: a "Skip intro" toggle on run start, shown only when the scripted Day 1 is due, plays the normal Day 1 instead |
| Day 1 goal | Battle basics (§3), plus the class relic |

## 3. Battle basics: the lessons, in order

Each lesson is something the player *does* in a teaching fight, then a hint names it. Terms follow
[`core-design.md`](core-design.md).

| # | Lesson | The player learns by | Hint (draft) |
|---|---|---|---|
| L1 | **The meter is the fight.** Filling it wins at once; at Judgment you need the 60% win line | Pushing the meter with their first cards | "Every push moves public opinion. Fill the meter to win, or hold 60% when Judgment comes." |
| L2 | **Cards cost energy; you get 3 a turn** | Running out of energy with cards left | "You get 3 energy each turn. Unspent cards go to the discard pile." |
| L3 | **Intents are revealed; shields guard the meter** | Seeing an enemy's intent land, then blocking one with Support | "Enemies show their next move. Support raises your shield against their pushes." |
| L4 | **Stances pay out when they change.** Hostile: an extra card next turn. Receptive: Support now | Turning a neutral enemy receptive, then riling one up | "Turning someone receptive pays Support. Riling them up pays a card next turn." |
| L5 | **The Echo Chamber.** An all-receptive room cuts your gains and bleeds your lead | Converting the whole room in fight 2 and watching the meter decay | "Everyone agrees with you, so the audience turns on you: gains are cut and their heckles cost more Opinion every turn it lasts. Stir someone up to break it." |
| L6 | **The class relic** (§4.2) | Fight 3, built around it | Per class, §4.2 |

L1–L3 are fight 1, L4–L5 fight 2, L6 fight 3. A lesson is learned when its moment happens, not when its hint
is read: the fights are built so the moment is near-certain without forcing it.

## 4. The scripted Day 1

### 4.1 Shape

Day 1 is a corridor, not a map choice. The clock runs and travel exists, but the next stop is the only stop,
so there is nothing to plan yet.

| Step | Where | What |
|---|---|---|
| 1 | HQ | **Morning Briefing** (short event): who you are, who you're running against, the day ahead. One option. |
| 2 | Public Market or Plaza | **Fight 1: First Impressions.** A small, forgiving room: a listener and a heckler. Teaches L1–L3. |
| 3 | Barangay | **Fight 2: The Crowd.** A room with a neutral, a receptive and an enemy who turns hostile. Converting all of them springs the Echo Chamber. Teaches L4–L5. |
| 4 | Class venue | **Fight 3: class showcase.** A room built so the relic fires early and often. Teaches L6. |
| 5 | HQ | **End of Day 1.** Card reward explained; "tomorrow the city opens up". |

**Forgiving, not rigged.** The fights are tuned so reasonable play wins well, but a loss is still possible and
still costs Credibility. Losing a teaching fight is a lesson, not a reset.

**Rewards stay real.** Each fight pays its normal card reward, so the deck the player leaves Day 1 with is
their own.

**As built (2026-12-24),** in `Assets/Data/Encounters/Day One`. Each fight is one round of 8 turns, starts the meter
at 50 (First Impressions at 60) and takes 1 hour. The meter is 105 to 120, at or under the usual 120, so the win line
is easier to reach:

| Encounter | Room | Meter | Where |
|---|---|---:|---|
| First Impressions | Heckler, Devotee | 110 | Public Market, Plaza |
| The Crowd | Loyal Partisan, Swing Voter, Devotee | 105 | Residential Barangay |
| The Riverside Vigil (Faith Leader) | Devotee, Rat, Devotee, Rat | 105 | Riverside Community |
| The Mall Show (Celebrity) | Spin Doctor, Tandang, Rat | 105 | Reclamation |
| The Clubhouse Lunch (Nepo Baby) | Parrot, Butiki, Devotee | 120 | Affluent Subdivision |

The heckler sits first because the Hostility lesson riles the first seat and calms the second. The event text is a
draft. The Echo Chamber in The Crowd is only in reach of a Faith Leader starter deck: the Celebrity and Nepo Baby have
no calming card on Day 1, so they meet L5 in a later battle.

### 4.2 Per class

The corridor above is the Faith Leader's. A first run as **another class** plays a normal Day 1 with that class's room
on the map as an extra stop: a player who opened the class already knows the basics, so nothing holds the day to it.
Each class's hints show the first time their moment comes, from the first fight:

| Class | Its own hints |
|---|---|
| Nepo Baby | Inside Track (Skim); an Owed card playing itself; Allowance running down |
| Celebrity | Glamour pushing the meter; an enemy hit knocking Glamour off; borrowing Glamour (Overpromise) |

The rooms:

| Class | Relic (see class docs) | Fight 3 room | Hint |
|---|---|---|---|
| Faith Leader | **The Deacon**: an enemy turning receptive takes 3 Sway | Several neutral enemies she can soothe one by one, each paying off as it turns | "The Deacon rewards every conversion: each enemy that turns receptive is swayed further." |
| Celebrity | **Captivating Smile**: starts with 5 Glamour; Glamour ticks the meter, cards spend it | A room where holding Glamour wins slowly and spending it wins a key turn | "Glamour pushes the meter every turn on its own. Spend it, or let it tick?" |
| Nepo Baby | **Skim 1**: look at the top of your draw pile each turn, discard what you don't want | A room that punishes one bad draw, so Skim visibly saves a turn | "Insider information: each turn you see your next card and can bin it." |

The generic battle hints are kept once per profile (§5), so the Faith Leader has shown them by the time another class
opens.

### 4.3 Opening the classes

`OriginDatabase` holds each class's condition (`ReachedDayAs`), read by `UnlockRules.IsUnlocked`. The furthest day per
class is a profile counter written at every campaign checkpoint, so the class opens the morning its day is reached. That
morning the map says so once, before the poll report. On the class select a locked class is a silhouette that says how to
open it, and can't start. A class the profile has already played stays open, and class locks hold even while card
unlocks are switched off (`UnlockRules.LocksEnabled`). The dev console's unlock-all opens everything.

## 5. Hints

A small system, used by Day 1 and by every "first time you see X" moment after it.

- **`HintData`** (ScriptableObject, ID from the asset GUID): the text, an optional screen anchor (a named UI
  element the hint points at), a **trigger**, and **After Battles**, the number of battles the run must have finished
  first. A relic can fire on turn 1 of fight 1, so this is what keeps L4–L5 to fight 2 and L6 to fight 3.
- **Triggers** are `[SerializeReference]` `HintTrigger` subclasses, one mechanic each: first battle turn, first
  intent revealed, first enemy turns receptive, first enemy turns hostile, Echo Chamber starts, relic first
  fires, first shop entered, first card reward, first elite on the map, first rain or rush hour, hours running low,
  first Credibility loss. A trigger listens on the EventBus; showing a hint is UI, which is what the bus is for.
- **Once per profile.** Shown hints are recorded in the profile, like unlock "seen" marks, and never repeat.
- **`HintPanel`** (a `UIPanel`): one hint at a time, queued; never blocks input or pauses play; dismissed with
  its button, a click, Escape or the pad's Cancel, or by carrying on. In battle it waits for the current card to resolve.
- **Settings:** a "Show tips" toggle; the Save Debugger gets a "reset seen hints" button and a dev-console
  command.

## 6. After Day 1

Days 2–7 of a first run use the normal draw. Day 2 is where the campaign opens up, so most "first time"
hints land there: the clock and travel, opening windows, choosing what to skip, the market, card removal,
allies. Later systems (elites, rain, rush hour) get their hint whenever the player first meets them, in any run.

**The day it opens into** (agreed 2026-12-15, to be written into [`metagame-campaign.md`](metagame-campaign.md)
when built):

- **Visit sizes:** quick 1h (broad windows), standard 2–3h (half-day windows; most events and ordinary battles),
  big 4–6h (narrow windows; Fiesta, Town Hall, elites).
- **A per-day plan on the pool:** offers per day, the minimum and maximum battles offered, and a market chance.
  Target from Day 3: about 6 offers with 3–5 battles, so the player chooses 2–4 fights a day by time.
  *Built 2026-12-24:* the minimum (2 on Days 1–2, 3 on Days 3–6), staggered closing times, and one or two stops that
  appear later in the day ([`campaign-encounters.md`](campaign-encounters.md) §5.4). Not built: a maximum.
- **The market is a daily pop-up:** most days (60–70%) one shop from the shop group appears in a random
  district with a narrow window and fresh stock, instead of each shop appearing once per run.
  *Built 2026-12-24:* certain on Day 2, 65% on Days 3–6. Each of the three shops keeps its own district and a window
  of about six hours; which one opens is random.
- **Battles pay Funds,** scaled by how well you won, so the market is affordable.
- **Ramp:** first run Day 1 = the three teaching fights; Day 2 = 1–2 fights and the first market; Days 3–6 =
  2–4 fights with elites; Day 7 = the boss. Later runs start at Day 2's pace.

## 7. How it's wired

- **First run per class:** a per-class runs-started counter in the profile (one per origin), read by a new
  `RunRequirement`, `ProfileCounterRequirement` (counter key, comparison, value). The scripted Day 1 is pool
  rows gated on "this class's runs started ≤ 1" and "playing as the Faith Leader". The run keeps the profile's counts from its own start, so the gate
  can't change partway through a run.
- **Taking over the day:** the scripted rows are `Guaranteed` and **`Exclusive`**: while an Exclusive row is
  eligible, no other row is. The normal Day 1 rows need no change, now or when more are added. (*Changed 2026-12-24:*
  the plan had each normal row carry the opposite gate, but "played before or skipped" is an either/or, and
  requirements on a row must all hold.)
- **Skip:** the run-start screen shows "Skip intro" while the class's scripted Day 1 is due. Skipping sets a run
  flag (`ftue_skipped`) that the scripted rows exclude, so the choice is one more requirement on the same rows.
  Hints still show the first time their moment comes.
- **Teaching fights** are ordinary `BattleEncounterData` with one-round sessions. The corridor is one pin at a time:
  each row requires the stop before it to have been visited, so the clock and travel run as on any day. The end of the
  day requires nothing, so there is always a way out.
- **Hints** as §5.

## 8. Build order

**Built (2026-12-16):** the hint system (step 3) and the first fight's hints (L1–L3 of step 4):

- `HintData` (`Assets/Data/Hints`, collected by `HintDatabase`) with `PlayerTurnStartsTrigger`, `EnergySpentTrigger`
  and `EnemyPushLandsTrigger`. More triggers come with the hints that need them.
- `HintPanel`, made once by `Bootstrap` from `Resources/UI/HintPanel` on its own overlay canvas, top-left. A hint
  counts as seen when it shows (`ProfileData.SeenHints`). Its "Got it" button, a click anywhere on it, Escape or the
  pad's Cancel dismisses it (`TipCancel`: only when no popup is open and no card is being aimed, which take that press
  first), and so does carrying on: the next card played or the end of your turn, once it has been up 2.5 s. Submit does not dismiss it, because Submit also
  presses whatever has focus. The end of a battle, or leaving it partway, closes the hint that is up, and one that
  hasn't shown yet waits for its moment in a later battle, so none opens over the result or the title screen. The card
  always shows top-left. A hint's **Highlight** names the UI object it is about: while it shows, the screen darkens
  around every active object with that name and a pulsing gold frame lights it (the meter, `Energy Pips`, every
  `EnemyIntent`). The darkening takes no clicks.
- Settings → Graphics → **Tips** (On/Off). Off shows nothing and marks nothing seen. Save Debugger → Unlocks →
  "Forget which hints were shown", and the `savehints` console command, reset them.
- Not yet: a play-mode test of the panel itself (EditMode tests cover the triggers, and the profile round trip
  covers `SeenHints`).

**Built (2026-12-24): the scripted Day 1 and its hints** (steps 1 and 2, and the rest of step 4's Day 1 hints):

- The gate, the "Skip Intro" button and the seven encounters (§4, §7). `ScriptedDayOneTests` covers the gate.
- Hints for the first receptive enemy, the first hostile one, the Echo Chamber and each class's relic, with
  `EnemyTurnsReceptiveTrigger`, `EnemyTurnsHostileTrigger`, `EchoChamberStartsTrigger` and `AllyPassiveFiresTrigger`
  (which hears `AllyPassiveFiredEvent`). L4 is two hints, one per stance.
- The Database window's **Hints & Tutorials** tab: every hint and lesson with what shows it, and an audit for a hint
  that can never show, a step that can never end, or blank text.
- Bot battles no longer show or use up hints.
- The playtest bot can play the scripted Day 1 (`PlaytestConfig.ScriptedDayOne`, off for balance baselines).

**Built (2026-12-16): the Hostility lesson on rails.** `TutorialData` (`Assets/Data/Tutorials/Hostility Lesson`) holds
steps; each step's `TutorialGate` is the battle's `IBattleInputGate` while it runs, so only its action goes through
(`ContinueGate`, `PlayRilingCardGate`, `PlayCalmingCardGate`, `EndTurnGate`; play gates pull a matching card into
hand, or skip themselves when the deck has none, e.g. Nepo Baby and Celebrity have no calming starter).
`TutorialPanel` runs it in the first battle a profile plays as the Faith Leader while Tips are on, from the first player turn (never in a
simulated battle, i.e. the playtest bot or a play-mode test): it spotlights the step's element, enemy and cards (each
framed, `UISpotlight`), offers Continue and Skip (Skip on every step, also Escape or the pad's Cancel), and records the
lesson in `SeenHints`. On a gamepad, a step waiting
on Continue keeps that button focused and holds the hand and board; a play step hands them back, and aiming starts on
an opponent the step accepts. Each finished step is recorded as it ends, so a lesson left partway (a quit, an
abandoned run) carries on from the first step not yet done. A resumed battle replays its saved plays before the lesson starts.
Hints wait while it runs. The lesson: what Hostility is, rile an opponent, what Hostile means, calm one, what
Receptive and the Echo Chamber mean, then over to you.

**Built (2026-12-29): one class teaches the basics.** Class locks (§4.3), the scripted Day 1 and the Hostility lesson for
the Faith Leader only, class rooms as extra stops, and four class hints (`GlamourKnockedOffTrigger`,
`GlamourBorrowedTrigger`, `OwedCardPlaysItselfTrigger`, `AllowanceChangesTrigger`).

Still to build:

1. The first-sight campaign hints (§6).
2. The rest of day pacing (§6): visit sizes, battle Funds.

## 9. How we'll know it works

Watch a first-timer and the playtest bot's first-run Day 1:
- They win fight 1 without help, and fights 2–3 at a reasonable rate.
- In fight 2 they either avoid the Echo Chamber or break it once it starts.
- In fight 3 the relic fires several times, and they play toward it.
- No hint appears twice, and none interrupts a play in progress.

**Bots (2026-12-24),** starter decks, 20 seeds per room, careful bot / random bot:

| Room | Faith Leader | Nepo Baby | Celebrity |
|---|---:|---:|---:|
| First Impressions | 100% / 75% | 100% / 100% | 100% / 100% |
| The Crowd | 90% / 45% | 100% / 55% | 100% / 85% |
| Class room | 100% / 60% | 100% / 75% | 100% / 85% |

The Deacon fires 4.3 times a fight in the Vigil and Inside Track 9.8 in the Clubhouse. Captivating Smile fires once, at
the start, by design; its Glamour then moves the meter +34 over the Mall Show. No person has played it yet.

## 10. Open questions

- **Guided class lessons:** should Nepo Baby and Celebrity get a forced-input lesson like Hostility's, or are hints
  enough?
- **Losing Day 1:** a loss costs Credibility as usual. Is that the right sting for a first-timer, or should
  teaching fights cost less?
- **Hostility card:** every starter has an Echo Chamber escape card (core-design §4). Fight 2 is where it's
  taught; should its hint name the card?
