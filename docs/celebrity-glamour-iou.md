# Celebrity: Glamour / IOU / Promises

> **Kind:** Design · **Status:** Partly built · **Updated:** 2026-11-27
>
> **Summary:** Glamour is Celebrity's core resource in every build: it ticks the meter like poison on himself and cards spend it, so each turn asks "tick or spend?". His relic Captivating Smile starts each battle with 3 Glamour; his pillars are Star Power (grow and hold), Overpromise (borrow Glamour, repay next turn) and Empty Platitudes (spend a little, often, to recycle lines). The 2026-11-27 redesign is decided but not built; the rules and card list below it describe what is built today. Numbers are playtest starting points.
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

## Redesign: tick or spend *(decided 2026-11-27, not built)*

Supersedes the 2026-11-21 class shape (relic Last Impressions; pillars Star Power, Leverage, Content Machine). Where it
disagrees with the rules and card list further down, this section is the intent.

### The core: Glamour in every build

Glamour is his one resource and it stays live whatever the run builds, like Regent's Stars in Slay the Spire 2: the
pillars move around it and never switch it off. It borrows from three known shapes:

| From | What Glamour takes |
|---|---|
| Silent's poison | The tick: after each enemy turn the meter rises by your Glamour, then it loses 1 |
| Regent's Stars | A currency cards cost, alongside energy; it carries between turns, uncapped |
| Defect's orbs | Passive every turn, or a burst now when you spend it |

Every point spent is a point that will not tick, so each turn asks **tick or spend?** That is the class. Many more cards
need Glamour as an extra cost for the question to come up every turn. No Focus-style stat and no cap: a Catalyst-style
"double your Glamour" card does the amplifying, and the decay limits the pile. Enemy pushes never strip Glamour.

### Relic and starter

- **Relic: Captivating Smile.** Start each battle with 3 Glamour, so the tick shows after the first enemy turn.
- **Starter Glamour cards:** **Smile and Wave** grows it (1 energy: gain 5 Support and Glamour). **Pity Party** spends it
  (new, Basic Pressure, 1 energy: spend up to 2 Glamour; each Glamour spent deals 3 Sway; upgrade idea: spend up to 3).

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
- **A pillar card (pillar not set):** a Policy under which Glamour stops decaying but no longer ticks the meter. It turns
  the pile into a bank for builds that spend.

**Not in the class:** Scandals are curses that punish bad overworld behaviour and Heckles are deck fillers; Celebrity
has no payoffs for either. Spotlight (a spend pillar) and Controversy (anger feeds Glamour; keystone idea Bad Press,
"losing Glamour deals that much Sway") were considered and dropped as pillars; spend cards and anger cards are glue.

### Overpromise (replaces Debt and Promises)

> **Overpromise X:** gain X Glamour now. At the start of your next turn, repay X.

- Borrowed Glamour is ordinary Glamour until it is repaid: spend it, or let it tick after the enemy turn. That tick is
  what borrowing buys.
- Repayment takes Glamour from the pile. Each Glamour you can't repay costs the meter on a Fibonacci curve, bypassing
  Support:

  | Unpaid Glamour | 1 | 2 | 3 | 4 | 5 | 6 |
  |---|---|---|---|---|---|---|
  | Meter lost | 1 | 2 | 3 | 5 | 8 | 13 |

  Small misses cost what you missed; over-borrowing is the gamble. The curve is a serialized list (past its end, each
  step adds the last two), and the turn-start read-out previews the cost before it lands.
- Owed Glamour is what the old Debt was. Cards that used "take Debt" as a price now owe Glamour without gaining any.
  Battle end discards the bill. Energy is no longer borrowed or charged.

| Role | Card | Decision |
|---|---|---|
| Source | **Overpromise** (Rare) | Overpromise 4; the next card this turn that deals Sway deals triple. Flagship |
| Source | Fine Print | Draw 2, Overpromise 2, Exhaust. Common entry card |
| Source | Loan Shark | Aggravate 2; if the target is hostile, Overpromise 4 |
| Source | Spending Spree | Overpromise 3, draw 3 |
| Payoff | **Hype Machine** (was Campaign Donors) | Policy: 2 Sway per Glamour you Overpromised this turn |
| Payoff | **Living Large** (was Big Spender) | Costs 1 less per Glamour owed; deal 14 Sway |
| Payoff | **Box Office Smash** (was Prime Time Ad Buy) | Deal 8 Sway; if you owe 4+, deal 8 more |
| Payoff | **Comeback Tour** (was Promissory Note) | Policy: when you miss a repayment, draw 2 |
| Out | Settle Up | Cancel 1 owed Glamour |
| Out | Hostile Takeover | Deal 6 Sway; if the target is hostile, cancel 3 owed |
| Out | Debt Consolidation | Cancel all owed; gain 3 Support per Glamour cancelled |
| Out | Line of Credit | Your next missed repayment moves one step down the curve |
| Out | Payment Holiday | Repay a turn later; the borrowed Glamour ticks a second time |
| Out | Empty Promise | Unchanged: Soothe 4, delay repayment 1 turn, next turn all enemies Aggravate 2 |
| Out | Too Big to Fail (Rare) | Your next shortfall costs nothing. Exhaust |
| Cost | NDA, Second Take, Advance Booking | "Take Debt" becomes "owe Glamour" |
| Cut | Cash Advance, Settle the Score, Paid-Off Promises | Duplicates, or a second debt system on top. Bailout leans cut |

Renamed assets keep their file GUIDs, so decks and references hold.

### Card decisions so far

| Card | Decision |
|---|---|
| Autograph | Rhetoric, 1 energy (0 upgraded): spend 1 Glamour, Soothe 3 |
| Photo With a Fan | Pressure, 1 energy: 3 Sway, gain 2 Glamour (upgraded 4 Sway); the Soothe is dropped |
| Red Carpet | Unchanged: 5 Sway; if you have 3+ Glamour, Soothe 3 (upgraded 7 Sway) |
| Star Power (card) | 4 Sway, doubled if you have 5+ Glamour; Soothe 1 (upgraded 6 Sway) |
| Beloved | Rare Rhetoric, 1 energy (0 upgraded), Exhaust: gain 2 Glamour per receptive enemy; Soothe 2 on hostile enemies; no Sway |
| Backhanded Thanks | Rare Pressure, 2 energy: deal Sway equal to twice your Glamour; lose half your Glamour; Aggravate the target by 1.5x the remaining Glamour (rounded down) |
| Callout | Unchanged (4 Sway, Aggravate 3; upgraded 6 Sway), plus: if the target turns hostile, gain 3 Glamour |
| Movie Quote | 0 energy, Soothe 1, Exhaust (was gain 1 Glamour) |
| Pity Party | New starter card, above |

Still to review: Hot Take onward, and the seven above against "tick or spend". Celebrity keeps soothes when they are
tied to Glamour; enemies aggravating each other is the enemies' job, not his.

### Open

- What Last Impressions becomes (a rare, or dropped): the relic it was and the Spotlight keystone it was proposed for are
  both gone.
- Overpromise: what Calling It In becomes; confirm cutting Bailout.
- Empty Platitudes: lines returned per spend (proposed one, whatever the amount); its payoff cards.
- Which pillar owns the "stops decaying, stops ticking" Policy.
- New effects the decisions need: a hostile-only filter on all-enemies Soothe (Beloved), "this card turned an enemy
  hostile" (Callout), "lose half your Glamour" (Backhanded Thanks), a spend cap on the Glamour cash-out (Pity Party).

**Earlier class shape (2026-11-21, superseded).** Relic Last Impressions (the first Pressure card each turn uses its
upgraded effect); pillars Star Power (Glamour), Leverage (Debt), Content Machine (generated cards); villain cards as glue.

**Superseded starting ally: the Publicist** (decided 2026-11-07, replaced by Last Impressions on 2026-11-21). At battle start every enemy is Exposed: the first hit on
each one deals double, then the status is spent. His charm and persona lower the room's defenses on entrance;
the Glamour engine carries the rest of the fight. Asset: [`Publicist`](../Assets/Data/Allies/Publicist.asset).

## Shared rules

### Glamour

After each enemy turn, Glamour raises Opinion by its stacks, then loses 1. This direct raise bypasses Denial
and observes the echo-chamber rule. Enemy pushes never strip Glamour (Scrutiny was removed 2026-11-27);
only the tick's decay and your own spending lower it.
Iconic Line consumes Glamour before its normal Sway hit. Disarming Charm requires a hostile target and sufficient Glamour.
Its Weakened application does not change stance; the ordinary targeted-card crowd reaction still applies.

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

Media Training opens a once-per-player-turn button after normal draws: spend 2 Glamour to draw 1 without energy.
The first card play or ending the turn dismisses it. No mandatory modal prompt.
The button is hidden when Glamour is insufficient, the hand is full, or draw and discard piles are empty.
Playing the Policy does not open the current turn's window; extra copies do not grant extra activations.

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
Manufactured Outrage turns every enemy that goes hostile into 1 Glamour. Feud locks hostile enemies as Hardened.
Empty Promise soothes one enemy and puts off the next normal Debt settlement (spent even on a turn with no Debt); at the start of your next turn every enemy Aggravates 2.
Playing a card never shifts Hostility by itself; only a card's own effects raise or lower it.

## Retained defensive cards

No Comment, Smile and Wave, Behind the Podium, and Prepared Remarks retain their existing assets and upgrades.
No Comment currently grants 7 Support. Prepared Remarks supplies 2 Soundbites alongside its 4 Support.
Charm Offensive is the rare hybrid exception to the four core defensive card types.

## Reworked cards

- **Thumbs Up:** Pressure, 0 energy. If Glamour is 2 or less, gain 2 Glamour; deal 2 Sway. Upgraded: 3 Sway. Threshold checked first.
- **Press Release:** Rhetoric, 1 energy. If Glamour is 6+, gain 5 Glamour. Upgraded: gain 6.
- **Photo Op:** Policy, 1 energy. The first Pressure card played each turn grants 1 Glamour.
- **Going Viral:** Policy, 1 energy. Trigger a Glamour tick now, including decay. Upgraded: 0 energy.
- **Trending:** Policy, 2 energy. Gain 2 Glamour and add 2 Soundbites; token setup rather than another doubling effect.
- **Campaign Donors:** Policy, 1 energy. Deal 2 Sway per Debt gained this turn. Upgraded: 3 per Debt.
- **Fine Print:** Rhetoric, 0 energy. Draw 2, take 2 Debt, Exhaust. Upgraded: draw 3.
- **Settle Up:** Rhetoric, 0 energy. Cancel up to 1 Debt. Upgraded: up to 2. No Glamour or Support payoff.
- **Line of Credit:** Rhetoric, 0 energy. The next Debt gain this turn is reduced by up to 2; discount a random hand card by 1 this turn. Exhaust.
- **Soundbite:** keep 0 energy, 2 Sway, Exhaust; extra options live on other cards and Policies.

## New cards

- **Iconic Line:** Enhanced Rhetoric, 1 energy. Consume all Glamour; deal 2 Sway per consumed stack. Upgraded: 0 energy.
- **Media Training:** Enhanced Policy, 1 energy. Install the optional start-of-turn Glamour draw button.
- **Signature Catchphrase:** Rare Policy, 1 energy. All Soundbites become Movie Quotes for this battle.
- **Victim Narrative:** Enhanced Rhetoric, 0 energy. Lose 5 Opinion bypassing Support; double Glamour. Exhaust.
- **Disarming Charm:** Enhanced Rhetoric, 1 energy. Spend 2 Glamour to apply 3 Weakened to a hostile opponent.
- **Overpromise:** Rare Rhetoric, 1 energy. Take 3 Debt; the next card this turn that deals Sway deals triple its Sway (cards without Sway leave it armed; it lapses at your next turn). Exhaust. Other effects are not tripled.
- **Payment Holiday:** Enhanced Rhetoric, 0 energy. Defer the next normal settlement; take 1 Debt. Exhaust.
- **Paid-Off Promises:** Enhanced Rhetoric, 0 energy. Reserve up to 3 Debt; next turn's printed-cost-2+ play cancels it. Exhaust.
- **Second Take:** Enhanced Rhetoric, 0 energy. Recover a non-Exhaust discard card; take 1 Debt. Upgraded: the recovered card costs 0 this turn.
- **Advance Booking:** Enhanced Rhetoric, 0 energy. Reserve a non-Exhaust draw-pile card for next turn; take 2 Debt.
- **Never Meet Your Heroes:** Enhanced Rhetoric, 1 energy. Apply Dumbfounded to a non-hostile opponent.
- **Charm Offensive:** Rare Pressure, X energy. Deal 2X Sway, gain 2X Support, reduce Hostility by X, in that order. X is energy actually spent; ordinary modifiers and subsequent crowd reaction apply.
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
Each mechanic has its own effect type: MediaTrainingEffect, SignatureCatchphraseEffect, LineOfCreditEffect,
OverpromiseEffect, PaidOffPromisesEffect, DisarmingCharmEffect, and CharmOffensiveEffect.
Debt policies likewise use BailoutEffect, DebtWaiverEffect, DelayDebtSettlementEffect, and SupportPaysDebtEffect.
Unpaid Debt publishes DebtUnpaidEvent after the meter takes the hit; DebtUnpaidTrigger lets any passive react (Promissory Note).
Choose the mechanic through the effect type picker; each exposes only its own named
tuning fields. Enums may configure a single mechanic's target, source, filter, or amount formula; they must
not select unrelated mechanics. The project rule is recorded in `AGENTS.md`.
Media Training accepts an authored BattleUI button or creates one above End Turn when unassigned.
Runtime transformations and policy rules reset with each battle; turn setups reset at player-turn start.
Reward bags are a separate future change.
Focused Play Mode tests cover card effects and deadlines; CardSmokeTests exercise each card against three stances.

## Playtest questions

- Does Press Release reward stockpiling without stranding low-Glamour hands?
- Are zero-energy Debt tools constrained enough by repayment, hand size, and Exhaust?
- Are promised Debt deadlines and printed-cost delivery clear?
- Does Overpromise create satisfying big turns without making ordinary attacks irrelevant?
- Is the Glamour button readable beside End Turn at supported resolutions?
