# Faith Leader: relic, pillars and card list

> **Kind:** Design · **Status:** Canonical · **Updated:** 2026-12-31
>
> **Summary:** The Faith Leader's approved card list: The Deacon relic (an enemy turning receptive takes 3 Sway; a new Fanatic is max receptive; Guilt doubles her Soothes), pillars Congregation (calm room), Inquisition (Guilt to conversion) and Martyr (Fanatics in a hostile room), with her starter, reward pool, cuts, enemy brake and allies.
>
> **Source of truth:** this doc for her card list; class rules and the Guilt / Fanatic engine in [`core-design.md`](core-design.md) §7 · **Related:** [`allies.md`](allies.md) · [`enemy-design-bible.md`](enemy-design-bible.md)

Card tables: **Status** is Keep (as built), Rework (asset and GUID stay, text changes), New (no asset yet), Move
(changes pillar or leaves the starter). Rarity B = Basic, E = Enhanced, R = Rare; **K** marks the pillar's keystone.
Numbers are placeholders, tuned in playtests. Shared rules and the system changes behind these lists:
[`core-design.md`](core-design.md) §7.

**Fanatics and the relic (decided 2026-12-11):** gaining a Fanatic stack puts the enemy at max receptive (its minimum
Hostility), however it was made: Gospel's conversion, God's Chosen or The World Is Against Us. So every new Fanatic fires
the relic. When the last stack runs out it reverts to neutral (Hostility 0) and gains Jaded,
unless an upgraded Gospel is in play. Gospel is still the only
passive conversion: without it Guilt just stacks (and doubles your Soothes). Fanatics count toward the echo chamber.

**Guilt is a conversion tool, not a defence (2026-12-11).** Your Soothes on a guilty enemy are
doubled (`FaithLeaderConfig.GuiltSootheMultiplier`), so Guilt sets up the flip to receptive and the conversion.

**Relic: The Deacon** (her starting ally; see section 2.5): whenever an enemy turns receptive, deal it 3 Sway. Fires every time.

**Fear:** not being able to convert. In the base class that means enemies she can't win over: Hardened enemies that
never turn receptive, and rooms whose enemies Aggravate each other faster than she can calm them. In Inquisition it is
the literal conversion: Jaded stacks pushing the threshold out of reach.

## Starter (10)

| Card | Qty | Status | Text |
|---|---|---|---|
| Pressure | 4 | Keep | B Pressure 1e: 5 Sway |
| Support | 3 | Keep | B Rhetoric 1e: 4 Support |
| Common Ground | 1 | New | B Rhetoric 2e: Soothe 3. If the target was hostile, Soothe 1 its neighbours. Gain 4 Support. 4 Sway |
| Stir the Flock | 1 | Keep | B Rhetoric 1e: draw 2, Soothe 2 all enemies |
| Call Out Sin | 1 | New | B Pressure 1e: 4 Sway, Aggravate 3. Her hostility card |

Turn 1 shows the relic: Common Ground flips a starting enemy (2 to -1) and the relic pays 3 Sway. Call Out Sin
teaches the loop: anger an enemy, calm it again, get paid again. Guilt and Traitor to the Cause move to Inquisition;
Shepherd's Joy moves to the reward pool (it is Basic, not a starter card).

## Reward pool (69 cards)

Trimmed 2026-12-08 from about 93 candidates. Rules used: one card per job inside a pillar; when a new idea and a built
card do the same job, the built asset takes the new text (its GUID and references stay); a calm that leaves the enemy at
0 (neutral) loses to one that makes it receptive, because only the second fires the relic.

Each pillar scales on its own count, so a deck's attacks show which pillar it chose: **Congregation** counts receptive
enemies and flips, **Inquisition** counts Guilt and Fanatics, **Martyr** counts hostile enemies and the Opinion she has
lost.

**Basics are the bulk of what a run is offered** *(2026-12-31)*: Confessional, Retribution and Wrath and
Mercy moved down from Enhanced, and Bowed Heads and Turn the Other Cheek are new. Rarity is rolled before the card, so
the share of Basics comes from the reward odds (`campaign-encounters.md` §10); more Basics only add variety.

### Core (15): calm and Sway for any pillar

| Card | R | Status | Text |
|---|---|---|---|
| Kind Word | B | New | Rhetoric 0e: Soothe 2, 2 Sway. Exhaust. *Upgraded: no Exhaust* |
| Laying On of Hands | B | New | Rhetoric 1e: Soothe 3, 3 Sway. If the target turns receptive, draw 1 |
| Peace Be With You | B | New | Rhetoric 1e: Soothe 3 the target and 1 its neighbours, 3 Sway (S7) |
| Absolve Sins | E | Rework | Pressure 1e: 5 Sway; set the target's Hostility to -1. Takes the "Meet Them Halfway" idea: today it stops at 0, which never fires the relic |
| Sanctuary | E | New | Policy 2e: whenever an enemy turns hostile, Soothe it 1. Answers the enemy brake |
| Calm the Storm | R | New | Rhetoric 2e, Exhaust: every hostile enemy goes to -1 |
| Play Favorites | B | Keep | Aggravate one enemy, Soothe another: the relic loop in one card |
| Parable | B | New | Pressure 1e: 6 Sway; if the target is receptive, 9 |
| Testimony | B | New | Pressure 2e: 8 Sway, Soothe 2. The ally of the same name becomes Witness (Allies below) |
| Preach | E | Keep | Pressure 1e: 8 Sway, draw 1. Upgraded: 11 Sway |
| Welcome Home | E | New | Pressure 1e: 6 Sway; if the target turned receptive this turn, 12 |
| Revival Meeting | E | New | Pressure 2e: 4 Sway to every enemy |
| Impenetrable Belief | E | Keep | 7 Support now, 10 next turn |
| Shepherd's Joy | B | Move | Out of the starter: this turn, whenever an enemy turns receptive, 3 Support |
| I am speaking | E | Keep | Silence an enemy. Also stops an enemy's ally-aggravate move |

### Congregation (12): calm room, outrun the echo chamber

| Card | R | Status | Text |
|---|---|---|---|
| **Tithe** (K) | E | Rework | Policy 1e: while the echo chamber is active, gain 1 energy at turn start (upgraded 2) |
| Full Pews | E | New | Policy 1e: while every enemy is receptive, draw 1 extra card at turn start |
| Fruits of Conversion | E | Keep | Policy 2e: whenever an enemy turns receptive, 5 Sway (stacks with the relic) |
| Sunday Service | E | Rework | Was the card "Congregation" (name clashes with the pillar). Next turn: Soothe 3, gain 2 energy |
| Altar Call | B | Keep | Rhetoric 1e: Soothe 3, 2 Sway; energy if the condition holds |
| Pass the Peace | B | New | Pressure 1e: 4 Sway to each receptive enemy |
| Psalm | B | New | Pressure 1e: 5 Sway; +2 for the rest of the battle each time an enemy turns receptive (counter on the badge slot, S1) |
| Bowed Heads | B | New *(2026-12-31)* | Rhetoric 1e: 4 Support, +2 per receptive enemy. Upgraded: 5, +3 |
| Choir Practice | E | New | Pressure 1e: 4 Sway twice; three times while the echo chamber is active |
| United Faith | E | Keep | Pressure 2e: if every enemy is receptive, 20 Sway |
| Choir of Angels | R | New | Policy 3e: whenever an enemy turns receptive, gain 1 energy (once per turn) |
| Word of God | R | New | Pressure 3e: 14 Sway (upgraded 18); costs 1 less per receptive enemy. Was 25 (32) until 2026-12-24 |

### Inquisition (19): Guilt to conversion

| Card | R | Status | Text |
|---|---|---|---|
| **Gospel** (K) | E | Keep | Policy 1e: conversion is on (3 Guilt, plus Jaded, makes a Fanatic for 2 turns; extra Guilt makes it follow harder, not longer). *Upgraded: still 1e, and Fanatics that run out gain no Jaded* |
| Guilt | B | Move | Out of the starter. Rhetoric 0e: 1 Guilt |
| Sow Discord | B | Rework | Pressure 1e: 4 Sway, 1 Guilt; if the target already had Guilt, 4 more Sway. Takes the "Brand of Shame" idea |
| Penitence | B | New | Rhetoric 1e: 2 Guilt; the target's Guilt does not drain next turn (S9) |
| Interrogation | B | New | Pressure 1e: 5 Sway, +3 per Guilt on the target |
| Public Penance | B | Keep | 4 Sway per guilty enemy |
| Searching Souls | B | Keep | Draw 1 per guilty enemy |
| Original Sin | E | New | Rhetoric 1e: move all Guilt on every enemy onto the target (S9 gather), then 2 more Guilt |
| Whispers in the Pews | E | New | Rhetoric 1e: each guilty enemy gives 1 Guilt to its neighbours (S9 spread) |
| Have you no Shame | E | Keep | Policy: whenever Hostility changes, 1 Guilt |
| God's Chosen | E | Keep | 1e: make a receptive enemy a Fanatic for 2 turns (also a Congregation bridge) |
| Lead the Charge | E | Rework | Pressure 1e: 6 Sway; each Fanatic follows this attack twice. Takes the "Zealous Assault" idea |
| Hallelujah | E | Keep | 2e (1e upgraded), 1 less per conversion this turn: Fanatics +2 Strength, +1 Fanatic, whatever the room |
| Baptism by Fire | E | New *(2026-12-28)* | Rhetoric 1e: this turn, enemies you Convert gain 2 more Fanatic. Upgraded: 0e. The one-turn version of Zealotry |
| Zealotry | H | Keep | Policy 2e (1e upgraded), 1 less per conversion this turn: conversions grant 2 extra Fanatic stacks. A Hidden Rare since 2026-12-28 |
| Burning Conviction | R | New | Pressure 2e: 8 Sway to each guilty enemy, then remove their Guilt. Damage now or conversion later |
| Door to Door | B | New *(2026-12-29)* | Pressure 1e: 4 Sway (6 upgraded); a target with Guilt becomes a Fanatic for 2 turns. Needs no Gospel |
| Spread the Word | E | New *(2026-12-29)* | Rhetoric 1e (0e upgraded): each Fanatic gives 3 Guilt to its neighbours, enough to convert one with no Jaded |
| Keep the Faith | E | New *(2026-12-29)* | Rhetoric 1e (0e upgraded): Fanatics gain 1 Fanatic; draw 1 per Fanatic |

### Martyr (14): Fanatics thrive in a hostile room (Inquisition's extension)

| Card | R | Status | Text |
|---|---|---|---|
| **Martyrdom** (K) | E | New | Policy 2e (1e upgraded): make a random enemy a Fanatic for 2 turns; each Fanatic's follow push gains 1 per hostile enemy |
| Righteous Fury | B | New | Pressure 1e: 4 Sway, +2 per hostile enemy |
| Sacrificial Lamb | E | Keep | 10 Sway, Aggravate 10 |
| Sermon | E | Rework | 1e *(2026-12-24, was 2e)*: 5 Sway, Aggravate all 5. Upgraded: 8 Sway |
| Retribution | B | Rework | Pressure 1e: 6 Sway; 12 if you lost Opinion last enemy turn. Takes the "Persecuted Voice" idea |
| Blessed are the Persecuted | E | Keep | This turn, whenever Hostility rises, 5 Sway |
| Cast the First Stone | E | New | Pressure 1e: Aggravate the target 2; every Fanatic follows now |
| The World Is Against Us | R | Keep | 2e (1e upgraded), 1 less per conversion this turn: make any enemy a Fanatic for 2 turns |
| Us vs Them | R | Keep | Policy 1e (0e upgraded): Fanatics push 2 harder; while hostile enemies outnumber receptive ones, enemies don't gain Jaded |
| Crown of Thorns | R | New | Pressure 2e: lose 6 Opinion (ignores Support), deal 20 Sway |
| Us or Nothing | R | New *(2026-12-29)* | Rhetoric 1e (0e upgraded): if hostile enemies outnumber receptive ones, every non-hostile enemy becomes a Fanatic for 2 turns. Exhaust |
| Holy Wrath | B | New *(2026-12-29)* | Pressure 1e: 5 Sway (7 upgraded); this turn Fanatics push 2 (3) harder |
| Last Rites | E | New *(2026-12-29)* | Policy 1e: when a Fanatic runs out, 8 Sway (12 upgraded) |
| Turn the Other Cheek | B | New *(2026-12-31)* | Rhetoric 1e: 5 Support; 3 more if you lost Opinion last enemy turn. Upgraded: 7, and 4 more |

### Bridges (9)

| Pillars | Card | R | Text |
|---|---|---|---|
| Congregation + Inquisition | Confessional | B | Pressure 1e: 5 Sway; if the target is receptive, 2 Guilt |
| Congregation + Inquisition | Altar of Penance | E | Policy 1e: whenever a guilty enemy turns receptive, 4 Sway |
| Inquisition + Martyr | Holy War | E | Pressure 2e: 6 Sway, +3 per Fanatic and +3 per hostile enemy |
| Inquisition + Martyr | Sinners in the Hands | B | Pressure 1e: 5 Sway; if the target is hostile, 2 Guilt |
| Inquisition + Martyr | Fervor | E | Policy 1e: Fanatics push 3 (4 upgraded) harder |
| Inquisition + Martyr | Mass Rally | R | Pressure 1e: Fanatics push twice (3 times upgraded) |
| Martyr + Congregation | Wrath and Mercy | B | Pressure 1e: 6 Sway, Aggravate 4; next turn, Soothe the target 5 |
| Martyr + Congregation | Repentance | B | Rhetoric 1e: Soothe 3; if the target was hostile, 6 Sway |
| Martyr + Congregation | Prodigal Return | R | Policy 2e: whenever an enemy turns receptive after being hostile this turn, draw 1 and gain 1 energy |

## What the trim removed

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

## The enemy brake

Her calming has no per-battle limit; enemies push back. Moves cast from any stance (system change S10, [`core-design.md`](core-design.md) §7):

- **Dumb Question** (a receptive enemy): Soothe itself 1 and Aggravate each enemy that isn't receptive 2 *(2026-12-28, was neutral enemies only)*. In an echo chamber it riles nobody.
- **Peer Pressure** (a hostile enemy): Aggravate each receptive enemy 2.
- **Heckler's Cue** (a neutral enemy): Aggravate a random other enemy 3.

Eleven enemies, each cast by the one whose character it fits. Curious Student and Musang ask a Reasonable Question
instead since 2026-12-31 ([`enemy-design-bible.md`](enemy-design-bible.md) §4):

| Move | Enemies | Why |
|---|---|---|
| Dumb Question | Swing Voter, Parrot, Butiki, Devotee, Maya, Maya Kumare, Rat, Uwak | Agreeable but clueless; the question stirs up everyone still undecided |
| Peer Pressure | The Bishop, Tandang | A rival pulpit and the radio loudmouth shame the converts |
| Heckler's Cue | Heckler, Maya Kumare, Rat | Heckling, gossip and spam calls set someone else off |

Uwak and Firebrand stay out: Uwak already floods Heckles, and Firebrand has Rally and Provoke.

## Allies

Today every Faith Leader ally pays off conversion, so only Inquisition decks are rewarded. Under the new shape most of
her allies pay off the **relic's event, an enemy turning receptive**, which every pillar produces; a few serve one
pillar each. Ally rules from [`allies.md`](allies.md) still apply (tunable numbers, elites pure, bosses may carry a
cost). Its "no repeatable Hostility reduction from allies" rule has a Faith Leader exception (decided 2026-12-08): her
allies may calm once per battle or pay off calming, but never calm every turn.

**Starting ally.** **The Deacon** keeps its asset and takes the relic text (whenever an enemy turns receptive, deal it
3 Sway). That settles the relic's name. His old effect (+1 energy on your first turn) moves to a new shared elite ally
or is dropped.

### Every pillar (elite, Faith Leader tag)

| Ally | Status | Effect |
|---|---|---|
| Devout Believer | New | The relic deals 2 more Sway |
| Church Mother | New | Battle start: Soothe 3 the most hostile enemy (the relic can fire on turn 1) |
| Good Samaritan | New | The first time an enemy turns receptive each turn, draw 1 |
| Prayer Warrior | New | Each time an enemy turns receptive, gain 2 Support |
| Altar Call | Move | Shared today (an enemy turns receptive: +1 Conviction this turn); takes the Faith Leader tag |
| Collection Plate | Rework | Was "each conversion: 3 Support". Each enemy that turns receptive earns 1,000 Funds, paid at battle end (shapes the map) |

### One pillar each (elite)

| Ally | Pillar | Status | Effect |
|---|---|---|---|
| Choir Director | Congregation | Rework | Was a Fanatic Conviction bonus. While every enemy is receptive, +1 Conviction at your turn start |
| Prayer Circle | Inquisition | Keep | Battle start: a random hostile enemy gains 1 Guilt |
| Witness | Inquisition | Rework | The ally "Testimony", renamed (a new card takes that name). Each conversion raises Opinion by 3 |
| Street Preacher | Martyr | New | Turn start: +1 Conviction per hostile enemy, up to 3 |

### Boss (mixed)

| Ally | Pillar | Status | Effect | Cost |
|---|---|---|---|---|
| Archbishop | Every | New | The relic fires twice | Your Soothe amounts are 1 lower |
| Missionary | Every | New | +1 energy each turn while at least one enemy is receptive | Each battle starts with every enemy at +1 Hostility |
| Megachurch Board | Inquisition | Keep | Gospel is in play every battle | Guilt cards cost +1 |
| Revival Tent | Inquisition | Keep | The first conversion each battle needs no conversion Policy | none |
| Firebrand Preacher | Martyr | Keep | Fanatics push +3 | A disillusioned Fanatic goes to +3 Hostility |
| Tithe Collector | Congregation | Rework | Was "+5,000 Funds per conversion". +3,000 Funds per turn spent in the echo chamber | none |

Choir Director and Collection Plate move off conversion, so Inquisition keeps four allies of its own (Prayer Circle,
Witness, Megachurch Board, Revival Tent) and the rest serve every pillar.
