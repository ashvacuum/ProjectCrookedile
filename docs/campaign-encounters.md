# Campaign Encounters

> **Kind:** Systems · **Status:** Built · **Updated:** 2026-12-31
>
> **Summary:** How encounters are typed, authored, scheduled and drawn, with every field, outcome, requirement and default: battles, events, shops, chaining, flags, pools, travel, enemy moves, statuses, run state, rewards and the editor tools.
>
> **Source of truth:** [`Data/Campaign/`](../Assets/Scripts/Data/Campaign/), [`EncounterDesignerWindow.cs`](../Assets/Scripts/Editor/EncounterDesignerWindow.cs) · **Related:** [`metagame-campaign.md`](metagame-campaign.md) · [`meta-progression.md`](meta-progression.md) · [`campaign-ideation.xlsx`](campaign-ideation.xlsx)

[`metagame-campaign.md`](metagame-campaign.md) is the campaign design (the "why"). This doc is the
reference for the code that exists: how each piece works, then every field you can set, its default
and what it does.

> **Status:** playable end to end. `CampaignFlow` drives `campaign.unity`, draws each day from
> a pool, dispatches battles, events and shops, and honours chaining. The run is saved and continued
> through `SaveSystem` ([`meta-progression.md`](meta-progression.md)). Its view is a temporary
> playtest UI (UI Toolkit built at runtime, plus an IMGUI stat strip).

---

## 1. The shape of an encounter

```
EncounterData (abstract SO)          ID, DisplayName, Blurb, DropWeight,
                                    District, DurationMinutes, OpeningMinute, ClosingMinute
├── BattleEncounterData              wraps a BattleSession, IsBoss, RewardOverride
├── EventEncounterData               Body text + EventOption[]
                                         └── RunRequirement[] (gate) + RunOutcome[] (does)
└── ShopEncounterData                Body text + optional CardStall, AllyCounter, Shredder
                                         + limited ShopOffer[] (price + RunOutcome[])

EncounterPoolData                    Days + EncounterPoolEntry[]   ← scheduling lives here
```

Create assets via `Assets → Create → Crookedile → Campaign → …`.

`EncounterData.ID` is the asset's file GUID (kept in sync in `OnValidate`). Everything keys off it —
`RunState.VisitedLocationIds`, saves, pool exclusions — so renaming or moving
an asset never resets its run state.

### 1.1 Base fields (on every encounter)

| Field | Type | Default | What it does |
|---|---|---|---|
| `ID` | string, read-only | the asset's file GUID | Stable identity. Keys `VisitedLocationIds`, saves, pool exclusions. Never edit; survives renames and moves, and a duplicated asset gets its own |
| `DisplayName` | string | empty | Name on the map. Falls back to the asset name in tooling when blank |
| `Blurb` | text (2–4 lines) | empty | Short line on the map *before* the player commits |
| `Hours`, `Extra Minutes` | int ≥ 0, 0–59 | **1**, **0** | How long a visit takes; code reads the total as `DurationMinutes`. The day budget is 11 hours |
| `MapIcon` | Sprite | none | The picture on its map pin. The pin is blank without one ([`art-bible.md`](art-bible.md) §7.3) |
| `DropWeight` | float ≥ 0 | **1** | Default relative draw chance. A pool entry can override it (§5) |
| `District`, `OpeningMinute`, `ClosingMinute` | travel fields | local, all day | Where it is and when it can be entered. See §6 |

An encounter is **self-contained** — no built-in "and then". Sequencing is a property of a
*choice* (`GoToEncounterOutcome`) or a *dependency* (`HasVisitedEncounter`); see §4.

### 1.2 Why ScriptableObject and not `[SerializeReference]`

The rule this codebase follows, consistently:

- **ScriptableObject = the noun you reference, name, and count.** `CardData`, `EnemyData`,
  `AllyData`, `EncounterData`.
- **`[SerializeReference]` = the polymorphic verb living inside it.** `BattleEffect` in
  `CardData`, `BattlePassive` in `AllyData`, `RunOutcome` in `EventOption`.

Encounters are nouns. They need stable identity across a scene load (`RunState.PendingBattle`),
they need to be enumerable (`t:EncounterData` is an asset query with no inline equivalent), and
they need to be *shared* — a pool entry, a hand-authored map list, and the deferred
`StartBattle` outcome all point at the same asset.

There's also a hazard: `[SerializeReference]` stores its type as an assembly + namespace +
class-name string. Rename or move that class and Unity throws "managed reference missing type"
and the authored data is gone unless `[MovedFrom]` was remembered. SO assets reference the
script's GUID, so renaming class and file together is harmless. Encounters are content authored
over months — not where that risk belongs.

---

## 2. Battle encounters

`BattleEncounterData` — the campaign never touches battle design, it just hands off a
`BattleSession` via `RunState.PendingBattle`.

| Field | Type | Default | What it does |
|---|---|---|---|
| `Session` | `BattleSession` | none | The fight. **Should be exactly one round** — multi-round can only chain battle→battle |
| `IsBoss` | bool | false | The finale. On a day it's offered, the map shows only "Face <boss>" (no travel or time cost), HQ and other day-ending stops (`EventEncounterData.EndsDay`) are left off the draw, and any way of ending the day (`RunState.AdvanceDay`) chains into the boss instead. Winning it restores full Credibility for the next week (`RunState.RestoreCredibility`), and its reward screen offers a pick of allies (§10) |
| `RewardOverride` | `RewardConfig` | none | The encounter's base reward tier, replacing the database default. A strong win, a landslide or a maxed boss meter still earns its own tier (`CardDatabase.RewardsForWin`) |

### 2.1 `BattleSession.BattleRound` — the tuning values for a fight

| Field | Type | Default | What it does |
|---|---|---|---|
| `label` | string | "Round" | Console log label only |
| `enemies` | `EnemyData[]` | empty | 1–5 enemies. List order = display order |
| `maxTurns` | int | **10** | Player turns before **Judgment**. `0` = no limit. In use: 8 normal, 10 elite, 12 The Incumbent |
| `maxOpinion` | int ≥ 1 | **100** | Opinion Meter ceiling = the win threshold |
| `startingOpinion` | int ≥ 0 | **50** | Where the meter starts. Clamped to `0..maxOpinion` |

**Meter sizes in use (2026-12-24):** ordinary battles 120, the day 5–6 rooms 150 to 170, elites 170 (Merienda at Aling
Corazon's 125), all starting at 50, so the win line (60%) is 72 in an ordinary battle and 102 in an elite. The scripted
Day 1's teaching fights use 105 to 120, see [`ftue.md`](ftue.md) §4. Troll Farm uses 100 *(2026-12-31)*, since four pushers already make it hard to finish in time. Bosses set their own (The Incumbent 150, starting at 65, so a full +15 from Poll Rating starts him at 80). Bigger meters make careless play miss the line
and make a landslide (a maxed meter) harder to reach.

**Win/lose, exhaustively:**

| Condition | Result |
|---|---|
| Opinion ≥ `maxOpinion` | Victory, immediately |
| Opinion ≤ 0 | Defeat, immediately |
| `maxTurns` reached (and >0) | **Judgment**: victory if Opinion ≥ the win line (`_judgmentWinPercent` on `BattleManager`, 60% of `maxOpinion`), else defeat |

Defeat ends the run (`RunState.Clear`). Victory returns to the map with rewards.

---

## 3. Event encounters

`EventEncounterData` adds:

| Field | Type | What it does |
|---|---|---|
| `Body` | text (4–10 lines) | Scene text in the event panel (the `Blurb` is the map teaser) |
| `Options` | `EventOption[]` | Choices. **At least one**, or the player can't leave the panel |

### 3.1 `EventOption`

| Field | Type | What it does |
|---|---|---|
| `Label` | string | Button text |
| `ResultText` | text | Shown after the pick, before returning to the map. Optional |
| `Requirements` | `RunRequirement[]` | ALL must hold. Unmet options render **disabled with the reason**, never hidden |
| `Outcomes` | `RunOutcome[]` | Applied **in order, all of them**, when picked |

Both lists are `[SerializeReference]` — pick a concrete type from the Odin dropdown. A row with
no type picked is skipped at runtime and flagged by the Database window's Encounters tab.

**Option gating** is how "you need the Bishop's Ring for this" works: put a `HasAlly` (or
`FundsAtLeast`, or anything else) in the option's `Requirements`. Unmet options render
**disabled with the reason attached**, never hidden — seeing the door you can't open is most of
what makes a gate interesting, and a hidden option just makes the event look shorter.
`CampaignFlow` re-checks availability in `ChooseOption` as well as in the view, because an
outcome applied from a locked option is silent and unrecoverable.

**Payoffs stay hidden until the pick.** An open option shows its label and, when it has a `SpendTimeOutcome`, the extra
time it takes ("Lose 2 hours"); nothing else. The result panel then shows `ResultText` followed by each outcome's
`GetPlayerText()`. Flag names never reach the player: setting one reads "They'll remember that.", clearing one says
nothing, and an option locked only by `HasFlag` reads "Not available yet". `GetDescription()` is the designer's line and
may name flags and assets. If another cost has to be known up front, put it in the label.

### 3.2 Outcomes — everything a choice can do

`RunOutcome` is the polymorphic base — abstract `Apply(RunState)` and `GetDescription()`,
mirroring the `BattleEffect` pattern one layer up (Odin type-picker dropdown, `[InfoBox]` live
description, `EditorSafeDescription` so one bad description can't break the whole asset's
inspector).

| Outcome | Fields | Effect |
|---|---|---|
| `AdjustFundsOutcome` | `Amount` (signed, default 10,000) | Funds ± amount, **clamped at 0** |
| `AdjustCredibilityOutcome` | `Amount` (signed, default 5) | Credibility ± amount, clamped at 0 |
| `AdjustCredibilityPercentOutcome` | `Percent` (signed) | Credibility ± a percentage of the origin's *starting* Credibility, so one asset means the same to every archetype |
| `HealPercentOfMaxCredibilityOutcome` | `Percent` (default 10) | Heals that percentage of *max* Credibility, rounded up. An ally with `StrongerCredibilityHealPassive` (the Spin Doctor, 20%) raises it to the ally's percentage when higher. HQ's Ad Spend uses it |
| `AdjustMaxCredibilityOutcome` | `Amount` (signed, default 10) | Raises or lowers max Credibility for the rest of the run (saved). A raise also heals that much; a cut clamps current Credibility to the new max. Max never drops below 1 |
| `RecruitAllyOutcome` | `Ally` | Adds an ally. Duplicates ignored (unique per run); its passives register into every battle |
| `GainCardOutcome` | `Card`, `Count` (≥1) | Adds N copies to the deck. How an event or a dirty move hands you a Scandal |
| `GainRandomCardOutcome` | `Scope` (Any / PlayerOrigin / Colorless), `RestrictType` + `Type`, `RestrictRarity` + `Rarity`, `Count` | Random card(s) from the chosen slice of the pool. Unrestricted rarity = rolls `RewardConfig`'s weights (70/25/5, no pity). Skips cards the run hasn't unlocked |
| `GainCardFromPoolOutcome` | `Pool` (card list), `Count` | Random card from a hand-picked shortlist: "one of *these*", not "something" |
| `RemoveCardOutcome` | `Card` | Removes one copy. No-op if not held |
| `RemoveRandomCardOutcome` | `RestrictType` + `Type`, `Count` | Removes N random cards, each rolled from what's left; Breaking News can't be removed. The cost side of a bargain |
| `RemoveChosenCardOutcome` | `RestrictType` + `Type`, `Prompt` | Player picks a card to remove — opens a picker, without Breaking News cards |
| `UpgradeRandomCardOutcome` | `RestrictType` + `Type` | Upgrades one random upgradeable card |
| `UpgradeChosenCardOutcome` | `RestrictType` + `Type`, `Prompt` | Player picks a card to upgrade |
| `GoToEncounterOutcome` | `Encounter` | Chains straight into another encounter — **any type, including a battle**. Costs no Hours |
| `SetFlagOutcome` | `Flag` (string), `Clear` | Records a narrative flag — the memory of *this choice*. See §3.4 |
| `CoinFlipOutcome` | `SuccessChance`, `OnSuccess[]`, `OnFailure[]` | Rolls the run's seeded RNG and applies one outcome list. Only where the uncertainty is the point |
| `OfferKeyCardsOutcome` | `Choices` | The player picks one of several cards from the pillar their deck leans on, key cards first (`PillarConfig`). With no build yet, one key card from each pillar |
| `OfferKeyAlliesOutcome` | `Choices` | The same for allies, filled up from the class's elite pool |
| `GainTiedScandalOutcome` | `Scandal` | Adds a Scandal tied to one of the deck's best cards: removing either removes both |
| `FixDebateOutcome` | `Count` | That many debates can be skipped for a win that offers its reward card, but no Funds or ally. Never a boss |
| `NextBattleCardOutcome` | `Card` | The next battle opens with this card in hand, for that battle only |
| `PayHushMoneyOutcome` | `Price`, `RaisePerPayment` | Charges Funds, more for each earlier payment this run. The price shows under the option, which is locked without the Funds |
| `BreakStoryOutcome` | — | On a shakedown: the Scandal the blackmailer has the story on becomes its Breaking News card. `{scandal}` in the event's body names it |
| `LoseBlackmailingAllyOutcome` | — | On a shakedown by an ally: that ally leaves. Their name shows under the option |
| `NextBattleHostilityOutcome` | `Amount` (signed) | Every enemy in the next battle starts this much more hostile (negative = more receptive) |
| `SpendTimeOutcome` | `Minutes` | Takes extra time off today's budget, on top of the encounter's duration |
| `AdvanceDayOutcome` | — | Ends the day as HQ does: next day, time refilled |
| `GainEarnedPollRatingOutcome` | `Amount` (≥1, default 2) | Clean outreach: earned Poll Rating in the district the player is in. Never decays on its own |
| `GainBoughtPollRatingOutcome` | `Amount` (≥1, default 6) | Dirty outreach: bought Poll Rating in the district the player is in. Decays every night (`OutreachConfig`) |
| `StartTrollFarmOutcome` | `Mornings` (≥1, default 3) | Bought Poll Rating in the district the player is in, every morning for that many mornings (`OutreachConfig` sets how much). A second farm there adds its mornings |
| `RaiseFamiliarityOutcome` | `Tiers` (1–3) | Familiarity with the player's district rises by whole tiers, up to Trusted. 2 is the dirty shortcut. Earns no community reward: those come from investing ([`regional-campaign.md`](regional-campaign.md)) |
| `OfferCardsOutcome` | `Rarity`, `Choices`, `Prompt` | The player picks one of several different class cards of that rarity, or skips |
| `OfferAlliesOutcome` | `Pool`, `Choices` | The player picks one of several allies their class can recruit |
| `AddFavorOutcome` | `Patron` (a trope), `Weight` (Small / Big / Family), `CallIn` (event) | Puts a Favor in the Utang na Loob ledger, owed to a patron of the player's district. Each morning there is a chance (`OutreachConfig`) that the weightiest Favor with a call-in comes due: its `CallIn` event is chained in, free. Empty `CallIn` = a patron who never collects |
| `PayCalledFavorOutcome` | — | On a call-in event: the called Favor leaves the ledger. Put it beside whatever the patron asked for (a card, time, Funds) |
| `RefuseCalledFavorOutcome` | — | On a call-in event: the patron goes balimbing, the Favor leaves the ledger and its district loses Poll Rating by the Favor's weight (`OutreachConfig`) |
| `LosePollRatingOutcome` | `Amount` (≥1, default 2) | Poll Rating lost in the player's district, bought first: a snub that offends |
| `LosePollRatingEverywhereOutcome` | `Amount` (≥1, default 3) | Poll Rating lost in every district: a story that runs everywhere |
| `UnlockContentOutcome` | `Card` | Unlocks a card **for the profile**, from the next run on. Pair with a card whose unlock condition is `GrantedByEvent` to make the event the only way in. See `meta-progression.md` |

`CoinFlipOutcome` is the one exception to "no branching within an option". Use it for a gamble
the player knowingly takes; a consequence they should get to *choose* is still its own option.
Chains nested inside it run, but the Encounter Designer only draws top-level chain edges.

The card outcomes resolve the database through `CardDatabase.Shared` (`Resources/Databases/CardDatabase`)
rather than an inspector field, because outcomes are plain serialized classes with nowhere to
hang an asset reference.

**Outcomes are signed on purpose.** `RunState.GainFunds` was gain-only and was replaced by
`AdjustFunds`/`AdjustCredibility`. A choice layer where every option is a pure gain has no
decision in it — a choice needs to be able to cost something.

**Not built:** `Nothing` (flavour-only option). The planned `StartBattle` outcome was
generalised into `GoToEncounterOutcome` — it points at any encounter, not just a battle, which
is the whole point.

Upgrades swap the deck entry for a runtime `Instantiate` clone, so the shared SO is never
mutated. `CanUpgrade` is false on a card with no upgrade authored; the pickers no-op rather
than open an empty list.

**Adding a new outcome:** `[Serializable] class X : RunOutcome`, implement `Apply(RunState)`
and `GetDescription()`. No other file changes.

### 3.3 Requirements — everything a gate can test

Same authoring shape (`[SerializeReference]`, type dropdown, live description). Used in three
places: option gates, pool hard gates, pool weight boosts.

| Requirement | Field | Tests |
|---|---|---|
| `HasFlag` | `Flag` (string) | A `SetFlagOutcome` set that flag this run — **the choice-level test** |
| `HasVisitedEncounter` | `Encounter` | That encounter was resolved this run (knows you were there, not what you did) |
| `FundsAtLeast` | `Amount` (default 50,000) | `Funds ≥ amount` |
| `CredibilityAtLeast` | `Amount` (default 25) | `Credibility ≥ amount` |
| `HasAlly` | `Ally` | Run holds that ally |
| `OriginIs` | `Origin` | The run's origin. The gate for class-specific options |
| `DayAtLeast` | `Day` (≥1, default 3) | `Day ≥ n` |
| `HasUnlocked` | `Card` | The run started with that card unlocked (reads the run's unlock snapshot) |
| `HasCardOfType` | `Type` (default Scandal) | The deck holds a card of that type that can be removed. Gates HQ's Clean-up PR, so it is disabled with nothing to bury |
| `ProfileCounter` | `Counter`, `For This Class`, `Comparison`, `Value` | A lifetime count from the profile, as it stood when the run started. `For This Class` reads the played class's own count. Gates the scripted Day 1 (runs started ≤ 1) |
| `FamiliarityAtLeast` | `Tier`, `District` (empty = where the player is) | The player knows that district at least this well. Leave District empty on event options; set it on pool rows, where the player is somewhere else |

Every one has a **`Negate`** toggle on the base class, so "hasn't visited X" (mutually
exclusive branches) needs no extra type. A null `RunState` (edit-time preview) passes.

### 3.4 Narrative flags — "this choice changes what shows up later"

`SetFlagOutcome` writes a free-form string into `RunState.Flags`; `HasFlag` reads it. That pair
is the whole system, and it works in all three requirement slots.

**Raised chance** — the usual case. On the *later* encounter's pool entry:

```
Bribe Night  →  option "Take the envelope"  →  SetFlagOutcome  flag = took_bribe

The Auditor (pool entry)
  Weight           1
  BoostIf          HasFlag "took_bribe"
  BoostMultiplier  4        ← 4× as likely to be drawn on any eligible day
```

**Hard unlock** — same flag in `Requirements` instead: the encounter cannot appear at all until
the flag is set. Use `Requirements` for content that makes no sense unprompted, `BoostIf` for
content that should merely lean toward the story you're actually in.

**Locked-out branch** — tick `Negate` on the `HasFlag`: appears only if you *didn't* take the
bribe. Mutually exclusive arcs cost one flag, not two.

**Gated dialogue** — the same `HasFlag` in an `EventOption.Requirements` makes an option
appear disabled-with-reason until the flag is set: "You know what he did. (Requires: flag
"took_bribe")".

Conventions, since nothing validates the strings:

- lowercase snake_case, named for the *fiction* (`took_bribe`), not the mechanic (`event3_opt1`)
- one flag per beat that something later reads — don't set flags nothing tests
- `Clear` exists for arcs that close ("the debt is paid"); most flags are one-way
- flags live on `RunState`, so they reset with the run and never persist between runs

Flags are deliberately *not* an enum: a story beat shouldn't need a code change and a recompile.
The cost is typos being silent — check the spelling against wherever you test it.

---

### 3.3 Shop encounters

`ShopEncounterData` is a district-bound location with a short introduction, up to three optional
sections and a list of one-off offers. Each section is independent, so one asset can be a full
market (all three, like the Market Arcade) or a single-purpose shop: a card stall alone is a card
shop, an ally counter alone is a hiring place.

| Section | Fields | What it does |
|---|---|---|
| `CardStall` | `Stock` (6), `Prices` by rarity (₱30,000/50,000/70,000), `Filler` (34), `Bins` (8) | On entry, rolls `Stock` cards like a battle reward offer for the run's origin, from the run's RNG. Each card sells once; a sold slot stays empty. `Filler` starter cards that aren't for sale are shuffled in among them and the lot is split across `Bins`, so the player rifles through the crate. The filler and crate order are cosmetic: seeded by the run seed and shop ID, not drawn from the run's RNG, so they don't shift later draws and come back the same on resume without being saved |
| `AllyCounter` | `Choices` (3), `Prices` by rarity (₱120,000/150,000/190,000) | On entry, rolls generic allies (no class) from the **Shop** and **Elite** ally pools, minus allies the run holds. Hiring one closes the board |
| `Shredder` | `Price` (₱80,000) | The player picks a deck card first, then pays. Once per visit (`shop.shredded.<shop id>` flag, cleared on entry) |

The rolled stock lives on `RunState.ShopCards` / `ShopAllies` while the shop is open and clears on
leaving. The Database flags a shop with nothing to sell, and an ally counter when neither pool
has a generic ally.

The authored offers below are one-off services. Create one from the Encounter Pool's **New Shop** button or
**Assets → Create → Crookedile → Campaign → Shop Encounter**. Offers use existing `RunOutcome`
types, so cards, chosen-card upgrades/removals, Credibility and next-battle Hostility reuse the
same effects as event choices.

| `ShopOffer` field | What it does |
|---|---|
| `Id` | Stable key within this shop. A run flag remembers that the offer sold, including after a save and reload, until the next visit restocks it |
| `DisplayName` | Purchase button label |
| `Price` | Funds charged before outcomes are applied |
| `Description` | Offer detail shown below its name |
| `Outcomes` | Effects granted after purchase. Chosen-card effects open the normal campaign card picker |

**Screens.** `CampaignFlow` opens a shop on its hub, `ShopPanel`: the wallet, a tile per
section and the one-off offers with Leave under them. A shop with exactly one section and no offers
skips the hub and opens straight into that section, whose Back then leaves the shop, so a card shop
or a hiring place can stand alone. The sections' screens:

- **Card ukay-ukay** (`CardStallView`): the stall's cards stand in bins, a page of bins laid out
  like a market table (`Bins Across` 2 × `Rows` 2 on the view; the back row stands raised, partly
  behind the front row), sunk so only a sliver shows above each bin's front, filler among them, and no sliver shows a
  price. Highlighting a card (pointer over it) lifts it out, with its price tag if it's for sale,
  and shows it large beside Buy (or "Not for sale" for filler). Spacing tightens to fit a full bin.
  Buying keeps the crate open, and a sold card leaves a gap so the bins don't reshuffle.
  Gamepad and keyboard: left/right rifles card by card across the page and onto the next or
  previous page at its ends, up/down moves to the row behind or in front (turning the page past
  the ends), Submit buys the card that's up, Cancel goes back. The press
  that opens the crate is ignored, and the crate's buttons are kept out of EventSystem navigation
  so no press acts twice. The mouse pages with the Prev/Next arrows under the bins. At Steam Deck
  resolution (1280×800) the canvas keeps its height and the layout fits unchanged.
- **Hire an Ally**: the ally board in the campaign popup, one row per ally with its price.
- **Remove a Card**: the card picker over the deck; its confirm reads the price and is disabled
  when the player can't pay.

The screen shown is view state only: a resumed shop opens on its hub (or its one section).

Players can buy multiple different offers during one visit. A sold offer remains visible as
**Sold**; unaffordable offers show the price and current Funds, and card services are disabled
when the deck has no eligible target. The shop itself is an ordinary pool location, so its
district, entry window, travel and one-hour visit cost use the same preview and commit rules as
other encounters. On the map it has a green pin and a Shop tag. Which day has a shop is rolled in the morning
(§5.4); one does not appear when the player crosses into a district.

Three shops take turns: **Market Arcade** (Market/Plaza, 10:00–16:00, Days 2–6, weight 1.2), **Riverside Print
Co-op** (Riverside, 11:30–18:00, Days 2–6, weight 1.2) and **Fixer's Back Room** (Business District, 14:00–21:00,
Days 3–6, weight 0.8). Their rows are not once-per-run: the same shop can come back on a later day, and **every visit
finds fresh stock**, with sold offers and the shredder available again. Purchases use `Funds`.

An open shop, its rolled stock and sold items survive a save/reload. `RunSaveData` schema 6 adds
the open shop asset ID, schema 7 its card and ally stock; sold offer keys and the used shredder ride
the run flags.

## 4. Chaining — encounters are not all battles

**A `BattleSession` is a test-harness construct**, not campaign content. It's an ordered
gauntlet of fights, and a multi-round one can only ever chain **battle → battle** with nothing
possible between them. A `BattleEncounterData` should normally wrap a session of exactly
**one round**.

**An encounter is self-contained.** It has no "and then go here" of its own — sequencing is a
property of a *choice*, not of an encounter. There are exactly two ways one encounter can lead
to another, and they differ in *when*:

| Mechanism | Resolves | Costs Hours | Example |
|---|---|---|---|
| `GoToEncounterOutcome` on an `EventOption` | Immediately, same visit | No | "Refuse the bribe → fight his muscle now" |
| `HasVisitedEncounter` requirement on a pool entry | Later, as a map location | Yes | "After meeting the Fixer, The Favour appears from day 4" |

A `GoToEncounterOutcome` can point at a **battle**, which is what makes "refuse him and fight"
one option on one event rather than a two-round `BattleSession`.

It writes `RunState.NextEncounter` — "don't return to the map yet, resolve this first" —
consumed by `CampaignFlow.ResolveChainOrRefresh`. That's distinct from `RunState.PendingBattle`,
which means "the battle scene should load this on the next scene load".

> **Removed 2026-07-28:** `EncounterData.NextEncounter`, an unconditional per-asset chain. It
> meant "this *always* leads there", which contradicts self-contained encounters, and everything
> it did is covered better by one of the two mechanisms above.

`CampaignFlow.ResolveChainOrRefresh` consumes `NextEncounter` on every return to the map, so a
chain resolves instead of re-rendering the locations. A battle's chain is queued *before* the
scene load so it survives the round-trip.

---

## 5. Scheduling — `EncounterPoolData`

| Pool field | Default | What it does |
|---|---|---|
| `Days` | **7** | Campaign length. Past this the run is won and summed up |
| `EventsOfferedPerDay` | **6** | Fewest events offered each morning |
| `BattlesOfferedByDay` | empty | Fewest fights offered each morning, one number per day from Day 1. Days past the end of the list have no minimum. The game's pool: 2, 2, 3, 3, 3, 3 |
| `ShopChanceByDay` | empty | Chance (0 to 1) that a shop is open, one number per day from Day 1. Days past the end have none. The game's pool: 0, 1, 0.65, 0.65, 0.65, 0.65, so Day 2 always has one |
| `LateStopsPerDay` | **2** | Most `Late` rows that appear in one day; each day rolls from 1 to this. 0 turns them off |
| `Entries` | — | One row per encounter, table-list |

**The week gets harder through the pool** *(2026-12-24)*. Enemies hit the same on every day; what changes is which fights
appear. Day windows follow how hard a fight is with a starter deck, so easy fights leave the pool as the player's deck
grows:

| Days | Fights |
|---|---|
| 1–3 | Chismosa Pair (1–2), The Second Shift, Fence-Sitters, Bouncer and Handler, Radio Commentator |
| 2–4 | Tambay (2–3), Troll Farm, Collection Day, You Started It, Group Chat Fallout |
| 3–5 | Vlogger, The Agitators (3–4), The Televangelist |
| 4–6 | Tabloid Reporter, Merienda at Aling Corazon's, Town Hall Floor (4–5) |
| 5–6 | Barangay Tanod, The Dynast, The Comment Section, Interview Battle and the late rooms, with Miting de Avance on 6 |

Among the late rooms, The Transport Strike, The Homeowners' Meeting and Miting de Avance have weight 2, and the two easy
ones (The Press Scrum, The Evening Procession) 0.5.

### 5.1 `EncounterPoolEntry`

| Field | Default | What it does |
|---|---|---|
| `Encounter` | none | The asset. A blank row can never be drawn |
| `FirstDay` | 1 | First day it can appear, inclusive |
| `LastDay` | 0 | Last day, inclusive. **0 = open-ended** |
| `Weight` | **-1** | Per-pool draw weight override. `-1` = inherit `DropWeight`. `0` disables the row without deleting it |
| `OncePerRun` | **true** | Once drawn, never offered again |
| `Guaranteed` | false | Always appears every day in its window, **ahead of the random picks and ignoring the per-day count**. This is how a day-7 boss or day-1 opener is made certain |
| `Exclusive` | false | Takes over the day: while any Exclusive row is eligible, every other row is not. Give it requirements, or every run loses its normal locations on those days. The scripted Day 1 uses it |
| `Late` | false | Stays off the morning map and appears at the encounter's own `OpeningMinute`. Give the encounter an opening time well into the day; the Checks tab flags one that opens by the start of it |
| `Requirements` | empty | **Hard gate** — all must hold or it can't appear at all |
| `BoostIf` | empty | **Soft nudge** — when all hold, weight × multiplier. Stays available either way |
| `BoostMultiplier` | **2** | Applied when every BoostIf holds. **A 0 here erases the weight it's meant to favour** — the Database window's Checks tab flags it |

Effective weight = `ResolvedWeight × (BoostActive ? BoostMultiplier : 1)`.

**`Guaranteed` is how fixed structure is built.** A weight only makes an encounter *likely*,
and "likely" isn't something you can design a run around. Guaranteed entries are added to the
day's offering before the random picks and ignore the per-day count, so a day-7 boss can't be
crowded out by a full slate of events. Set `FirstDay = LastDay = 7` and tick it. Same mechanism
for a fixed day-1 opener. The Gantt shows these as `ALWAYS`.

### 5.2 Dependencies — one encounter unlocking or favouring another

`Requirements` (hard gate) and `BoostIf` (soft nudge) take the same `RunRequirement` list as
option gates (§3.3). `HasVisitedEncounter` keys off `RunState.VisitedLocationIds`, which is why encounters needed a
stable GUID id.

**A null `RunState` means "requirements pass."** Edit-time tooling has no run to test against,
and a preview that showed an empty board would be useless. So `DrawForDay`, `EligibleOn`, and
`IsEligibleOn` all take an optional state: `CampaignFlow` passes the live run, the designer
window passes null.

### 5.3 Drop chance resolves in two levels

1. **`EncounterData.DropWeight`** — the encounter's own chance, defaulting to 1. This is the
   "default if left empty".
2. **`EncounterPoolEntry.Weight`** — a per-pool override. Defaults to `-1`, meaning inherit.
   Set a number only when the encounter should be rarer or commoner *in this pool* than it is
   by default. `0` disables the row without deleting it.

`EncounterPoolEntry.ResolvedWeight` is the single resolution point — draws, eligibility checks,
and the Gantt view all read it, so the fallback can't drift between them.

### 5.4 Drawing

`CampaignFlow` draws at least six event choices each day, deterministic from `(seed, day)`, along
with the regular weighted location draw. Guaranteed entries come first. Events are paid visits and count
toward a separate five-visit daily limit, so at least one offered event must be skipped. If every offered event is unaffordable or has already been used,
the controller rolls another eligible event that fits the current clock and
district. The pool needs at least six eligible event rows per day for a full slate plus one eligible
event outside the slate for replacement rolls; the pool inspector warns when either condition
is missing, or when a day has fewer eligible fights than `BattlesOfferedByDay` asks for. Travel uses a deterministic 2× network cost multiplier after traffic and weather.

```csharp
List<EncounterData> morning = pool.DrawMorning(day, count, seed, runState.VisitedLocationIds, runState);
List<EncounterData> later = pool.DrawLateStops(day, seed, runState.VisitedLocationIds, runState);
```

`DrawMorning` is `DrawForDay` with the pool's own event and fight minimums; the Encounter Designer uses the same call.
Fights that make up the minimum are drawn last, so raising it only adds to a seed's morning. When too few unvisited
fights are left, the morning falls short of it. Six fights are held back for Days 5–6 so that it doesn't, even for a
player who takes every fight.

**Shops** *(daily since 2026-12-24)* are not part of the weighted draw above. `DrawShop` rolls the day's
`ShopChanceByDay` on a random stream of its own, then picks one shop row by weight and adds it to the morning. A day
has one shop at most, and it never takes the place of a fight or an event.

**Late stops** *(built 2026-12-24)* are drawn with the morning on a random stream of their own and wait in
`RunState.LateStops` (saved), so how the player spends the day never changes what was coming. `RevealLateStops` puts
each on the map when the clock reaches its opening time:

- One that has already closed still appears, dimmed with its reason, so the player sees what the hours cost.
- When nothing on the map fits any more, the next one that still fits appears early and holds the day open. The day
  never ends with a stop the player saved hours for and wasn't told about.
- Once the day's event visits are used up, late events stay away. Late fights still come.
- `Late` rows are never part of a morning, a replacement event roll or the coverage strip, and none appear while an
  `Exclusive` row holds the day (the scripted Day 1).

Deterministic from `(seed, day)`. One `System.Random` per day, so day 5 is reproducible without
day 4 having run first. Uses its own RNG rather than `RandomHelper`/`UnityEngine.Random`
deliberately: **seeding the campaign must never perturb battle RNG, or vice versa.**

### 5.5 Seeds — what they do and don't cover

`RunState.Seed` is set at `Create`. Passing `0` (the default, and every existing call site)
picks a random one; any other value replays that exact campaign.

Two streams derive from it, and one thing deliberately doesn't:

| Stream | Covers | Source |
|---|---|---|
| Encounter draws | Which locations appear on which day | `EncounterPoolData.DrawForDay`, own `System.Random` per (seed, day) |
| `RunState.Rng` | Card reward offers, `GainRandomCardOutcome`, `CoinFlipOutcome` | One `System.Random` per run, offset from the seed |
| **Not seeded** | Battle shuffles, chance effects, Confused rolls | `UnityEngine.Random` |

**Battle RNG stays unseeded on purpose.** Sharing one global stream would make the campaign
seed depend on how many times combat happened to roll — adding a single shuffle anywhere would
silently change every later reward. It would also make reloading a fight replay identical
draws. Isolated streams mean the seed keeps meaning the same thing as the game grows.

The reward stream still diverges if the player makes different choices, which is correct: the
seed fixes the *map*, and identical play gives identical results.

Both `CardDatabase.GenerateRewardOffer` and `GetRandomByRarityWeight` take an optional
`System.Random`; passing null keeps the old `UnityEngine.Random` behaviour, so editor tools and
non-run callers are unaffected.

---

## 6. Time of day and district travel

Day selection remains on pool rows; the encounter asset owns its daily entry window and
district. The pool's **Travel** field references a `CampaignTravelData` road network.
Create assets through **Assets → Create → Crookedile → Campaign → District / Travel Network**.
Assign HQ on the network, add roads, and assign districts on encounters. Odin exposes road
endpoints, direction, clear travel minutes, and traffic windows directly in the inspector.

Under an encounter's **Travel and time** foldout:

- **District:** blank = local, no travel and no relocation.
- **Extra Minutes:** 0–59, added to the existing Hours field. Hours 0 + Extra Minutes 30 = 30 minutes.
- **Opening Minute:** inclusive minute since midnight; 480 = 08:00.
- **Closing Minute:** exclusive latest-entry minute; 1020 = 17:00. 0 means midnight.
  A valid window has closing after opening. Entry before closing can finish afterwards.

The current routing assets live in `Assets/Data/Campaign Routing`. HQ, the residential
barangay, market/plaza, civic center, business district, and riverside form six connected
districts. The civic-to-business bridge carries directional commuter traffic; the market-to-riverside
bridge provides a quieter southern detour. Rush windows are 08:00–12:00 and 18:00–22:00, with individual road multipliers from 2× to 5×, including fractional intensities, plus a milder 14:00–16:00 rush on every busy road, halfway between clear roads and that road's average rush (1.5× to 2.5×).
*Added 2026-11-26, placeholder roads to tune:* **Reclamation (Port and Malls)** (15 minutes from the business
district), **Affluent Subdivision** (15 minutes from the residential barangay) and **Exclusive Village** (12 minutes
beyond it), all two-way with the usual rush windows and no encounters yet. Every district now points at a
`CityNeighbourhoodData` type for how it looks on the city (`city-generator.md` §4.5).
Use Encounter Designer's travel graph and inline Odin inspectors to edit these assets.

`CampaignTravelData._travelCostMultiplier` applies a network-wide multiplier after traffic and
weather. It defaults to **2×**, so the authored base road duration, active traffic and rain
penalty all feed the same preview and committed cost.

The daily budget is eleven hours (10:00–21:00), including travel and waiting. Windows spread across
the whole day, and closing times are staggered from 13:30 to 21:00, so the order of visits matters and the evening
still has somewhere to go. Brgy Fiesta is a five-hour commitment with
entry from 11:30 until 14:00 exclusive. Other paid visits
take 45–120 minutes; HQ remains free. Morning market visits, office meetings, and afternoon
civic events have different entry windows. These are entry deadlines, not forced finish times.

Road traffic windows are also inclusive at start and exclusive at end. Split overnight
windows into two rows. The largest active multiplier wins if windows overlap. Fastest-route
search samples all roads at trip departure; previews and commits use the same result.

A 10:00 departure with 30-minute travel to an 11:00 event includes 30 minutes of waiting.
A 30-minute event then finishes at 09:30, spending 90 minutes from the daily Hours budget.
The player can also wait 15 minutes on the map to change departure time. No path, arrival at
or after closing, invalid windows, insufficient total time, and crossing midnight block entry.
The clock and last district survive battle returns. Advancing the day resets both time and HQ.
**The day ends only when nothing else fits** (`RunState.DayCanEnd`, *built 2026-11-26*): **End Day is going home to
HQ.** The HQ event (an `EventEncounterData` with `EndsDay`) is not a place on the map list; the End Day button is
held back while any other location left today can still be entered, waiting for it to open included, so a day can't
be cut short for free. Waiting 15 minutes runs the clock down. Once offered, End Day is free (the overnight return
costs nothing) and opens today's HQ event, whose options each end the day; on a day with no HQ event (a boss day) it
just ends the day. The playtest bots follow the same rule.

**The map shows deadlines.** A location's card has a Closes time beside Arrive and Done, left out when the place stays
open past the end of the day and coloured when the player would arrive within an hour of it. Its pin then adds "till
5:00 PM" to the travel time. A late stop that has just appeared has its name in gold and a
"Just in" note, or an "Out of reach" note when the player is already too far away to make it. Check a new late stop's
travel time against its window: rush hour (14:00–16:00, and heavily from 18:00) can put a far district two hours away.

Regular daily offerings remain cached across time changes and scene loads. Future/expired entries
remain visible; they are not rerolled. The local event reserve is the exception: it is rolled
when no offered event can be entered, is free and stays at the current district. Up to two event
visits can be made per day. Direct narrative chains retain their existing free, same-visit
semantics and do not relocate the player. The mandatory boss finale bypasses time
and travel restrictions so the run cannot be stranded; its separate button states this exception.

**Encounter Designer → Travel** previews every pool entry from a chosen district, departure
minute, and remaining budget. Click **Edit** on an encounter or the network button to open
its full Odin inspector in the Designer's **Authoring** tab.

The Travel tab's **District connections** diagram shows HQ, road endpoints, and every
district referenced by the pool (including disconnected districts). Drag nodes to arrange
them; positions live on the shared district assets and support Undo. Select a district to
filter its encounters, or **Show all encounters** to include local encounters too.
**Show route** on an encounter highlights the same quickest route used by gameplay.
Scrubbing departure time updates road durations and route selection: blue marks the
selected route, orange marks delayed roads, and arrows show allowed directions. Road
labels show minutes and traffic multiplier before ally discounts; visit previews include allies.

**New district** creates HQ when none exists; otherwise it connects the new district to
the selected district (or HQ) with a 15-minute two-way road. **Add road** connects the
selected district to an existing district, then opens the network inspector. Click a road
label to edit road direction, base duration, and traffic windows through Odin. Save assets
from Authoring to persist edits to disk.

Each encounter has a 00:00–24:00 timeline: green is the entry window; below it, blue is
travel, amber is waiting, purple is encounter duration, and gray is the remaining budget.
The vertical marker is departure. Blocked visits retain their reason. This previews pool
entries, not a day's generated offer: use Timeline and Simulate for daily draws and gating.

**Authoring** edits the original assets directly with Odin's validation, polymorphic type
pickers, and Undo. Use **Pool** to edit scheduling requirements and boosts or create an event
or battle. The pool's **Travel → New** button creates and assigns a network. **New district**
creates a district beside the pool; the **New** button on an encounter's District field also
assigns it immediately. Expand district references on encounters and road endpoints to edit
them inline. The network itself expands inline on the pool. **Save assets** persists pending
asset edits. These are shared assets: editing a district updates every reference to it.
**Simulate** greedily visits the reachable encounter finishing earliest, including travel,
waiting, and duration, and only consumes encounters visited. Requirements still pass in this
editor simulation and event outcomes are not applied; it is not a complete playthrough model.

`Tests/EditMode/CampaignTravelTests` (Test Runner → Edit Mode) covers routes, traffic, the clock,
entry windows, visit state and ally bonuses, using temporary in-memory assets. Existing content needs no migration: unset fields mean local all-day encounters.

### 6.1 Ally overworld passives

On the **Ally ScriptableObject (`AllyData`)**, add entries under **Overworld passives** using
Odin's `[SerializeReference]` type picker. Each entry owns its settings and description,
separately from the ally's existing battle passive list. The first two authorable types are:

- **Reduce Travel Time Passive:** reduces the selected route's duration after traffic.
- **Reduce Encounter Duration Passive:** reduces the duration of both event and battle visits.
  It does not speed up combat animations or reduce waiting for an event to open.

Each has a **Reduction Percent** field (25% on a newly added entry). An empty list grants
no overworld benefits. Recruited allies' passive percentages add together independently for each
category, capped at 100%. Fractional minutes round up, and a positive duration stays at least
one minute. Already-free travel/encounters remain free. An ally may grant either bonus,
both, battle passives, or any combination; the generated description and the Database window's Allies tab
recognize campaign-only allies.

These are plain serializable classes, not separate ScriptableObject assets. They are saved
inside the ally asset and remain editable inline from Encounter Designer. Both are listed
in **Crookedile → Database → Building blocks** (Kind: Overworld passive), including their fields and usages.

To add another visit modifier, create a `[Serializable]` subclass of `OverworldPassive`,
implement `ModifyVisit(EncounterData, ref VisitModifiers)` and `GetDescription()`, and give
its private serialized fields tooltips. Odin discovers the type automatically; no switch,
registry, or change to `AllyData` is needed. `ModifyVisit` is a pure preview hook: only change
the provided modifiers, never mutate the run, encounter, or passive instance. New kinds of
overworld triggers beyond visit-cost calculation will need their own runtime hook.

For example, 25% travel reduction changes a 30-minute traffic-adjusted trip to 23 minutes.
50% encounter reduction changes a 30-minute encounter to 15 minutes. If faster travel gets
you there before opening, the extra waiting still costs time. Traffic severity continues to
describe road conditions; the preview lists the ally's saved minutes separately.

In **Encounter Designer → Authoring**, use **New ally** or select an existing ally in
**Editing asset**. In an event's `RecruitAllyOutcome`, expand the **Ally** reference to edit
that same asset inline with Odin. Recruitment activates bonuses for subsequent visits; it
does not refund the visit already in progress. In **Travel** or **Simulate**, use **Add preview
ally** to choose a hypothetical recruited roster and **Edit ally** to tune it in Authoring.
The roster is shared between these two previews; it does not recruit anyone in the live run.

The runtime, Travel preview, and simulation all use the same cost calculation. Duplicate ally
references count once. Timing checks also cover stacking, rounding, opening/closing windows,
and charging exactly the previewed cost after recruitment.

### 6.2 Rain *(built 2026-12-07, except the travel-UI markers)*

Rain is a travel modifier: on a rainy day, roads near rainy districts are slower.

- **Whole rainy days, some districts.** At the start of each day the run rolls whether it rains and, if so, which
  districts are rainy. Rain lasts the whole day; there are no showers within a day.
- **Which roads slow down.** A road with either endpoint in a rainy district gets the **rain multiplier** for that
  whole day. It combines with the road's traffic windows by the existing rule: **the largest active multiplier wins**,
  so rain only matters on a road when it is larger than that road's rush-hour multiplier at departure. Same 1–5 range
  as traffic windows.
- **Surprise, then predictable.** There is no forecast for future days. From 08:00 on a rainy day the player sees which
  districts are rainy, and visit previews include the rain, so the previewed cost is still exactly the cost charged.
- **Deterministic.** The roll is a pure function of the run seed and the day number, on its own random stream, so it
  never shifts encounter draws and a run replays the same weather. Because it can be recomputed, it needs no save
  field.
- **Tunables** (on `CampaignTravelData`, tooltipped): chance a day is rainy, how many districts a rainy day covers (a
  range), and the rain multiplier. Allies that reduce travel time apply after rain, as they do after traffic.
- **Shown in the travel UI** *(not built: waits for the campaign UI rework)*. Rainy districts and the roads they slow
  are marked; route previews name rain as the reason when it is the multiplier that applied. The city map shows rain across the whole map whenever any district
  is rainy (`city-generator.md` §6.3); the map itself never decides who is affected.
- **Code:** `CampaignTravelData.RainyDistricts(seed, day)` rolls the day; `RunState.RainyDistricts` feeds it to
  `PlanVisit`, so previews and charges match and the playtest harness gets rain too; `CampaignCity` sets
  `CitySky.Rain.Intensity`. The Encounter Designer's travel previews ignore rain.

---

## 7. Enemy abilities — what a fight is built from

Encounters don't own abilities; enemies do. Values you can set per `EnemyData`:

| Field | Default | What it does |
|---|---|---|
| `EnemyName`, `Portrait` | — | Display |
| `StartingHostility` | 0 | Position on the hostility line. Negative = receptive, positive = hostile |
| `MaxHostility` | **+5** | Ceiling |
| `MinHostility` | **-3** | Floor (most receptive) |
| `NeutralZone` | **0** | Buffer around 0 that must be crossed to commit to a side. `2` = must exceed +2 to go Aggressive, below -2 to go Receptive |
| `StartingEffects` | empty | Statuses applied at battle start: behavior + `Stacks` + `Duration` |
| `Passives` | empty | Reactive trigger/condition/effect abilities, same system as card and ally passives |
| `MovePattern` | Sequential | `Sequential` / `Random` / `RandomSequential` (random start offset, then in order) |
| `AggressiveMoves` / `NeutralMoves` / `ReceptiveMoves` | empty | **The move list is chosen by current stance** — an enemy's options are driven entirely by how it feels about the player |

### 7.1 `EnemyMoveData`

| Field | What it does |
|---|---|
| `MoveName` | Internal name |
| `MoveType` | Intent category — drives the badge icon/colour (see below) |
| `IntentDescription` | The telegraph line the player reads before it acts |
| `Effects` | Polymorphic `BattleEffect` list. Avoid CardManipulation effects — enemies have no deck |
| `MoveVFX` | Optional, non-blocking |
| `CounterCardType` | *Counter moves only.* Fires only if the player played that card type this turn, else fizzles to Idle |
| `MinionToSummon`, `MinionCount` | *Summon moves only.* Capped so total enemies stay ≤ 5 |
| `Condition` + `ConditionTurn` / `ConditionPercent` | When the move is eligible (below) |

**Intent types:** `Attack`, `Defend`, `Buff`, `Debuff`, `OffensiveBuff`, `DebuffAttack`,
`SummonMinion`, `Idle`, `DefendOpinion`, `RileOthers`, `Ward`, `Counter`, `Calm`, `Yield`.
*Integers are serialized — append new ones, never reorder.*

**Move conditions** (re-checked every selection, so mid-battle changes count):

| Condition | Parameter | Eligible when |
|---|---|---|
| `None` | — | Always |
| `OnlyIfNoMinionsAlive` | — | No living enemy matches `MinionToSummon` |
| `OnTurnOrAfter` | `ConditionTurn` | Turn ≥ n |
| `BeforeTurn` | `ConditionTurn` | Turn < n |
| `EveryNTurns` | `ConditionTurn` | Turn divisible by n |
| `OpinionAtOrAbove` | `ConditionPercent` (0–100) | Meter ≥ n% — desperation/phase moves |
| `OpinionAtOrBelow` | `ConditionPercent` | Meter ≤ n% — finishers |

---

## 8. Statuses — the in-battle vocabulary

Applied by card effects, enemy moves, or an enemy's `StartingEffects`. Every one takes a stack
count and a duration type.

**Durations:** `DecreasePerTurn` (default, -1/turn) · `RemoveEndOfTurn` · `Permanent` ·
`RemoveAtPlayerTurnStart`.

| Debuffs | Buffs |
|---|---|
| `Flustered` — deals N less Opinion | `Conviction` — deals N more Opinion |
| `Frail` | `Dexterity` — N more Support per card |
| `Vulnerable` | `Focus` — cards cost N less AP this turn |
| `Entangled` | `Energized` — cards cost N less AP this turn |
| `Exposed` | `Plated` — reduces incoming Opinion by N |
| `Smear` — take N Opinion at end of turn | `Regeneration` — raise Opinion by N at end of turn |
| `Confused` | `Intangible` |
| `Silenced` | `Thorns` — reflect N Opinion when hit |
| `Stunned` | `Cover` — guards allies from hostility shifts/debuffs |
| `Rattled` | `Hardened` — resists hostility gains by N |
| `Doubt` | `Fanatic` |
| `Jaded` — Pacify cost +N, permanent | `Devotion` |
| `Guilt` | `Airtime` — gain N Support at start of each turn |
| `Shame` | `Momentum` / `Echo` / `Turncoat` — deals +N Opinion while freshly betrayed |

---

## 9. Run state — what persists between encounters

`RunState` is the run. Everything an encounter can move:

| Value | Start | Changed by | Notes |
|---|---|---|---|
| `Funds` | per origin | `AdjustFundsOutcome` | Whole pesos, clamped at 0, no ceiling. Shown through `NumberText` (`Utilities`): commas below a million (₱150,000), then millions cut to two decimals (₱1.25M). Use it for any new money text |
| `Credibility` | per origin | `AdjustCredibility(Percent)Outcome`, `HealPercentOfMaxCredibilityOutcome`, lost battles | Clamped between 0 and **max Credibility**: the origin's Max Credibility (`OriginDatabase` entry; 0 = the starting value) plus any `AdjustMaxCredibilityOutcome` changes this run, so heals can't bank above it. **The run's HP:** a lost battle costs 5 (just short of the win line) to 30 (Opinion collapsed to 0), scaling linearly with the shortfall; a lost elite costs 15 to 45 on the same scale — all tunable on `OriginDatabase` (Campaign defeat). Reaching 0 by any route, a lost battle or an event choice, ends the run, and losing a boss fight (the election) ends it whatever Credibility is left. HQ's Ad Spend heals 10% of max Credibility (20% with the Spin Doctor). Battle itself never reads it |
| Time (`MinutesRemaining`) | `MaxHours` × 60 | visits (travel + duration), `SpendTimeOutcome`, Wait | Refills on day end; the day ends when it runs out, at 21:00 |
| `Day` | 1 | End Day, `AdvanceDayOutcome` | Run ends past `pool.Days` |
| `Deck` | starter deck | card outcomes + post-battle rewards | Holds SO refs; upgrades store clones |
| `Allies` | empty | `RecruitAllyOutcome` | Unique per run; passives register into every battle |
| `VisitedLocationIds` | empty | every resolved encounter | Drives `OncePerRun` and `HasVisitedEncounter` |
| `Flags` | empty | `SetFlagOutcome` | Narrative memory of *choices*. Read by `HasFlag`. Run-scoped: saved with the run, gone when it ends |
| `NextBattleHostility` | 0 | `NextBattleHostilityOutcome` | Spent by the next battle |
| `UnlockedContent` | the profile's unlocks | — | Snapshot taken when the run starts; read by reward pools and `HasUnlocked` |
| `Seed` / `Rng` | random (or set) | — | Fixes the *map* and reward offers. Battle RNG is deliberately unseeded |

**The run is saved** (`SaveSystem`) on every map redraw and before each battle, so quitting and
re-entering the campaign continues it. Quitting mid-battle restarts that battle. A new field that
must survive this goes in `RunSaveData` and `RunState.Save.cs` too.

### 9.1 Where a run starts

Starting Funds, Credibility, and day length live on **`OriginDatabase.Entry`**, per archetype —
the same asset that already owns each origin's portrait, passive, starter tag, and Max AP.
`RunState.Create` reads them via `OriginDatabase.Shared`, so no run-creation path can start a
player at zero by forgetting to pass them along.

| Origin | Funds | Credibility | Reads as |
|---|---|---|---|
| Faith Leader | ₱150,000 | 90 | Least money, most trusted — has to earn its way through events |
| Nepo Baby | ₱300,000 | 65 | Can buy any option on the board, trusted least |
| Celebrity | ₱200,000 | 79 | Comfortable and well-liked, until the first scandal |

Current values in `OriginDatabase` (all three have Max hours 16). They are placeholders, not
balance — tune them in the inspector. `MaxHours` of `0` means "use the run's default" (until midnight), and every origin sets 11, so day length only differs per
origin if you deliberately set it.

This is a real design lever rather than flavour: starting Funds decides which event options are
even *reachable* on day one, which is the cheapest way to make two archetypes feel different in
the campaign layer without any new systems.

> **Naming trap:** `core-design.md` §140 records a **battle** resource called "Credibility"
> that was cut as over-engineered (Overload / exposure cliff / fabricated tags). The campaign
> meta stat here is unrelated — battle never reads it.

---

## 10. Rewards

**The reward screen.** When a battle ends, `PostBattleFlow` settles it and lists the rewards as buttons on a
result popup (a `ChoicePopup` inside the `Post Battle Rewards` prefab): **Claim Funds**, **Add a card** (opens
the card pick; skipping it returns to the list), and on an encounter's last round the **ally** (an elite's ally
as one Recruit button per ally; a boss's pick as "Choose an ally", listed in the same popup). Each button turns
into a disabled "claimed" line. The last button leaves (**Back to the map**, **Next round** mid-session, **Play
again** in a test run) and skips whatever is unclaimed. The title reads the margin: *Landslide!* (full meter),
*Won at Judgment*, *Victory*; the body shows the final Opinion against the win line and the turns taken.

**Funds** come from the win's tier (`RewardConfig.Funds`): default **₱10,000**, strong win and landslide **₱15,000**, maxed
boss meter **₱75,000**, defeat **₱0**. Cut twice on 2026-12-28, from ₱25,000 and ₱40,000: careful runs
never spent 41 to 48% of their money, and clean money has to be short for the dirty moves to tempt
([`regional-campaign.md`](regional-campaign.md)).

The card offer's tier follows the margin: a win at **80%+** of the meter
(`CardDatabase` Strong Win Percent) draws from `Data/Cards/StrongWinRewardConfig` (Basic 62 / Enhanced 37.8, 3 cards,
**no Rares** since 2026-12-28; it was Rare 15). The game never tells the player about this line, so a win just short of a
full meter must not be a better source of Rares than the landslide itself. A **landslide** (maxed meter) offers **4 cards, about half Enhanced** (`Data/Cards/LandslideRewardConfig`: Basic
50 / Enhanced 49.3 / Rare 0.5; it guaranteed a Rare until 2026-12-28). Both tiers leaned harder on Enhanced until
2026-12-31 (landslide 79.3, strong win 52.8): most wins are landslides, so about 63% of the cards bots were shown were
Enhanced and their final decks held 16 of them against 4 Basics. Neither rare pity nor the crowd
bonus applies to either tier, but their cards still count towards the pity of the next ordinary win.
Maxing the meter in a **boss fight** offers **4 Rares, pick 1** instead (`Data/Cards/BossMaxedRewardConfig`). Below 80%
uses the default config:

**Hidden Rares** *(2026-12-28)* roll on their own weight, **0.2** in every win tier and 0 after a loss: about 1 full run in
10 is offered one. Pity and the crowd bonus don't raise it, a random card from an event is never one, and the card
stall sells one for ₱120,000 if it rolls.

| Knob | Where | Default |
|---|---|---|
| Offer count | `RewardConfig.DefaultOfferCount` (the one assigned to `CardDatabase`: `Data/Cards/DefaultRewardConfig`) | **3** |
| Rarity weights | `RewardConfig`, read by `CardDatabase.GenerateRewardOffer` | Basic **70** / Enhanced **25** / Rare **5** |
| Rare pity | `RewardConfig._rarePityStep` × `RunState.CardsSinceRare` added to the Rare weight; resets when an offer shows a rare. Saved with the run | **+1** per non-rare card offered |
| RNG | `RunState.Rng` | Seeded per run |

A **lost** battle charges its Credibility cost when it ends. The result screen's centred HP / coins / card row
(`ResultSummary`) shows it: HP counts down from where it was to its new value, with the loss ("−30") beside it, and
the body says when an elite loss costs more. If the run survives, the screen offers **Salvage a card**: a
consolation pick from `CardDatabase`'s defeat config (`Data/Cards/DefeatRewardConfig`): **2** cards at
Basic **85** / Enhanced **15** / Rare **0**, no pity, and the offer doesn't feed the rare pity timer.
Unassign it to give nothing after a loss.

A run-ending loss (Credibility at 0, or any boss defeat) titles the screen *The Campaign Is Over*, says why,
and offers only **End the campaign**.

The card offer skips cards the run hasn't unlocked and cards with no upgrade authored (unfinished; Heckles and
Scandals are exempt). Art doesn't gate it: a card without art is offered with a blank frame. It also skips Policies tagged with another
origin (class Policies stay in their class; untagged ones are universal). The offer's `RewardConfig` is the win's tier: a maxed boss
meter, then a landslide, then a strong win, then the encounter's `RewardOverride`, then the database default.

---

## 11. Validation and tools

### 11.1 Database window audits

**Crookedile → Database** audits campaign content in three places:

- **Encounters tab** — events with no options (unleavable), options with no label, options
  that do nothing *and* say nothing, `[SerializeReference]` rows where no type was picked,
  battle encounters with no session, and sessions with more than one round (chain with a
  `GoToEncounterOutcome` instead).
- **Checks tab, Encounter pools** — day coverage (a day with nothing eligible is an empty map, and is
  invisible from the inspector), unreachable windows, weight-0 non-guaranteed entries,
  dependencies on encounters outside the pool (never satisfiable), pools with no boss, late rows that
  open by the start of the day, and a
  boost multiplier of 0 — which older assets deserialize by default and which *erases* the
  weight of whatever it's meant to favour.

- **Hints & Tutorials tab** — not campaign content, but the hints a run shows: see [`ftue.md`](ftue.md) §5.
- **Battle sessions tab** — the sessions themselves. A session is a test-harness gauntlet, not campaign content.

> Pool coverage is evaluated without a `RunState`, so requirement gates count as passing. A day
> covered only by a gated encounter reads as covered; the dangling-dependency check is what
> catches the common version of that mistake.

### 11.2 Finding encounters

There is no encounter database. The save system resolves encounter IDs through the campaign pool and every encounter
its events chain to (`SaveContent`), and the editor tools find them with an asset query (`t:EncounterData`).

### 11.3 Encounter Designer

**Crookedile → Encounter Designer.** Timeline, Table, Dependencies, Flags, Simulate, Travel,
and Authoring views over one pool. Authoring embeds the original asset's Odin inspector;
Table provides compact bulk scheduling edits. Click encounters in Timeline, Table,
Dependencies, or Travel (or a flag owner in Flags) to edit them in Authoring without leaving
the window. Undo/Redo and authoring edits invalidate cached previews; rerun simulations to
see updated results.

**Timeline** — the Gantt, plus a seed simulator.

- A bar per entry spanning its day window, coloured by encounter type. `w2` = weight overridden
  on that row, `w2*` = inherited from the encounter's `DropWeight`, `late` = appears later in the day. Click a row label to edit
  the asset in Authoring.
- **Coverage strip** — eligible count and total weight per day, red when a day has nothing
  eligible. That day would hand the player an empty map, and it's the one authoring mistake in
  this asset that fails silently.
- **Seed roller** — enter a seed, hit Roll, and every day's real draw appears under its column.
  Runs the campaign's own morning and late draws with once-per-run exclusions carried forward, so it matches what
  a live run produces rather than approximating per-day.

A dash in the preview means the pool ran dry for that slot: not enough distinct eligible
encounters remained once once-per-run picks were spent.

**Dependencies** — the unlock graph. Nodes are encounters, laid out left to right by depth in
the chain (longest hard-requirement path). Solid arrow = hard gate, dotted = weight boost. Drag
to untangle; positions aren't saved.

The two tabs answer different questions and neither subsumes the other. A gated entry's Timeline
bar shows when it *could* appear, not whether it will — those rows are tagged `[dep]` there to
stop the timeline being read as the whole truth. Depth is computed by iterative relaxation
rather than recursion, so a cyclic authoring mistake settles instead of blowing the stack.

---

## 12. Gaps and known shortcuts

- **Battle rewards are cards only.** An event outcome is currently the only way to hand out Funds, Credibility, or an ally.
- **No per-day weight curve.** An encounter's odds vary only because the *eligible set* varies.
- **The campaign screen is a playtest UI.** `CampaignFlow` builds a UI Toolkit list at runtime plus an IMGUI stat strip; it is a harness for judging the loop, not the shipping map.
- **Flat weights, no per-day curve.** Chance varies by day only because the *eligible set*
  varies. An encounter whose own odds ramp across days needs an `AnimationCurve` on the entry —
  one field and one lookup in `ResolvedWeight`. Worth adding only if flat weights feel wrong in
  balancing.
- **Weight inheritance uses a `-1` sentinel**, not a bool + `ShowIf` pair. One field, and the
  tooltip carries the meaning. Swap to the toggle if designers keep typing `0` for "default"
  and silently disabling rows.
- **`EncounterPoolEntry` is a plain `[Serializable]` class**, not polymorphic. If a second
  *kind* of scheduling rule ever appears ("only after a boss", "only if Credibility < 20"),
  that's when a `[SerializeReference] EncounterSchedule` base earns its place — the encounter
  stays an SO, only the *when* rule becomes polymorphic.
