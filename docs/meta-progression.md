# Meta-progression: profiles, saves, unlocks, achievements (v0.2)

> **Kind:** Systems · **Status:** Partly built · **Updated:** 2026-12-29
>
> **Summary:** Profiles, the binary save format, run save/continue, unlocks and the save debugging tools. Achievements and Steam are designed, not built; a launch set of achievements, the counters behind them and Steam's release requirements are planned (§5, §7).
>
> **Source of truth:** [`Data/Save/`](../Assets/Scripts/Data/Save/), [`Data/Unlocks/`](../Assets/Scripts/Data/Unlocks/) · **Related:** [`metagame-campaign.md`](metagame-campaign.md) · [`nepo-baby-class.md`](nepo-baby-class.md)

Save system and unlocks are built (2026-10-03); achievements, Steam and UI are not. **Card locks are off for now** (class locks are on, §0):
`UnlockRules.LocksEnabled` is false, so every card counts as unlocked (`locks true` in the dev console turns them on). Replaces the
"Meta-progression" stub in `needs-detailing.md` section 9. Open decisions are in section 9 with a recommended default.

## 0. Built so far

Code: `Assets/Scripts/Data/Save/`, `Assets/Scripts/Data/Unlocks/`, `RunState.Save.cs`. No UI yet: the campaign
scene continues a saved run or starts a new one on entry, and the dev console lists unlocks (`unlocks`).

- **`SaveSystem`** (static): profiles (up to 3, one created on first use), `StartNewRun`, `ContinueRun`,
  `Checkpoint`, `EndRun`, `AbandonRun`, `GetUnlocks`, `GrantUnlock`, `MarkUnlocksSeen`, `SetUnlockAll`.
  `UseRoot(path)` points it at another folder (tests).
- **Files:** `persistentDataPath/profiles.idx` and `profiles/<id>/profile.sav` + `run.sav`, each with a `.bak`. The editor
  saves to `persistentDataPath/Editor/` instead (2026-12-16), so a test build never continues an editor run; its older
  saves moved there once, leaving Unity's own files (Player.log) in place.
- **Format:** hand-written binary payloads (`ProfileData`, `ProfileIndex`, `RunSaveData`) inside the CRC envelope.
- **Run RNG:** `RunRng` (xorshift128 behind the `System.Random` API) so a resumed run continues the same stream.
- **Content IDs:** `CardData._id` is now the asset GUID (all 117 card assets rewritten). `AllyDatabase` moved to
  `Resources/Databases`. Encounters resolve through the Game Encounter Pool plus anything its events chain to.
- **Unlocks:** `UnlockCondition` on `CardData` (`CounterAtLeast`, `WonRunAs`, `GrantedByEvent`), answered by
  `UnlockRules`. Runs snapshot their unlocks at start. Campaign hooks: `UnlockContentOutcome`, `HasUnlocked`.
  Trust Fund unlocks by winning a run as Nepo Baby.
- **Class locks:** on, whatever `LocksEnabled` says. A Faith Leader run reaching Day 3 opens Nepo Baby and Day 6 opens
  Celebrity (`ReachedDayAs`, on `OriginDatabase`); see [`ftue.md`](ftue.md) §4.3.
- **Lifecycle:** the campaign map checkpoints on every redraw, before battles and between rounds. Every decision in
  a battle is written to `battle.sav` as it's made, so quitting mid-battle resumes into the same spot. Winning the last day, losing the boss debate, running out of Credibility (in a battle or an event) or abandoning calls `EndRun` with a `RunEnding`, which updates counters, reports unlocks and keeps the ended run for its summary.
- **Debugging:** The Save Debugger has structured profile and run fields, expandable content lists with clickable assets,
  a Saved checkpoint / Live run selector, and local timestamps. Live campaign state refreshes twice per second;
  saved data refreshes on Reload from disk. The open event is only available in the saved checkpoint.
  Destructive profile/run actions and corruption tests are under Advanced.
  `SaveDebug` + the **Crookedile > Save Debugger** window + dev-console commands. Readable dumps
  (IDs resolved to names, `savedump` writes `save-dump.txt`), named snapshots of every save file (`savesnap`,
  `saveload`, `savesnaps`), counter and grant edits (`savecounter`, `savegrant`, `saverevoke`), wipe, abandon,
  checkpoint now, and deliberate corruption (`savecorrupt run true`) to exercise the backup fallback. Snapshots
  live in `debug-snapshots/` under the save folder; wipe and restore only touch the save system's own files.
- **Tests:** `Tests/EditMode` (Unity Test Runner, Edit Mode). `SaveCoreTests` covers the Unity-free core;
  `SaveSystemTests` covers profiles, save/continue/end and unlocks against the real databases; `SaveDebugTests`
  covers the debug tools.

## 1. Design names → code

| Concept | Code | Status |
|---|---|---|
| Profile progress | `ProfileData` (counters, granted/seen unlocks, seen hints, unlock-all; schema v2 added seen hints, v3 counts Funds in pesos) | Built |
| Profile list | `ProfileIndex` (`profiles.idx`) | Built |
| Run save | `RunSaveData`, written by `RunState.ToSaveData`, read by `RunState.Restore` | Built |
| Run lifecycle owner | `SaveSystem.StartNewRun` / `ContinueRun` / `Checkpoint` / `EndRun` / `AbandonRun` | Built |
| Serializer | Hand-written binary in `SaveEnvelope` (`SaveBinary` helpers) | Built |
| Unlock answer | `UnlockRules.IsUnlocked(card, profile)`, `UnlockRules.IsAvailableThisRun(card)` | Built |
| Unlock conditions | `CounterAtLeast`, `WonRunAs`, `ReachedDayAs`, `GrantedByEvent` | Built |
| Counter keys | `ProfileCounters` constants | Built |
| Debug tools | `SaveDebug`, Save Debugger window, `save*` console commands | Built |
| Stats tracker | `StatsTracker` (started by Bootstrap), `RunEndedEvent` from `EndRun` | Built |
| Achievements as a view over unlocks | — | Not built |
| Steam mirror, Cloud | — | Not built |
| Run summary | `EndedRun` (from `SaveSystem.TakeEndedRun`), shown by `RunSummaryView` on the campaign scene | Built |
| Profile settings, unlock screens | — | Not built |

## 2. The model: three layers

```
Profile (one per player slot, persists forever)
├── ProfileData       unlocked content, lifetime counters (achievement state later)
├── settings          not built (see 9.6)
└── RunSaveData?      the in-progress run, at most one per profile
```

- **Profile** is the unit the player will pick on a title screen. Up to 3 slots; one is created on first use.
- **`ProfileData`** is everything that outlives a run: explicit unlock grants, unlocks already shown, and counters
  that unlock conditions (and later achievements) read.
- **`RunSaveData`** is a snapshot of `RunState`, written at checkpoints and deleted when the run ends. Continuing
  rebuilds `RunState` from it.

One rule holds it together: **the profile is the source of truth. Steam will be a mirror** (section 7).

## 3. Storage and serialization

### Files

```
<persistentDataPath>/
  profiles.idx                 slot list + last-used profile (tiny)
  profiles/<profileId>/
    profile.sav                ProfileData
    profile.sav.bak            previous good copy
    run.sav                    RunSaveData, only while a run is in progress
    run.sav.bak
    battle.sav                 BattleLogData: the pending round's decisions, only mid-battle
    battle.sav.bak
  debug-snapshots/<name>/      Save Debugger snapshots (dev only)
```

Every write goes to `*.tmp`, is read back and verified, then replaces the real file, keeping the previous one as
`.bak` (`SaveFileStore`). On load, a file that fails its checksum falls back to `.bak`.

### Format: binary save classes in a versioned envelope

- **Save classes are separate from runtime types.** `ProfileData`, `ProfileIndex` and `RunSaveData` hold only
  primitives, strings, lists and content IDs, never `ScriptableObject` references. `RunState` converts to and from
  `RunSaveData`. The file format stays stable while runtime classes change.
- **Envelope:** `magic "CRKS"`, envelope version, kind (index / profile / run), the payload's schema version, length,
  CRC-32, then the payload. A file of the wrong kind, truncated, or failing its CRC is rejected.
- **Serializer:** hand-written `BinaryWriter` payloads, one `Write`/`Read` pair per save class, with the schema
  version passed to `Read` for migrations. Chosen over Odin's binary format because it has no Unity or reflection
  dependency (works under IL2CPP unchanged, and the core is testable outside Unity) and the save classes are few.
  **Adding a field:** write it at the end, bump `SchemaVersion`, and read it only when the version says it's there.
- **No encryption.** A key hardcoded in the binary only stops honest players editing their own single-player save.
  The CRC catches corruption, which is the real risk.

### Content IDs

Saves store content by ID and resolve it through `SaveContent`: cards, enemies and allies from the databases in
`Resources/Databases`, encounters from the Game Encounter Pool plus every encounter its events chain to. A missing
ID on load (a cut card) is dropped with a warning, never a crash. Every content type's ID is its asset GUID,
`CardData` included.

## 4. Unlocks

Builds on the shape first proposed in `needs-detailing.md` section 9: **counting and answering are separate**,
and **the unlock condition lives on the content asset**, with no separate unlock database.

### The gate lives on the content

`CardData` carries an `[SerializeReference] UnlockCondition` beside `_isUnlockable` (shown only when the card is
unlockable). `AllyData` and `EncounterData` get the same pair when they need it. The set is deliberately small:

| Condition | Meaning | Status |
|---|---|---|
| `CounterAtLeast(key, n)` | A lifetime counter reached n ("win 3 runs", later "burn 100 cards") | Built |
| `WonRunAs(origin)` | Won a run as that origin | Built — Trust Fund uses it (Nepo Baby) |
| `GrantedByEvent` | Unlocked only by an explicit grant from a campaign event (below) | Built |
| Chained unlock | Unlocked once another piece of content is | Not built |

An unlockable card with **no** condition unlocks only through a grant. A grant unlocks any card, whatever its
condition.

**Answering "is this unlocked?" is a pure static function:** `UnlockRules.IsUnlocked(card, profile)`. No singleton
and no lifetime, so reward pools, the save system and editor tools all ask the same thing. The Database window's
Checks > Unlocks audit flags unlockable cards nothing can unlock (no condition or Granted By Event with no granting
event) and counter conditions on keys the game never bumps.

Conditions only read counters, which only grow, so once something is unlocked it stays unlocked.

### Beyond cards: campaigns, events and allies *(not built)*

The design is in [`unlocks.md`](unlocks.md). The code reuses what cards have, with nothing new in the profile:

- `AllyData`, `EncounterData` and `EncounterPoolData` get the same `_isUnlockable` + `UnlockCondition` pair, and
  `UnlockRules` answers for any of them. IDs are asset GUIDs and grants are ID strings already.
- Filters: the daily draw skips locked encounters; a recruit option for a locked ally shows disabled with how to unlock
  it; the run-start screen lists locked campaigns. A `GoToEncounterOutcome` chain still runs a locked encounter.
- `UnlockContentOutcome` and `HasUnlocked` take any of the four kinds. New condition: won a given campaign.
- `RunSaveData` records the run's campaign (schema bump), so Continue loads the right pool.
- The Encounter Designer's coverage strip and seed roller get an "as unlocked" toggle.

### Explicit grants from the campaign

`UnlockContentOutcome : RunOutcome` writes a card's ID into `ProfileData.GrantedUnlocks` ("the Fixer remembers
you"). `HasUnlocked : RunRequirement` lets event options and pool entries appear only in runs that started with
that card unlocked.

### When it takes effect: the next run

`SaveSystem.StartNewRun` copies the profile's unlocked set into `RunState.UnlockedContent`, and every acquisition site
(`CardDatabase.IsAcquirable`, `GenerateRewardOffer`, `HasUnlocked`) reads only that snapshot. Nothing re-checks
mid-run, and a seeded run stays reproducible. Test runs made with `RunState.Create` directly have an empty snapshot,
so locked cards never appear in them.

### Reveal

`SaveSystem.EndRun` returns the cards that run unlocked (unlocked now minus unlocked before). `GetUnlocks()` lists
every unlockable card with unlocked/seen/how-to-unlock, and `MarkUnlocksSeen` records a reveal so it happens once.
The reveal screen itself is not built.

### Dev

Console: `unlockall`, `lockall`, `unlocks`, plus the `save*` commands (`savegrant`, `saverevoke`, `savecounter`,
`savewipe`, …). The Save Debugger window has the same controls.

## 5. Achievements

**Achievements are unlocks** (decided 2026-10-03, `unlocks.md` rule 7). There is no separate achievement asset or
database: an achievement is an unlock condition on a piece of content, shown with that content's name, and the Steam
achievements mirror them. Not built beyond what cards already have.

### Counters are the design surface

Unlocks never subscribe to battle internals. `StatsTracker` (a static subscriber Bootstrap starts) listens on the
`EventBus` and bumps the run's counters, which `EndRun` folds into `ProfileData`, so a cheated run counts nothing where
cheats are enforced. `SaveSystem` also bumps counters at run start and end, and `RunState` counts what the campaign does:
battles fought and won, elites, bosses, allies recruited, community work, dirty moves, and Funds in and out.

- **Keys are `const string`s** (`ProfileCounters`), offered to conditions through an Odin `[ValueDropdown]`. Designers pick
  counters but don't invent them (code increments them), and strings stay stable in saves and assets where enum
  ordinals would shift.
- **Run-scoped counters** ("burn 30 cards in one run") live on the run and are folded into best-ever values at run end.
  Most add up; `fastest_win_turns` keeps the lowest (`LowerCounterTo`), `highest_day` and `run_win_streak` the highest
  (`RaiseCounterTo`).
- A run also keeps the profile's counters as they stood when it started (`RunState.CountersAtStart`, run save v12), so a
  `ProfileCounter` gate gives the same answer all run long.
- The day's late stops, drawn but not on the map yet, are saved with it (`RunState.LateStops`, run save v13).
- Built so far: runs started, won, lost, started and won per origin, battles fought and won, highest day, cards played,
  enemies converted, Fanatics disillusioned, and the ones marked **built** below. (Cards burned and Debt settled were
  dropped with the retired Burn and Debt code.)

**Checked at checkpoints:** end of battle, end of run, and when a counter changes (a compare, so cheap).

### Counters to add (plan, 2026-12-16)

Each is a `ProfileCounters` key bumped by `StatsTracker` or `SaveSystem`; the ones marked *best* are run- or
battle-scoped and folded into a best-ever value.

| Key | Counts | Bumped by |
|---|---|---|
| `elites_beaten` **built** | Elite encounters won | `RecordBattleVictory` (encounter `IsElite`), on its last battle |
| `bosses_beaten`, `bosses_beaten_<origin>` **built** | Boss debates won | `RecordBattleVictory` (encounter `IsBoss`), on its last battle |
| `landslides` **built** | Wins with the meter maxed | battle end (`finalOpinion >= max`) |
| `judgment_exact_wins` | Judgment wins at exactly the win line | battle end |
| `fastest_win_turns` *best, lowest* **built** | Fewest of the player's own turns in a won battle | battle end (`BattleResult.playerTurns`; `turnsToWin` counts both sides' turns) |
| `comebacks` | Wins after Opinion fell under 10% that battle | battle end (needs the battle's low point) |
| `flawless_wins` | Wins where the meter never moved against you | battle end |
| `echo_breaks` **built** | Times you broke your own Echo Chamber | `EchoChamberChangedEvent` on the player's turn; one an enemy stirs up on its own turn doesn't count |
| `whole_room_conversions` **built** | Battles where every enemy was converted | battle end (`BattleResult.wholeRoomConverted`: each enemy at least once, summons included) |
| `glamour_peak` *best* | Most Glamour held at once | Glamour change event |
| `funds_at_run_end` *best* | Funds left when a run is won | run end |
| `funds_spent` **built** | Funds spent in shops and on ads | `RunState.Pay` |
| `funds_earned` **built** | Every Fund that came in after the start | `RunState.AdjustFunds`, on a gain |
| `funds_paid_out` **built** | Every Fund that went out: `funds_spent` plus event costs and daily upkeep. Start + earned - paid out = left | `RunState.AdjustFunds`, on a loss |
| `community_work` **built** | Days of community work | `RunState.TryCommunityWork` |
| `dirty_moves` **built** | Dirty moves played on the map | `RunState.TryPlayDirty` |
| `allies_recruited` **built** | Allies recruited | `RunState.RecruitAlly` |
| `run_win_streak` *best* **built** | Runs won in a row | run end. The streak in progress is `run_win_streak_now`, cleared by a loss |
| `losses_to_<encounter>` | Losses to one named encounter (the Merienda gag) | `RecordBattleDefeat`. Only for encounters an achievement names |
| `runs_won_with_<ally>` | Runs won holding one named ally | run end. Only for allies an achievement names |

Two achievements below need a *set*, not a count: events seen and districts visited. Those go in the profile beside
`SeenUnlocks` (schema bump), with the count compared against the pool.

### Launch set (plan, 2026-12-16)

About 32, under Steam's starting limit of 100. Names are working titles. **Unlocks** says whether it gates content
(an unlock condition on that content, the current rule) or is a badge only (see open decision 8).

| ID | Name | Condition | Unlocks |
|---|---|---|---|
| `first_win` | First Term | Win a battle (`battles_won` ≥ 1) | badge |
| `first_run` | Elected | Win a run (`runs_won` ≥ 1) | a campaign or class (TBD) |
| `win_faithleader` | Ordained | Win a run as the Faith Leader | Faith Leader cards (TBD) |
| `win_celebrity` | Box Office | Win a run as the Celebrity | Celebrity cards (TBD) |
| `win_nepobaby` | Inheritance | Win a run as the Nepo Baby | Nepo Baby cards (TBD) |
| `win_all` | Clean Sweep | Win a run with every class | badge |
| `incumbent` | Crookedile Down | Beat the Incumbent (`bosses_beaten` ≥ 1) | badge |
| `incumbent_all` | Three Terms | Beat the Incumbent with every class | badge |
| `election_day` | Election Day | Reach Day 7 (`highest_day` ≥ 7) | badge |
| `landslide` | Landslide | Max the meter (`landslides` ≥ 1) | badge |
| `photo_finish` | Photo Finish | Win at Judgment on exactly the win line | badge |
| `blitz` | Blitz | Win a battle in 3 turns or fewer | badge |
| `untouchable` | Untouchable | Win a battle without the meter moving against you | badge |
| `comeback` | Comeback Kid | Win after falling under 10% Opinion | badge |
| `elite_slayer` | Party Crasher | Beat 10 elites | badge |
| `echo_breaker` | Dissent | Break your own Echo Chamber | badge |
| `streak` | Dynasty | Win 3 runs in a row | badge |
| `full_congregation` | Full Congregation | Faith Leader: convert every enemy in a battle | Faith Leader card (TBD) |
| `missionary` | Missionary | Convert 100 enemies (`enemies_converted`) | badge |
| `crisis_of_faith` | Crisis of Faith | Disillusion 10 Fanatics (`fanatics_disillusioned`) | badge |
| `star_power` | Star Power | Celebrity: hold 30 Glamour (`glamour_peak`) | Celebrity card (TBD) |
| `trust_fund` | Trust Fund | Nepo Baby: win a run with 500,000 Funds left | Nepo Baby card (TBD) |
| `coalition` | Coalition | Recruit 20 allies | an ally (TBD) |
| `big_spender` | Campaign Finance | Spend 1,000,000 Funds | badge |
| `stump_speech` | Stump Speech | Play 1,000 cards (`cards_played`) | badge |
| `seen_it_all` | Beat Reporter | See every event | badge |
| `town_crier` | Town Crier | Visit every district | badge |
| `snack_attack` | Snack Attack | Lose to Merienda | badge |
| `devils_bargain` | Devil's Bargain | Win a run holding Devil's Advocate | badge |
| `sore_loser` | Concession Speech | Lose 10 runs (`runs_lost`) | badge |
| `ghostwriter` | Ghostwritten | Win a run holding Speechwriter | badge |
| `machine` | Machine Politics | Win a run holding Party Machine | badge |

Numbers (10 elites, 100 conversions, 30 Glamour, 500,000 Funds…) are placeholders for the balance pass: an achievement
should land for a player going for it on purpose, not by accident on run one.

## 6. Campaign and run lifecycle

**Built:** `SaveSystem` owns a run's lifetime.

- `StartNewRun(origin, seed, skipIntro)`: the origin's starter deck, the profile's unlock snapshot, `runs_started` and
  `runs_started_<origin>`, first save. `skipIntro` skips the class's scripted Day 1 ([`ftue.md`](ftue.md) §7).
- `ContinueRun(pool, out openEvent)`: rebuilds `RunState` from `run.sav` (falling back to `.bak`).
- `Checkpoint(openEventId)`: writes `run.sav` for campaign runs only. `CampaignFlow` calls it on every map redraw
  and before each battle, `PostBattleFlow` between rounds; an event that's open but unanswered is saved so a resume
  reopens it. A checkpoint with no pending battle deletes `battle.sav`.
- `SaveBattleLog` / `LoadBattleLog` / `ClearBattleLog`: the pending round's decisions (see below).
- `EndRun(victory)`: folds the run's counters into the profile, updates won/lost/per-origin/highest-day, saves the
  profile, deletes `run.sav`, clears `RunState`, and returns the cards that became unlocked. Called when the last day
  is survived (victory) and when a campaign battle is lost.
- `AbandonRun()`: drops the run without counting it.

`CampaignFlow` continues the profile's saved run on entry, or starts a new one with its inspector origin and seed.

**Resume granularity: the decision.** `run.sav` is never written mid-battle: it stays as it was when the round began.
Alongside it, `battle.sav` (`BattleLogData`) holds the round's decisions, keyed by encounter ID and round index:
card plays (hand index and focused enemy), End Turn and card-choice answers (indices into the offered
cards). A battle is deterministic from its seed (`BattleRandom`, drawn from the restored `RunRng`), so a resume starts
the same round and `BattleInputLog.StartBattleWithReplay` feeds the decisions back with every delay and card VFX
skipped. The replay answers a card choice as the player does: on its next step, when everything that doesn't wait for
the answer has run. Whatever must find the cards as the answer leaves them waits for it
(`BattleManager.CardChoiceAnswered`): the later effects of the card or passive that asked, the passives and the first
turn at the battle's start, the passives at a turn's start, and a repeat of the card that asked. Quitting on the result or reward screen replays to the end and offers the
same reward. If content changed since the save and a decision no longer fits, the replay stops there and the player
carries on from that point.
Save & Quit (map and battle) just quits: everything is already on disk, and launching the game continues the run.

**Deterministic resume:** the run RNG is `RunRng`, a xorshift128 generator behind the `System.Random` API, whose
four-`uint` state is saved. Same seed and same choices give the same run, across a save and reload.

**What a `RunSaveData` holds:** origin, seed, RNG state, deck (card ID + upgraded), allies, funds, credibility, time
(minutes remaining and elapsed, max hours), day, today's paid event visit count, district
(by asset name), visited locations, flags, today's locations, pending battle, next encounter, open event or shop,
next-battle Hostility, battle queue and round, the run's unlock snapshot and run counters.

An open "pick a card" prompt (upgrade or remove) is saved as its kind, prompt and candidate deck indices (v5). An open
shop is saved by encounter ID (v6), and purchased offer keys and the used shredder remain in the run flags. The
shop's rolled stock is saved as card IDs (a null slot is a sold card) and ally IDs (v7). Both resume on Continue. A card
prompt is dropped if a deck card was cut since. `EndRun` publishes `RunEndedEvent`
(victory, origin, unlocked cards, cheated) after the profile is saved. The ended run stays in memory until the campaign
scene takes it for the run summary (`ui-elements.md`) or another run starts, so quitting on the summary loses it.
**Not built:** achievement evaluation at run end.

## 7. Steam

- `IAchievementPlatform` with `SteamAchievementPlatform` (Steamworks.NET `SteamUserStats.SetAchievement` +
  `StoreStats`, gated on `SteamManager.Initialized`) and a no-op version for non-Steam and dev builds.
- **Local first:** an achievement unlocks in the profile, then mirrors to Steam. On startup, anything unlocked locally
  but missing on Steam is pushed again (handles offline play). Steam never unlocks anything locally.
- **Steam stats:** mirror `runs_won`, `battles_won`, `enemies_converted`, `cards_played`, `landslides` and `elites_beaten`
  as INT stats (Increment Only, Set By Client), set when they change, stored with `StoreStats` at the same
  checkpoints. `IndicateAchievementProgress` at 25/50/75% for the counted achievements (missionary, stump speech,
  elite slayer). Steam's global unlock percentages double as free balance data.
- **Steam Cloud:** use Auto-Cloud on `profiles/`. Needs the real AppID (`SteamManager` still uses 480).
- **Profiles vs Steam accounts:** Steam achievements belong to the Steam account, so any profile on that account
  earns them. Accepted; it's how most games with profiles behave.
- **Gate:** every write goes through `SteamManager.ProgressAllowed`, so a cheated run sends nothing.

### Release requirements (checked against Valve's docs, 2026-12-16)

- **AppID:** a real one through Steam Direct before achievements, stats, Cloud, Deck review or a store page.
  `steam_appid.txt` and `SteamManager` still say 480.
- **Steam Deck Verified** (`partner.steamgames.com/doc/steamhardware/compat`): the default controller setup reaches
  everything with no settings change; glyphs match the active controller (built: `InputDeviceFamilyResolver` asks
  Steam Input for Deck and Steam Controller); text entry uses Steam's on-screen keyboard (only the dev console takes
  text today); **the smallest text is at least 9 px tall at 1280×800, 12 px recommended** (the UI is authored at
  1080p and scales by about 0.74 on the Deck, so small text needs an audit); 1280×800 (16:10) is the recommended
  resolution (the layout targets 16:9 and needs a 16:10 pass); 30 fps at 800p; no "unsupported" warnings or
  launchers. Without a Linux build, Valve tests the Windows build under Proton.
- **Store assets:** header 920×430, small 462×174, main 1232×706, vertical 748×896, at least 5 gameplay screenshots
  at 1920×1080 (4 suitable for all ages), optional background 1438×810. **Library:** capsule 600×900, header
  920×430, hero 3840×1240 (no text, 860×380 safe area), logo 1280 wide and/or 720 tall on transparent PNG.
  **Icons:** shortcut 256 or 512, app icon 184×184 JPG.
- **AI disclosure:** players' AI-generated content must be disclosed on the store page (rules rewritten January 2026;
  dev tools are exempt). The plan is to replace all AI art before launch, which removes the need.

## 8. Build order

1. **Foundations — done.** Card IDs → asset GUIDs; save classes, envelope, atomic writes; profiles; old
   `SaveManager`/`SaveData` deleted; first NUnit Edit Mode tests.
2. **Unlocks — done**, including the reachability audit (Checks > Unlocks). `UnlockCondition` on cards, `UnlockRules`,
   unlock-aware acquisition, `UnlockContentOutcome`, `HasUnlocked`, `unlockall`/`lockall`.
3. **Run lifecycle — done** in `SaveSystem`, including `RunEndedEvent`; the run-end reveal screen is not built.
4. **Unlocks beyond cards — when locks go on** (everything is unlocked for now). Classes, campaigns, events and allies.
5. **Achievements.** More counters on `StatsTracker`, then an achievements view over the unlocks (no separate data).
6. **Run save/resume — done**, except a title screen with "Continue run" (the campaign scene continues
   automatically for now).
7. **Steam — not started.** Achievement mirror and resync, Cloud, real AppID.
8. **Save debugging — done.** `SaveDebug`, the Save Debugger window, `save*` console commands.

## 9. Open decisions (recommended default first)

1. **Serializer.** *Decided: hand-written binary* (see section 3).
2. **Resume granularity.** *Built as: campaign map only; mid-battle quits restart the battle* · full mid-battle saves (needs
   every status, pile and pending choice serialized; large and fragile).
3. **When unlocks apply.** *Built as: next run* · immediately, mid-run.
4. **Profile count.** *Built as: 3 slots* · unlimited.
5. **Unlock sources.** *Counters and campaign events only; achievements are the same thing* · a meta-currency shop
   (not planned).
6. **Settings.** *Global (audio, video, input) with per-profile gameplay options only* · fully per profile.
7. **What else is unlockable?** *Decided 2026-10-03: classes, campaigns, events and allies too.* Design in
   `unlocks.md`; not built yet, only cards are unlockable today.
8. **Badge-only achievements.** Most of the launch set (§5) unlocks nothing, but the current rule says an achievement
   *is* an unlock condition on content. *Recommended: a small `AchievementData` asset (asset-GUID id, Steam API name,
   icon, the same `UnlockCondition`) for badges, while content-gating achievements stay conditions on their content* ·
   give every achievement a piece of content to unlock · drop badges.
9. **Real-player analytics.** *Recommended: none at launch; the playtest bots plus Steam's global achievement
   percentages cover balance, and opt-in telemetry with a privacy notice comes only for closed playtests* · opt-in
   telemetry in the shipped game · none ever.
