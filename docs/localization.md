# Localization (v0.1)

> **Kind:** Systems · **Status:** Partly built · **Updated:** 2026-12-22
>
> **Summary:** Every player-facing string comes from a string table, so a language can be added without touching code or game assets. Covers the languages, the Loc class, text and keyword rules, the phases and tests, and the file-by-file plan for phase 1 (five cards and one event). Phase 1 is built; the rest is not.
>
> **Source of truth:** this doc · **Related:** [`naming-glossary.md`](naming-glossary.md) · [`campaign-encounters.md`](campaign-encounters.md) · [`core-design.md`](core-design.md) · [`meta-progression.md`](meta-progression.md)

Sections 1 to 9 are the spec of 2026-12-22. Section 10 records what checking it against the code found, and section 11 is
the phase 1 plan. Where section 10 corrects the spec, section 10 wins once approved.

## 1. Goal and scope

Every player-facing string in Crookedile comes from a string table, so a language can be added without touching code or
game assets. Build it in phases. Phase 1 proves the approach on five cards and one event.

| Order | Languages | Notes |
|---|---|---|
| Launch | English (`en`) | Source text |
| Launch | Taglish (`en-PH`) | Story text only; card rules, keywords and menus stay in English |
| Launch | Spanish (`es-419`) | One neutral Spanish that leans Latin American |
| Launch | Brazilian Portuguese (`pt-BR`) | |
| SEA update | Thai (`th`), Indonesian (`id`), Malay (`ms`) | Test Thai in the new card frame now |
| Later | Full Filipino | Only if players ask for it |

**In scope:** card, status, enemy, ally, event, hint, tutorial, settings and menu text, plus text drawn by code.

**Out of scope:** voice, text painted into art, the dev console, editor tools, logs and right-to-left languages.

## 2. How it works

Use the Unity Localization package, version 1.5, behind one small class called `Loc`. Game code never calls the package
directly, so a later package change touches one file.

### 2.1 English stays in the assets

Designers keep writing English in the card, event and ally assets. An editor tool copies it into the English table. At
runtime, `Loc` looks up the current language by key and falls back to the English in the asset. No card asset needs its
text fields migrated.

| Text | Table | Key |
|---|---|---|
| Card, enemy, ally and event text | Content | `card.<guid>.name`, `event.<guid>.body` |
| Event choices | Content | `event.<guid>.option.<optionId>.label` |
| Effect, trigger, condition and status sentences | Rules | `fx.draw_cards.fixed`, `status.guilt.name` |
| Menus, buttons and settings | UI | `ui.settings.vsync` |

- Asset keys use the file GUID the assets already store as their ID.
- `EventOption` needs a new stable `_optionId`. Using the list position would attach translations to the wrong choice when
  options are reordered.
- `CardName`, `AllyName` and similar properties stay English, because `PolicyTrayUI` and `CampaignFlow` compare cards by
  name. Add `LocalizedName` beside them for the UI.

### 2.2 The Loc class

```csharp
namespace Crookedile.Data.Localization
{
    public static class Loc
    {
        #region Lookup
        /// <summary>A sentence from Rules or UI, with named arguments.</summary>
        public static string Get(string key, params (string name, object value)[] args);

        /// <summary>Text that lives on an asset. Falls back to the asset's English.</summary>
        public static string Asset(string kind, string id, string field, string english);
        #endregion

        #region Language
        public static string Current { get; }
        public static UniTask SetLanguage(string code);
        #endregion
    }
}
```

- It lives in `Assets/Scripts/Data/Localization`, in the `Crookedile.Runtime` assembly.
- It must also work outside Play Mode, because the Database window and card previews call `GetDescription()` there.
- A missing key shows `[!key]` in the editor and development builds. Release builds show English and log one warning per
  key.

### 2.3 Starting up and switching language

1. Bootstrap starts localization right after Steam, before any service that shows text. **Initialize Synchronously** is
   on, because every Bootstrap step is synchronous.
2. Set **Preload Behavior** to Preload Selected Locale And Fallbacks.
3. Pick the language in this order: the player's saved choice, Steam's language, then English.
4. Map Steam's `spanish` and `latam` to `es-419`, and `brazilian` and `portuguese` to `pt-BR`. Taglish is only ever picked
   by hand. `StartupLanguage`, the startup selector in the Localization Settings asset, makes this pick before any text
   loads. Never switch language while the game is starting: the switch waits for the old language's files to unload, which
   can't happen during the first frame, so the game freezes.
5. `Loc.SetLanguage` loads the new tables, saves the choice in `GameSettings`, then publishes `LanguageChangedEvent`. Open
   panels refresh when they hear it.

For launch, let players change language only from the title screen. During a run, show the setting greyed out with a short
note. That avoids refreshing a battle halfway through.

An empty save (a profile that has never played) is asked for its language on the title screen, then shown the satire note:
the game is satire, and any relevance to real-world politics is coincidental. Both are asked once per profile, tracked by
`GameSettings.IntroSeenBy`. The text is in the UI table under `ui.intro.*`.

Release builds offer only the languages in `Loc.Released`, today English and Taglish. Add a language there when its
translation is ready; the editor and development builds list them all.

Each language needs Fallback Locale metadata pointing to English. Unity describes both settings in its Localization
Settings and Locale pages.

## 3. Text rules

Every sentence a player reads is one template with named values. Code chooses the template and supplies the numbers. It
never joins sentence pieces.

### 3.1 Templates

| Today in code | Template |
|---|---|
| `$"Draw {n} cards"` with a special case for 1 | `Draw {count:plural:1 card\|{} cards}` |
| `$"Shift Opinion by {amount}{target}{cap}"` | One full sentence per target, such as `fx.apply_opinion.all_hostile` |
| `$"If {test}: {then}"` | `If {condition}: {effects}` |
| `string.Join(", then ", parts)` | `join.then` = `{a}, then {b}` |

- A value may be a number, or a complete phrase that has its own key, such as "every enemy is Receptive".
- Convert `EffectText` first. Its unit, amount, condition and target phrases feed most effects.
- A card whose assembled text reads badly gets an override in its Description field, such as `Sway {0}, or {1} if Behind`.
  `{0}` and `{1}` are the numbers of the generated English text in order, so an override stays right after a retune and
  covers the upgraded card. The Upgraded Description field is for upgrades that change more than numbers. Retain, Innate,
  Allowance, Owed and the cost discount are added around it.
- A card in hand shows its scaled amounts as they stand. An override marks them as `{=0 formula|now|zero}`, where 0 is the
  card's first scaled amount: `Sway {0}{=0, then {1} per Hostile enemy|, then #|}` reads "Sway 4, then 6", or "Sway 4" when
  no enemy is Hostile. `{=0 {0}× your Glamour}` alone shows just the amount. Outside battle, in passives, and for amounts
  that depend on the target or the Energy paid, the formula shows. Translators keep the marks and translate the words.
- An override is one Content row, `card.<guid>.desc` (and `card.<guid>.desc_up`), so a translator rewrites the whole
  sentence and may reorder the numbers. The sync tool adds the keyword markers to that row. A language can also override a
  card that has none in English by adding the row.
- Allies use the same override, `ally.<guid>.desc`, and the same `{0}` numbers.
- Enemy moves use it too, `enemy_move.<guid>.desc`. Leave it blank unless the generated text reads badly: the generated
  text already says Denial instead of Support, names who is summoned and states a Counter's trigger. A move that targets
  "all allies" needs an override, because the shared phrase for that target means the player.
- `CardText.txt` records the generated text of cards, allies and enemy moves beside each override. Changing the effects fails the test until someone
  rereads the override and records again.
- Plural forms follow the table's language. See Unity's plural formatter page.

### 3.2 Keywords

`KeywordGlossary` finds keywords by searching for the English word, so every tooltip would stop working in Spanish. Mark
keywords in the template instead:

```text
en   [soothe:Soothe] {amount}
es   [soothe:Calma] {amount}
```

The word before the colon is a fixed ID, and the word after it can take any form the sentence needs. The Spanish here only
shows the format; it is not an approved translation.

- `Linkify` turns each marker into the existing link and style tags.
- A new `KeywordGlossary.Strip` removes markers for logs, CSV exports and editor windows.
- Glossary entries and tooltips are looked up by ID, not by display name.
- Agree one translation per keyword before translating any cards. In English, a push on the meter is always "Sway".

### 3.3 Taglish

`en-PH` covers event text, choices, enemy lines, flavor text and character intros. Leave its Rules and UI tables empty so
they fall back to English.

### 3.4 Card fit

Measured on the card prefab on 2026-12-22, in Lilita One (Thai in Leelawadee UI, not counting vowel and tone marks):

| Field | Box | Font size | English | Spanish | Thai |
|---|---|---|---|---|---|
| Name | 170 × 26, one line | 14 (largest) | 25 | 27 | 26 |
| Name | | 10 (smallest) | 36 | 37 | 36 |
| Description | 184 × 74 | 14 (largest) | 118 | 118 | 103 |
| Description | | 11 | 237 | 213 | 160 |
| Description | | 9 (smallest) | 335 | 323 | 246 |

Write English names in **26 characters** and descriptions in **180**, which leaves room for text 30% longer. The tests fail
past 36 and 213. Two names are at or over 26 today: "I Know You Are But What Am I" (28) and "Blessed are the Persecuted"
(26). The longest description is 109.

Each frame's description box now matches its own parchment, from 184 × 72 on Pressure down to 168 × 59 on Scandal. The
table was measured at 184 × 74, so expect a little less room on Policy and Scandal.

### 3.5 Fonts

- Lilita One, Inter and Bangers cover `áéíóúüñ¿¡ãõâêôàç` in upper and lower case. Lilita One has no `₱` and borrows
  Inter's as a fallback.
- Thai needs a fallback font, and break marks (U+200B) added between words when the text is imported. Both were tested on
  one card with a Windows font, which can't ship. Noto Sans Thai (Open Font License) is the suggestion for the SEA update.

## 4. Phase 1: prove it on five cards and one event

Phase 1 is done when these six assets read correctly in English, Taglish and a fake stretched language, with no change to
how they play.

| Card | Text today | What it tests |
|---|---|---|
| Family Favor | Owed. Draw 1 card | Plurals (the upgrade draws 2) and a card keyword |
| Charm Offensive | Deal 3X Sway, gain 3X Support, Soothe X (X = Energy spent) | X cost and three keywords in one sentence |
| Altar Call | Soothe 3. If every enemy is Receptive: Gain 1 Energy. Shift Opinion by 2 | A condition and several effects |
| Public Penance | For each Guilt enemy: Shift Opinion by 4 (that enemy) | A status name inside a sentence |
| Tithe | At turn start if every enemy is Receptive: Gain 1 Energy | A passive with a trigger and a condition |

The event is **Anonymous Envelope**: a title, map blurb, body, three choices and three result texts. Write its Taglish
version for this phase.

### 4.1 Build steps

1. Add `com.unity.localization` 1.5. Reference it from the Runtime and Editor assemblies.
2. Create the `en`, `en-PH`, `es-419` and `pt-BR` locales plus a pseudo-locale, and the three tables.
3. Write `Loc`, start it in Bootstrap, and add the saved language to `GameSettings`.
4. Replace the old `LocalizationManager`, `LocalizationData` and `Localization` helper. Point the `setlang` cheat at
   `Loc.SetLanguage`.
5. Add `_optionId` to `EventOption` and fill it in on existing events.
6. Build the editor tool that copies English from assets into the Content table. It must be safe to run repeatedly.
7. Convert `EffectText`, the shared amount helpers in `BattleEffect`, and the effect, trigger, condition and status classes
   these cards use.
8. Move `KeywordGlossary` to marked keywords. Keep the old English search for text that isn't converted yet, and remove it
   in phase 2.
9. Add a Language row to `SettingsView`.
10. Put one long Spanish card and one Thai card in the new frame, and record the real character limits.

### 4.2 Decide first: what event choices show

`CampaignFlow` currently prints every outcome under a choice before the player picks it. "Take it" would show
`Gain 50 Funds, Set flag "took_envelope"`. That breaks the event rule that payoffs stay hidden and flags never appear.

Fix this before converting outcome text. Show only the requirements beforehand, and give flag outcomes a line such as
"They'll remember that." afterwards.

### 4.3 Done when

- [x] All five cards and the event switch language from the title screen without a restart
- [x] English card text matches today's text, apart from agreed wording fixes
- [x] Keyword tooltips work in the pseudo-locale
- [x] Taglish shows its own event text and English rules
- [x] A missing key shows as `[!key]` in the editor and as English in a release build (a key with no English shows bare)
- [x] The Database window and card previews show text outside Play Mode
- [x] Existing EditMode and PlayMode tests pass

The card texts in the table at the top of this section are from before the wording was shortened on 2026-12-22.

## 5. Later phases

Start phase 2 only after the phase 1 checklist passes.

| Phase | Work | Done when |
|---|---|---|
| 2. Rules text | Convert the rest of about 290 text overrides in 175 files, then remove English keyword matching | Every card reads correctly in the pseudo-locale |
| 3. Story and menus | Events, enemies, allies, hints, tutorials, prefab labels and text set in UI code | No untranslated text in a full pseudo-locale run |
| 4. Launch translation | Taglish written in-house; Spanish and Portuguese sent out once the cards are final | Each language has been played through by a native speaker |
| 5. SEA update | Thai, Indonesian, then Malay | Same check, plus Thai line breaks |

In phase 2, sort by use: convert the effects that real cards use first. The cleanup Sheet lists 85 content types that no
asset uses, so decide whether to delete those before converting them.

Translators work in Google Sheets or CSV and never open Unity. Give them the keyword list, a screenshot per screen, and a
note on any joke that depends on Philippine politics. When English changes after translation, mark that row for review
instead of silently keeping the old translation.

## 6. Tests to add in EditMode

- Every card and event has English text for each key it needs.
- Every template formats without error, with counts of 0, 1, 2 and 10.
- Every keyword marker uses an ID that exists in the glossary.
- Each translation has the same named values and keyword IDs as the English.
- Names and descriptions stay within the measured limits.

## 7. Rules for new content from now on

- Don't build player text by joining strings in code.
- Don't look anything up by its display name. Use the asset ID.
- Don't put words inside art. Draw them as text on top.
- Format numbers and percentages with the current language.

## 8. How to work on it

Work on a branch and do phase 1 only. Follow `CLAUDE.md`, including `_camelCase` private fields, `#region` blocks and
`GameLogger`. Propose a plan that names the files before writing code. Stop and ask if a step would change saved games or
rewrite many card assets.

## 9. Open questions

- [ ] Do card names get translated, or stay in English everywhere? The spec supports both.
- [ ] Who writes the Taglish? Anonymous Envelope has a draft by Claude that needs a native speaker's edit.
- [ ] Is one Spanish for Spain and Latin America acceptable at launch?
- [x] Shift Opinion and Sway are one mechanic (decided 2026-12-22), with one keyword ID, `sway`, and one tooltip. Cards
  now say Sway everywhere ("Sway 5"), which also shortened them.

## 10. What checking the code found (2026-12-22)

| Spec says | Found | Plan |
|---|---|---|
| Localization starts first in Bootstrap | Steam's language can only be read after the Steam step | Order becomes Steam, Localization, then the rest. The Steam step shows no text |
| Strip markers in logs, CSV exports and editor windows | Only `CardButton` calls `Linkify`. The policy tray, ally lists, shop, post-battle and enemy intent text show descriptions raw, so players would see `[soothe:Soothe]` | Strip inside `CardData.Description`, `GetDescription`, `AllyData.Description` and `EnemyMoveData.Description`. `CardButton` alone reads a new marked version |
| Fonts must cover the accents and ₱ | Inter and Bangers cover all of it. Lilita One has every accent but no ₱. None has Thai. The three SDF assets are dynamic with no fallback fonts | Add Inter as Lilita One's fallback, and a Thai font as a fallback |
| Family Favor tests a card keyword | Owed, Innate and Allowance have no glossary entry, so Owed has no tooltip today | Add an Owed entry. This is new visible text |
| Payoffs stay hidden (event rule) | No doc in `docs/` states this rule | Write it into `campaign-encounters.md` with the code change |
| A pseudo-locale | Unity's generated pseudo text would probably alter the IDs in keyword markers (not tested) | The sync tool writes a stretched table that leaves markers and `{values}` alone |
| Release builds show English for a missing key | `Loc.Get` receives no English, so a Rules or UI key missing from the English table has nothing to show | An EditMode test fails when code uses a key the English table lacks |
| About 290 text overrides in 175 files | 303 in 184, counting effect, outcome, trigger, condition and status text | Phase 2 is slightly larger |
| Replace the old localization classes | No scene, prefab or asset uses them. Only the `setlang` cheat and one Checks provider do | Safe to delete |

`core-design.md` §7 already says **Sway** pushes the meter, so the docs answer the last open question in
section 9. Card text has said Sway everywhere since 2026-12-22.

The package also brings in Addressables, which adds an `Assets/AddressableAssetsData` folder and a content build to every
player build.

## 11. Phase 1 file plan (built)

No step changes the save format or edits a card asset. Step 4 adds one line per choice to the 32 event assets. Each step is
one or more commits and is checked before the next starts.

| Step | Files | Check |
|---|---|---|
| 1. Event choices show requirements only; outcomes appear with the result | `Data/Campaign/RunOutcome.cs` (a player-facing line beside the designer one, so the Inspector keeps flag names), `Data/Campaign/EventEncounterData.cs`, `Gameplay/Campaign/CampaignController.cs`, `UI/Campaign/CampaignFlow.cs`, `docs/campaign-encounters.md` | Play Anonymous Envelope: no payoff before the pick, no flag name at any point |
| 2. Record today's English for every card, base and upgraded | New `Tests/EditMode/CardTextTests.cs` and its text file | Test passes on unchanged code |
| 3. Package, locales, tables, `Loc`; delete the old classes | `Packages/manifest.json`, `packages-lock.json`, `Crookedile.Runtime.asmdef`, `Editor/Crookedile.Editor.asmdef`, new `Assets/Localization/`, new `Data/Localization/Loc.cs`, `Runtime/GameSettings.cs`, `UI/Bootstrap.cs`, `Managers/CheatsManager.cs`, `Editor/Database/ContentChecks.cs`; delete `LocalizationManager.cs` and `LocalizationData.cs` | **Gate:** one key resolves in Play Mode, in the Database window outside Play Mode, and in a release build. If any fails, stop and report |
| 4. Choice IDs | `Data/Campaign/EventEncounterData.cs`, 32 event assets | Reordering or duplicating a choice keeps IDs stable and unique within the event |
| 5. Sync tool, stretched language and localized asset text | New `Editor/Localization/LocalizationSync.cs`, `CardData.cs`, `EncounterData.cs`, `EventEncounterData.cs`, `CardButton.cs`, `PolicyTrayUI.cs`, `BattleLogPanel.cs`, `LocationCard.cs`, `LocationPinsView.cs`, `CampaignFlow.cs`, `CampaignController.cs` | A second run changes no file |
| 6. Marked keywords | `KeywordGlossary.cs`, `CardButton.cs`, `EnemyIntentDisplay.cs`, `CardData.cs`, `AllyData.cs`, `EnemyMoveData.cs`, `BattleEffect.cs`, `Editor/Database/BuildingBlocksTab.cs` | Step 2 test still passes; no raw marker in any of those screens |
| 7. Rules text for the five cards | `EffectText.cs`, `BattleEffect.cs`, `DrawCardsEffect.cs`, `CharmOffensiveEffect.cs`, `ReduceHostilityEffect.cs`, `GainActionPointsEffect.cs`, `IfContextValueEffect.cs`, `ApplyOpinionEffect.cs`, `ForEachEnemyWithStatusEffect.cs`, `BattlePassive.cs`, `TurnStartTrigger.cs`, `ContextValueCondition.cs`, `StatusBehavior.cs`, `StatusBehaviors.cs`, `CardData.cs`; new `Tests/EditMode/LocalizationTests.cs` | Step 2 test still passes for every card; the section 6 tests pass |
| 8. Language row | `UI/Input/SettingsView.cs`, `Prefabs/UI/SettingsView.prefab`, `UI/Title/MainMenuPanel.cs` | Switches on the title screen; greyed with a note in battle and on the map |
| 9. Taglish event, fonts and card fit | String tables, the font assets in `Resources/Fonts & Materials/`, a Thai font, this doc | Screenshots of a long Spanish card and a Thai card; measured limits replace section 3.4 |

Unless a path says otherwise, files are under `Assets/Scripts/`.

- **Shared phrases:** a cap or "ignores Support" wraps the amount or the sentence with its own template. That avoids a
  separate row for every mix of target, cap and bypass.
- **Mixed text:** one card can hold converted and unconverted effects during phase 1. `Linkify` handles markers and the old
  English search in a single pass, so no word is linked twice.
- **Needed from outside the repo:** a Thai font. Noto Sans Thai (Open Font License) is the suggestion.
