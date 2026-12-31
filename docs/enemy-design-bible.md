# Crookedile — Enemy Design Bible (v2, shared-meter model)

> **Kind:** Design · **Status:** Canonical · **Updated:** 2026-12-31
>
> **Summary:** The v2 shared-meter enemy model: enemies are conditions to manage, not HP bars to delete.
>
> **Source of truth:** this doc · **Related:** [`core-design.md`](core-design.md) · [`needs-detailing.md`](needs-detailing.md)

> Source: `crookedile_enemies.xlsx` (2026-07-08). Corrected to match locked core design: ONE shared Opinion Meter per room; enemies are conditions to manage, not HP bars to delete.
>
> **Session notes (2026-07-08):** Credibility (P2) is a META/campaign resource, not a battle loss axis — parked as a goal. Ward redesigned: consumable status, not untargetability (see Roles). Echo Chamber needs its own design pass. Target types (below) not finalized — free to redo.

## 1. Design Pillars

| # | Pillar | Detail | Status |
|---|--------|--------|--------|
| P1 | Win axis: the shared Opinion Meter | ONE meter per room. Player pushes it up (Sway); enemies push it down / block it. Fill it = win the room. Directional shields: enemies place up-block shields, player places down-block shields. | LOCKED (core design) |
| P2 | Loss axis: player Credibility | Player Credibility hits 0 = run over. Enemy attacks (Smears/Exposés/Red-tags) damage Credibility. Support = the block analog. | ~~LOCKED~~ → META resource, parked (2026-07-08) |
| P3 | Enemies are conditions, not HP bars | Not "killed." Managed: statused (Guilt), Silenced, state-flipped, converted (Fanatic), corrupted. Room ends when the METER fills. | LOCKED (core design) |
| P4 | Hostile / Receptive states + Echo Chamber | Per-enemy states modify behavior and card effectiveness. ECHO CHAMBER: if ALL enemies are Receptive, meter gains drop 25% and the meter decays. Keep ≥1 non-receptive enemy — managing the mix IS the game. | LOCKED (needs design pass on UI/holdout) |
| P5 | Role × Stance variety engine | 7 roles: Pusher, Shielder, Amplifier, Converter, Inflictor, Escalator, Protector. Variety from role combos + stances, not bespoke stat blocks. | LOCKED |
| P6 | One question per encounter | Each encounter composition asks one deck question — usually in the COMBO of roles, not a single enemy. | LOCKED |
| P7 | Every room has a clock | Meter decay, enemy ramp (Escalator), shield stacking, Credibility chip, deck pollution. No free turtling. | LOCKED |
| P8 | Readable intents (voice intents) | Telegraphed via the 21-glyph set. Conditional intents allowed ("Counter-Argues IF you play Rhetoric"). Constrained randomness in move pools. | LOCKED |
| P9 | Bosses = rigged rooms | Separate, untargetable rival candidates contest the same meter through committed bundles of 2–3 revealed moves. Rivals never count toward Echo Chamber or audience effects. Phases use Opinion, turns and audience changes. Incumbent = final boss. | LOCKED (core design §5) |
| P10 | Archetype asymmetry | Rate encounters vs Nepo Baby (burn / pull / replay, Hostility as his clock, rot-sensitive), Faith Leader (Guilt→Fanatic engine, Jaded escalator), Celebrity (Glamour / IOU: Debt bills land next turn). No encounter uniformly hard. | IN PROGRESS |
| P11 | Theme & act framing | Anthro Filipino animals + mythological creatures, Spiritfarer-adjacent painterly register. Wardrobe = class satire. Acts: Barangay → City → National (proposed). Metagame: 30-day campaign, Debate milestone boss. | LOCKED / PROPOSED |

## 2. Room Anatomy — shared meter model

| Element | What it is | Player interaction | Enemy interaction |
|---|---|---|---|
| Opinion Meter | Single shared per-room win track. Fill = win. | Sway pushes (Pressure cards), Fanatics following your attacks (Faith Leader), Glamour lifting it every round (Celebrity). | Pushers drag it down; Shielders block upward movement. |
| Directional shields | Blockers on the meter. Enemy shields block UP; player shields block DOWN. | Player places down-block shields (Support/Rhetoric tools); can strip enemy up-shields. | Shielder role places/refreshes up-shields. |
| Player Credibility | *(META resource — campaign layer, parked)* | Guard with Support; heal rarely. | Smear/Exposé/Red-tag moves chip it. Which roles carry Credibility attacks = D8. |
| Enemy states (Hostile/Receptive) | Per-enemy behavior modes. | Flip states via cards/statuses; MANAGE the mix — all-Receptive triggers Echo Chamber penalty. | Converters drag Receptives back to Hostile; some (Televangelist) weaponize Echo Chamber deliberately. |
| Statuses on enemies | Guilt (the pacify status; Shame and Doubt retired 2026-10-31), Silence, Devotion, Jaded, Hardened, Fanatic, Turncoat, Cover. | FL engine: stack Guilt to 3+Jaded → consume → Fanatic follows your attacks and defends while the buff lasts → reverts with Jaded. Jaded = permanent per-enemy escalator (anti-milking). | Hardened resists statuses; Protectors guard allies via Cover stacks. |
| The row | Ordered enemy positions. Adjacency matters (Praise). | Target selection, positional cards, enemy summons occupy slots. | Amplifier/Converter range limits (proposed D10), summon insertion (bosses). |
| Clocks | Anti-stall pressure. | Race or control. | Escalator ramps, meter decay, shield stacking, pollution, Credibility chip. |

## 3. Role Taxonomy + Targeting

| Role | Targets | Core moves | Counterplay | Notes / open questions |
|---|---|---|---|---|
| Pusher | The Meter (down) | Sway-down pushes; heavy variants telegraphed | Down-block shields; Silence; flip to Receptive weakens pushes | Baseline threat. Credibility-attack variant? (D8) |
| Shielder | The Meter (up-block shields) | Place/refresh up-shields; shield-stack ramp | Shield-strip cards; overwhelm with burst (Fanatic) | Shield HP vs count — D9, leaning count (code = count ✓) |
| Amplifier | Other enemies (buff) | +Sway to allies, +shield value, haste | Priority target: Silence or pacify first; positional range limits it | The Tita (gossip). Range = adjacent only? (D10) |
| Converter | Other enemies (states) | Drag Receptive → Hostile; strip player-applied statuses | Time your all-in around his cooldown; Silence | Also the anti-Echo-Chamber relief valve — deliberate tension! |
| Inflictor | Player deck / statuses | Inject Heckles (this battle only) into the deck or the discard pile, never Scandals: those are the player's own doing; player debuffs | Purge tools | Tabloid Reporter. |
| Escalator | Self | Ramp stacks (Airtime): +push, +resist | Race; or pacify early before stacks matter | The clock role. |
| Protector | Other enemies (guard) | **Cover stacks on allies (REDESIGNED 2026-07-08):** each stack absorbs the next hostility change or incoming debuff on the carrier, then is consumed. Ally stays targetable. | Burn the stacks with cheap effects; pacify/Silence the Protector so wards stop refreshing | Supersedes the old "untargetable, no redirect" lock; D11 (AoE bypass) is MOOT. |

### Player-side target types (NOT finalized — free to redesign)

| Code | Target type | Examples | Rules |
|---|---|---|---|
| MTR | The Meter | Pressure pushes, Fanatics following your attacks | No enemy selection. Blocked by enemy up-shields unless [pierce]. |
| ST | Single enemy | Insinuate Sins, Cast Out, Silence | Receptive enemies REMAIN legal targets; Jaded punishes milking (LOCKED). |
| POS | Positional (row-relative) | Praise (adjacency) | Row is ORDERED; enemies do not move (LOCKED). No player-side summons. |
| AOE | All enemies | Preach-type wide status | — |
| RND | Random enemy | (none yet) | D12: leaning NONE — deterministic fits debate-puzzle identity. |
| SLF | Self / player | Support, draw, burn, pull, skim, purge | — |
| SHD | Shields (meter objects) | Shield-strip | Shields as targetable objects distinct from enemies. |

## 4. Act 1 — Barangay Politics (encounter compositions)

Enemies are conditions → the QUESTION lives in the role combo. Every enemy push goes through Support (2026-10-30): no move ignores it, so shields always matter; heavy hits come from bigger numbers, not from bypassing defence. Every room has at least two enemies at the start, so the state mix (and the echo chamber) is always in play; an elite may open alone only when its own summons fill the row (The Dynast).

| ID | Slot | Encounter | Members (animal — roles — key moves & targets) | The Question | Clock | vs Nepo | vs Faith | vs Celeb |
|---|---|---|---|---|---|---|---|---|
| E01 | Easy | Tambay | 1x Askal — Pusher — Sway-down [MTR], light Smear + 2x Rat hangers-on (weak Pushers) | Push vs block on the meter? | Push +1 every 2 turns | Easy | Easy | Easy |
| E02 | Easy | Chismosa Pair | 2x Maya — Pusher + Amplifier — Tita-lite: one pushes, one buffs her | Do you see priority (buffer first)? | Amplified pushes stack | Easy | Easy | Easy |
| EL4 | Elite | Barangay Tanod | 1x Barangay Tanod — Pusher/Escalator — ramps while Hostile; flipping Receptive stops ramp + 1x Devotee (sings while Receptive; over-calming the room springs the echo chamber) | Do you use states, not just pushes? | +2 Conviction per Patrol while Hostile, from starting Hostility 3 (2026-12-15) | Hard | Med (his engine) | Med |
| E04 | Easy | Vlogger | 1x Parrot (a Philippine cockatoo, katala) — Inflictor — telegraphs big Heckle dump [deck], avoidable if answered + 2x Uwak live chat (small Support-piercing hits, Heckles) | Do you read voice intents? | Heckles accumulate if ignored | Easy | Med | Easy (fuel-ish) |
| N01 | Normal | Troll Farm | 4x Rat — all Pushers, weak — swarm math | Do you have wide answers (AoE status / wide flips)? | Each un-pacified rat = +1 push/turn | Hard (slots contested) | Med | Easy (Attention AoE) |
| N02 | Normal | The Tita | 1x Cat Tita — Amplifier/Converter + 1x Askal Pusher — Tita buffs AND drags Receptives back Hostile | Silence/pacify the engine or race the output? | Amplified pushes ramp | Med | Med | Med |
| N03 | Normal | Tabloid Reporter | 1x Musang — Inflictor/Escalator — builds Crowd Murmurs on himself (Rumor Mill 2, Front Page 3): every turn end costs 1 Opinion per stack, past Support, until he is Receptive. Front Page also puts 3 Heckles in the discard pile + 2x Uwak amplifiers (Heckles straight into the deck) | Can you win him over before the talk gets loud? | Stacks never fade, so the cost climbs each time he adds some | Hard | Hard | EASY (fuel!) |
| N04 | Normal | Fence-Sitters | 3x Butiki — Pushers with meter DECAY aura | Can you commit and close (tempo)? | Meter decays 15%/turn | Med | Hard (setup-heavy) | Easy |
| N05 | Normal | Bouncer & Handler | Bayawak Pusher/heavy Credibility hits + Ahas PROTECTOR warding him | Do you answer wards (burn stacks / pacify Protector)? | Bayawak Smears ramp | Med | Med | Hard |
| N06 | Normal | Radio Commentator | 1x Tandang — Shielder/Escalator — stacks up-shields + Airtime + 2x Rat spam callers | Can you strip shields or burst through? | Airtime +1/turn | Med | Easy (Fanatic burst) | Med |
| N07 | Late | The Press Scrum | 1x Musang + 1x Parrot + 1x Heckler — Inflictors — Crowd Murmurs, Heckles in the deck and the discard pile, and a Silence, from three sides | Can your deck work through junk now and more after a reshuffle? | Heckles pile up | Hard | Hard | Easy (fuel) |
| N08 | Late | The Price Hike | 2x Butiki around 1x Firebrand — meter decay + rilers — he riles the two beside him while the meter drains | Do you calm the middle, or close before it matters? | Meter decay; Hostility climbs | Med | Med | Med |
| N09 | Late | The Transport Strike | 1x Askal + 1x Tandang + 1x Bayawak — Pushers behind a Shielder — heavy pushes while up-shields stack | Can you break shields and block at the same time? | Shield stacks; Bayawak ramps | Med | Med | Hard |
| N10 | Late | The Homeowners' Meeting | 1x Loyal Partisan + 1x Maya Kumare + 1x Spin Doctor — Pusher, Amplifier, Shielder — she amplifies both neighbours | Which of the three do you stop first? | Amplified pushes stack | Med | Med | Med |
| N11 | Late | The Evening Procession | 1x Devotee + 1x The Bishop + 1x Loyal Partisan — Cleanser between two Pushers — he absolves the row of your statuses | Can you win without leaning on statuses? | Each cleanse undoes your setup | Med | Hard (statuses are her engine) | Easy |
| N12 | Late (Day 6) | Miting de Avance | 2x Loyal Partisan + 1x Firebrand + 1x Swing Voter — a full row of Pushers — the voter turns on you if neglected | Do you have wide answers left after a week? | Riled Partisans push 6 each | Hard | Med | Med |
| EL1 | Elite | The Televangelist | 1x Peacock (a Palawan peacock-pheasant) — Converter(inverted)/Shielder — pushes YOUR enemies Receptive to force Echo Chamber penalty on you | Manage the state MIX, not just flip everything friendly? | Echo Chamber decay while all-Receptive | Med | Hard (mirrors yours) | Med |
| EL2 | Elite | The Dynast | 1x Agila — Pusher/Amplifier + summons proxy allies — summons occupy row, warded | Handle summon pressure + wards? | New proxy every 3 turns | Hard (proxies refill the room faster than Calm can settle it) | Med | Med |
| EL3 | Elite | The Comment Section | 3x Uwak — Inflictors, CHAIN-adjacent — alternate Heckle floods + Smears | Purge/cycle through temporary pollution? | Heckle flood scales | Med | Hard | Easy |
| B01 | Boss | The Kagawad Machine | Rigged room: Shielder core + rotating Pusher adds; PHASE = room change swaps the add roster | Full exam: shields + priority + tempo | Room change every N turns | Med | Med | Med |
| B02 | Boss | The Debate (milestone) | Rival candidate (croc-adjacent?) contests the SAME meter — pushes it toward HIS side; audience enemies as conditions | Out-tempo a mirror who uses your win axis? | Meter is tug-of-war; stale after N turns | Med | Med | Med |
| B03 | Boss | The Network Executive | Gagamba — Inflictor/Shielder rigged room — News Cycle staleness + scheduled Primetime Exposé Credibility nukes | Burst windows + Credibility survival | Gains halve every 4 turns (stacking) | Med | Med | Hard |

All Draft status. "Late" rooms are Normal rooms for Days 5–6, with 150 to 170 Opinion to fill instead of 120 *(added
2026-12-24; the class ratings are estimates)*. The day each fight can appear is in
[`campaign-encounters.md`](campaign-encounters.md) §5.

**Every enemy push doubled on 2026-12-24,** except those of The Incumbent and the four enemies in his crowd (Loyal
Partisan, Swing Voter, Tandang, Devotee). The numbers in §8 are the doubled ones. His own attacks and Denial went to 2.5×
on 2026-12-28 ([`boss-brain.md`](boss-brain.md)); his crowd stayed.

**Each stance has a job *(2026-12-28)*.** The stance picks the move list, so what an enemy does changes with its mood:

| Stance | Job | Moves |
|---|---|---|
| Neutral | Protects the room, and hits about half as hard as when hostile | Bar the Door (Bayawak: 8 Denial), Human Shield and Coil (Ahas: Cover on its neighbours), On Message (Spin Doctor, The Fixer, Barangay Tanod: neighbours can't be made receptive on your next turn) |
| Hostile | Hits about twice as hard as when neutral, and heckles | Booing (Sway 4 and a Heckle: Curious Student, Devotee, Heckler, Loyal Partisan, Maya, Maya Kumare, Rat, Swing Voter, Tandang), Babble (Butiki), Pile On (Uwak: 2 Heckles). Two talk back (Disagreeable): Tsk Tsk (Maya Kumare), Smear Campaign (Spin Doctor) |
| Receptive | Means well: calms itself and riles everyone who isn't receptive | Dumb Question ([`faith-leader-class.md`](faith-leader-class.md), The enemy brake). Three back you up (Agreeable): Nod (Butiki), Like and Subscribe (Parrot), Wag (Askal). Three ask a Reasonable Question: Curious Student, Musang, Spin Doctor. Eleven help in a way that backfires, and two are Off-Putting (below) |

Riling a guard drops its protection at the price of its attacks. **Loyal Partisan is the die-hard**: he starts hostile, and
his Unhinged Rant Soothes his neighbours by 2, so leaving him angry warms the room to you while he hits and heckles.
Firebrand doesn't heckle: several of him already rile each other. Moves that both stances used have a "Neutral" copy at
about half the push (Sermon of Shame, Testify!, Old Money, Flip-Flop, Tsk Tsk, Hindi Ako Naniniwala, Gotcha, On Air, Quote Tweet).

**Enemies answer what you say *(2026-12-31)*.** Two statuses work like thorns on the meter. They answer each card that
raises Opinion, whoever it was aimed at, and once a card however many enemies it hit. A replayed card is answered again.

| Status | Size | What it does | Stops when |
|---|---|---|---|
| Agreeable | 1 | Adds 1 Opinion on top of the card | The enemy isn't receptive, or the room is an echo chamber |
| Disagreeable | 2 | Costs you 2 Opinion. Support blocks it, and it strips no Glamour | The enemy is receptive |

Both last the battle, and using the move again keeps the size instead of adding to it. The size is the move's stack count.
Agreeable makes a mixed room pay: win over the ones who back you up and leave someone else unconvinced. Tsk Tsk pays for
its status with 4 less Sway (6, was 10), and Smear Campaign with its 4 Denial. The four enemies in The Incumbent's crowd
have neither, so that fight's tuning stands.

**Reasonable Question *(2026-12-31)*.** A receptive enemy asks something fair: "And how will you pay for all that?" You
gain 2 Conviction for your next turn and lose 3 Opinion, which Support blocks. The Conviction is the point and the
Opinion is its price, so the price stays below what two Swaying cards win back. It goes to the enemies who ask questions
for a living or argue one through, and it took Dumb Question's place on Curious Student and Musang.

**Help that backfires *(2026-12-31)*.** A receptive enemy means well and gets in your way. Eleven who used to do nothing
now do one of these. Each costs you a little, so it stays below what an enemy does on purpose when neutral (Bayawak: 8
Denial) and winning someone over still pays.

| Backfire | Moves |
|---|---|
| Talks over you: 3 Denial (Rat 2), which blocks your pushes next turn | Shed (Ahas), Nap in the Doorway (Bayawak), Repeat It Wrong (Maya), Change the Topic (Maya Kumare), Off the Record (Musang), Spam the Hearts (Rat), Rephrase You (Spin Doctor) |
| Picks a fight for you: Aggravate 3 on a random enemy who isn't receptive | Argue in the Replies (Uwak), Push Them Back (Barangay Tanod) |
| Drowns the others out, so they shout louder: 1 Conviction to its neighbours | Shout Them Down (Heckler), Drown Them Out (Firebrand) |

**Off-Putting** is a status, on Maya and Firebrand from the start of the fight. While its owner is receptive, a random
enemy who isn't becomes Hardened as each enemy turn ends, so you can't win that one over on your next turn. Its stacks are
how many it hardens. With one other enemy in the room it always picks that one: win the other over first.

The Incumbent's crowd still has quiet turns, so that fight's tuning stands. So do Proxy Candidate and The Fixer. Aling
Corazon, Bro Milagroso and Doña Agila are Hardened for good and never use their receptive moves.

## 5. Hostile/Receptive Mix — the group-fight system

v1 wrongly modeled per-enemy Opinion ripple links. Actual system: the group puzzle is the STATE MIX under the Echo Chamber rule.

| Dynamic | How it works | Puzzle created | Enemies that exploit it |
|---|---|---|---|
| Echo Chamber penalty | All Receptive → meter gains -25% + decay. You WANT a managed mix. | Anti-snowball: the "winning" state is a trap. Deciding WHO stays Hostile (weakest pusher) is the skill. | Televangelist force-feeds Receptives; converters removing Hostiles can accidentally trigger it. |
| Hostile ramps | Some escalate while Hostile (Tanod). | Flip the ramping ones, keep a harmless one Hostile as "designated holdout." | Escalator-Pushers. |
| Receptive vulnerabilities | Receptives take amplified statuses / enable payoffs, but count toward Echo Chamber. | Milking tension — Jaded escalates per-enemy to cap it. | FL target-milking (Jaded exists for this). |
| Converter tension | Enemy Converters drag Receptives back Hostile — HURTS their Echo Chamber defense, HELPS you avoid the penalty. | Sometimes you LET the Converter act. When to Silence him vs use him. | The Tita, Televangelist counterplay. |
| Protector wards | Cover stacks absorb hostility shifts / debuffs on allies. | Burn stacks vs remove Protector; composition ordering. | Handler (N05), Dynast proxies. |
| Row adjacency | Ordered row; adjacency cards (Praise); summons pick slots. | Positional value; Amplifier range limits (proposed D10). | Comment Section (chain-adjacent), Dynast proxy insertion. |

### Design rules (v2)
- **R1** Every encounter has at least one "safe holdout" candidate (low-threat enemy you can afford to leave Hostile) OR deliberately denies one (elite/boss pressure).
- **R2** Echo Chamber UI: show the penalty state loudly BEFORE triggering (warning at all-but-one Receptive). The state itself shows since 2026-12-28 (a heckling gallery and a meter tag, `core-design.md` §4); the warning before it is still open.
- **R3** ~~Protector: ward untargetable by ST~~ → superseded by Cover-stacks redesign.
- **R4** Row is ordered; enemies never reposition (v1). Only enemies summon (no player-side summons).
- **R5** No random-target player cards in v1 (pending D12) — deterministic debate-puzzle identity.
- **R6** Receptive enemies stay legal targets; Jaded is the anti-milking valve, not targeting rules.

## 6. Voice Intents — 21-glyph mapping

| Intent category | Player label | Meaning | Example moves | Conditional? | Code mapping (EnemyMoveType) |
|---|---|---|---|---|---|
| Push (meter) | Condemn | Sways the meter down by shown amount | Rally the Base, Block Walk | No | Attack / DebuffAttack |
| Shield (meter) | Rebuke | Places/refreshes up-block shields | Stonewall, Talking Points | No | DefendOpinion |
| Smear (Credibility) | — | Damages player Credibility | Callout, Exposé, Red-tag | No | *(meta layer, parked)* |
| Buff (ally) | Rally | Amplifies an ally (show WHO via row arrow) | Chika, Endorsement | No | RileOthers / Buff |
| Convert (state) | Win Back | Drags a Receptive back to Hostile (show WHO) | Sermon, Guilt Trip | No | RileOthers + AnyAllyReceptive |
| Inflict (deck) | Disrupt | Injects Heckles into the deck, or the discard pile (Front Page) | Fake News, Front Page | No | Debuff + AddCardToDeckEffect or AddCardToDiscardEffect |
| Ramp (self) | Rally | Escalator stack incoming | Airtime, Rumor Mill (Crowd Murmurs) | No | Buff + turn-gated condition |
| Ward (guard) | Cover | Covers an ally (Cover stacks) | Human Shield | No | **Ward = 10** (built) |
| Counter (conditional) | Counter | Punishes IF player does X this turn | "Counter-Argue if Rhetoric played" | YES | **Counter = 11** (built; fizzles to idle) |
| Threshold (conditional) | (any) | Triggers at meter % / turn count | Phase/room changes, Padrino wake | YES | **OpinionAtOrAbove/Below conditions** (built) |
| Unknown (?) | — | Hidden intent proposal | — | Not used by boss debates: all rival moves reveal before player input | not built |

Pattern rules: audience move pools use constraints (no repeat x2 unless scripted; threshold/room-change moves override pool). Bosses use a Behaviour Designer planning subtree selecting named, cooldown-controlled bundles of two or three existing move assets. Reveal the whole ordered bundle and its selected audience targets before player input. Boss execution precedes both audience passes. See [core design §5](core-design.md#5-enemies--voice-intents) for the runtime and authoring rules.

## 7. Open Decisions (v2)

| # | Decision | Options | Leaning | Blocks |
|---|---|---|---|---|
| D8 | Which roles carry Credibility attacks? | (a) Pusher variants only (b) any role can carry a Smear move (c) dedicated 8th role | (b) — moves, not roles | Enemy kit writing *(meta layer, parked)* |
| D9 | Shield model: HP vs count | (a) shields have HP (b) discrete charges stripped 1/card | (b) count — code already does this | Shielder kits, shield-strip cards |
| D10 | Amplifier/Converter range | (a) global (b) adjacent-only | (b) adjacent-only — makes row order matter | Row/positional design |
| D11 | ~~AoE bypass Protector wards?~~ | — | MOOT — ward redesigned to consumable stacks | — |
| D12 | Random-target cards allowed? | (a) none (b) commons-only | (a) none for v1 | Card audit |
| D13 | Heckle exit rule | (a) exhaust on draw/play (b) end-of-encounter purge | TBD | Inflictor tuning, EL3 |
| D14 | Credibility recovery economy | Rest slots? Cards? Post-room partial? | TBD — campaign-layer pass *(parked with Credibility)* | Difficulty tuning |
| D15 | Numbers pass | Meter size, push values, shield counts, status thresholds | AFTER kits + targeting locked | Everything downstream |
| D16 | Boss 2 "The Debate" tug-of-war | Rival pushes same meter negative vs own meter | Tug-of-war — same meter, purest mirror | B02 design |
| D23 | Do player summons/allies count as non-Receptive presences for the Echo Chamber check? | — | **Moot (2026-10-03):** player-side summoning is cut (`nepo-baby-class.md`). Only enemies count. | — |
| D24 | Elite rewards system | Endorsement relics (His Flock Follows, Borrowed Machinery) vs rare cards vs campaign resource | Leaning endorsement relics (Allies in code) | Elite rewards |

**R7 (RULING, LOCKED):** Converter actions consume the enemy's full turn. The N02 judo line depends on it; converting is a real tempo cost for enemies too.

## 8. Encounter Specs

Merged from the xlsx "Encounter Specs" sheet (2026-09-29). Provisional baseline: Meter 100, ~3 cards/turn; every number is a tuning stake (D15). The sheet's Credibility figures predate the 2026-07-08 ruling: **Smear moves hit the Opinion Meter directly, bypassing Support** (pushes go through Support; smears don't), until Credibility returns as a battle axis.

### N02 — "Merienda at Aling Corazon's" (Normal, mid-Act 1)

Question: silence the engine, race the output, or use the engine against itself? Clock: Chika compounding — turn 6+ pushes outpace most decks. Meter 125 *(2026-12-24, was 140, so racing her is a real option)*. Cast: Cat Tita (Amplifier/Converter) + 2x Askal (Pushers).

**Aling Corazon — Cat Tita — Amplifier/Converter.** Starts Hostile. Hardened 1 (first status each turn resisted). Never pushes the meter herself. While Receptive: no Chika; Guilt Trip 50%.

| Move | Intent | Targets | Effect | Pattern rule |
|---|---|---|---|---|
| Chika | Buff (ally arrow) | Adjacent Askal | Target gains +2 Push permanently | Default; alternates targets |
| Guilt Trip | Convert | One Receptive ally | Drag back to Hostile. Full turn (R7) | Only if an ally is Receptive; overrides Chika |
| Mano Po | Smear | Player | 12 | Only if both Askals are Receptive (cornered move) |

**Askal x2 — dogs — Pushers.** Start Hostile, Push 8. While Receptive: Wag (Agreeable, §4) — one won over adds to your cards while the other holds out, but Guilt Trip re-drags.

| Move | Intent | Targets | Effect | Pattern rule |
|---|---|---|---|---|
| Bark It Down | Push | Meter | -8 (+Chika stacks) | 2 of every 3 turns |
| Nip | Smear | Player | 6 | Every 3rd turn |

Three lines, all must stay viable: (1) DECAPITATE — flip the Tita through Hardened; dogs trivialize. (2) RACE — out-push the amplified dogs; fails for setup decks past T6. (3) JUDO — flip both dogs and LET Guilt Trip fire; every convert turn is a turn without pushes (depends on R7). Ratings: Nepo Med · Faith Med-Hard · Celebrity Easy-Med.

### EL1 — "The Televangelist" (Elite) — hijacks the Echo Chamber

Question: can you fight someone forcing you to "win"? Clock: every all-Receptive turn → meter -8 and he gains a shield. Cast: Bro. Milagroso, Peacock (a Palawan peacock-pheasant; inverted Converter/Shielder, Hardened 2 — convertible but expensive) + 2x Devotee doves.

Scripted opener: turn 1 is always Anointing — both Devotees flip Receptive, so you start one step from the penalty.

| Move | Intent | Targets | Effect | Pattern rule |
|---|---|---|---|---|
| Anointing | Convert (mass, inverted) | All allies | Force all allies Receptive | T1 scripted; recast whenever ≥1 ally is Hostile; max every other turn |
| Pass the Plate | Shield | Meter | +3 Support, +4 per Receptive ally *(2026-12-15, was +2 and +1)* | Default when allies are Receptive |
| Sermon of Shame | Smear | Player | 28 *(2026-12-24, was 14)* | Only while both Devotees are receptive (built: every other enemy receptive); weighted twice in his hostile and neutral pools (2026-12-15), so a calm flock is punished for every class |
| Testify! | Push | Meter | -20 *(2026-12-24, was -10)* | Filler |

**Devotee x2 — Luzon bleeding-heart doves.** Push 3. While Receptive they sing — harmless-looking, but they feed Pass the Plate and the penalty. The trap is that they look solved.

Puzzle: keep ≥1 Devotee Hostile on purpose, or use removal. Reward proposal: "His Flock Follows" — the first enemy you flip each room stays Receptive permanently. Ratings: Nepo Med · Faith Hard · Celebrity Med.

### EL2 — "The Dynast" (Elite) — hijacks the row

Question: can you fight for physical space? Clock: a new Proxy whenever she picks the summon (any turn, *2026-12-12*); 3+ proxies snowball. Opens with one Proxy beside her. Cast: Doña Agila, Eagle (Amplifier/Protector/Summoner, Hardened 1, centre slot).

| Move | Intent | Targets | Effect | Pattern rule |
|---|---|---|---|---|
| Anak, Halika | Summon | Slot adjacent to her | Proxy Candidate enters | Any turn, max 4 proxies (5-enemy cap); weighted twice in her hostile and neutral pools (2026-12-15) |
| Under Her Wing (was Wing Ward) | Cover | Adjacent proxies | 2 Cover stacks *(2026-12-15, was 1)* | Whenever a new proxy lands |
| Family Name | Buff | All proxies | +1 Push each | With 3+ proxies |
| Talon Memo | Smear | Player | 28 *(2026-12-24, was 14)*; her filler Old Money pushes 14 (was 7) | Only with 2+ proxies |
| Disowned | Eject | One Receptive proxy | Removes a converted proxy, freeing the slot | Replaces Anak, Halika when a Receptive proxy holds a slot she wants |

**Proxy Candidate (fledgling).** Push 10 hostile *(2026-12-24, was 5)*, 4 neutral *(2026-12-24, was 2)*, fragile, no resistances. Converted proxies stay in their slot and give +2 meter/turn to you until Disowned ejects them. Wards cover adjacent slots only (D10). Reward proposal: "Borrowed Machinery" — once per room, summon a free Proxy. *(Conflicts with no player-side summoning; needs a new reward.)* Ratings: Nepo Hard-but-fair · Faith Med · Celebrity Med-Hard.
