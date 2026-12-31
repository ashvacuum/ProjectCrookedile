# Needs Detailing — design questions awaiting a decision

> **Kind:** Tracking · **Status:** Living · **Updated:** 2026-12-31
>
> **Summary:** Design questions awaiting a call, ordered by how much they block. Read before authoring content.
>
> **Source of truth:** this doc · **Related:** [`core-design.md`](core-design.md)

*These are not build tasks: each needs a design call, and usually a playtest, before code. Calls already made are at the
bottom.*

---

## 1. Fanatic followers

A Fanatic copies your attacks and defends while its buff lasts, then goes neutral and gains Jaded (`core-design.md` §7).
What counts is what the card did: it pushed the meter, or it gained Support. Its numbers are in
`Resources/FaithLeaderConfig`: 3 Guilt converts, and each Fanatic adds 7 Sway to an attack and 3 Support to a defend. Two
conversions in a turn with neither make them Silence instead. Open:

- **A cap:** does a room of Fanatics and a hand of cheap attacks need a limit per turn?
- **Silence:** count the turn's conversions, as now, or the Fanatics present?

## 2. Nepo Baby

Redesigned 2026-11-21, pillars revised 2026-11-28 (`nepo-baby-class.md`, "Redesign"): Skim 1 relic; pillars Trust
Fund (Allowance), Owed, Failing Upward. The starter, card pool and cuts are approved in `nepo-baby-class.md`. Open:
Allowance numbers; how far Behind pays (about 2x).

---

## Resolved

- **Silenced after the card-type re-type** (2026-12-08): Silenced on the player still blocks **Rhetoric**, which now
  means skills: a heckled player can push the meter but can't defend, draw or set up that turn. On an enemy it still
  skips its action.
- **CardType taxonomy** (2026-11-21): the type is the card's role. **Pressure = attack**: a card that pushes the meter is
  Pressure first and foremost, whatever else it does. **Rhetoric = skill** (defend, statuses, calming, draw, tricks).
  **Policy = persistent.** Heckle and Scandal unchanged. 18 Pressure cards that never push and 11 Rhetoric cards that do
  get re-typed once the card pools settle (`core-design.md` §8).
- **Starting relics and pillars** (2026-11-21): each class has one upfront relic and three pillars (`core-design.md`
  §7, §9): The Deacon, Captivating Smile (on the Publicist) and Inside Track.
- **Intent vocabulary** (2026-11-02): players see the core-design words (Condemn / Rebuke / Rally / Turn / Murmur (now Quiet), plus
  Summon / Ward / Counter). `EnemyMoveType` is unchanged; the mapping and each word's effects are in
  `naming-glossary.md` §C. The enemy "Sway" became **Turn** so it doesn't clash with the player's Sway.
- **Card highlight** (2026-10-09; green and red since 2026-12-24, `BattleManager.GetCardCue`): a playable card
  with a condition on it glows **green** when **the condition is met** right now (target is Hostile, Debt is owed, the enemy
  has a status), or would be met by its own Soothe or Aggravate ("If it turns Receptive"), and **red** when it would play
  without its special effect. Until it is aimed, any enemy it could be played on counts; while it is aimed, only that enemy
  does. A card with no condition keeps its rarity's glow. Boosted numbers
  are not a highlight; they belong on the card's own numbers, once damage, Aggravate and Soothe preview per target. Combos
  are out: there's no clear rule for when one is "ready".
- **Receptive enemy bonus** (2026-10-03): **+2 Support when an enemy turns receptive** (`core-design.md` §3). The
  per-turn +1 per receptive enemy was removed 2026-11-26: crowd rewards pay only on a stance change.
- **Echo-chamber escape valve** (2026-10-03): the hostility card is an ordinary, removable card. The bot playtests show
  no Echo Chamber problem; revisit only if they start to.
- **Starter deck quantities:** `OriginDatabase` holds an authored deck per origin (card + count). All three classes have
  one.
- **Status database scope** (2026-10-03): `StatusEffectIconMapSO` holds icon and colour; sound and VFX map
  elsewhere. Name and tooltip text come from the status's own `StatusBehavior` (since 2026-12-23). The concern is the statuses cards apply, which need an audit (the Database window's Statuses tab shows which used statuses lack an icon).
- **Celebrity** (2026-10-03): the Glamour / IOU build is the Celebrity (`celebrity-glamour-iou.md`); the Attention /
  Scandal / Drama King pools are dropped. Scandal cards stay as enemy-inflicted junk.
- **EncourageSides** (2026-10-03): an enemy move that angers the other enemies (raises their Hostility). That is the
  existing `RileOthers` move type (`RaiseAlliesHostilityEffect`), already used by three enemies — nothing new to build.
- **Unlocks** (2026-10-03, `unlocks.md`): everything unlocked for now; campaign 2 needs day 7 of campaign 1;
  achievements and unlocks are one system; no difficulty ladder. When locks go on, poles stay open and only pole
  improvements and meta cards lock.
- **Meta-progression shape:** in `meta-progression.md` (profiles, saves, card unlocks, achievements, Steam).
- **Campaign form** (2026-09-18, built since): a free-roam 2:1 isometric city over seven days, an hour budget, districts
  and travel (`metagame-campaign.md` §1.5, `campaign-encounters.md` §6). Still deferred, so don't detail yet: viral
  moments / News Cycle, the production resource HUD, the `EnemyConvertedEvent` flourish, and overworld art beyond
  greybox.
