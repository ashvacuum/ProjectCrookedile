# Crookedile

Unity deck-builder: a political-campaign roguelike. Battles are card fights over an Opinion
Meter; between them a seven-day campaign map offers encounters that cost Hours.

`docs/` is canonical for design — `core-design.md`, `metagame-campaign.md`,
`campaign-encounters.md`, `enemy-design-bible.md`. When code and docs disagree about intent, the
docs win; say so rather than quietly following the code.

## Environment

- **Unity 6000.3.7f1.** **Input System only** (`activeInputHandler: 1`) — `Input.GetKeyDown` and
  friends throw at runtime. Use `Keyboard.current` / `Mouse.current`. This has silently killed
  working features twice.
- **Odin (Sirenix) is available everywhere**, auto-referenced without an asmdef entry. Reach for
  attributes before writing a custom editor.
- Assemblies: `Core` → `Utilities` → `Runtime` → `UI`, plus `Editor` and `Tests`. Runtime code
  cannot see `UI`; editor-only APIs need `#if UNITY_EDITOR` when they live in a runtime class.

## Patterns that carry the codebase

- **`[SerializeReference]` polymorphic content.** `BattleEffect`, `RunOutcome`, `RunRequirement`,
  `BattlePassive`, `StatusBehavior`. To add one: a `[Serializable]` subclass with its own fields
  and description override. No registry, no factory, no other file changes.
- **One mechanic per effect type.** Give each distinct mechanic its own `BattleEffect` subclass
  with only its relevant, clearly named tuning fields. Do not dispatch unrelated mechanics through
  an enum, boolean, or string selector (for example, a single effect that chooses between a Debt
  waiver, free Borrows, and settlement delay). Compose cards from effects and passives instead.
  Keep dependent steps of one mechanic together (for example, paying Glamour before applying Weakened).
  Enums may select a target, source, filter, or amount formula within one mechanic. When splitting
  an existing effect, migrate every base, upgraded, and nested serialized reference while preserving
  asset GUIDs, reference IDs, tuning values, and assigned assets; remove the old selector type only
  after all users are migrated. Verify both runtime behavior and Database/Inspector authoring.
- **`GameLogger`, not `Debug.Log`.** `GameLogger.LogInfo<T>(...)` takes its category from the
  class's `[Debuggable("Category")]` attribute, which is inherited — mark a base class once.
- **Asset IDs come from the asset's file GUID** (`EncounterData`, `EnemyData`, `AllyData`).
  Never mint `Guid.NewGuid()` for a new id field: duplicating an asset copies the value and two
  assets answer to one id.
- **`EventBus` is notification-only** (UI, VFX, log, audio); `Singleton<T>` for managers. Game rules that
  react to a state change are called directly and in order by `BattleManager` (e.g. `ApplyHostilityRules`,
  hooked in through `BattleStats.HostilityRules`), never subscribed. Requests that need an answer go through a
  `BattleManager` hook (`RequestCardChoice`), not an event with a callback. Passives still run off the bus.
- **One class per job around a card in battle** (`Gameplay/Battle`): `DeckManager` moves cards between piles,
  `CardPlayController` plays one, `CardPrices` says what it costs now and pays for it, `CardCostOverrides`
  (`deck.Costs`) holds what effects did to costs, and `CardAllowance` (`deck.Allowance`) holds Allowance points. Call
  the one that owns the job; don't add forwarding methods to the others.
- **In battle every copy of a card is its own `CardData` object** (`DeckManager.NewCopy`), so a reference means one
  copy. Compare `ID`s to ask whether two cards are the same card, and put cards into a battle only through
  `DeckManager`. The run's deck still shares the asset between copies.
- **Every UI panel subclasses `UIPanel`** (`UI/Framework/UIPanel.cs`): subscribe with `On<T>` in `OnEnable`
  (auto-unsubscribed on disable; override `OnDisable` only to call `base.OnDisable()`). Battle panels subclass
  `BattlePanel`, which adds `Battle` (`BattleManager.Current`). No BattleUI field or Bind call. `UIView` popups
  are `UIPanel`s too and find their `UIRouter` themselves.
- **Battle rules roll on `BattleRandom`** (`Gameplay/Battle/BattleRandom.cs`), never `UnityEngine.Random` or
  `RandomHelper`: it is seeded per battle from `BattleSetup.seed` (a draw from the run's `Rng`), so a battle
  replays from the run seed. `UnityEngine.Random` is for cosmetics only (audio pitch, VFX).
- **Saves go through `SaveSystem`** (`Data/Save`): binary save classes with a schema version, content stored by
  asset-GUID ID. A new `RunState` field that must survive a reload also goes in `RunSaveData` and
  `RunState.Save.cs`. See `docs/meta-progression.md`.
- Databases (`GameDatabase<T>`) self-refresh on asset import via `DatabaseAutoRefresh`.

## Conventions

- Private serialized fields `_camelCase` with `[SerializeField]`; expose via read-only properties.
- `[Tooltip]` on anything a designer edits — these assets are authored, not just read.
- Formatting is CSharpier-style; match the file you're in rather than reformatting it.
- Comments state the invariant that holds now. Explaining what a change fixed belongs in the
  commit message.
- Mark deliberate simplifications with a `ponytail:` comment naming the ceiling and the upgrade
  path.

## Docs

- Every doc in `docs/` opens with the standard header (Kind, Status, Updated, Summary, Source of truth,
  Related — format in `tools/check_docs.py`). The readme's documentation map is generated from those headers.
- Run `python3 tools/check_docs.py --fix` after adding or editing a doc, adding or renaming a card, or pulling
  the card-art workbook. It regenerates the map, adds workbook rows for new cards, and fails on dead links,
  unlisted files in `docs/`, or workbook rows naming cards that no longer exist. Bump a doc's Updated date
  when you change it.
- The card assets own the workbook's Card, Rarity and Type columns; the Google Sheet owns Mechanic and Subject.

## Authoring tools (menu: Crookedile)

- **Database** — the one content window, a tab per type: Cards, Enemies, Statuses, Allies, Origins, Encounters,
  Battle sessions, Hints & Tutorials, Building blocks (every `[SerializeReference]` effect, trigger, condition, outcome and
  requirement, with its fields and users) and Checks (project-wide audits). Search, filters, sortable columns,
  audit badges, a preview and the inline inspector. Check here before assuming data is fine. Shared browser in
  `Editor/Database/ContentTab.cs`; to add a type, write one `ContentTab<T>` subclass (columns, filters, audit,
  preview) and list it in `DatabaseWindow`; a new project-wide audit is a provider in `ContentChecks`. Don't build
  new standalone browser windows.
- **Encounter Designer** — day-window timeline, dependency graph, multi-seed schedule simulation,
  and CSV import from `docs/campaign-ideation.xlsx`.
- **Save Debugger** — profiles, counters, unlocks (toggle grants), the run save as readable text,
  named snapshots of the whole save folder, and corruption tests for the backup fallback. The dev
  console has the same tools as `save*` commands (`saveinfo`, `savesnap`, `saveload`, `savewipe`, …).
- Backquote (`` ` ``) opens the in-game dev console: `[CheatCommand]` methods plus log control
  (`logs`, `log <category> <level>`, `filter`). Cheats need the `CHEATS_ENABLED` define
  (Ctrl+Shift+C) to be compiled in, and `Cheats.Enabled` to run: on in the editor and development
  builds, otherwise turned on by the `-cheats` launch argument or by typing `Cheats.EnableCode`.
- **A cheat command acts directly** on `RunState`, `BattleManager.Current` or `SaveSystem`, never through an
  EventBus event. Mark one that only reads or changes debug output `Safe = true`; any other flags the run as
  cheated (`RunState.Cheated`), and where `Cheats.Enforced` such a run earns no profile progress. Gate Steam
  achievement and stat writes on `SteamManager.ProgressAllowed`. `Code = "..."` gives a command a typed cheat code.
- Runtime `OnGUI` receives no input here (Input System only), so IMGUI is draw-only: fine for a read-out,
  useless for anything clickable.

## Known soft spots

- `Tests/EditMode` (NUnit, Unity Test Runner > Edit Mode) covers what needs no running battle: saves, campaign
  rules, rewards, card text, asset checks. `Tests/PlayMode` runs battles. Its `CardSmokeTests` plays every card
  against a receptive, neutral and hostile enemy and fails on loops, errors or a stuck battle: a smoke test, not a
  check of card text. `PassiveLoopTests` fails when passives can set each other off without end. Other tests build cards from effects in code (`Tests/PlayMode/TestContent.cs`) rather than loading card
  assets, so retuning a card never breaks them; card-specific tests wait until the cards are final.

## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

Rules:
- When graphify-out/graph.json exists, use the graph before your first grep, search or source-file read for a codebase question, and put this rule in every subagent prompt that explores code. For a precise structural lookup, run a terse `file:line` command — `graphify def NAME`, `graphify callers NAME` / `graphify callees NAME` (add `--depth 3` for callers of callers), `graphify chain FROM TO`, `graphify importers FILE`, `graphify tests NAME`, or `graphify outline FILE`; `callers` already cross-checks with rg, so do not grep again to confirm. Use `graphify query "<question>"` for a broad question about how a feature spans files. Read raw files only for the lines these commands point to. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. When the answer is under a Markdown heading, `graphify section "<heading>"` prints that section's text, so the .md need not be opened. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn or suggest skipping the graph rebuild or its hooks.
