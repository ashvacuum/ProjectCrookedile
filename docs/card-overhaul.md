# Card overhaul: the full card list per class and pillar

> **Kind:** Design · **Status:** Proposal · **Updated:** 2026-12-08
>
> **Summary:** Every card each class keeps, reworks, cuts or gains under the relic-plus-three-pillars shape, with the starters, the new Faith Leader calming cards and the system changes the list needs.
>
> **Source of truth:** this doc, until each section is approved and moved into the class docs · **Related:** [`core-design.md`](core-design.md) · [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md) · [`nepo-baby-class.md`](nepo-baby-class.md) · [`needs-detailing.md`](needs-detailing.md)

## How to read this

- **Status** per card: **Keep** (as built), **Rework** (asset stays, GUID kept, text changes), **New** (no asset),
  **Cut** (delete after nothing references it), **Move** (changes pillar or leaves the starter).
- **Rarity:** B = Basic, E = Enhanced, R = Rare. **K** marks a pillar's keystone.
- Words: **Sway** pushes the meter, **Support** guards it, **Soothe** lowers Hostility, **Aggravate** raises it.
  Hostility runs -10 to 10; below 0 is receptive, above 0 hostile. Most enemies start at 2, so Soothe 3 flips one.
- Numbers are placeholders. Design the relationships, tune in playtests.
- Target per class: a 10-card starter, about 12 cards per pillar and about 10 glue cards, about 45 in the reward pool.

## 1. System changes the list needs

The card list leans on these. Each is one mechanic; most are small.

| # | Change | Used by | Notes |
|---|---|---|---|
| S1 | **Card badge slot** on `CardButton` (icon + number) | Glamour cost, Allowance, Owed | One shared slot; agreed 2026-11-27 |
| S2 | **Glamour as a card cost** (a cost type next to energy) | ~12 Celebrity cards | Replaces per-effect `glamourCost` fields (Disarming Charm, Media Training) |
| S3 | **Overpromise X** keyword, owed Glamour, Fibonacci shortfall list | Overpromise pillar | Replaces `Borrow`, Debt, `DebtRuleEffect`; curve is serialized |
| S4 | **Discard reason** on `CardDiscardedEvent` | Owed | Effect discards count; end-of-turn hand discard does not |
| S5 | **Allowance X** per-card battle state + **Top Up** effect | Trust Fund pillar | Drains 1 per play, cap 3 |
| S6 | **Behind** condition + "Opinion lost this battle" value | Failing Upward | Behind = meter below the midpoint |
| S7 | **Soothe neighbours** splash (no chain) | Common Ground, Peace Be With You | Mirrors Turncoat's adjacent nudge |
| S9 | **Guilt shaping:** gather all Guilt onto one enemy; spread to neighbours; skip next drain | Inquisition | Three effects, one per mechanic |
| S10 | **Stance filter** on `RaiseAlliesHostilityEffect` + caster-stance move condition | Enemy pools | The brake on Faith Leader's calming; see section 2.6 |
| S11 | **Reruns:** track lines played this battle, return one | Empty Platitudes | Hand first, draw pile when full |
| S12 | Context values: "this card turned the target hostile", "lose half your Glamour", spend cap on the Glamour cash-out, hostile-only filter on all-enemies Soothe | Callout, Backhanded Thanks, Pity Party, Beloved | Already listed in the Celebrity doc |
| S13 | **Remove** the hardcoded once-per-battle upgrade for `OriginType.Actor` in `CardPlayController` | Celebrity | The old Last Impressions |
| S14 | **Playtest bot:** tick-or-spend, Scry keep/discard, Allowance timing | All | Without it the next playtest shows basics-only play again |

Already built and reused: `ScryEffect`, `SetEnemyMood` (Damage Control), `ForEachEnemyWithStatus`,
`EnemyBecameReceptiveTrigger`, `ConsumeGlamourForOpinion`, `ReturnToHand` with its brake.

## 2. Faith Leader

**Relic: The Deacon** (her starting ally; see section 2.5): whenever an enemy turns receptive, deal it 3 Sway. Fires every time.

**Fear:** not being able to convert. In the base class that means enemies she can't win over: Hardened enemies that
never turn receptive, and rooms whose enemies Aggravate each other faster than she can calm them. In Inquisition it is
the literal conversion: Jaded stacks pushing the threshold out of reach.

### 2.1 Starter (10)

| Card | Qty | Status | Text |
|---|---|---|---|
| Pressure | 4 | Keep | B Pressure 1e: 5 Sway |
| Support | 3 | Keep | B Rhetoric 1e: 4 Support |
| Common Ground | 1 | New | B Rhetoric 2e: Soothe 3. If the target was hostile, Soothe 1 its neighbours. Gain 4 Support |
| Stir the Flock | 1 | Keep | B Rhetoric 1e: draw 2, Soothe 2 all enemies |
| Call Out Sin | 1 | New | B Pressure 1e: 4 Sway, Aggravate 3. Her hostility card |

Turn 1 shows the relic: Common Ground flips a starting enemy (2 to -1) and the relic pays 3 Sway. Call Out Sin
teaches the loop: anger an enemy, calm it again, get paid again. Guilt and Traitor to the Cause move to Inquisition;
Shepherd's Joy moves to the reward pool (it is Basic, not a starter card).

### 2.2 Reward pool after the trim (58 cards)

Trimmed 2026-12-08 from about 93 candidates. Rules used: one card per job inside a pillar; when a new idea and a built
card do the same job, the built asset takes the new text (its GUID and references stay); a calm that leaves the enemy at
0 (neutral) loses to one that makes it receptive, because only the second fires the relic.

Each pillar scales on its own count, so a deck's attacks show which pillar it chose: **Congregation** counts receptive
enemies and flips, **Inquisition** counts Guilt and Fanatics, **Martyr** counts hostile enemies and the Opinion she has
lost.

#### Core (15): calm and Sway for any pillar

| Card | R | Status | Text |
|---|---|---|---|
| Kind Word | B | New | Rhetoric 0e: Soothe 2. Exhaust. *Upgraded: no Exhaust* |
| Laying On of Hands | B | New | Rhetoric 1e: Soothe 3. If the target turns receptive, draw 1 |
| Peace Be With You | B | New | Rhetoric 1e: Soothe 2 the target and 1 its neighbours (S7) |
| Absolve Sins | E | Rework | Pressure 1e: 5 Sway; set the target's Hostility to -1. Takes the "Meet Them Halfway" idea: today it stops at 0, which never fires the relic |
| Sanctuary | E | New | Policy 2e: whenever an enemy turns hostile, Soothe it 1. Answers the enemy brake |
| Calm the Storm | R | New | Rhetoric 2e, Exhaust: every hostile enemy goes to -1 |
| Play Favorites | B | Keep | Aggravate one enemy, Soothe another: the relic loop in one card |
| Parable | B | New | Pressure 1e: 6 Sway; if the target is receptive, 9 |
| Testimony | B | New | Pressure 2e: 8 Sway, Soothe 2. The ally of the same name becomes Witness (section 2.5) |
| Preach | E | Keep | Pressure 1e: 8 Sway, draw 1 |
| Welcome Home | E | New | Pressure 1e: 6 Sway; if the target turned receptive this turn, 12 |
| Revival Meeting | E | New | Pressure 2e: 4 Sway to every enemy |
| Impenetrable Belief | E | Keep | 7 Support now, 10 next turn |
| Shepherd's Joy | B | Move | Out of the starter: this turn, whenever an enemy turns receptive, 3 Support |
| I am speaking | E | Keep | Silence an enemy. Also stops an enemy's ally-aggravate move |

#### Congregation (11): calm room, outrun the echo chamber

| Card | R | Status | Text |
|---|---|---|---|
| **Tithe** (K) | E | Rework | Policy 1e: while the echo chamber is active, gain 1 energy at turn start (upgraded 2) |
| Full Pews | E | New | Policy 1e: while every enemy is receptive, draw 1 extra card at turn start |
| Fruits of Conversion | E | Keep | Policy 2e: whenever an enemy turns receptive, 5 Sway (stacks with the relic) |
| Sunday Service | E | Rework | Was the card "Congregation" (name clashes with the pillar). Next turn: Soothe 3, gain 2 energy |
| Altar Call | B | Keep | Rhetoric 1e: Soothe 3; energy if the condition holds |
| Pass the Peace | B | New | Pressure 1e: 4 Sway to each receptive enemy |
| Psalm | B | New | Pressure 1e: 5 Sway; +2 for the rest of the battle each time an enemy turns receptive (counter on the badge slot, S1) |
| Choir Practice | E | New | Pressure 1e: 4 Sway twice; three times while the echo chamber is active |
| United Faith | E | Keep | Pressure 2e: if every enemy is receptive, 20 Sway |
| Choir of Angels | R | New | Policy 3e: whenever an enemy turns receptive, gain 1 energy (once per turn) |
| Word of God | R | New | Pressure 3e: 25 Sway; costs 1 less per receptive enemy |

#### Inquisition (15): Guilt to conversion

| Card | R | Status | Text |
|---|---|---|---|
| **Gospel** (K) | E | Keep | Policy 3e: conversion is on (Guilt at threshold converts) |
| Guilt | B | Move | Out of the starter. Rhetoric 0e: 1 Guilt |
| Sow Discord | B | Rework | Pressure 1e: 4 Sway, 1 Guilt; if the target already had Guilt, 4 more Sway. Takes the "Brand of Shame" idea |
| Penitence | B | New | Rhetoric 1e: 2 Guilt; the target's Guilt does not drain next turn (S9) |
| Interrogation | B | New | Pressure 1e: 5 Sway, +3 per Guilt on the target |
| Public Penance | B | Keep | 4 Sway per guilty enemy |
| Searching Souls | B | Keep | Draw 1 per guilty enemy |
| Original Sin | E | New | Rhetoric 1e: move all Guilt on every enemy onto the target (S9 gather) |
| Whispers in the Pews | E | New | Rhetoric 1e: each guilty enemy gives 1 Guilt to its neighbours (S9 spread) |
| Have you no Shame | E | Keep | Policy: whenever Hostility changes, 1 Guilt |
| God's Chosen | E | Keep | Make a receptive enemy a Fanatic (also a Congregation bridge) |
| Lead the Charge | E | Rework | Pressure 1e: 6 Sway; each Fanatic follows this attack twice. Takes the "Zealous Assault" idea |
| Hallelujah | E | Keep | Fanatics +2 Strength, +1 Fanatic |
| Zealotry | R | Keep | Policy: conversions grant an extra Fanatic stack |
| Burning Conviction | R | New | Pressure 2e: 8 Sway to each guilty enemy, then remove their Guilt. Damage now or conversion later |

#### Martyr (10): Fanatics thrive in a hostile room (Inquisition's extension)

| Card | R | Status | Text |
|---|---|---|---|
| **Martyrdom** (K) | E | New | Policy 2e: each Fanatic's follow push gains 1 per hostile enemy |
| Righteous Fury | B | New | Pressure 1e: 4 Sway, +2 per hostile enemy |
| Sacrificial Lamb | E | Keep | 10 Sway, Aggravate 10 |
| Sermon | E | Rework | Fix its cost (no cost type set). 5 Sway, Aggravate all 5 |
| Retribution | E | Rework | Pressure 1e: 6 Sway; 12 if you lost Opinion last enemy turn. Takes the "Persecuted Voice" idea |
| Blessed are the Persecuted | E | Keep | This turn, whenever Hostility rises, 5 Sway |
| Cast the First Stone | E | New | Pressure 1e: Aggravate the target 2; every Fanatic follows now |
| The World Is Against Us | R | Keep | Make a hostile enemy a Fanatic |
| Us vs Them | R | Keep | Hostile enemies shed Jaded |
| Crown of Thorns | R | New | Pressure 2e: lose 6 Opinion (ignores Support), deal 20 Sway |

#### Bridges (7)

| Pillars | Card | R | Text |
|---|---|---|---|
| Congregation + Inquisition | Confessional | E | Pressure 1e: 5 Sway; if the target is receptive, 2 Guilt |
| Congregation + Inquisition | Altar of Penance | E | Policy 1e: whenever a guilty enemy turns receptive, 4 Sway |
| Inquisition + Martyr | Holy War | E | Pressure 2e: 6 Sway, +3 per Fanatic and +3 per hostile enemy |
| Inquisition + Martyr | Sinners in the Hands | B | Pressure 1e: 5 Sway; if the target is hostile, 2 Guilt |
| Martyr + Congregation | Wrath and Mercy | E | Pressure 1e: 6 Sway, Aggravate 4; next turn, Soothe the target 5 |
| Martyr + Congregation | Repentance | B | Rhetoric 1e: Soothe 3; if the target was hostile, 6 Sway |
| Martyr + Congregation | Prodigal Return | R | Policy 2e: whenever an enemy turns receptive after being hostile this turn, draw 1 and gain 1 energy |

### 2.3 What the trim removed

**Built cards cut (23):**

| Card | Why |
|---|---|
| Word is Law | Same as Sunday Service |
| Gleeful Convention | Same as Tithe |
| Answered Prayer | Same condition and energy as Altar Call |
| Faith | Same wipe as Absolve Sins at 3e |
| Praise | Kind Word does it cheaper |
| Peace Offering | Self-harm calm; Crown of Thorns owns self-harm |
| Holier Than Thou | Vanilla 20 Sway; Word of God is the big hit |
| The Other Cheek | 4e; Word of God covers the finisher |
| Call out the Wicked | 2e for 1 Strength; no pillar |
| Fire and Brimstone | Gives guilty enemies Strength; works against her |
| Force Majeure | Unfinished rare (1 Guilt for 2e) |
| Quiet Reflection | No cost set; delayed Support is covered by Impenetrable Belief |
| Silent Majority | Guilt source; Guilt and Penitence cover it |
| Still Small Voice | Same job as Have you no Shame |
| Traitor to the Cause | Sinners in the Hands does hostile Guilt with Sway |
| Confession | Sow Discord covers Sway plus Guilt |
| Insinuate | Sinners in the Hands covers it |
| Heavy Conscience | Third per-guilty payoff; two is enough |
| Close Ranks | Fanatic Support; she has enough defence |
| Shun the Infidels | I am speaking covers Silence |
| Persecution Complex | Same shape as Blessed are the Persecuted |
| Drown out the Haters | Righteous Fury replaces it |
| Name and Shame | I am speaking covers Silence |

**New ideas dropped (10):** Gentle Rebuke (Testimony flips, it doesn't), Benediction (worse than Stir the Flock),
Fellowship (Sanctuary does it better), Forgive and Forget (needed a new tracked value for a niche job), Hallowed Words
(filler), Hymn of Praise (same as Pass the Peace), Amen (an echo-chamber exception is a rule, not a card), Good News
(same as Welcome Home), Inquest (same as Interrogation and Public Penance), Thunder from the Pulpit (fourth
aggravating attack). Merged into built cards: Meet Them Halfway, Brand of Shame, Zealous Assault, Persecuted Voice.

### 2.4 The enemy brake

Her calming has no per-battle limit; enemies push back. Proposed moves, cast from any stance (S10):

- **Dumb Question** (a receptive enemy): Aggravate each neutral enemy 2.
- **Peer Pressure** (a hostile enemy): Aggravate each receptive enemy 2.
- **Heckler's Cue** (a neutral enemy): Aggravate a random other enemy 3.

Give one of these to roughly a third of the roster, weighted toward Faith Leader's campaign rooms.

### 2.5 Allies

Today every Faith Leader ally pays off conversion, so only Inquisition decks are rewarded. Under the new shape most of
her allies pay off the **relic's event, an enemy turning receptive**, which every pillar produces; a few serve one
pillar each. Ally rules from [`allies.md`](allies.md) still apply (tunable numbers, elites pure, bosses may carry a
cost). Its "no repeatable Hostility reduction from allies" rule has a Faith Leader exception (decided 2026-12-08): her
allies may calm once per battle or pay off calming, but never calm every turn.

**Starting ally.** **The Deacon** keeps its asset and takes the relic text (whenever an enemy turns receptive, deal it
3 Sway). That settles the relic's name. His old effect (+1 energy on your first turn) moves to a new shared elite ally
or is dropped.

#### Every pillar (elite, Faith Leader tag)

| Ally | Status | Effect |
|---|---|---|
| Devout Believer | New | The relic deals 2 more Sway |
| Church Mother | New | Battle start: Soothe 3 the most hostile enemy (the relic can fire on turn 1) |
| Good Samaritan | New | The first time an enemy turns receptive each turn, draw 1 |
| Prayer Warrior | New | Each time an enemy turns receptive, gain 2 Support |
| Altar Call | Move | Shared today (an enemy turns receptive: +1 Conviction this turn); takes the Faith Leader tag |
| Collection Plate | Rework | Was "each conversion: 3 Support". Each enemy that turns receptive earns 1 Funds, paid at battle end (shapes the map) |

#### One pillar each (elite)

| Ally | Pillar | Status | Effect |
|---|---|---|---|
| Choir Director | Congregation | Rework | Was a Fanatic Conviction bonus. While every enemy is receptive, +1 Conviction at your turn start |
| Prayer Circle | Inquisition | Keep | Battle start: a random hostile enemy gains 1 Guilt |
| Witness | Inquisition | Rework | The ally "Testimony", renamed (a new card takes that name). Each conversion raises Opinion by 3 |
| Street Preacher | Martyr | New | Turn start: +1 Conviction per hostile enemy, up to 3 |

#### Boss (mixed)

| Ally | Pillar | Status | Effect | Cost |
|---|---|---|---|---|
| Archbishop | Every | New | The relic fires twice | Your Soothe amounts are 1 lower |
| Missionary | Every | New | +1 energy each turn while at least one enemy is receptive | Each battle starts with every enemy at +1 Hostility |
| Megachurch Board | Inquisition | Keep | Gospel is in play every battle | Guilt cards cost +1 |
| Revival Tent | Inquisition | Keep | The first conversion each battle needs no conversion Policy | none |
| Firebrand Preacher | Martyr | Keep | Fanatics push +3 | A disillusioned Fanatic goes to +3 Hostility |
| Tithe Collector | Congregation | Rework | Was "+5 Funds per conversion". +3 Funds per turn spent in the echo chamber | none |

Choir Director and Collection Plate move off conversion, so Inquisition keeps four allies of its own (Prayer Circle,
Witness, Megachurch Board, Revival Tent) and the rest serve every pillar.

## 3. Celebrity

**Relic: Captivating Smile**, carried by the Publicist (section 3.4). Start each battle with 3 Glamour. **Tick or spend** every turn.

**Fear:** not being able to build Glamour. With no Glamour he has no tick and nothing to spend. Enemies threaten
the gain, not the pile (Scrutiny, which stripped Glamour on hits, was removed): a status or move that blocks or halves
Glamour gain for a turn is the counter to design.

### 3.1 Starter (10)

| Card | Qty | Status | Text |
|---|---|---|---|
| Hot Take | 4 | Keep | B Pressure 1e: 6 Sway |
| No Comment | 3 | Keep | B Rhetoric 1e: 7 Support |
| Smile and Wave | 1 | Keep | B Rhetoric 1e: 5 Support, 3 Glamour |
| Pity Party | 1 | New | B Pressure 1e: spend up to 2 Glamour; 3 Sway each |
| Callout | 1 | Rework | B Pressure 1e: 4 Sway, Aggravate 3; if the target turns hostile, 3 Glamour. His hostility card |

Autograph leaves the starter: it now spends Glamour, and three copies would fight Pity Party for the relic's 3.

### 3.2 Reward pool (59 cards)

Built with the Faith Leader rules: one card per job inside a pillar; a new idea that copies a built card goes onto the
built asset; every pillar gets its own Sway and two bridges to each other pillar.

Each pillar scales on its own count: **Star Power** counts the Glamour you hold, **Overpromise** counts the Glamour you
owe, **Empty Platitudes** counts the lines you've played. Cards that cost Glamour use S2; Regent's lesson is that Stars
stay live because half his cards cost them.

#### Core (15): Glamour costs and anger, for any pillar

| Card | R | Status | Text |
|---|---|---|---|
| Autograph | B | Rework | Rhetoric 1e + 1 Glamour: Soothe 3 |
| Cameo | B | New | Pressure 0e + 1 Glamour: 5 Sway |
| Velvet Rope | B | New | Rhetoric 1e + 1 Glamour: 9 Support |
| Thumbs Up | B | Keep | 0e: 2 Sway; gain 2 Glamour if you have 2 or fewer |
| Exclusive Interview | E | New | Rhetoric 0e + 2 Glamour: draw 2 |
| Diva Moment | E | New | Pressure 1e + 2 Glamour: 12 Sway |
| Disarming Charm | E | Rework | Rhetoric 1e + 2 Glamour: Weakened 3 (the cost moves to the badge) |
| Iconic Line | E | Keep | Spend all Glamour, 2 Sway each |
| Charm Offensive | E | Keep | X cost: Sway and Support per energy |
| Charity Gala | E | Keep | 6 Sway, Aggravate 4, gain 3 Glamour |
| Feud | E | Keep | Aggravate 3, Hardened, gain 2 Glamour |
| Manufactured Outrage | E | Keep | Policy: whenever an enemy turns hostile, 1 Glamour |
| Never Meet Your Heroes | E | Keep | Dumbfounded 3 |
| Backhanded Thanks | R | Rework | 2e: Sway = 2x Glamour, lose half, Aggravate 1.5x the rest |
| Last Impressions | R | New | Policy 2e: the card that spends your last energy each turn is played upgraded |

#### Star Power (13): never spend

| Card | R | Status | Text |
|---|---|---|---|
| **Victim Narrative** (K) | E | Rework | Rhetoric 0e, Exhaust: lose 5 Opinion (ignores Support), double your Glamour. Built today (it gains Glamour equal to your Glamour); takes the "Overnight Sensation" idea |
| They Love Me | E | Keep | Policy 2e: 1 Glamour at turn start |
| Photo Op | E | Rework | Policy 2e (was 3e): first Rhetoric each turn, 1 Glamour |
| Press Release | B | Keep | If you have 6+ Glamour, gain 5 |
| Photo With a Fan | B | Rework | Pressure 1e: 3 Sway, 2 Glamour |
| Fan Mail | B | Keep | Draw 1; draw 1 more at 5+ Glamour |
| Red Carpet | B | Keep | 5 Sway; at 3+ Glamour, Soothe 3 |
| Star Power | E | Rework | 4 Sway, doubled at 5+ Glamour, Soothe 1 |
| Standing Ovation | E | Keep | Sway equal to your Glamour |
| Behind the Podium | E | Keep | Support equal to your Glamour |
| Going Viral | R | Rework | Rhetoric (was Policy) 1e: Glamour ticks now. Exhaust |
| Household Name | R | New | Policy 3e: Glamour no longer decays |
| Beloved | R | Rework | 2 Glamour per receptive enemy; Soothe 2 on hostile ones; Exhaust |

#### Overpromise (14): borrow Glamour

| Card | R | Status | Text |
|---|---|---|---|
| **Overpromise** (K) | R | Rework | Overpromise 4; the next card this turn that deals Sway deals triple. Exhaust |
| Fine Print | B | Rework | Draw 2, Overpromise 2, Exhaust |
| Loan Shark | E | Rework | Aggravate 2; if the target is hostile, Overpromise 4 |
| NDA | E | Rework | Soothe 4; owe 2 Glamour |
| Hype Machine | E | Rework | Was Campaign Donors. Policy: 2 Sway per Glamour you Overpromised this turn |
| Living Large | R | Rework | Was Big Spender. Costs 1 less per Glamour owed; 14 Sway |
| Box Office Smash | R | Rework | Was Prime Time Ad Buy. 8 Sway; if you owe 4+, 8 more |
| Comeback Tour | E | Rework | Was Promissory Note. Policy: when you miss a repayment, draw 2 |
| Hostile Takeover | E | Rework | 6 Sway; if the target is hostile, cancel 3 owed |
| Debt Consolidation | E | Rework | Cancel all owed; 3 Support per Glamour cancelled |
| Payment Holiday | E | Rework | Repay a turn later; the borrowed Glamour ticks a second time |
| Empty Promise | E | Rework | Soothe 4, delay repayment 1 turn; next turn every enemy Aggravates 2 |
| Under Contract | E | New | Policy 1e: Glamour stops decaying but no longer ticks. A steady pile is what repays loans |
| Too Big to Fail | R | Rework | Your next shortfall costs nothing. Exhaust |

#### Empty Platitudes (11): spend a little, often

| Card | R | Status | Text |
|---|---|---|---|
| **Reruns** (K) | E | New | Policy 1e: whenever you spend Glamour, return a random line played this battle |
| Prepared Remarks | B | Keep | 6 Support, add 3 Signature Lines |
| Off the Cuff | B | New | Rhetoric 0e: add 1 Signature Line and 1 Movie Quote. Exhaust |
| Broken Record | B | New | Pressure 1e: 2 Sway per line played this turn |
| Trending | E | Rework | Rhetoric (was Policy) 1e: add 2 random lines, gain 1 Glamour |
| Greatest Hits | E | New | Rhetoric 1e: return 2 played lines of your choice to hand |
| Rehearsed | E | New | Policy 1e: Reruns returns the line you choose |
| Stump Speech | E | New | Pressure 2e: 6 Sway, +2 per line played this battle |
| Quotable | E | New | Policy 2e: lines deal +1 Sway and Soothe +1 |
| Spin Cycle | E | New | Policy 1e: whenever you play a line, 1 Support |
| Signature Catchphrase | R | Rework | Policy: add 1 Movie Quote at turn start (the Movie Quote generator) |

Generated, not in the pool: **Signature Line** (today's Soundbite: 0e, 2 Sway, Exhaust) and **Movie Quote** (rework:
0e, Soothe 1, Exhaust, no Glamour).

#### Bridges (6)

| Pillars | Card | R | Text |
|---|---|---|---|
| Star Power + Overpromise | Star Credit | E | Rhetoric 1e: Overpromise half your Glamour. The famous borrow more |
| Star Power + Overpromise | Hype Train | E | Pressure 1e: Sway equal to your Glamour plus the Glamour you owe |
| Star Power + Empty Platitudes | Fan Favorite | E | Rhetoric 1e: add a Signature Line per 3 Glamour you hold (spends none) |
| Star Power + Empty Platitudes | Signature Look | E | Policy 1e: whenever you play a line with 5+ Glamour, gain 1 Glamour |
| Overpromise + Empty Platitudes | Promises, Promises | B | Rhetoric 0e: Overpromise 2, add 2 Signature Lines |
| Overpromise + Empty Platitudes | Talk Is Cheap | E | Policy 1e: whenever you play a line, cancel 1 owed Glamour (2 per turn at most) |

Signature Look can't loop with Reruns: Reruns fires on spending, Signature Look on gaining.

### 3.3 What the pool removes

**Built cards cut (13):** Cash Advance, Settle the Score, Paid-Off Promises, Bailout (already decided); Settle Up (Debt
Consolidation and Hostile Takeover cover cancelling), Line of Credit (a curve-step rule for a niche case), Second Take
and Advance Booking (borrowed-card selection, the old Debt system), Spending Spree (same job as Fine Print), Calling It
In (same job as Box Office Smash), Media Training (Exclusive Interview pays Glamour for draw), Rage Bait (1 Sway for 1e;
Callout is his anger attack), Turn on the Charm (pays off enemies turning receptive, which is Faith Leader's).

**New ideas dropped (3):** Overnight Sensation (Victim Narrative already doubles Glamour), Stage Presence (same as
Standing Ovation), Talking Points (third line maker next to Prepared Remarks and Off the Cuff).

### 3.4 Allies

Today's pool pays off Glamour, Debt and Soundbites, so it carries over; Debt allies switch to owed Glamour. Most allies
should touch Glamour itself, which every pillar uses.

**Starting ally.** **The Publicist** keeps its asset and takes the relic text (start each battle with 3 Glamour), as
The Deacon does for Faith Leader. The relic is then a person, like the other two classes'.

#### Every pillar (elite, Celebrity tag)

| Ally | Status | Effect |
|---|---|---|
| Superfan | New | End your turn with 0 Glamour: gain 2. Answers his fear |
| Talent Agent | New | The first card each turn that costs Glamour costs 1 less Glamour |
| Paparazzi | Rework | Was "battle start: 3 Glamour", now the relic's job. Whenever you gain 3+ Glamour at once, draw 1 |
| Fan Club | Keep | Every 3rd turn: 2 Glamour |
| Stylist | Keep | When an enemy turns hostile: 1 Glamour |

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
| Manager | Every | +1 energy each turn while you have 5+ Glamour | Glamour decays 2 a turn instead of 1 |
| Studio Contract | Star Power | Glamour no longer decays | Battles start with 0 Glamour (the relic's 3 is lost) |
| Loan Officer | Overpromise | Missed repayments cost one step less on the curve | Each battle starts with one random enemy at +2 Hostility |
| Talk Show Host | Empty Platitudes | Turn start: add a random line | Your hand holds 1 card fewer |

## 4. Nepo Baby

**Relic: Inside Track** (built): Scry 1 at turn start.

**Pillars (latest, 2026-11-28):** Trust Fund (Allowance), Owed, Failing Upward. Pulling Strings becomes glue;
Inheritance and The Family Name are retired. The Nepo doc still shows the 2026-11-21 pillars and needs this update.

**Fear:** being cut off. His power is borrowed: Allowance runs dry, the filter only throws cards away, and when he
falls Behind he needs the right card handed to him.

### 4.1 Starter (10)

| Card | Qty | Status | Text |
|---|---|---|---|
| Name Drop | 4 | Keep | B Pressure 1e: 5 Sway |
| Daddy's Lawyer | 3 | Keep | B Rhetoric 1e: 4 Support |
| Blow the Allowance | 1 | Rework | B Pressure 1e: 4 Sway. Allowance 3 (burn effect retired) |
| Ghostwritten | 1 | New | B Pressure 1e: 6 Sway. **Owed** |
| Pull Rank | 1 | Keep | B Pressure 1e: 8 Sway, Aggravate 5. His hostility card |

Ghostwritten shows the relic on turn 1: Scry finds it, discard it, it plays itself. I'm Just Like You leaves the starter
for the glue pool.

### 4.2 Reward pool (55 cards)

Same rules as the other two classes. Each pillar scales on its own count: **Trust Fund** counts Allowance left on your
cards, **Owed** counts cards discarded this turn, **Failing Upward** counts the Opinion you've lost. Pulling Strings is
the core: it moves cards where he wants them, which every pillar needs.

#### Core (15): Pulling Strings, Sway and defence for any pillar

| Card | R | Status | Text |
|---|---|---|---|
| I Know a Guy | B | Keep | Return a Rhetoric card from the discard pile to hand (brake: once per card per battle) |
| Stacked Deck | B | Keep | Put a card from hand on top of the draw pile |
| Special Order | B | Keep | Look at the top 5, take a 3+ cost card, it's free this turn |
| Fast Track | B | Keep | 12 Sway, or 8 if the condition fails |
| Security Detail | B | Keep | 7 Support |
| Apology Tour | B | Keep | 0e: Soothe 2, stops at neutral |
| I'm Just Like You | B | Move | Out of the starter. Soothe 2; draw and discount if the condition holds |
| Black Card | B | Keep | X: Sway and Support per energy |
| Heirloom | E | Keep | 10 Sway, returns to hand (brake) |
| A Second Opinion | E | Keep | Replay a card. Exhaust |
| Inside Information | E | Keep | Policy: at turn start, take a card from the top 3; Aggravate 1 |
| Old Boys' Club | E | Keep | Policy: first Rhetoric each turn refunds 1 energy |
| Daddy's Influence | E | Keep | Policy: 5 Support at turn start |
| Hush Money | E | Move | From Failing Upward. 16 Sway, Aggravate all 5 |
| I Have All the Cards | R | Keep | Take up to 5 cards from the top 5; 2 Hostility per card |

#### Trust Fund (11): early power that fades

| Card | R | Status | Text |
|---|---|---|---|
| **Trust Fund** (K) | R | Rework | Policy 2e: at turn start, Top Up a card in your hand. Resolves the name clash |
| Pocket Money | B | New | Pressure 0e: 2 Sway. Allowance 2 (+2 per point) |
| Weekly Stipend | B | New | Rhetoric 1e: 5 Support. Allowance 3 (+3 per point) |
| Bank Transfer | B | New | Rhetoric 1e: Top Up every card in hand; draw 1 |
| Daddy's Credit Card | E | New | Pressure 2e: 10 Sway. Allowance 3 (+4 per point) |
| Spoiled Rotten | E | New | Pressure 1e: 4 Sway. Allowance 3. Costs 0 at full Allowance |
| Silver Platter | E | New | Pressure 1e: 3 Sway per point of Allowance on cards in your hand |
| Cut Off | E | New | Policy 1e: whenever a card's Allowance runs out, draw 1 |
| Old Money Talks | E | Rework | Policy 1e: the first Allowance card you play each turn doesn't use up a point (was a burn card) |
| Splurge | R | New | Pressure 2e: empty the Allowance of every card in hand; 4 Sway per point |
| Inheritance | R | Rework | Rhetoric 2e, Exhaust: Top Up every card you own, wherever it is (was 20 Support) |

#### Owed (12): paid for throwing cards away

| Card | R | Status | Text |
|---|---|---|---|
| **Entitled** (K) | R | New | Policy 2e: Owed cards play upgraded |
| Old Debts | B | New | Pressure 1e: 7 Sway. Owed |
| Family Favor | B | New | Rhetoric 0e: draw 1. Owed |
| Pull Strings | B | Keep | Draw 2, discard 1 |
| Skip the Line | B | Keep | Scry 3, draw 1, Aggravate all 1, Exhaust |
| Do-Over | B | Keep | Redraw your hand, Aggravate all 5 (an effect discard: every Owed card in hand fires) |
| Expense Account | E | New | Rhetoric 1e: gain 1 energy. Owed |
| Hand-Me-Downs | E | Rework | Rhetoric 1e: 6 Support. Owed (was a return Policy) |
| Clean House | E | New | Rhetoric 1e: discard any number of cards, draw that many |
| Spring Cleaning | E | New | Pressure 1e: 3 Sway per card discarded this turn |
| VIP Access | E | Keep | Policy: Scry 1 more at turn start |
| Silver Spoon | E | Rework | Policy 1e: whenever an Owed card plays itself, 3 Support |

#### Failing Upward (11): the comeback

| Card | R | Status | Text |
|---|---|---|---|
| **Golden Parachute** (K) | R | Rework | Policy 2e: the first time the meter would hit the loss line, it stops short. Exhaust (burn version retired) |
| Not My Problem | B | Rework | Pressure 1e: 5 Sway; Behind: 10 (was a Hostility move) |
| Last Season | B | Rework | Pressure 1e: 6 Sway, +2 per 5 Opinion lost this battle |
| Participation Trophy | B | New | Rhetoric 0e: 2 Support; Behind: 6 |
| Fail Upward | E | New | Pressure 2e: 8 Sway; costs 1 less per 5 Opinion lost this battle |
| Promoted Anyway | E | New | Rhetoric 1e: Behind: draw 2, gain 1 energy |
| Second Chance | E | New | Policy 1e: while Behind, your first card each turn costs 0 |
| Daddy Will Fix It | E | New | Rhetoric 1e: Support equal to the Opinion you lost last enemy turn |
| I Know You Are But What Am I | E | Rework | 1e (was 3e): this turn, push back what gets through |
| Damage Control | E | Keep | Set every enemy's mood. Exhaust |
| Daddy's Money | R | New | Pressure 2e: 20 Sway; costs 0 while Behind |

#### Bridges (6)

| Pillars | Card | R | Text |
|---|---|---|---|
| Trust Fund + Owed | Regifted | E | Pressure 1e: 4 Sway. Allowance 2. Owed; playing itself doesn't use up a point |
| Trust Fund + Owed | Expense It | E | Policy 1e: whenever an Owed card plays itself, Top Up a card in hand |
| Trust Fund + Failing Upward | Broke Again | E | Pressure 1e: 4 Sway, +4 per card in hand at 0 Allowance |
| Trust Fund + Failing Upward | Spoiled Brat | B | Pressure 1e: 4 Sway; Behind: Top Up every card in hand |
| Owed + Failing Upward | Write It Off | B | Pressure 1e: 5 Sway; Behind: 10. Owed |
| Owed + Failing Upward | Blame the Help | E | Rhetoric 0e: Behind: discard 2, draw 2 |

### 4.3 What the pool removes

**Built cards cut (20).** The burn identity: Clearance Sale, Bail Out, Executive Privilege, Legacy Admission, Dynasty,
Cash Burn, Family Foundation, Tax Shelter, Burn the Receipts, Born Into It, Scorched Earth, Spin Doctor, Friends in High
Places. Overlaps: Background Check and Call in a Favor (two more draw-pile tutors next to Special Order, Inside
Information and I Have All the Cards), Family Seat (I Know a Guy returns Rhetoric), That Was Supposed to Be Mine (takes
back from Exhaust, which no pillar fills now), Smooth Operator (pays off a receptive room, Faith Leader's), Smooth
Things Over (Apology Tour does it for 0e), Blank Cheque (second X card next to Black Card). `BurnEffect`,
`BurnAndPlayEffect` and the exhaust-trigger Policies go once nothing uses them.

### 4.4 Allies

Today's Nepo pool pays off exhausting cards, so almost all of it reworks. Most allies should touch Scry and the draw
pile, which every pillar uses. **Starting ally:** Inside Track (built) is the relic.

#### Every pillar (elite, Nepo Baby tag)

| Ally | Status | Effect |
|---|---|---|
| Tipster | New | Scry 1 more at turn start |
| Butler | Keep | First turn: take a card of your choice from the draw pile, no Hostility cost |
| Old Money | Keep | Every 3rd turn: the next non-Policy card resolves twice |
| Old Boys' Club | Rework | Was an exhaust payoff. The first card you return from the discard pile each turn costs 0 |
| Family Office | Keep | Turn start with no hostile enemy: 3 Support |

#### One pillar each (elite)

| Ally | Pillar | Status | Effect |
|---|---|---|---|
| Trustee | Trust Fund | Rework | The ally "Trust Fund", renamed (the keystone card takes that name). Cards hold up to 4 Allowance instead of 3 |
| Yacht Club | Owed | Rework | Was an exhaust payoff. Discard 3+ cards in a turn: gain 1 energy, once per turn |
| Sexton | Owed | Rework | Was an exhaust payoff. Each card discarded by an effect: 1 Support |
| Legacy Admission | Failing Upward | Rework | Was "take back from Exhaust". The first time you fall Behind each battle, draw 2 and gain 1 energy |

#### Boss (mixed; he has none today)

| Ally | Pillar | Effect | Cost |
|---|---|---|---|
| The Patriarch | Every | Scry 3 at turn start instead of 1 | The first card you play each turn costs 1 more |
| Family Fortune | Trust Fund | Allowance never drops below 1 | -10 max Credibility |
| Debt Collector | Owed | Owed cards also play when discarded at end of turn | Each battle starts with every enemy at +1 Hostility |
| Prenup | Failing Upward | The first time each battle the meter would hit the loss line, it stops short | Battles start with the meter 10% lower |

## 5. Counts

| Class | Starter (unique) | Reward pool | New | Rework | Cut |
|---|---|---|---|---|---|
| Faith Leader | 5 | 58 | 31 | 7 | 23 |
| Celebrity | 5 | 59 | 22 | 25 | 13 |
| Nepo Baby | 5 | 55 | 26 | 10 | 20 |

## 6. Open

- Conversion and the relic: as built, a converted enemy goes to Hostility 0 (neutral), so conversion never fires the
  relic; Fanatic only blocks Hostility gain, so calming a Fanatic below 0 later does. Keep that?
- Keystone rarity: Enhanced keystones show up often enough to commit; Rare ones make the pillar a lucky find. Pick one
  rule for all nine.
- Which enemies get the section 2.4 moves.
- Celebrity's fear needs an enemy-side threat: which moves block or halve Glamour gain, and on which enemies.
- Allowance upgrade rule: a higher cap, or the card starts topped up past 3? (The Trustee ally already raises the cap to 4.)
- Nepo Baby's fear ("being cut off") is proposed, not decided.
- `nepo-baby-class.md` still shows the 2026-11-21 pillars; update it once section 4 is approved.
