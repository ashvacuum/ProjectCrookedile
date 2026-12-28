# Celebrity: Glamour / IOU / Promises

> **Kind:** Design · **Status:** Partly built · **Updated:** 2026-12-28
>
> **Summary:** Glamour is Celebrity's core resource in every build: it ticks the meter every turn, enemy hits on his Opinion knock it down, and cards spend it, so each turn asks "tick or spend?". His relic Captivating Smile starts each battle with 5 Glamour; his pillars are Star Power (grow and hold), Overpromise (borrow Glamour, repay next turn) and Empty Platitudes (spend a little, often, to recycle lines). The approved card list (2026-12-11) has its own section; the rules sections after it describe what is built today. Numbers are playtest starting points.
>
> **Source of truth:** this doc; values in [`Data/Cards/Celebrity/GlamourIou/`](../Assets/Data/Cards/Celebrity/GlamourIou/), shared rules in [`GlamourIou.cs`](../Assets/Scripts/Gameplay/Battle/Celebrity/GlamourIou.cs), effects in [`Celebrity/`](../Assets/Scripts/Gameplay/Battle/Celebrity/) · **Related:** [`core-design.md`](core-design.md) · [`needs-detailing.md`](needs-detailing.md)

## Identity

Celebrity wins through spectacle, borrowed momentum, and promises he may or may not deliver.
Sway means an ordinary Opinion push through Denial and the existing modifiers.

- **Glamour:** bank it for round ticks, cash it out for Sway, or spend it on draws and suppression.
- **Debt:** acquire cards and energy now, then manage the repayment deadline.
- **Promises:** reserve existing Debt and earn cancellation by delivering a costly card next turn.
- **Soundbites:** generated, zero-energy, 2 Sway, Exhaust. No Glamour payment prompt on the token.

This revision supersedes the earlier defensive v0.2 proposals. There is no blanket Glamour damage bonus.
Enemy debuffs, hostility changes, and limited card recovery are now explicit parts of this kit.
Celebrity has no separate conversion mechanic; these effects use normal stance and Opinion rules.

## Redesign: tick or spend *(decided 2026-11-27, built 2026-12-11)*

Supersedes the 2026-11-21 class shape (relic Last Impressions; pillars Star Power, Leverage, Content Machine). Where it
disagrees with the rules and card list further down, this section is the intent.

### The core: Glamour in every build

Glamour is his one resource and it stays live whatever the run builds, like Regent's Stars in Slay the Spire 2: the
pillars move around it and never switch it off. It borrows from three known shapes:

| From | What Glamour takes |
|---|---|
| Silent's poison | The tick: after each enemy turn the meter rises by your Glamour. Unlike poison it doesn't wear off; enemy hits wear it down |
| Regent's Stars | A currency cards cost, alongside energy; it carries between turns, uncapped |
| Defect's orbs | Passive every turn, or a burst now when you spend it |

Every point spent is a point that will not tick, so each turn asks **tick or spend?** That is the class. Many more cards
need Glamour as an extra cost for the question to come up every turn. No Focus-style stat and no cap: a Catalyst-style
"double your Glamour" card does the amplifying, and enemy hits limit the pile: each one that lowers his Opinion takes 1
Glamour, and nothing else wears it down (decided 2026-12-28, see Shared rules), so guarding the pile is part of the question.

### Relic and starter

- **Relic: Captivating Smile.** Start each battle with 5 Glamour (was 3, raised 2026-12-12), so the tick shows after the first enemy turn.
- **Starter Glamour cards:** **Smile and Wave** grows it (1 energy: gain 5 Support and Glamour). **Pity Party** spends it
  (Basic Pressure, 1 energy: spend up to 3 Glamour; each Glamour spent deals 3 Sway; upgraded 4 Sway each).

### Pillars: three answers to "tick or spend?"

- **Star Power: never spend.** Grow the pile and let it tick; threshold payoffs (Red Carpet, the Star Power card), a
  Catalyst-style doubler, per-turn gains like They Love Me.
- **Overpromise: borrow Glamour.** The keyword shares the pillar's name; rules and cards below. It replaces Debt.
- **Empty Platitudes: spend a little, often.** Spam generated lines.
  - **Signature Lines** come first: his own staple, made by early cards such as Prepared Remarks (today's Soundbite:
    0 energy, 2 Sway, Exhaust).
  - **Movie Quotes** come from a separate generator (Signature Catchphrase could become it): 0 energy, Soothe 1, Exhaust.
    Movie Quote no longer gains Glamour: with Reruns that looped.
  - **Keystone Reruns** (Policy): whenever you spend Glamour, return a random line you've played this battle, to your
    hand first and to the draw pile when the hand is full. Lines never gain or spend Glamour, so it can't loop.
  - **Manipulation cards** steer which line returns (ideas: Rehearsed, Greatest Hits, Same Old Story, Off the Cuff).
- **A pillar card (pillar not set):** a Policy under which enemy hits take no Glamour but it no longer ticks the meter. It turns
  the pile into a bank for builds that spend.

**Not in the class:** Scandals are curses that punish bad overworld behaviour and Heckles are deck fillers; Celebrity
has no payoffs for either. Spotlight (a spend pillar) and Controversy (anger feeds Glamour; keystone idea Bad Press,
"losing Glamour deals that much Sway") were considered and dropped as pillars; spend cards and anger cards are glue.

### Overpromise (replaces Debt and Promises)

> **Overpromise X:** gain X Glamour now. At the start of your next turn, repay X.

- BorrGlamour debt is ordinary Glamour until it is repaid: spend it, or let it tick after the enemy turn. That tick is
  what borrowing buys.
- Repayment takes Glamour from the pile. Each Glamour you can't repay costs the meter on a Fibonacci curve, bypassing
  Support:

  | Unpaid Glamour | 1 | 2 | 3 | 4 | 5 | 6 |
  |---|---|---|---|---|---|---|
  | Meter lost | 1 | 2 | 3 | 5 | 8 | 13 |

  Small misses cost what you missed; over-borrowing is the gamble. The curve is a serialized list (past its end, each
  step adds the last two), and the turn-start read-out previews the cost before it lands.
- Glamour debt is what the old Debt was. Cards that used "take Debt" as a price now owe Glamour without gaining any.
  Battle end discards the bill. Energy is no longer borrowed or charged.

| Role | Card | Decision |
|---|---|---|
| Source | **Overpromise** (Rare) | Overpromise 4; the next card this turn that deals Sway deals triple. Flagship |
| Source | Fine Print | Draw 2, Overpromise 2, Exhaust. Common entry card |
| Source | Loan Shark | Aggravate 2; if the target is hostile, Overpromise 4 |
| Source | Spending Spree | Overpromise 3, draw 3 |
| Payoff | **Hype Machine** (was Campaign Donors) | Policy: 2 Sway per Glamour you Overpromised this turn |
| Payoff | **Living Large** (was Big Spender) | Costs 1 less per Glamour debt; deal 18 Sway |
| Payoff | **Box Office Smash** (was Prime Time Ad Buy) | Deal 8 Sway; if you owe 4+, deal 8 more |
| Payoff | **Comeback Tour** (was Promissory Note) | Policy: when you miss a repayment, draw 2 |
| Out | Settle Up | Cancel 1 Glamour debt |
| Out | Hostile Takeover | Deal 6 Sway; if the target is hostile, cancel 3 owed |
| Out | Debt Consolidation | Cancel all owed; gain 3 Support per Glamour cancelled |
| Out | Line of Credit | Your next missed repayment moves one step down the curve |
| Out | Payment Holiday | Repay a turn later; the borrGlamour debt ticks a second time |
| Out | Empty Promise | Unchanged: Soothe 4, delay repayment 1 turn, next turn all enemies Aggravate 2 |
| Out | Too Big to Fail (Rare) | Your next shortfall costs nothing. Exhaust |
| Cost | NDA, Second Take, Advance Booking | "Take Debt" becomes "owe Glamour" |
| Cut | Cash Advance, Settle the Score, Paid-Off Promises | Duplicates, or a second debt system on top. Bailout leans cut |

Renamed assets keep their file GUIDs, so decks and references hold.

### Card decisions so far

| Card | Decision |
|---|---|
| Autograph | Rhetoric, 1 energy (0 upgraded): spend 1 Glamour, Soothe 3 |
| Photo With a Fan | Pressure, 1 energy: 3 Sway, gain 3 Glamour (upgraded 4 Sway); the Soothe is dropped |
| Red Carpet | Unchanged: 5 Sway; if you have 3+ Glamour, Soothe 3 (upgraded 7 Sway) |
| Star Power (card) | 4 Sway, doubled if you have 5+ Glamour; Soothe 1 (upgraded 6 Sway) |
| Beloved | Rare Rhetoric, 1 energy (0 upgraded), Exhaust: gain 3 Glamour per receptive enemy; Soothe 2 on hostile enemies; no Sway |
| Backhanded Thanks | Rare Pressure, 1 energy (0 upgraded): deal Sway equal to twice your Glamour; lose half your Glamour; Aggravate the target by 1.5x the remaining Glamour (rounded down) |
| Callout | Unchanged (4 Sway, Aggravate 3; upgraded 6 Sway), plus: if the target turns hostile, gain 4 Glamour |
| Movie Quote | 0 energy, Soothe 1, Exhaust (was gain 1 Glamour) |
| Pity Party | New starter card, above |

Still to review: Hot Take onward, and the seven above against "tick or spend". Celebrity keeps soothes when they are
tied to Glamour; enemies aggravating each other is the enemies' job, not his.

### Open

- Overpromise: what Calling It In becomes.
- Empty Platitudes: lines returned per spend (proposed one, whatever the amount); its payoff cards.
- Which pillar owns the "safe from hits, stops ticking" Policy.
- New effects the decisions need: a hostile-only filter on all-enemies Soothe (Beloved), "this card turned an enemy
  hostile" (Callout), "lose half your Glamour" (Backhanded Thanks), a spend cap on the Glamour cash-out (Pity Party).

**Earlier class shape (2026-11-21, superseded).** Relic Last Impressions (the first Pressure card each turn uses its
upgraded effect); pillars Star Power (Glamour), Leverage (Debt), Content Machine (generated cards); villain cards as glue.

**Superseded Publicist relic** (decided 2026-11-07, replaced by Last Impressions on 2026-11-21; the Publicist came back on
2026-12-11 carrying Captivating Smile). At battle start every enemy is Exposed: the first hit on
each one deals double, then the status is spent. His charm and persona lower the room's defenses on entrance;
the Glamour engine carries the rest of the fight. Asset: [`Publicist`](../Assets/Data/Allies/Publicist.asset).

## Card list *(approved and built 2026-12-11)*

Card tables: **Status** is Keep (as built), Rework (asset and GUID stay, text changes), New (no asset yet), Move
(changes pillar or leaves the starter). Rarity B = Basic, E = Enhanced, R = Rare; **K** marks the pillar's keystone.
Numbers are placeholders, tuned in playtests. Shared rules and the system changes behind these lists:
[`core-design.md`](core-design.md) §7.

**Relic: Captivating Smile**, carried by the Publicist (Allies below). Start each battle with 5 Glamour. **Tick or spend** every turn.

**Every fixed Glamour gain gives 1 more (2026-12-28).** Hits take 1 Glamour each and his pile faded from 5 to about 2 by
turn 7, so every card and ally that gives a set amount of Glamour gives 1 more, conditional ones included. Plus 2 was
tested and made careless play too safe. The relic stays at 5. Afterglow and Victim Narrative scale by themselves, and
Overpromise loans are paid back, so none of those changed.

**Glamour costs in every pillar (2026-12-12).** The first Actor run with Glamour tracking showed the pile peaking at
about 4, cards almost never held back for lack of Glamour (0.1 a battle), the tick at 13-20% of his Opinion, and no
pillar card that cost Glamour. Eight pool cards now cost it, at about 3 Sway per Glamour, and he earns more: the relic
starts at 5 and Smile and Wave gains 5. Glamour costs are paid before a card's effects, so a card that counts your
Glamour sees the pile after paying; Standing Ovation and Hype Train add 1 Sway to make up for it.

**Fear:** not being able to build Glamour. With no Glamour he has no tick and nothing to spend. No enemy blocks Glamour
(decided 2026-12-11): his threat is deck filler, Heckles (Parrot, Uwak) choking the draws that build it.

### Starter (10)

| Card | Qty | Status | Text |
|---|---|---|---|
| Hot Take | 4 | Keep | B Pressure 1e: 5 Sway (was 6, 2026-12-12). Upgraded: 6 Sway ignoring Support; Aggravate or Soothe the target 2 at random |
| No Comment | 3 | Keep | B Rhetoric 1e: 5 Support *(2026-12-24, was 7: careless play lived off it)*. Upgraded: 8 |
| Smile and Wave | 1 | Keep | B Rhetoric 1e: 5 Support, 5 Glamour (upgraded 7 and 6) |
| Pity Party | 1 | New | B Pressure 1e: spend up to 3 Glamour (was 2); 3 Sway each. Upgraded: 4 Sway each |
| Callout | 1 | Rework | B Pressure 1e: 4 Sway, Aggravate 3; if the target turns hostile, 4 Glamour. His hostility card |

Autograph leaves the starter: it now spends Glamour, and three copies would fight Pity Party for the relic's Glamour.
All five are marked as starter cards, so rewards and shops never offer them.

### Reward pool (69 cards)

Built with the Faith Leader rules: one card per job inside a pillar; a new idea that copies a built card goes onto the
built asset; every pillar gets its own Sway and two bridges to each other pillar.

Each pillar scales on its own count: **Star Power** counts the Glamour you hold, **Overpromise** counts the Glamour you
owe, **Empty Platitudes** counts the lines you've played. Cards that cost Glamour use S2; Regent's lesson is that Stars
stay live because half his cards cost them.

#### Core (16): Glamour costs and anger, for any pillar

| Card | R | Status | Text |
|---|---|---|---|
| Autograph | B | Rework | Rhetoric 1e + 1 Glamour: Soothe 3 |
| Cameo | B | New | Pressure 0e + 1 Glamour: 5 Sway |
| Velvet Rope | B | New | Rhetoric 1e + 1 Glamour: 9 Support |
| Thumbs Up | B | Keep | 0e: 2 Sway; gain 3 Glamour if you have 2 or fewer |
| Exclusive Interview | E | New | Rhetoric 0e + 2 Glamour: draw 2 |
| Diva Moment | E | New | Pressure 1e + 3 Glamour (was 2): 12 Sway. Upgraded: 16 Sway |
| Disarming Charm | E | Rework | Rhetoric 1e + 2 Glamour: Flustered 3 (the cost moves to the badge) |
| Iconic Line | E | Keep | Spend up to 4 Glamour (was all), 4 Sway each (was 2). Upgraded: 0 energy. The cap keeps a doubled or borrowed pile from ending a battle in one play |
| Charm Offensive | R | Keep | X cost: 4 Sway and 4 Support per energy *(2026-12-24, was 3)*. Upgraded: 5 of each, Retain |
| Charity Gala | E | Keep | 6 Sway, Aggravate 4, gain 4 Glamour (upgraded 5) |
| Feud | E | Keep | Aggravate 3, Hardened, gain 3 Glamour (upgraded 4) |
| Manufactured Outrage | E | Keep | Policy: whenever an enemy turns hostile, 2 Glamour |
| Never Meet Your Heroes | E | Keep | Dumbfounded 3 |
| Backhanded Thanks | R | Rework | 1e (upgraded 0e; was 2e): Sway = 2x Glamour, lose half, Aggravate 1.5x the rest |
| Last Impressions | R | Rework | Pressure 1e (was a 2e Policy that upgraded your last card each turn): 3 Sway per Glamour spent this turn. Upgraded: 4 per. The combo cash-out |
| Afterglow | E | New | Rhetoric 0e: gain 1 Glamour per 2 spent this turn (rounded down). Upgraded: Retain. A refund that can't loop: gaining isn't spending |

#### Star Power (14): never spend

| Card | R | Status | Text |
|---|---|---|---|
| **Victim Narrative** (K) | E | Rework | Rhetoric 0e, Exhaust: lose 5 Opinion (ignores Support), double your Glamour. Built today (it gains Glamour equal to your Glamour); takes the "Overnight Sensation" idea |
| They Love Me | E | Keep | Policy 2e: 2 Glamour per receptive enemy at turn start |
| Photo Op | E | Rework | Policy 2e (was 3e): first Rhetoric each turn, 2 Glamour |
| Press Release | B | Keep | If you have 6+ Glamour, gain 6 (upgraded: at 4+, gain 7) |
| Photo With a Fan | B | Rework | Pressure 1e: 3 Sway, 3 Glamour |
| Fan Mail | B | Keep | Draw 1; draw 1 more at 5+ Glamour |
| Red Carpet | B | Keep | 5 Sway; at 3+ Glamour, Soothe 3 |
| Star Power | E | Rework | 1e + 1 Glamour: 6 Sway, doubled at 5+ Glamour after paying, Soothe 1 |
| Standing Ovation | E | Rework | Pressure 1e + 1 Glamour (was 2e): Sway equal to your Glamour, +1 |
| Behind the Podium | E | Keep | Support equal to your Glamour |
| Going Viral | R | Rework | Rhetoric (was Policy) 0e (was 1e): Glamour ticks now. Exhaust. Upgraded: also add a Movie Quote |
| Airbrushed | E | New *(2026-12-28)* | Rhetoric 0e: enemy pushes don't take your Glamour until your next turn. Upgraded: Retain. Takes Household Name's place in the reward pool |
| Household Name | H | New | Policy 3e: enemy pushes no longer take your Glamour. A Hidden Rare since 2026-12-28 |
| Beloved | R | Rework | 3 Glamour per receptive enemy; Soothe 2 on hostile ones; Exhaust |

#### Overpromise (17): borrow Glamour

| Card | R | Status | Text |
|---|---|---|---|
| Overpromise | R | Rework | Overpromise 4; the next card this turn that deals Sway deals triple. Exhaust |
| Fine Print | B | Rework | Draw 2, Overpromise 2, Exhaust |
| Loan Shark | E | Rework | Aggravate 2; if the target is hostile, Overpromise 4 |
| NDA | E | Rework | Soothe 4; owe 2 Glamour |
| **Hype Machine** (K) | E | Rework | Was Campaign Donors. Policy: 2 Sway per Glamour you Overpromised this turn |
| Living Large | R | Rework | Was Big Spender. Costs 1 less per Glamour debt; 18 Sway *(2026-12-24, was 14)*. Upgraded: 24 |
| Box Office Smash | R | Rework | Was Prime Time Ad Buy. 2e + 2 Glamour (was 3e): 8 Sway; if you owe 4+, 8 more |
| Comeback Tour | E | Rework | Was Promissory Note. Policy: when you miss a repayment, draw 2 |
| Hostile Takeover | E | Rework | 1e + 2 Glamour (was 2e): 6 Sway; if the target is hostile, cancel 3 owed |
| Debt Consolidation | E | Rework | Cancel all owed; 3 Support per Glamour cancelled |
| Payment Holiday | E | Rework | Repay a turn later; the borrGlamour debt ticks a second time |
| Empty Promise | E | Rework | Soothe 4, delay repayment 1 turn; next turn every enemy Aggravates 2 |
| Under Contract | E | New | Policy 1e: Glamour no longer ticks, and enemy pushes no longer take it. A steady pile is what repays loans |
| Too Big to Fail | R | Rework | Your next shortfall costs nothing. Exhaust |
| On Credit | B | New *(2026-12-24)* | Rhetoric 1e: 5 Support; if you owe Glamour, 4 more. Upgraded: 7 and 5 |
| Promise Kept | E | New *(2026-12-24)* | Policy 1e: when you repay all you owe, 1 energy. Upgraded: also draw 1. The other half of Comeback Tour, which pays for missing |
| Double Down | R | New *(2026-12-24)* | Rhetoric 0e: Overpromise as much Glamour as you owe. Exhaust. Upgraded: Retain |

#### Empty Platitudes (17): spend a little, often

| Card | R | Status | Text |
|---|---|---|---|
| **Reruns** (K) | E | New | Policy 1e: whenever you spend Glamour, return one random line played this battle (one per spend, whatever the amount) |
| Prepared Remarks | B | Keep | 6 Support, add 3 Signature Lines. Upgraded: 8 Support, 4 lines |
| Off the Cuff | B | New | Rhetoric 0e: add 1 Signature Line and 1 Movie Quote. Exhaust |
| Broken Record | B | New | Pressure 1e + 1 Glamour: 3 Sway per line played this turn |
| Trending | E | Rework | Rhetoric (was Policy) 1e: add 2 random lines, gain 2 Glamour (upgraded 3) |
| Greatest Hits | E | New | Rhetoric 0e + 1 Glamour (was 1e): return 2 played lines of your choice to hand |
| Rehearsed | E | New | Policy 1e: Reruns returns the line you choose |
| Stump Speech | E | New | Pressure 1e + 1 Glamour (was 2e): 6 Sway, +2 per line played this battle |
| Quotable | E | New | Policy 2e: lines deal +1 Sway and Soothe +1 |
| Spin Cycle | E | New | Policy 1e: whenever you play a line, 1 Support |
| Signature Catchphrase | R | Rework | Policy: add 1 Movie Quote at turn start (the Movie Quote generator) |
| Ad Lib | B | New *(2026-12-24)* | Rhetoric 1e: 4 Support, +2 per line played this turn. Upgraded: 5, +3 |
| Clapback | B | New *(2026-12-24)* | Pressure 1e: 4 Sway; if the target is hostile, add 2 Signature Lines. Upgraded: 6 Sway. His one card linking lines and hostility |
| Punchline | E | New *(2026-12-24)* | Policy 1e: when you play your 3rd line in a turn, draw 2. Upgraded: the 2nd line |
| Monologue | R | New *(2026-12-24)* | Pressure 2e: 3 Sway to every enemy per line played this turn. Upgraded: 4 |
| Press Tour | R | New *(2026-12-24)* | Policy 3e: at turn start, add 4 Signature Lines. Upgraded: 2e. The strongest card he has: see `playtest-results.md` |
| Shock Value | R | New *(2026-12-24)* | Policy 2e: Signature Lines deal 4 more Sway and Aggravate 1. Upgraded: 1e. Movie Quotes are unaffected |

Generated, not in the pool: **Signature Line** (today's Soundbite: 0e, 2 Sway, Exhaust) and **Movie Quote** (rework:
0e, Soothe 1, Exhaust, no Glamour).

#### Bridges (6)

| Pillars | Card | R | Text |
|---|---|---|---|
| Star Power + Overpromise | Star Credit | E | Rhetoric 1e: Overpromise half your Glamour. The famous borrow more |
| Star Power + Overpromise | Hype Train | B | Pressure 1e + 1 Glamour: Sway equal to your Glamour plus the Glamour you owe, +1. Basic since 2026-12-24, so a debt payoff turns up early |
| Star Power + Empty Platitudes | Fan Favorite | E | Rhetoric 1e: add a Signature Line per 3 Glamour you hold (spends none) |
| Star Power + Empty Platitudes | Signature Look | E | Policy 1e: whenever you play a line with 5+ Glamour, gain 2 Glamour |
| Overpromise + Empty Platitudes | Promises, Promises | B | Rhetoric 0e: Overpromise 2, add 2 Signature Lines |
| Overpromise + Empty Platitudes | Talk Is Cheap | E | Policy 1e: whenever you play a line, cancel 1 Glamour debt (2 per turn at most) |

Signature Look can't loop with Reruns: Reruns fires on spending, Signature Look on gaining.

### What the pool removes

**Built cards cut (13):** Cash Advance, Settle the Score, Paid-Off Promises, Bailout (already decided); Settle Up (Debt
Consolidation and Hostile Takeover cover cancelling), Line of Credit (a curve-step rule for a niche case), Second Take
and Advance Booking (borrowed-card selection, the old Debt system), Spending Spree (same job as Fine Print), Calling It
In (same job as Box Office Smash), Media Training (Exclusive Interview pays Glamour for draw), Rage Bait (1 Sway for 1e;
Callout is his anger attack), Turn on the Charm (pays off enemies turning receptive, which is Faith Leader's).

**New ideas dropped (3):** Overnight Sensation (Victim Narrative already doubles Glamour), Stage Presence (same as
Standing Ovation), Talking Points (third line maker next to Prepared Remarks and Off the Cuff).

### Allies

Today's pool pays off Glamour, Debt and Soundbites, so it carries over; Debt allies switch to Glamour debt. Most allies
should touch Glamour itself, which every pillar uses.

**Starting ally.** **The Publicist** keeps its asset and takes the relic text (start each battle with 5 Glamour), as
The Deacon does for Faith Leader. The relic is then a person, like the other two classes'.

#### Every pillar (elite, Celebrity tag)

| Ally | Status | Effect |
|---|---|---|
| Superfan | New | End your turn with 0 Glamour: gain 3. Answers his fear |
| Talent Agent | New | The first card each turn that costs Glamour costs 1 less Glamour |
| Paparazzi | Rework | Was "battle start: 3 Glamour", now the relic's job. Whenever you gain 3+ Glamour at once, draw 1 |
| Fan Club | Keep | Every 3rd turn: 3 Glamour |
| Stylist | Keep | When an enemy turns hostile: 2 Glamour |

#### One pillar each (elite)

| Ally | Pillar | Status | Effect |
|---|---|---|---|
| Red Carpet | Star Power | Keep | First turn: 2 Glamour, draw 1 |
| Entourage | Star Power | New | While you have 10+ Glamour, it ticks 1 more |
| Business Manager | Overpromise | Rework | Turn start while you owe Glamour: 2 Support |
| Bail Bondsman | Overpromise | Rework | When you miss a repayment: 3 Support |
| Ghostwriter | Empty Platitudes | Keep | First turn: add a Signature Line |
| Hype Reel | Empty Platitudes | Keep | Every 3rd card you play adds a Signature Line |
| Viral Team | Empty Platitudes | Keep | Each line-making effect makes one more |

#### Boss (mixed; he has none today)

| Ally | Pillar | Effect | Cost |
|---|---|---|---|
| Manager | Every | +1 energy each turn while you have 5+ Glamour | Enemy pushes take 2 Glamour instead of 1 |
| Studio Contract | Star Power | Enemy pushes no longer take your Glamour | Battles start with 0 Glamour (the relic's 3 is lost) |
| Loan Officer | Overpromise | Missed repayments cost one step less on the curve | Each battle starts with one random enemy at +2 Hostility |
| Talk Show Host | Empty Platitudes | Turn start: add a random line | Your hand holds 1 card fewer |

## Shared rules

### Glamour

After each enemy turn, Glamour raises Opinion by its stacks and keeps them. This direct raise bypasses Denial
and observes the echo-chamber rule.

**Hits strip Glamour (2026-12-28).** Every enemy push that lowers Opinion takes 1 Glamour as it lands, so three enemies
getting through take 3. A push Support blocks in full takes none; one it blocks in part still does. Only enemy pushes
count: his own losses (Victim Narrative, missed Overpromise repayments), the echo chamber's decay and a turncoat's sting
don't. Support guards the pile as well as the meter, and a crowded room is the bigger threat to it. The amount is
`CelebrityConfig` Glamour Lost Per Hit (0 turns it off). A strip is not a spend: Reruns ignores it.

This replaces two older losses: 1 Glamour after every tick, and 1 for a leaking enemy turn however many pushes landed
(2026-12-12). A turn he blocks completely now costs him nothing. Otherwise only his own spending and Overpromise
repayments lower the pile. What used to act on the turn loss acts on the hit loss: Household Name, Under Contract and
Studio Contract stop it, Airbrushed stops it for one turn, Manager raises it by 1, and Going Viral's extra tick is now free of any loss.
Iconic Line consumes Glamour before its normal Sway hit. Disarming Charm requires a hostile target and sufficient Glamour.
Its Flustered application does not change stance; the ordinary targeted-card crowd reaction still applies.

### Debt and Promises

Normal Debt settles at next player-turn start after energy refreshes. It consumes energy first, then lowers
Opinion directly, bypassing Support. Battle end discards the bill. Debt gained this turn records the amount actually added.

Line of Credit is a Rhetoric setup, not a permanent Policy. Only the next positive Debt gain this turn is reduced;
it also discounts a random card still in hand until next turn. Old Debt is unaffected; an unused setup expires.
Payment Holiday skips the next normal settlement and adds 1 Debt.
Neither postpones a missed Promise deadline.

Paid-Off Promises reserves up to 3 existing Debt, exempting that portion from next-turn-start repayment.
Play a card with printed energy cost 2+ during the next player turn to cancel it. Discounts do not invalidate delivery.
X-cost cards qualify when at least 2 energy was actually spent.
Setup-turn plays and ordinary effect replays do not count. One qualifying play fulfils all due commitments.
A missed commitment collects at the end of that next turn, using remaining energy first, then Opinion.
Fresh Debt keeps its normal deadline. Settle Up can remove ordinary or reserved Debt.

A Collateral Policy (SupportPaysDebtEffect) makes Support pay what energy cannot, before Opinion, for the rest of the battle.
Normal settlement uses the Support left over from last turn, set aside just before it expires; missed Promises use current Support.
A delayed settlement spends no Support.

### Tokens, draws, and recovery

Soundbite: 0 energy, 2 Sway, Exhaust. Movie Quote: 0 energy, gain 1 Glamour, Exhaust.
Both are Rhetoric tokens excluded from acquisition pools. Generated-only cards never upgrade (not by the Actor's first play,
upgrade effects, or campaign upgrades); effects such as Signature Catchphrase transform them instead.
Signature Catchphrase transforms existing Soundbites in every zone and future generated copies for this battle.
It never changes the campaign deck or source assets.

Second Take and Advance Booking charge Debt only when selection successfully moves a non-Exhaust card.
Recovery preserves its normal energy cost unless the effect sets a cost reduction (-1 = free, N = N less, floor 0),
which lasts the turn the card reaches hand (now for recovery, next turn for booking). Recovery does not access Exhaust.
Booked cards arrive after next turn's normal draws; hand overflow goes to discard rather than losing the card.

### Dumbfounded *(renamed from Starstruck, 2026-11-26)*

Renamed so it is not mistaken for a Glamour effect; it is an enemy debuff. The code class is still `StarstruckStatus`.
Never Meet Your Heroes applies the debuff to a non-hostile opponent for 3 enemy turns.
Each enemy-turn start raises their Hostility by 2, respecting Fanatic, Devotion, Ward, and hostility limits.
Becoming hostile by any source removes the debuff before dealing 10 normal Sway; it triggers once.
Otherwise it expires after the third enemy turn. Reapplication refreshes the deadline without stacking payoffs.

### Hostility

Celebrity wants a villain on camera. Aggravate feeds Glamour; Soothe costs Glamour or Debt.
Hostility guards gate the best rates: Loan Shark only lends against a hostile target; They Love Me pays per receptive enemy. The echo chamber caps soothing everyone.
Manufactured Outrage turns every enemy that goes hostile into 2 Glamour. Feud locks hostile enemies as Hardened.
Empty Promise soothes one enemy and puts off the next normal Debt settlement (spent even on a turn with no Debt); at the start of your next turn every enemy Aggravates 2.
Playing a card never shifts Hostility by itself; only a card's own effects raise or lower it.

## Retained defensive cards

Smile and Wave and Behind the Podium retain their existing assets and upgrades.
No Comment grants 5 Support (upgraded 8), close to the other classes' basic shield (4, upgraded 6). Prepared Remarks
supplies 3 Signature Lines alongside its 6 Support (upgraded: 4 lines and 8 Support).
Charm Offensive is the rare hybrid exception to the four core defensive card types.

## Reworked cards

- **Thumbs Up:** Pressure, 0 energy. If Glamour is 2 or less, gain 2 Glamour; deal 2 Sway. Upgraded: 3 Sway. Threshold checked first.
- **Press Release:** Rhetoric, 1 energy. If Glamour is 6+, gain 5 Glamour. Upgraded: gain 6.
- **Photo Op:** Policy, 1 energy. The first Pressure card played each turn grants 1 Glamour.
- **Going Viral:** Policy, 1 energy. Trigger a Glamour tick now. Upgraded: 0 energy.
- **Trending:** Policy, 2 energy. Gain 2 Glamour and add 2 Soundbites; token setup rather than another doubling effect.
- **Campaign Donors:** Policy, 1 energy. Deal 2 Sway per Debt gained this turn. Upgraded: 3 per Debt.
- **Fine Print:** Rhetoric, 0 energy. Draw 2, take 2 Debt, Exhaust. Upgraded: draw 3.
- **Settle Up:** Rhetoric, 0 energy. Cancel up to 1 Debt. Upgraded: up to 2. No Glamour or Support payoff.
- **Line of Credit:** Rhetoric, 0 energy. The next Debt gain this turn is reduced by up to 2; discount a random hand card by 1 this turn. Exhaust.
- **Soundbite:** keep 0 energy, 2 Sway, Exhaust; extra options live on other cards and Policies.

## New cards

- **Iconic Line:** Enhanced Rhetoric, 1 energy. Consume up to 4 Glamour; deal 4 Sway per consumed stack (was all, 2 each). Upgraded: 0 energy.
- **Signature Catchphrase:** Rare Policy, 1 energy. All Soundbites become Movie Quotes for this battle.
- **Victim Narrative:** Enhanced Rhetoric, 0 energy. Lose 5 Opinion bypassing Support; double Glamour. Exhaust.
- **Disarming Charm:** Enhanced Rhetoric, 1 energy. Spend 2 Glamour to apply 3 Flustered to a hostile opponent.
- **Overpromise:** Rare Rhetoric, 1 energy. Take 3 Debt; the next card this turn that deals Sway deals triple its Sway (cards without Sway leave it armed; it lapses at your next turn). Exhaust. Other effects are not tripled.
- **Payment Holiday:** Enhanced Rhetoric, 0 energy. Defer the next normal settlement; take 1 Debt. Exhaust.
- **Paid-Off Promises:** Enhanced Rhetoric, 0 energy. Reserve up to 3 Debt; next turn's printed-cost-2+ play cancels it. Exhaust.
- **Second Take:** Enhanced Rhetoric, 0 energy. Recover a non-Exhaust discard card; take 1 Debt. Upgraded: the recovered card costs 0 this turn.
- **Advance Booking:** Enhanced Rhetoric, 0 energy. Reserve a non-Exhaust draw-pile card for next turn; take 2 Debt.
- **Never Meet Your Heroes:** Enhanced Rhetoric, 1 energy. Apply Dumbfounded to a non-hostile opponent.
- **Charm Offensive:** Rare Pressure, X energy. Deal 4X Sway, gain 4X Support (upgraded: 5X each, Retain), reduce Hostility by X, in that order. X is energy actually spent; ordinary modifiers and subsequent crowd reaction apply.
- **Movie Quote:** Basic generated-only Rhetoric, 0 energy. Gain 1 Glamour. Exhaust.
- **Callout:** Basic Pressure, 1 energy. Deal 4 Sway; Aggravate 3. Upgraded: 6 Sway.
- **Photo With a Fan:** Basic Pressure, 1 energy. Deal 3 Sway; Soothe 3; gain 1 Glamour. Upgraded: 4 Sway, Soothe 4.
- **Rage Bait:** Enhanced Pressure, 1 energy. Aggravate 2; deal 1 Sway per Hostility gained this turn. Upgraded: 0 energy.
- **Feud:** Enhanced Rhetoric, 1 energy. Aggravate 3; apply permanent Hardened to every hostile enemy; gain 2 Glamour. Upgraded: 3 Glamour.
- **Empty Promise:** Enhanced Rhetoric, 0 energy. Soothe 4; delay Debt settlement by 1 turn; next turn, Aggravate 2 to all enemies. Upgraded: Soothe 7.
- **Manufactured Outrage:** Enhanced Policy, 1 energy. Whenever an enemy becomes hostile, gain 1 Glamour. Upgraded: 0 energy.
- **Red Carpet:** Basic Pressure, 1 energy. Deal 5 Sway; if Glamour is 3+, Soothe 3. Upgraded: 7 Sway.
- **Backhanded Thanks:** Basic Pressure, 0 energy. Deal 2 Sway; Aggravate 2; gain 1 Glamour. Upgraded: gain 2.
- **Star Power:** Enhanced Pressure, 1 energy. Deal 4 Sway; Soothe 1 per 2 Glamour (rounded). Upgraded: 6 Sway.
- **Tell-All Interview:** Enhanced Rhetoric, 2 energy. Gain 3 Glamour; Aggravate 4; deal 6 Sway. Upgraded: gain 4.
- **NDA:** Enhanced Rhetoric, 0 energy. Soothe 4; take 2 Debt. Upgraded: Soothe 6.
- **Settle the Score:** Enhanced Rhetoric, 0 energy. Cancel up to 2 Debt; Aggravate 4. Upgraded: up to 3.
- **They Love Me:** Enhanced Policy, 1 energy. At the start of your turn, gain 1 Glamour per receptive enemy. Upgraded: 0 energy.
- **Loan Shark:** Enhanced Rhetoric, 0 energy. Aggravate 2; if the target is hostile, Borrow 4 energy and owe 2 Debt. Upgraded: 5 energy.
- **Promissory Note:** Enhanced Policy, 1 energy. Once per turn, when Debt goes unpaid, draw 2. Upgraded: 0 energy.
- **Turn on the Charm:** Basic Rhetoric, 0 energy. Until your next turn, when an enemy turns receptive, draw 1 and gain 1 Glamour. Upgraded: gain 2.
- **Big Spender:** Rare Pressure, 3 energy, costs 1 less per Debt. Deal 14 Sway. Upgraded: 18 Sway.
- **Prime Time Ad Buy:** Rare Pressure, 3 energy. Deal 8 Sway; if Debt is 4+, deal 8 more. Upgraded: 10 and 10.
- **Debt Consolidation:** Enhanced Rhetoric, 2 energy. Cancel all Debt; gain 3 Support per Debt cancelled. Upgraded: 4 per Debt.
- **Spending Spree:** Enhanced Rhetoric, 2 energy. Borrow 3 energy and owe 3 Debt; draw 3. Upgraded: draw 4.
- **Hostile Takeover:** Enhanced Pressure, 2 energy. Deal 6 Sway; if the target is hostile, cancel up to 3 Debt. Upgraded: 9 Sway.
- **Beloved:** Rare Rhetoric, 1 energy. Soothe 2 on all enemies; gain 2 Glamour per receptive enemy; deal 4 Sway. Exhaust. Upgraded: 0 energy.

Unlisted existing cards retain their existing values. New cards reuse Soundbite's illustration as placeholder art.

## Authoring and validation

Effects use the existing SerializeReference model, visible in the Database window's Building blocks tab.
Each mechanic has its own effect type: SignatureCatchphraseEffect, OverpromiseEffect,
DisarmingCharmEffect, and CharmOffensiveEffect. The Debt and Promises effects (Borrow, Line of Credit, Paid-Off
Promises, Bailout, Collateral and the rest) and DebtUnpaidEvent were removed on 2026-12-15; no card used them.
Choose the mechanic through the effect type picker; each exposes only its own named
tuning fields. Enums may configure a single mechanic's target, source, filter, or amount formula; they must
not select unrelated mechanics. The project rule is recorded in `AGENTS.md`.
Runtime transformations and policy rules reset with each battle; turn setups reset at player-turn start.
Reward bags are a separate future change.
Focused Play Mode tests cover card effects and deadlines; CardSmokeTests exercise each card against three stances.

## Playtest questions

- Does Press Release reward stockpiling without stranding low-Glamour hands?
- Are zero-energy Debt tools constrained enough by repayment, hand size, and Exhaust?
- Are promised Debt deadlines and printed-cost delivery clear?
- Does Overpromise create satisfying big turns without making ordinary attacks irrelevant?
