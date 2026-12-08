# Nepo Baby: Scry / Trust Fund / Owed / Failing Upward class spec

> **Kind:** Design · **Status:** Proposal · **Updated:** 2026-12-09
>
> **Summary:** The Nepo Baby class: Scry 1 relic, pillars Trust Fund (Allowance: cards that start strong and fade), Owed (plays itself when discarded) and Failing Upward (Behind: the comeback), with Pulling Strings as core glue. The built burn / return / calm design below is superseded and kept as card salvage.
>
> **Source of truth:** this doc for the rules; the card list in [`card-overhaul.md`](card-overhaul.md) §4; built in [`Data/Cards/NepoBaby/`](../Assets/Data/Cards/NepoBaby/) and [`NepoBabyConfig`](../Assets/Resources/NepoBabyConfig.asset) · **Related:** [`core-design.md`](core-design.md) · [`core-design.md` §8](core-design.md#8-starter-decks) · [`crookedile-card-art-prompts.xlsx`](crookedile-card-art-prompts.xlsx)

## Redesign (2026-11-21, pillars revised 2026-11-28)

**Fantasy: his power isn't his own.** Someone handed everything. He never has to live with a bad draw, his money is an
allowance, and when he fails someone catches him. His mechanic is **deck filtering**: he only ever gets the good cards,
because someone tipped him off. Burn (exhaust as a cost) is no longer his identity: it was hard to grasp and the class
was undefined.

Class shape and rules for all three classes: [`core-design.md`](core-design.md) §7. Pillars follow the Silent / Ironclad
model: the relic is a small helper and each pillar stands on its own.

### Starting relic

**Inside Track** (built): **at the start of your turn, Scry 1:** look at the top card of your draw pile and discard it
or keep it. A light choice that reuses the choose-to-discard screen; pillar cards and allies can raise the count.
Replaces the once-per-battle opening mulligan (too weak next to the other classes' per-turn relics). No button: it
fires on its own.

### Pillars

Each pillar scales on its own count, so a deck's attacks show which one it chose.

| Pillar | Counts | Rules |
|---|---|---|
| **Trust Fund** | Allowance left on cards | Keyword **Allowance X**: the card is stronger by X. Each play uses up 1 point; no card holds more than 3. **Top Up** cards refill it, up to the cap. Cards can check their own level ("costs 0 at full Allowance"). Early power that fades unless someone tops it up. |
| **Owed** | Cards discarded this turn | Keyword **Owed**: "When discarded, play it." Only discards caused by an effect count (Scry, discard-and-draw, choose-to-discard, redraw), never the end-of-turn hand discard. He gets paid for throwing cards away. |
| **Failing Upward** | Opinion lost | Condition **Behind**: the meter favours the enemy. Behind cards pay about 2x (not 3x, so throwing early turns isn't the only line); scaling cards grow or get cheaper per 5 Opinion lost this battle. Keystone **Golden Parachute**: the first time the meter would hit the loss line, it stops short. |

**Pulling Strings** is the core glue, not a pillar: return cards from the discard pile to hand, put cards on top of the
draw pile, take cards from the top of it. Brake: a card returned from the discard pile to hand can't be returned again
that battle (closes the Owed loop).

**Fear:** being cut off. His power is borrowed: Allowance runs dry, the filter only throws cards away, and when he falls
Behind he needs the right card handed to him. *(Proposed, not decided.)*

**Rejected for the pillar slots:** Inheritance / The Family Name (one card that grows and returns to the top of the
deck; too close to the Regent's Forge), Inherit from Exhausted cards, The Perfect Hand (retain), Daddy's Money as a map
economy, Connections (ally-heavy), Scapegoat (overlaps Faith Leader's aggravate).

### Starter (10)

Name Drop x4, Daddy's Lawyer x3, **Blow the Allowance** (4 Sway, Allowance 3; the burn effect retires), **Ghostwritten**
(new: 6 Sway, Owed) and **Pull Rank** (his hostility card). Ghostwritten shows the relic on turn 1: Scry finds it,
discard it, it plays itself. Not My Problem, the first Behind card, is an early reward, not a starter card.

### What exists and what is new

- **Exists:** `ScryEffect` (Skip the Line), choose-to-discard plus draw (Pull Strings), `CardDiscardedTrigger`,
  `CardDiscardedEvent`, `ReturnToHand` with its brake, and the Inside Track relic.
- **New:** the Allowance keyword (per-card battle state) and a Top Up effect; the Owed keyword; a discard **reason** on
  `CardDiscardedEvent` (today it fires for Scry, choose-to-discard and the end-of-turn hand discard alike, so Owed can't
  tell them apart); the Behind condition and an "Opinion lost this battle" value; a shared badge slot on the card for
  Allowance and the Owed marker.
- **Retired:** the opening mulligan relic (Do-Over stays as a card); burn as the class verb; the exhaust-payoff allies.
  The cards and allies that stay, change or go are listed in [`card-overhaul.md`](card-overhaul.md) §4.

---

# Previous design (superseded 2026-11-21): burn / return / calm

This is the Nepo Baby class. It replaced the Patronage / summon design (2026-10-03); `core-design.md`,
`enemy-design-bible.md` now summarise this doc (starter decks are in `core-design.md` §8). Section 12 lists the conflicts with
the old code and how each was resolved; section 13 records what was built.

Vocabulary: **Support** = the shield. **Sway** = a push on the Opinion meter. Statuses, not keywords.

## 0. How to use this doc

Implement the Nepo Baby class as data-driven content on top of the existing combat system. Every number marked
(placeholder) lives in the config asset (section 9), never hardcoded. Anything under "Open questions" (section 8) is NOT
decided: implement the stated default behind a config flag. Before changing any existing behavior, list conflicts with
current code (section 12).

## 1. Existing system to respect (do not change)

- Combat is single-axis: one shared **Opinion meter** per encounter (enemies push down, the player pushes up). Zero =
  loss, max = win. No player HP in combat. Credibility lives on the metagame layer.
- **Sway** = push on the Opinion meter in the player's favor. **Support** = defensive resource that absorbs incoming
  Opinion damage (existing Support rules).
- Each enemy has **Hostility** and a state: Hostile / Neutral / Receptive. Hostile = stronger (see 12.A2), Receptive =
  weaker moveset. If ALL enemies are Receptive at once, the echo chamber decays Opinion. Every encounter has more than
  one enemy.
- Card types: Pressure, Rhetoric, Policy, Scandal, Heckle. Rarity: Basic / Enhanced / Rare. **Policies are pole
  anchors**, Rares are reserved for build-declaring cards.
- Starter decks are standardized: 3 pressure + 3 shield + 3 hostility-reducer + 1 class seed card = 10 cards. Do not
  touch the Faith Leader or Celebrity starters.
- Encounter length targets: standard 3-5 turns, elite 7-8, boss 9-10. Enemy-side summoning exists, player-side summoning
  does not. Statuses are the only state-guard language.
- Roster relevant to Nepo: Encounter 1 "First Impressions" (teaches convert early or bleed Opinion), Encounter 2
  "Heckler", Encounter 3 "The Receptive Trap" (Bodyguard punishes Hostility changes), elite "Ardent Fan". (See 12.A5.)

## 2. Class fantasy

Someone who has never been told no. He relishes spending the family's resources (his own deck) to get exactly what he
wants, and the whole room pays the bill (Hostility). He is a **glass cannon**: best-in-class damage and access, thin
defense, and a clock set by the room's anger. Design goal: the **hardest class and the most mechanically different**.
His resource is the deck itself, not a status.

Contrast with Celebrity (do not blur): Celebrity **creates** cards (Soundbites, tokens, empty promises). Nepo
**consumes** cards (burns, pulls, replays).

## 3. Class structure

Three lanes plus a valve package. Each lane has its own verb and its own brake, so the class is not "exhaust
everything".

- **Burn (exhaust from hand):** the high-ceiling engine. His cards are mostly cost 2-3, so burning one is a big swing
  and a double play is a worthy opener. It thins the deck, so it is the only lane that Heckle/Scandal rot punishes.
- **Return (cards come back to hand):** powerful but sparse. Only a small slice of the pool returns to hand (at most
  ~15% of the pool, see config). Brake: in-turn cost increase.
- **Calm (Hostility control):** the low-damage slow burn. Small hits, steady Hostility reduction, payoffs for a room
  with no Hostile enemies. Wins elites and bosses by outlasting. Nothing in this lane should burst.
- **Valves (the old "Fixer" pole, now a package, not a pole):** insurance against bad hands. Scry, skip, cycle,
  redirect. **Every valve costs something** (Hostility, energy, or deck cleanliness) so he is recoverable, never safe.

### Cost model
- **Burning is paid in cards** (the deck thins).
- **Pulling and scanning is paid in Hostility** (the room gets angrier).
- Hostility is a **pure price and clock**. Do NOT add payoffs that reward Hostility (that is the Faith Leader's
  Martyr/Agitator pole).

### Hard guardrails
- **vs Faith Leader:** no stacking statuses on enemies, no deep conversion. Calming caps at Neutral (cannot push an
  enemy to Receptive). He may convert incidentally via reducers but is never rewarded for the all-Receptive state.
- **vs Celebrity:** no token generators, no "add X cards to hand" engine. Nepo fetches, burns, replays, and retrieves.
- **Policy cards cannot be exhausted from hand as a cost, anywhere.** One flat rule, no per-card exceptions.
- No new card keywords beyond existing vocabulary plus the terms in section 4.

## 4. Terms and rules

- **Burn:** exhaust a card from hand as a cost. Policies cannot be burned.
- **Pull:** take a chosen card from the draw pile into hand.
- **Scry N:** look at the top N cards of the draw pile, discard any, reorder the rest.
- **Replay:** play a card an extra time from one play (Executive Privilege, Dynasty, Encore). A replay is not a second
  play for any "first card each turn" effect.
- **Printed cost:** a card's base energy cost, ignoring discounts. Burn effects read printed cost.
- **Heckle / Scandal (enemy junk):** Heckles are light (exhaust normally, burnable as fuel). Scandals are heavy and stick
  in the deck until removed by dedicated cleanup. Proposal, flagged in config.

## 5. Starter deck (10 cards, placeholders)

| Qty | Card | Type | Cost | Effect |
|---|---|---|---|---|
| 4 | Name Drop | Pressure | 1 | Sway attack. Pitched above Faith Leader/Celebrity baseline (config multiplier) |
| 1 | **Pull Rank** (aggravator) | Pressure | 0 | Deal 4 Sway to target, then raise that enemy's Hostility by 1. Single target |
| 2 | Daddy's Lawyer | Shield | 1 | Support, light. Pitched below other classes' (config multiplier) |
| 2 | I'm Just Like You | Hostility-reducer | 1 | Reduce target Hostility by a flat amount. If it converts the target to Receptive, draw a card, otherwise reduce a random card in hand's cost by 1 (floor 1) |
| 1 | **Blow the Allowance** (seed) | Rhetoric | 1 | Burn a non-Policy card from hand. Play it for free, and deal Sway equal to its printed energy cost. Enhanced: cost 0 and damage doubled |

- **Starting ally (Personal Assistant):** once per battle, a full-hand Mulligan (discard hand, redraw fresh), offered on the opening
  hand.
- Seed rulings: printed cost, not current cost. The seed goes to discard normally so it recurs. A burned card played
  this way is a play for triggers (Old Boys' Club) but does NOT add Hostility by itself. A card with no valid play (some
  junk) cannot be targeted (open question 8.1).
- Pull Rank teaches the class: free damage now, enemy anger later, thin shields to absorb it. It is a poor burn target
  (printed cost 0), which is intended.
- "I Know a Guy" moves OUT of the starter and into the pool (section 6).

## 6. Reward pool (first batch, all placeholders)

### Burn lane and extra plays
- **Executive Privilege** (Policy, persistent): once per turn, burn a card to play your next card twice.
- **Dynasty** (Policy, Rare, persistent): after a double play, burn another card to play it a third time. The third
  play raises Hostility on all enemies, escalating (reuse the escalating scale from "I Have All the Cards").
- **Legacy Admission** (Policy, one-shot, 0, exhaust): burn a card; your next two cards cost 0 this turn.
- **Trust Fund** (Policy, Rare, persistent, 3): whenever a replay of a Rhetoric card resolves, gain 1 energy and raise
  Hostility on all enemies by 1. Locked behind a future unlock system (section 7).
- **Encore** (Rhetoric, 1, exhaust): replay the last non-Policy card you played; raise Hostility on all enemies by 1.
- **Born Into It** (Pressure, 0, exhaust): deal Sway per card exhausted this combat, with a config cap.
- **Tax Shelter** (Policy, Enhanced, persistent, 1): whenever you exhaust a card (a burn, or any exhaust), gain 3
  Support. Upgraded: 5. The burn lane's shield.
- **Family Foundation** (Policy, Enhanced, persistent, 1): whenever you exhaust a card, deal 2 Sway to the focused
  enemy. Upgraded: 3. Tax Shelter's attacking twin.
- **Cash Burn** (Policy, Rare, persistent, 2): whenever you exhaust a card, gain 1 energy. Upgraded: cost 1. Note a
  played Policy exhausts too, so it refunds Policies (including itself); burns are bounded by the hand.
- **Clearance Sale** (Rhetoric, Basic, 1): burn up to 2 cards; for each, deal 3 Sway and gain 3 Support. Upgraded: 4/4.
- **Old Money Talks** (Pressure, Enhanced, 1): burn a card; deal Sway and gain Support, each 3x its printed cost.
  Upgraded: 4x. A 0-cost burn pays nothing.
- **Scorched Earth** (Pressure, Rare, 2, exhaust): deal 2 Sway and gain 2 Support per card in your exhaust pile.
  Upgraded: 3/3. The late-fight finisher.
- **Spin Doctor** (Rhetoric, 1): burn a Heckle or Scandal from hand and lower target Hostility by 1.
- **Golden Parachute** (Policy, one-shot, 1, exhaust): burn a Heckle or Scandal from hand and draw 2.
- **Silver Spoon** (Policy, persistent): at the start of your turn, if your hand has no card costing 2+, take a random
  card costing 2+ from your draw pile (a Pull), or from your discard pile if the draw pile has none.
- **Old Boys' Club** (Policy, persistent, Enhanced, 1): the first Rhetoric card you play each turn refunds 1 energy, up
  to the energy actually paid (0-cost cards give nothing). Replays do not count and never trigger it.

### Shields (plain)
- **Security Detail** (Pressure, Basic, 1): gain 7 Support. Upgraded: 10. No condition, so the pool always has a
  shield that works on turn one; Daddy's Lawyer is the starter version (4). Both pass through the class's Support
  multiplier (`NepoBabyConfig`, 0.8), so the glass cannon stays thin, just not empty-handed.
- **Inheritance** (Rhetoric, Basic, 2): gain 20 Support. Upgraded: 26. The big one-off wall.
- **Daddy's Influence** (Policy, Enhanced, persistent, 2): at the start of each of your turns, gain 5 Support.
  Upgraded: 7. The recurring shield.
- **Friends in High Places** (Policy, Rare, 2, exhaust): for the rest of the battle your Support no longer expires
  at the start of your turn, so it carries over and stacks. Upgraded: cost 1. Pairs with Daddy's Influence and
  Tax Shelter; watch that pairing in playtests, since stacked Support has no ceiling.

### X-cost Sway (X = energy actually paid)
- **Blank Cheque** (Pressure, Enhanced, X): deal 5 Sway per energy spent. Upgraded: 7.
- **Black Card** (Rhetoric, Basic, X): deal 3 Sway and gain 3 Support per energy spent. Upgraded: 4/4.

### Pull and scan (paid in Hostility)
- **I Have All the Cards** (Pressure/Arsenal capstone): pull any number of cards from the deck; each pull raises
  Hostility on all enemies, with per-pull cost scaled by Fibonacci. (Not in the repo yet, see 12.A6.)
- **Inside Information** (Policy, persistent): at the start of each turn, look at the top 5 of your draw pile and take
  one; raises Hostility slightly each turn.
- **Background Check** (Policy, one-shot, 0, exhaust): look at the top 5, take one, put the rest back in any order.
- **Call in a Favor** (Policy, one-shot, 1, exhaust): take any card from the draw pile; it costs 0 this turn; raises
  Hostility.
- **Special Order** (Rhetoric, 1): take any card with printed cost 2+ from the draw pile; raise Hostility on all enemies
  by 1.
- **Fast Track** (Pressure, 1): 8 Sway, or 12 if you pulled a card this turn.
- **Hush Money** (Pressure, 2): 16 Sway; raise Hostility on all enemies by 1.

### Return lane (sparse by design)
- **I Know a Guy** (Rhetoric, 1): retrieve the last Rhetoric card played from the discard. Enhanced: any Rhetoric card,
  player's choice. (No extra exhaust on the retrieved card. The in-turn cost rule is the brake.)
- **Heirloom** (Pressure, 2): deal 10 Sway, then return this card to hand. It costs 1 more for the rest of the turn.
- **Family Seat** (Shield, 1): gain 2 Support per card played this turn (counting this one), then return this card
  to hand at +1 cost this turn, stacking with each return. Upgraded: 3 Support per card played. A free-this-turn
  price (Call in a Favor) covers one play only, so the returns still climb.
- **Hand-Me-Downs** (Policy, persistent): once per turn, a card with printed cost 2+ that would go to discard returns to
  hand instead; raise Hostility on all enemies by 1.
- **Stacked Deck** (Rhetoric, 1): put up to 2 cards from hand on top of the draw pile.
- **Last Season** (Pressure, 1): deal Sway per card discarded this turn.

### Calm lane (low damage, slow burn)
- **Apology Tour** (Rhetoric, 1): lower target Hostility by 2, not below Neutral.
- **Smooth Things Over** (Rhetoric, 2): lower ALL enemies' Hostility by 1, not below Neutral. Expensive on purpose;
  best against full Hostile rooms.
- **Smooth Operator** (Policy, persistent, Enhanced, 1): at the start of your turn, if no enemy is Hostile, draw 1 extra
  card and the first card you play costs 1 less.

### Valves (every valve costs something)
- **Skip the Line** (0, exhaust): scry 3, discard any of them, draw 1; raise Hostility on all enemies by 1.
- **VIP Access** (Policy, persistent, Enhanced, 2): at the start of each turn, scry 1.
- **Pull Strings** (0): draw 2, then discard 1. Not exhaust.
- **Do-Over** (2, not exhaust): discard your hand and draw that many cards; raise Hostility on all enemies by 1. A paid,
  weaker Mulligan, so the passive stays valuable.
- **Bail Out** (0, exhaust): burn up to 3 cards from hand; gain 2 energy per burned card with printed cost 2+.
- **That Was Supposed to Be Mine** (1, exhaust): take a card from your exhaust pile back into hand (not Heckles or
  Scandals); raise Hostility on all enemies by 2. The Burn lane's only way back.
- **Not My Problem** (1, once per turn): move up to 2 Hostility from one enemy to another.
- **I Know You Are But What Am I** (1): this turn, the first time Opinion damage gets through Support, gain Sway equal
  to that damage.
- **Burn the Receipts** (1, exhaust): gain 3 Support per card in your exhaust pile, capped (config).
- **Damage Control** (2, exhaust): set all Hostile enemies to Neutral; add a Heckle to your discard pile.

Spread valves across card types. Do not make them mostly Rhetoric (it would make Old Boys' Club trigger trivially).

## 7. Rare gating and unlocks

Rarity ladder stays Basic / Enhanced / Rare. **Trust Fund** is a plain Rare (unlock locks are off for now, so it is in the pool), locked until the profile **wins a run as
Nepo Baby** (`_isUnlockable` + a `WonRunAs` unlock condition; see `meta-progression.md`). Runs started before the
unlock never offer it. No new rarity tier, no unique flag.

## 8. Open questions (implement default, flag in config)

1. **Can the seed target Heckle/Scandal?** Default: no (must have a valid play). Alternative: yes, as a free play with
   its downside, which would make the seed answer rot alone.
2. **"I'm Just Like You" card type:** default Rhetoric (feeds Old Boys' Club from fight one). Alternative: Pressure.
3. **Skip the Line:** valve card only (default) vs also a persistent Policy (VIP Access is the persistent version,
   include both).
4. **Does a replay also raise Hostility by default?** Default: no, except cards that say so (Encore, Dynasty, Trust
   Fund).
5. **Rot link to Hostility:** Hostile enemies inject Heckles faster and calmed ones slower. Default off, flag
   `junkInjectionScalesWithHostility`.
6. **"Friends in High Places"** (on Hostile-to-Receptive conversion, discount the next card) has no home in the new
   structure. Default: unimplemented. Decide whether it becomes an optional pool Policy.
7. **Scry discarding junk for free:** default free within Skip the Line (the Hostility price is the cost). Paid removal
   stays on Spin Doctor and Golden Parachute.

## 9. Config (ScriptableObject)

Ruling (2026-10-03): the config holds the class rules and the class modifiers; each card's own numbers (Sway, cost, caps,
Hostility) live on its card asset, where the Database window audits them. Asset: `Assets/Resources/NepoBabyConfig.asset`
(`NepoBabyConfig`, menu Crookedile > Class Config > Nepo Baby). Without the asset the defaults below apply.

| Group | Field | Default | Notes |
|---|---|---|---|
| Class modifiers | Sway multiplier | 1.15 | Every Sway Nepo Baby's cards push |
| | Support multiplier | 0.8 | Every Support Nepo Baby's cards grant |
| Burn | Policies burnable | false | Decided. Checked by `NepoBabyRules.CanBurn`, the one Burn check |
| | Seed can target junk | false | Open question 8.1 |
| Replays | Hostility every replay raises on all enemies (`ReplayHostilityPerEnemy`) | 0 | Open question 8.4 |
| Energy refunds | Refund capped at energy paid | true | Old Boys' Club |
| Return lane | Return in-turn cost increase | 1 | Applied by every Return-lane effect; stacks per return |

`ClassModifiers` is a shared struct, so another class can get modifiers by adding its own config.

Per-card values from the original draft (Pull Rank's Sway, the seed's numbers, Born Into It's cap, Burn the Receipts, Bail Out,
Trust Fund, Skip the Line, Do-Over) are on the card assets. Open question 8.2 is the "I'm Just Like You" card type,
set on that asset (Rhetoric).

Not wired, so not in the config: `junkInjectionScalesWithHostility` (8.5, default off, so nothing to do yet),
`scandalsStickInDeck` (current behaviour already matches `true`) and `maxReturnShareOfPool` (an authoring target:
4 Return cards of 42, about 10%).

## 10. Testing

The auto-play bots (`Editor/Playtest/PlaytestRunner`) lean heavily on Hostility and rarely play for hand control, so
they are a poor fit for this class. Use smarter bots or human playtests, and set Nepo's target win rate **lower** than
the other classes (hardest class by design).

- **Encounter 1:** Pull Rank pushes against "convert early or bleed Opinion". Human-playtest it first.
- **Encounter 3:** the Bodyguard punishes Hostility changes, and Pull Rank is a Hostility change. Confirm it teaches
  restraint and does not feel unfair.
- **Combo checks, in order:** Executive Privilege + Dynasty + Trust Fund + I Know a Guy; Encore + Executive Privilege;
  Special Order + Old Boys' Club; Born Into It in long fights; Pull Rank spam with replays.
- **Rot:** measure deck cleanliness over a long elite or boss fight with the Burn lane. Burn decks should be hurt by
  Heckle/Scandal rot, Return and Calm decks much less.
- **Valves:** cap how many are offered per reward screen. With three or four valves in the deck he stops being a glass
  cannon.
- **Trust Fund:** test in a separate run with it forced into the pool, so the combo is measured without distorting the
  baseline win rate. Force it with `savegrant trustfund` (next run) or `addcard trustfund` (this battle).

## 11. Deliverables

1. Nepo Baby config ScriptableObject and the card assets for sections 5-6, all reading the config.
2. New effect implementations: Burn (exhaust from hand as cost), Pull, Scry, Replay, Return-to-hand, top-of-draw
   placement, "once per turn" Policy gating.
3. The Policy-cannot-be-burned rule enforced at the Burn cost check.
4. The locked-until-unlocked flag and reward-pool filtering.
5. Nepo Baby starter deck and the once-per-battle Mulligan passive.
6. A test report per section 10.
7. The conflict list below, resolved **before** changing existing behavior.

## 12. Conflicts with existing docs and code

Audited 2026-10-03. Items marked **Resolved** are settled; the rest are still open.

### A. Design docs (docs win over code, so these need a decision first)

1. **The whole class identity.** `core-design.md` section 7 and the starter-decks doc (now `core-design.md` §8) defined Nepo Baby as the
   Patronage / summon class ("Who can I bring in?", summons receptive allies, Plant summons a hostile, fear = his own
   allies turning Turncoat). This spec says player-side summoning does not exist and makes the deck itself the resource.
   `core-design.md` section 8 ("teaches the Patronage loop") and `needs-detailing.md` section 8 ("Nepo Baby leash")
   are built on the old design. **Resolved (2026-10-03):** this spec supersedes them; core-design, starter-decks,
   enemy-design-bible, needs-detailing, naming-glossary, art-bible and the readme were rewritten to match. The leftover
   Patronage / summon code is B3.
2. **Hostile = Conviction buff.** Section 1 originally said Hostile grants a passive Conviction buff. `core-design.md` section 3
   (ruling 2026-09-29) says hostility sets behaviour, never numbers: stance picks which authored move list an enemy
   draws from, and the old hostility damage multiplier was removed. The spec's "Hostility is a clock" still works under
   the ruling, but no Conviction buff should be added.
3. **Echo chamber.** Section 1 says all-Receptive decays Opinion. Canon (`core-design.md` section 4, `CrowdReactions`)
   is decay **and** halved gains. The spec's wording is incomplete, not a change.
4. **Starter passive.** `core-design.md` section 9: start of battle, discard any number of cards and redraw that many.
   This spec: once per battle, a full-hand Mulligan at any time. The old passive asset was neither: the
   first card played each battle reduces a random card's cost by 1. **Resolved in docs:** core-design section 9 now
   states this spec's version. The asset has since been replaced (item 8).
5. **Roster names.** "First Impressions", "The Receptive Trap", the Bodyguard and "Ardent Fan" are not in
   `enemy-design-bible.md`, `campaign-encounters.md` or `Assets/Data`. Only the Heckler exists. Section 10's encounter
   tests cannot run until these exist or are mapped onto current encounter IDs.
6. **"I Have All the Cards" is called existing.** No card, effect or doc by that name exists, and no Fibonacci cost
   scale exists. Dynasty reuses that scale, so it has to be built first.
7. **Hardened.** `core-design.md` section 3 says Nepo Baby "may be able to break Hardened". This spec doesn't mention
   it. **Resolved:** dropped. Calm caps at Neutral, so Hardened barely touches him; core-design section 3 says so.
8. **Heckle exit rule.** Section 4 says Heckles "exhaust normally". `enemy-design-bible.md` D13 leaves the Heckle exit
   rule open (exhaust on draw/play vs end-of-encounter purge). Today a Heckle is just a card: it discards unless
   authored with an exhaust effect.

### B. Code

1. **Config vs card-asset numbers.** **Resolved:** the config holds class rules and class modifiers; per-card numbers
   stay on the card assets (section 9).
2. **Field naming.** **Resolved:** `NepoBabyConfig` follows project convention.
3. **Patronage.** **Resolved:** removed (cost type, banked pool, event, `GeneratePatronageEffect`, UI readouts).
   Serialized enum ordinals were kept stable. `SummonBodyEffect` stays for future summon content.
4. **Unlock flag.** **Resolved:** reuses `CardData._isUnlockable`, now backed by the unlock system: reward pools skip
   cards the run didn't start with unlocked. The Faith Leader's 28 flagged cards were unflagged so its pool is
   unchanged. Only Trust Fund starts locked; it unlocks by winning a run as Nepo Baby.
5. **Policies exhaust on play.** No change needed. "Persistent" Policies carry passives, "one-shot" ones only effects.
6. **Burn.** **Resolved:** `BurnEffect` / `BurnAndPlayEffect`, with the Policy rule in `NepoBabyRules.CanBurn`.
7. **Scandals are unplayable.** Blow the Allowance skips unplayable cards by default (8.1).
8. **Mulligan.** **Resolved:** the Personal Assistant (`Personal Assistant.asset`, Nepo Baby's starting ally) is an
   opt-in full-hand redraw. The old Celebrity mulligan is now the Speechwriter, a shared ally; Celebrity starts with
   the Publicist (`celebrity-glamour-iou.md`).
9. **Calm caps at Neutral.** **Resolved:** `ReduceHostilityEffect` has a stop-at-Neutral option.
10. **Missing effects.** **Resolved:** see section 13.
11. **Starter deck slot.** **Resolved:** the Nepo Baby origin entry lists the 10-card starter.
12. **Cards without art are never offered.** **Resolved (2026-10-28):** art no longer gates rewards; a card without
    art is offered with a blank frame, and the Database Cards tab's Art filter lists it as art to generate. What
    gates the pool instead is an authored upgrade: a card without one is unfinished and never offered (Heckles,
    Scandals and generated-only cards are exempt).
13. **Policies leaked across classes.** **Resolved:** `GenerateRewardOffer` offered every Policy to every class.
    A Policy tagged with another origin is now kept out of that class's offers; untagged Policies stay universal.
14. **Upgraded costs were ignored.** **Resolved:** card play read the base cost list even on upgraded cards. It now
    reads the upgraded list. This affects every upgraded card with an authored upgraded cost.
15. **Simultaneous card choices.** **Resolved:** `BattleUI` held one pending choice, so a second prompt (say the
    mulligan and Inside Information at turn start) dropped the first. Choices now queue.

## 13. Build notes (2026-10-03)

Cards: `Assets/Data/Cards/NepoBaby/{Basic,Enhanced,Rare}` (42 cards, tag `nepobaby`), generated from one table.
Effects and triggers are `[SerializeReference]` building blocks, so they show up in the Database window's Building blocks tab.
Free plays, next-card discounts, and next-card replays are separate effect types with their own tuning fields,
not variants selected through a shared mechanic enum.

**Building blocks added:** `BurnEffect`, `BurnAndPlayEffect`, `PullFromDrawPileEffect`, `ScryEffect`,
`ReturnToHandEffect`, `PutHandCardsOnTopEffect`, `RedrawHandEffect`, `ReplayCardEffect`, `GrantFreePlaysEffect`, `DiscountNextCardEffect`, `ReplayNextCardEffect`,
`IfContextValueEffect`, `EscalatingHostilityEffect`, `RefundEnergyEffect`, `MoveHostilityEffect`; the
`CardResolvedTrigger`, `CardReplayedTrigger` and `DamageGotThroughTrigger` triggers; the `HandHasNoJunkCondition` and
`TriggeringCardCostCondition` conditions; once-per-turn gating on `BattlePassive`; the `onceperturn` card tag.

**Replays** resolve the card's effects again and publish `CardReplayedEvent`, never `CardPlayedEvent`, so replays never
count as plays. Policies never replay. Nested replays are capped at 3.

**Deliberate readings of the spec:**
- Pull Rank's "+1 Hostility on the target" was the old core rule that every single-target Sway raised the target's
  Hostility by 1. That rule is gone (2026-11-02): playing a card never shifts Hostility by itself, so Pull Rank, Name Drop
  and the other single-target attacks raise it only if an effect on the card says so.
- The class modifiers apply to every Sway and Support Nepo Baby's cards produce, not only the starter basics.
- Executive Privilege offers its burn at the start of each turn; the next non-Policy card played that turn replays.
- Hand-Me-Downs returns a card once it finishes resolving. Its Hostility is charged only if the card actually returns.
- I Know You Are But What Am I lasts until your next turn, so it sees the enemy pushes.
- Not My Problem moves Hostility onto a random other enemy (the choice panel picks cards, not enemies).
- Scry and Background Check keep the unpicked cards in their order (the choice panel can't reorder).
- Damage Control adds Deflated as its Heckle.
- Upgrades are authored for the starter cards and the two Enhanced versions the spec names (Blow the Allowance,
  I Know a Guy). Pool cards have no upgrade yet.

**Testing (section 10):** not run. The section 10 checks need a human playtest. The code type-checks against Unity
reference assemblies, and every card asset was checked so each reference resolves and each field exists on its class.
Tools for the playtest: `addcard <name>` puts any card in hand mid-battle (no Nepo card has art, so reward offers skip
them), and `savesnap` / `saveload` keep a run at a chosen point so a combo can be retried.

**Renames:** "Hand Me Down" is now **Last Season** and "Hush Fund" is now **Burn the Receipts**, so neither reads
as Hand-Me-Downs or Hush Money. Card IDs are asset GUIDs, so saves and unlocks are unaffected.
