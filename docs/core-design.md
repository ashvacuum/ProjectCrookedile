# Crookedile — Core Design Doc

> **Kind:** Design · **Status:** Canonical · **Updated:** 2027-01-01
>
> **Summary:** The combat model: Opinion Meter, hostility, the Echo Chamber rule, voice intents, turn structure, the three archetypes (each a starting relic plus three pillars), card types, starter decks.
>
> **Source of truth:** this doc · **Related:** [`needs-detailing.md`](needs-detailing.md) · [`naming-glossary.md`](naming-glossary.md) · [`enemy-design-bible.md`](enemy-design-bible.md)

*A Filipino political roguelite deckbuilder. Working title: **Crookedile** (formerly Palakasan).*

> You are not winning a fight. You are working a crowd — managing who speaks, how loudly, and in what direction they push public opinion.

---

## 1. Core Fantasy

You stand before a room and manage the conversation. The goal is never to defeat or eliminate enemies — it's to control their **voice** so the public ends up on your side. Crucially, you never want the room fully agreeable (an echo chamber) and you never want it fully against you. The sweet spot is **controlled tension**: keep at least one villain present so you look brave for engaging them, while the crowd stays behind you.

**The central decision every encounter:** who is my villain today, and what do I do with everyone else?

---

## 2. The Opinion Meter & Shields

The **opinion meter** is public sentiment — the actual battleground. It is *not* a "push as high as possible" resource; it's a balance you manage.

There are **no enemy HP pools**. Shields exist purely to guard the opinion meter, and they are **directional**:

- **Upward shield** — enemies raise this to block the meter from rising in your favor. You must break through to gain sentiment.
- **Downward shield** — you raise this to protect your current standing from being pushed down.

The meter is **live** — it adjusts in real time during both the player action phase and the enemy action phase, so every card play and every enemy intent visibly moves it.

**Winning (2026-10-27):** filling the meter wins immediately and emptying it loses immediately. The turn limit is 8
turns in a normal talk, 10 in an elite and 12 against The Incumbent *(2026-12-24, was 10 everywhere)*. At the limit
(Judgment) you win only at or above the **win line, 60% of the meter** (`BattleManager` Judgment Win Percent).
Edging past half is a loss: the room wants a clear verdict, so a good setup pays off and a careless one fails.
Margin also shapes the reward: a win at **80%+** draws more Enhanced cards and no Rares, and a **landslide (maxed meter)
offers 4 cards, about half Enhanced, almost never a Rare** (see `campaign-encounters.md` §10).

---

## 3. Hostility

Hostility is the heart of the game. It exists as both:

1. **An enemy stance** — enemies start outwardly hostile, neutral, or meek/receptive. **Mostly neutral (decided
   2026-12-16):** an enemy starts at Hostility 0 unless its design says otherwise; the exceptions today are Askal and
   Aling Corazon (start Hostile), the Swing Voter (starts Receptive), the elites (Barangay Tanod, Doña Agila, Bro Milagroso)
   and the Incumbent. A hostile room is something an encounter or the player makes, not the default.
2. **A card element** — cards can seed, manage, redirect, or amplify hostility deliberately. Playing a card never
   shifts Hostility by itself (ruling 2026-11-02): every raise or drop is an explicit effect on the card.

**Hostility sets behaviour, never numbers (ruling 2026-09-29).** An enemy's hostility decides its stance, and the stance decides which of its authored move lists it draws from (hostile / neutral / receptive). Since 2026-12-28 every enemy is authored so the stance is a real choice: **neutral enemies protect the room** (Denial, Cover, keeping others from turning receptive), **hostile ones hit about twice as hard as when neutral and shuffle Heckles into your deck**, and **receptive ones ask Dumb Questions**, which calm the asker by 1 and rile everyone who isn't receptive by 2, or help in a way that backfires (Denial on the meter, or the others riled, louder or Hardened; [`enemy-design-bible.md`](enemy-design-bible.md) §4). **A receptive enemy always takes its turn** *(2026-12-31; it used to skip 20% of the time per point below 0, which silenced the ones you had won over most)*. Riling a guard drops its protection at the price of its attacks. A hostile enemy hits harder only because its hostile moves are authored harder — hostility is never a damage multiplier. (An earlier `1 + 0.5 × hostility` multiplier on enemy pushes was removed: it turned every riling card into a compounding damage spiral.)

Hostile enemies are **not purely a problem** — they are a resource. You want them present (see Echo Chamber). When an enemy turns hostile, whoever riled it, you draw an extra card at the start of your next turn: the normal hand is dealt first, then each of those enemies pays its card, shown leaving that enemy. **Receptive enemies pay in Support (2026-09-29):** +2 Support the moment an enemy turns receptive. **Only the change pays (2026-11-26):** staying hostile or staying receptive earns nothing; an enemy that flips again pays again. Hostile = more cards; receptive = more cushion — and an all-receptive room still triggers the echo chamber.

### Locked-state statuses
- **Hardened** — cannot be turned receptive. The permanent villain.
- **Fanatic** — cannot be turned hostile. The permanent loyalist.

Both are **statuses** (can be applied and potentially removed), not fixed enemy types. Each archetype relates differently: Faith Leader is frustrated by Hardened (conversion kit fails), Celebrity loves Hardened (free permanent villain), Nepo Baby barely notices it (his calming stops at Neutral anyway, so Hardened only blocks reducers that convert incidentally).

### Status list (working)
Guilt · Silence · Devotion · Jaded · Hardened · Fanatic · Turncoat · Glamour (Celebrity, on the player)

*Faith Leader's core status:* **Guilt** (doubles your Soothes on its owner) is her one *pacify status* (counts toward conversion, consumed on convert). Shame and Doubt were retired on 2026-10-31. **Jaded** is a *threshold status* (permanent, stacks, raises pacify cost, never consumed). See §7 Faith Leader.

---

## 4. The Echo Chamber Rule *(LOCKED)*

> **If all enemies in the row are receptive, you are in an echo chamber: opinion meter increases drop 25%, AND the meter decays each turn until the chamber is broken.**

- **Smaller gains** punish the player still climbing — converting everyone stops being efficient. The cut was half until
  2026-12-28: it also halved the cards built for a converted room, so building them won no more runs than not. It rounds
  to the nearest point and is `_echoChamberGainCut` on `BattleManager`.
- **Decay** punishes the player already ahead — you can't turtle on a won board; your lead bleeds.

Together, converting the *whole* room is a mistake at every stage. You must always leave someone non-receptive.

**How it shows (2026-12-28):** the desk agrees with you, so the audience turns on you. For as long as the chamber lasts the
whole gallery is angry and heckles in loose comic lettering ("BOOO!", "WEH!", "?!"), no bubbles, and the hall behind it
turns red. "ECHO CHAMBER!" fills the screen when it forms and at the start of each turn it still stands.

**Heckle damage (2026-12-28):** the turn-end decay is **5 Opinion, half as much again every turn the chamber stands**: 5, 8,
11, 17. Breaking the chamber starts it over, even if it forms again the same turn. One to three turns in a chamber are
affordable; staying longer usually loses the fight. Careful Faith Leader runs (200 each, gains cut 25%) finish 48% of the time
on this, 59% on 3 + 2 a turn (5, 7, 9, 11) and 36% when it doubles (5, 10, 20, 40); building Congregation, 42% on this.
Three heckles carry it and split it at random, at least 1 each (6, 1, 3). They fly into the Opinion Meter one after another and each takes its share. It is one loss to the rules, so a
loss guard or an on-loss passive answers it once, and it still ignores Support. The numbers are on `BattleManager`.
This is the audience's doing, not the Heckle card type. Angry faces alone only mean low Opinion, so the lettering is
the sign: the gallery never shouts at any other time. A tag under the meter names the rule and what this turn's end
will cost, and until you end the turn that slice of the meter flashes with its number.

**Counterplay:** Every archetype's starting deck includes a default **hostility card** (an echo-chamber escape valve), so no one can be locked out. The chamber should be **breakable on the same turn it's noticed** — playing a seed-hostility card immediately stops the decay rather than eating a forced turn of bleed.

*(Open: whether the default hostility card should be un-removable so deck-thinning can't re-create the trap.)*

---

## 5. Enemies & Voice Intents

### Boss debates (2026-10-04)

For tree authoring, task settings, cooldown examples and runtime debugging, see [Boss Brain — Authoring and Runtime](boss-brain.md).

A rival candidate is a separate entity who faces the player across the room: player on the left, rival on the right, the audience listening between them (built 2026-12-22, see [`enemy-visuals.md`](enemy-visuals.md) §3). Only a boss does this; every other fight is the player against the crowd. The rival has no HP, cannot convert, and is not a player card target. The rival is always adversarial but does not contribute to Echo Chamber, hostile bonus draws, audience counts, Fanatic counts, wide audience effects, or adjacency. Cards still work against a populated audience; the rival manipulates that same audience and the shared Opinion Meter.

At each player-turn start, Behaviour Designer selects one named bundle containing **two or three moves**. All moves reveal together in numbered execution order. The bundle stays committed throughout card play; randomly selected hostile/receptive audience targets also reveal and remain committed even if their stance changes. A target absent at reveal stays absent for that move. Group effects resolve against the live audience.

The opponent phase resolves the rival's moves in their displayed order, then audience modifier intents, then audience direct intents. Reaching full Opinion wins immediately; reaching zero loses immediately. Timed Judgment uses the win line (60% of the meter), after the final opponent response in a boss debate. Standard fights retain their existing Judgment timing.

The planning tree runs only during intent declaration and stops before player input. Its conditions can inspect Opinion, audience stance counts, player turn, Support and Denial. Bundle cooldowns prevent repetitive plans; a valid two/three-move bundle with no cooldown is the fallback. Effects use the existing move/effect system. Player delayed-effect wrappers are unsupported for rival moves; represent later threats with future planning bundles.

Author through **Crookedile → Database → Encounters**: campaign scheduling/rewards on the encounter, audience and turn/Opinion limits in its inline Battle Session, rival/tree/bundles in the round's inline Boss asset, and effects in the bundle's inline move assets. An assigned rival makes the scenario read **Boss Debate**; an empty rival makes it **Standard Fight**. The campaign Boss flag must agree with that assignment and is checked by Database audits. Shared boss/move assets affect every referring encounter; use the Bosses tab's duplicate action for an independent boss, tree and move set, then assign the variant to the desired round.

The prototype encounter is `Assets/Data/Bosses/Debate Prototype/Debate Prototype.asset`. Its session contains four audience members and an eight-turn limit. The rival chooses defensive pressure at 75% Opinion, audience disruption with at least two receptive members, and otherwise an opening bundle. Use the Encounters preview's selected-encounter bot playtest with an origin and seed to iterate.

Enemies have **no HP**. Instead they have:
- **Voice** — their revealed intent for the turn (what they plan to do).
- **Hostility** — the direction of their influence.
- **Statuses** — guilt, shame, silence, devotion, etc., which modify their voice.

### Intents *(LOCKED: revealed)*
Intents are **revealed and visible from the start of the turn** so the player can assess the room before acting. Working set of intents:
- **Rally** — boost hostility of adjacent enemies
- **Rebuke** — place upward shield on the meter
- **Win Back** — try to turn a receptive enemy back to hostile (named Sway, then Turn, in older notes)
- **Condemn** — heavy downward push on the meter
- **Quiet** — does nothing this turn (named Murmur in older notes)

Plus **Disrupt** (debuffs or junk cards), **Recruit**, **Cover**, **Counter**, **Calm** and **Yield** for the enemies that need them. The code-name to label mapping is in
[`naming-glossary.md`](naming-glossary.md) §C.

### Row & adjacency
Enemies sit in a **single static row** (no positioning/movement — moving people around breaks the rally-crowd fantasy). Adjacency still matters: rally/influence effects ripple to the **closest** enemies first. Instead of moving people, cards manipulate **targeting patterns** and **reach**.

### Card targeting patterns
- **Single target** — precise, low cost
- **Adjacent** — target + neighbors
- **All hostile** — address the dissenters
- **All receptive** — rally supporters
- **Whole row** — full crowd address; big swing, higher cost, less control

### Variety
Need enough enemies that encounters feel distinct — think StS scale (~60-70 total), not hundreds. Variety comes from combining **hostility stance** × **intent pattern** (aggressive / defensive / disruptive / passive-amplifier). Prototype target: ~6-8 enemies covering different role combos.

### Receptive → Hostile turn (Turncoat)
When a receptive enemy flips hostile, it should **cascade**, not just flip a stat:
- Their next intent becomes aggressive (Rebuke/Condemn)
- Adjacent enemies get a hostility nudge (betrayal is contagious)
- Any ally buff they gave you drops
- Small opinion meter hit — the crowd noticed the betrayal
- **Turncoat** status: freshly-turned enemies hit harder than a natural hostile for a turn or two (they knew your strategy)

Losing a receptive ally should *hurt* — painful, memorable, but recoverable. Political betrayal, not run-ending.

---

## 6. Turn Structure *(LOCKED)*

1. **Start of turn** — all enemy intents visible; player assesses the room.
2. **Player action phase** — 3 energy; play cards in any order (order matters, esp. Faith Leader); meter is **live** and reacts as you play. Silencing an enemy removes its intent immediately.
3. **Enemy action phase** — remaining intents execute; meter stays **live**. Modifier intents (Rally/Turn) resolve **first**, then direct intents (Condemn/Rebuke) **left to right**.
4. **End of turn** — statuses tick/compound; new intents revealed; viral-moment check.

Energy is **3 per turn**.

---

## 7. The Three Archetypes

**Class shape *(2026-11-21)*.** Like most Slay the Spire classes, each archetype has **one upfront mechanic** that runs
from the first turn, carried by its **starting relic** (a starting ally) and taught by the starter deck, and **three
pillars** in the reward pool: three ways to bend that mechanic, each strong on its own, so a run's picks decide which
version of the class you play. Shared **glue** cards serve any pillar. The relics act on different things, so the
classes stay apart: Faith Leader acts on **enemies**, Celebrity on **his own Glamour**, Nepo Baby on **his draw pile**.

**Why:** the 2026-11-06 playtest showed every class playing as its basics (Faith Leader's basic attack and defend were
60% of plays; each reward card about 1-2%) and Faith Leader's conversion never firing. The identity showed too late.

**No buttons.** Every relic fires on its own or through normal card play. Nothing asks the player to press a button or
choose to spend a resource.

| Archetype | Starting relic | Acts on | Pillars |
|---|---|---|---|
| **Faith Leader** | **The Deacon:** whenever an enemy turns receptive, deal it 3 Sway | Enemies | **Congregation**, **Inquisition**, **Martyr** |
| **Celebrity** | **Captivating Smile** (the Publicist): start each battle with 5 Glamour | His own Glamour | **Star Power**, **Overpromise**, **Empty Platitudes** |
| **Nepo Baby** | At the start of your turn, **Skim 1** | His draw pile | **Trust Fund**, **Owed**, **Failing Upward** |

**Card lists *(approved 2026-12-11)*.** Each class doc holds its starter, reward pool, cuts and allies:
[`faith-leader-class.md`](faith-leader-class.md), [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md),
[`nepo-baby-class.md`](nepo-baby-class.md). Shared rules for all three:

- **Status** per card: **Keep** (as built), **Rework** (asset stays, GUID kept, text changes), **New** (no asset),
  **Cut** (delete after nothing references it), **Move** (changes pillar or leaves the starter).
- **Rarity:** B = Basic, E = Enhanced, R = Rare, H = Hidden Rare. A **Hidden Rare** *(2026-12-28)* is a run-defining
  card that few runs ever offer: about 1 full run in 10 shows one, whatever the class has of them, and events that
  give a random card never do. Celebrity's is Household Name, Nepo Baby's Golden Parachute and Faith Leader's Zealotry.
  Each has a weaker, one-turn version in the ordinary pool, so its niche is open in every run: Airbrushed, Bailout and
  Baptism by Fire. **K** marks a pillar's keystone. Keystones are Enhanced: the card you
  commit on. Rares are the plays that take a committed pillar to town.
- Words: **Sway** pushes the meter, **Support** guards it, **Soothe** lowers Hostility, **Aggravate** raises it.
  Hostility runs -10 to 10; below 0 is receptive, above 0 hostile. Most enemies start at 2, so Soothe 3 flips one.
- Numbers are placeholders. Design the relationships, tune in playtests.
- Target per class: a 10-card starter, about 12 cards per pillar and about 10 glue cards, about 45 in the reward pool.

| Class | Starter (unique) | Reward pool | New | Rework | Cut |
|---|---|---|---|---|---|
| Faith Leader | 5 | 58 | 31 | 7 | 23 |
| Celebrity | 5 | 59 | 22 | 25 | 13 |
| Nepo Baby | 5 | 55 | 26 | 10 | 20 |

**System changes the card lists need** (one mechanic each; all built 2026-12-11):

| # | Change | Used by | Notes |
|---|---|---|---|
| S1 | **Card badge slot** on `CardButton` (icon + number) | Glamour cost, Allowance, Owed | One shared slot; agreed 2026-11-27 |
| S2 | **Glamour as a card cost** (a cost type next to energy) | ~12 Celebrity cards | Replaces per-effect `glamourCost` fields (Disarming Charm) |
| S3 | **Overpromise X** keyword, Glamour debt, Fibonacci shortfall list | Overpromise pillar | Replaces `Borrow`, Debt, `DebtRuleEffect`; curve is serialized |
| S4 | **Discard reason** on `CardDiscardedEvent` | Owed | Effect discards count; end-of-turn hand discard does not |
| S5 | **Allowance X** per-card battle state + **Top Up** effect | Trust Fund pillar | Drains 1 per play, cap 3 |
| S6 | **Behind** condition + "Opinion lost this battle" value | Failing Upward | Behind = meter below the win line (the midpoint until 2027-01-01) |
| S7 | **Soothe neighbours** splash (no chain) | Common Ground, Peace Be With You | Mirrors Turncoat's adjacent nudge |
| S9 | **Guilt shaping:** gather all Guilt onto one enemy; spread to neighbours; skip next drain | Inquisition | Three effects, one per mechanic |
| S10 | **Stance filter** on `RaiseAlliesHostilityEffect` + caster-stance move condition | Enemy pools | The brake on Faith Leader's calming; see section 2.4 |
| S11 | **Reruns:** track lines played this battle, return one | Empty Platitudes | Hand first, draw pile when full |
| S12 | Context values: "this card turned the target hostile", "lose half your Glamour", spend cap on the Glamour cash-out, hostile-only filter on all-enemies Soothe | Callout, Backhanded Thanks, Pity Party, Beloved | Already listed in the Celebrity doc |
| S13 | **Remove** the hardcoded once-per-battle upgrade for `OriginType.Actor` in `CardPlayController` | Celebrity | The old Last Impressions |
| S14 | **Playtest bot:** tick-or-spend, Skim keep/discard, Allowance timing | All | Without it the next playtest shows basics-only play again |

Already built and reused: `ScryEffect`, `SetEnemyMood` (Damage Control), `ForEachEnemyWithStatus`,
`EnemyBecameReceptiveTrigger`, `ConsumeGlamourForOpinion`, `ReturnToHand` with its brake.

**How it was built (2026-12-11).** Every card, ally and starter in the three class docs exists as an asset; the card
smoke test plays each one against a receptive, neutral and hostile enemy.

- S1: the badge is the card prefab's `Keyword Badge`, an icon with its number: a gem for a Glamour cost, a credit card for
  the Allowance left, a torn slip for Owed (no number). The icons are on `CardVisualSettings`.
- S2/S3: Glamour is a `CostType` next to energy; Overpromise is `OverpromiseGlamourEffect` (gain now, owe next turn).
  The shortfall curve lives on `Resources/CelebrityConfig`. Repayment runs at player turn start.
- S5: every copy of a card is its own instance in battle, so Allowance points, cost changes, Retain and a card's own
  passives are per copy. An Owed card playing itself keeps its Allowance point (only Regifted has both).
- S10: enemies already pick moves from a pool per stance (hostile, neutral, receptive), so the brake moves sit in the
  caster's stance pool instead of needing a caster-stance condition.
- S14: `ClassBot` / `ClassRun` in the playtest runner.
- Simplified, with the ceiling in a `ponytail:` comment: Trending adds one of each line; Fan Favorite tops out at 3
  lines; Old Boys' Club makes your next card free; The Patriarch's cost is 1 less energy a turn; Prenup lowers the
  meter by a flat 10. Brought up to spec on 2026-12-15: Church Mother (most hostile enemy, `TargetType.MostHostile`),
  Street Preacher (up to 3, `ApplyStatusBehaviorEffect` max stacks), Clean House (`DiscardAnyEffect` drawing 1 per card;
  upgraded draws 1 first) and Talk Is Cheap (2 a turn, `BattlePassive` max per turn).
- Repentance pushes the meter, so it is a Pressure card (the card-role rule), though its list entry said Rhetoric.

> A distinctiveness test: each archetype must have a **unique capability** AND a **unique fear**. Overlapping fears are what make archetypes feel samey.

### Nepo Baby — *his power isn't his own* *(redesigned 2026-11-21)*
> **Full spec: [`nepo-baby-class.md`](nepo-baby-class.md).**

Someone handed everything. He never has to live with a bad draw, his money is an allowance, and when he fails someone
catches him. His mechanic is **deck filtering**: he only ever gets the good cards, because someone tipped him off.

- **Relic: Inside Track,** Skim 1 at the start of your turn. One light choice: keep the top card or discard it.
- **Trust Fund** *(2026-11-28)*: keyword **Allowance X**, the card is stronger by X and each play uses up a point
  (cap 3); **Top Up** cards refill it. Early power that fades.
- **Owed** (keyword): "When discarded, play it." Only discards caused by an effect count (Skim, discard-and-draw,
  choose-to-discard), never the end-of-turn hand discard. Owed pays him for throwing cards away.
- **Failing Upward** *(2026-11-27)*: **Behind** (short of the win line) pays about double; scaling cards grow per
  Opinion lost; its Hidden Rare, Golden Parachute, stops the meter short of the loss line once.
- **Pulling Strings** is core glue, not a pillar: return cards from the discard pile, put cards on top of the draw pile.
  Brake: a card returned from the discard pile to hand can't be returned again that battle (closes the Owed loop).
- Inheritance / The Family Name was retired as too close to the Regent's Forge.
- **Fear** *(proposed)*: being cut off. Allowance runs dry, the filter only throws cards away, and when Behind he needs
  the right card handed to him.

### Celebrity — *the empty promise* *(redesigned 2026-11-27, built 2026-12-11)*
> **Full spec: [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md)** (rules, all cards, open questions).

A guy who knows nothing, talks the talk, and never walks the walk. Every promise is empty and it is all for the press.
He does not convert enemies. **Glamour is his identity** and stays live in every build, like Regent's Stars: it ticks
like poison on himself (after the enemy acts, the meter rises by your Glamour) and cards spend it as an extra cost. Every
point spent won't tick, so each turn asks **tick or spend?** Each enemy push that lowers Opinion takes 1 Glamour, so
Support guards the pile as well as the meter.

- **Relic: Captivating Smile.** Start each battle with 5 Glamour. Starter: Smile and Wave grows it, Pity Party spends it.
- **Star Power:** never spend. Grow the pile and let it tick; thresholds and a Catalyst-style doubler pay it off.
- **Overpromise:** borrow Glamour now, repay it at the start of your next turn; it ticks meanwhile. Each Glamour you
  can't repay costs the meter 1, 2, 3, 5, 8 (Fibonacci).
- **Empty Platitudes:** spend a little, often. Spam Signature Lines and Movie Quotes; keystone **Reruns** returns a
  random played line whenever you spend Glamour.
- **Glue:** spend cards (Pity Party, Autograph, Iconic Line), anger cards (Callout, Backhanded Thanks) and the core
  defensive cards.

**Design history:** the open-canvas Celebrity (Attention / Scandal / Drama King) was replaced by the Glamour / IOU build
on 2026-10-03; an earlier "Credibility" resource was cut as over-engineered. The 2026-11-21 redesign gave him a relic
and three pillars and replaced the Publicist (enemies start Exposed) with Last Impressions; the 2026-12-11 overhaul
brought the Publicist back carrying Captivating Smile (start each battle with 5 Glamour) and made Last Impressions a
Rare card.

### Faith Leader — *the converter* (status specialist)

**2026-11-26 redesign (decided; built in the 2026-12-11 overhaul, card list in [`faith-leader-class.md`](faith-leader-class.md)).** The base class calms the room and is paid for it; Guilt and conversion
move into Inquisition.

- **Relic:** whenever an enemy turns receptive, deal it **3 Sway** (a tunable value). It fires every time, so an enemy
  that is riled and calmed again pays again. It stacks with every other "turns receptive" payoff (Shepherd's Joy, Fruits
  of Conversion, Altar Call, Crowd Control, Devil's Advocate); that synergy is intended.
- **Starter:** the Guilt cards leave the starter for Inquisition's reward pool. One **Common Ground** (an old basic,
  revived) goes in: Rhetoric, 2 energy: Soothe 3; if the target was hostile, Soothe 1 its neighbours; gain 4 Support. The
  neighbour splash never chains. Calm spreads the way Turncoat's anger already does.
- **The brake is enemy-side, not a per-battle limit.** More enemies get moves that Aggravate their allies, cast from any
  stance and aimed by stance; for example a receptive enemy asks a dumb question and Aggravates the neutral ones. Needs a
  stance filter on the ally-aggravate effect and a caster-stance move condition.
- **Pillars unchanged in name:** Congregation (calm room, outrun the echo chamber), Inquisition (Guilt and conversion,
  now the swerve away from the starter), Martyr (Inquisition's extension).
- **Open:** which enemies get the ally-aggravate moves; the full starter list.

**How the pillars work** *(2026-11-21)*:

- **Guilt drains** 1 per turn, so stacks must land close together to convert. It doubles your Soothes on whoever carries
  it and feeds the payoffs that count guilty enemies (Searching Souls, Public Penance): that is the base class.
- **Inquisition:** amplify Guilt past the drain (more per application, more triggers, gather it onto one enemy, spread
  it) and **earn conversion**. **Gospel** (conversion only while a conversion Policy is in play) is this pillar's
  keystone, not a card every Faith Leader needs. The Fanatic rules below are Inquisition's engine.
- **Martyr** (Inquisition's extension): Fanatics push harder per hostile enemy. Only while Fanatics exist; converting a
  hostile enemy lowers the count it scales on, so the choice is more followers or angrier ones.
- **Congregation:** calm the room into the echo chamber and **outrun it** with much bigger output; the echo chamber still
  applies. Keystone **Tithe**: while the echo chamber is active, gain 1 energy at the start of your turn. Also a cheap
  Policy: draw 1 extra card at turn start while every enemy is receptive.
- **Rulings:** a Hardened enemy at the threshold is Silenced, not converted. A Fanatic that reaches the threshold while
  still following converts again on the spot: +1 Fanatic stack, no Jaded (Jaded comes on disillusion). Guilt on a Fanatic
  primes it to be converted again once disillusioned. Passives convert each enemy at most once per chain reaction (one
  event and every passive it sets off); without that, Gospel and two copies of Have you no Shame feed each other forever.
  A conversion you play from a card has no such limit.

**Inquisition's engine (as concrete as Nepo Baby's filter):**

> **Stack Guilt on an enemy to the pacify threshold. This consumes the Guilt and converts them. Normal enemy → becomes a Fanatic, a loyal follower that copies your attacks and defends for as long as the Fanatic buff lasts, then is disillusioned and reverts to neutral. Hardened enemy → silenced instead (can't be converted, but can be shut up).**
>
> **Pacify threshold = 3 + the enemy's Jaded stacks,** for a Fanatic that lasts 2 turns *(2026-12-29)*. Each time an enemy is fanaticized they gain a stack of **Jaded** (permanent for the fight, never consumed), raising their future conversion cost by 1. So a fresh enemy converts at 3; a once-burned backslider at 4; twice at 5; etc. **This is the anti-milking brake** — re-converting the same person hits diminishing returns, pushing you to win *new* converts rather than farm one target. On-fantasy: a believer who's already lapsed is harder to inspire again.

**Two status categories (keep distinct):**
- **Pacify status** (Guilt) — *you* apply it, it counts toward the threshold, **consumed on conversion**.
- **Threshold status** (Jaded) — applied *automatically* on each fanaticization, **modifies** the requirement, **permanent & never consumed**, does **NOT** count toward its own threshold. Stacks. Visible on the enemy so the player reads conversion cost directly off the Jaded count.

**One status: Guilt *(2026-10-31)*.** Guilt is a conversion tool, not a defence *(2026-12-11)*: your Soothes on an
enemy with any Guilt are doubled, however many stacks it carries (`FaithLeaderConfig.GuiltSootheMultiplier`), *while*
counting toward the pacify threshold: **3 Guilt = pacify** (plus Jaded). Guilt sets up the flip to receptive, which
fires the relic, and the conversion. A new Fanatic goes to max receptive (its minimum Hostility), so it fires the relic too. Shame and Doubt were
retired: three interchangeable statuses split her payoff cards three ways (draw the wrong setup and the payoff was
dead) and crowded the enemy with markers. Every setup card now feeds every payoff card; variety lives in what the
payoffs give, not in which status they need. Guilt never weakens the enemy's push: its one job is winning the enemy over.

**Lifecycle:** stack to threshold (3 + Jaded) → consume pacify statuses → the enemy becomes a **Fanatic**, your loyal follower, for as long as the Fanatic buff lasts → when it runs out the follower is **disillusioned**: it **reverts to neutral** + gains a **Jaded** stack. While it follows it sits at **max receptive** *(2026-12-11)*. No permanent emitters. The class is **relentlessly active** — every turn is spent either stacking toward the next conversion or using the followers you have. Kills auto-pilot; you can never coast on a built board, and you can't infinitely milk one target (Jaded escalation).

#### Fanatics follow your lead *(ruled 2026-10-03)*

A Fanatic is not a one-off burst. It is a follower that copies what you do, and cards can order it around. Conversion
itself pays nothing; the value is in what the Fanatic does while it lasts. *All numbers are placeholders for the
config.*

- **Duration:** a follower for **as long as the Fanatic buff lasts**. The buff counts down each turn (placeholder
  length: through the end of your next turn, so a Fanatic converted by your last play still follows a full turn), and
  cards can extend it. When it runs out the follower is **disillusioned**: it reverts to neutral and gains Jaded.
- **It follows your plays.** Each time you play a card:
  - that pushes the meter (an **attack**), every Fanatic also pushes: **+7 Opinion each** (`FaithLeaderConfig`, raised from 4 on 2026-12-29);
  - that gains Support (a **defend**), every Fanatic adds to it: **+3 Support each** (raised from 2);
  - that does both, both happen.
- **If you do neither, they shout the room down.** At the end of your turn, if you played no attack and no defend card
  and converted **2 or more** enemies this turn, each Fanatic **Silences** one non-Fanatic enemy (most hostile first)
  for its next action.
- **Command cards force it** whatever you played: *attack now* (each Fanatic pushes), *defend now* (each Fanatic adds
  Support), *silence now* (each Fanatic Silences an enemy, no conversion count needed). These live in the reward pool.
- **Over-stacking:** each pacify stack consumed above the threshold adds +1 to that Fanatic's follow amount.
- **It is on your side in the enemy phase:** a Fanatic takes no action against you. Enemies can still interfere: a
  Silenced or Stunned Fanatic doesn't follow.
- **Harvest cards** (Sermon) scale off Fanatics present or conversions this turn.

**Echo-chamber immunity (emergent):** because converts revert to *neutral* (not receptive), Faith Leader's core engine can't accidentally fill the row with permanent receptives — so playing their identity doesn't self-trigger the all-receptive penalty. The other two classes make *lasting* allies and genuinely risk the echo chamber; Faith Leader's allies are momentary, so they're naturally immune. (On non-converting turns they still want a hostile present — the **Hardened-enemy-as-permanent-villain** interaction handles this: can't convert them, so they reliably keep you out of the echo chamber; silence them only if too loud.)

**Status engine *(2026-10-30, Guilt-only 2026-10-31)*.** Placeholder cards, all keyed to Guilt:

- *Setup.* **Confession** (Rhetoric, Basic, 1): 2 Guilt on a target; upgraded 3, a full conversion in one card. **Force
  Majeure** (Rhetoric, Rare, 2): 1 Guilt on every hostile enemy (2 upgraded); the angrier the room, the wider it lands.
  **Still Small Voice** (Policy, Enhanced, 1; upgraded 0): whenever an enemy turns hostile, it gains 1 Guilt, so riling
  the room feeds conversion.
- *Payoff while Guilt sits on enemies,* so setup turns aren't dead turns: **Searching Souls** (Rhetoric, Basic, 1;
  upgraded 0): draw 1 per guilty enemy. **Public Penance** (Pressure, Basic, 1): 4 Opinion against each guilty enemy
  (6 upgraded). **Heavy Conscience** (Rhetoric, Basic, 1): 4 Support per guilty enemy (6 upgraded). **Fire and
  Brimstone** (Rhetoric, Enhanced, 2; upgraded 1): for each guilty enemy, gain 1 Conviction until end of turn, so every
  Opinion hit that turn deals +1 per guilty enemy.
- *Conversion payoff.* Her bigger payoffs (Zealotry, The World Is Against Us, Hallelujah, Faith) cost
  1 less per enemy converted this turn, so a conversion turn is a payoff turn.

The starter swaps one Support for Confession (Pressure ×5, Support ×4, Guilt, Traitor to the Cause, Confession).

**Full house: energy for courting the echo chamber *(2026-10-30)*.** A second, deliberately risky lane beside
conversion. Calming (not converting) can turn the *whole* room receptive, which is the echo chamber: gains cut and the
meter decaying. Faith Leader is paid for taking that risk in **energy**, the resource she otherwise lacks, so a full
house funds the big plays that break it again. Placeholder cards: **Tithe** (Policy, Enhanced, 1; upgraded 0): at the
start of your turn, if every enemy is receptive, gain 2 energy (3 upgraded). **Altar Call** (Rhetoric, Basic, 1): reduce
a target's Hostility by 3 (4 upgraded); then if every enemy is receptive, gain 1 energy. **Answered Prayer** (Pressure,
Basic, 1): 4 Opinion (6 upgraded); then if every enemy is receptive, gain 1 energy. The check is the room's state when
the card resolves (`RoomFullyReceptive`), so the energy comes once per play.

**Hard counter / fear:** a row of **Hardened** enemies starves Faith Leader (can't be pacified). On-fantasy: the preacher is powerless against true non-believers. **Leash:** disruption — losing setup or being rushed before reaching 3 stacks.

**Tuning flags (key balance levers):**
- Payoff math must be **generous** — 3 status-applications for a follower that lasts 2 turns is a steep trade; the follow amounts (or a harvest card scaling off them) must pay well or it feels bad.
- Needs cards that apply **multiple statuses at once**, so conversion isn't always a full 3 turns of setup.
- Over-stacking is ruled: each stack past the threshold strengthens that Fanatic's follow by 1.

- Loop: **Stack → Convert → Lead your Fanatics → (revert) → repeat**

---

## 8. Starter Decks

Design rule: starters teach the **core verb** in its simplest form, mostly via repeats, with as few distinct cards as a
first-timer can hold. Excitement comes from the reward pool, not the starter. Each deck is mostly basic offense + basic
defense (heavy repeats), one shared-role hostility card, and as many identity cards as the verb needs. All numbers are
placeholders: design the **relationships**, tune the magnitudes in play.

The built decks are authored per origin in [`OriginDatabase`](../Assets/Resources/Databases/OriginDatabase.asset) (card +
count). Where its list differs from the tables below, these tables are the design. All three classes have an authored deck.

**2026-11-21: starters now teach the relic.** Each starter is to be rebuilt so the class's relic (§7) does something
from turn 1, with a few cards that hint at each pillar. The decks below are the pre-redesign versions and are kept until
the rebuild.

### Card types *(2026-11-21)*

The type is the card's role, so relics and pillars can key off it and the frame colour tells the player what counts:

- **Pressure = attack.** If a card pushes the meter, it is Pressure first and foremost, whatever else it does.
- **Rhetoric = skill:** defend, statuses, calming, draw and tricks.
- **Policy = persistent:** it stays in play.
- **Heckle** and **Scandal** are the junk cards, two different threats:
  - **Heckle:** battle filler. Enemies (Parrot, Uwak) shuffle them in; they are temporary and make the cards you want
    harder to find. The Musang puts his in the discard pile, so they only turn up after a reshuffle. A Heckle or Scandal with an Energy cost can be played; one without can't be (a normal card that
    costs 0 can).
  - **Scandal:** a curse, and always something the player did. Bad overworld choices add one to the deck (never a random
    card reward, and never an enemy: bad press in a fight is a Heckle) and it sticks with them; it can't be upgraded. No class builds around Scandals: they punish, they are not fuel.
    **Playing one is the way out:** it costs Energy for an effect clearly below a Basic's, goes to the discard pile like
    any card, and takes nothing that turn. Holding it keeps the Energy and pays its price at turn end. A card that
    discards or exhausts it works too. Ghost Project and Scandal do nothing when played; Doubt, False Accusations and
    Crisis of Faith can't be played, and nothing hands them out today.
    Each carries a price on top of the latch below, paid at most once per battle. Scandal, Ghost Project, Stapled Ballot, Nephew on Payroll and
    Family Portrait shuffle a Heckle into the deck when held at turn end. Leaked Group Chat, Planted Question, Envelope
    Photo and Kickback Ledger make the player discard a random card when drawn. Invalid SALN is tied to one of the
    deck's best cards for the run: removing either removes both.
    **Enemies latch onto Scandals:** each one still in hand when the turn ends makes every enemy hit that turn 1 harder
    (`CardData.Latch`), and the attack numbers show it while it is held. One discarded or exhausted during the turn costs
    nothing: no latch and no turn-end price. The discard at the end of the turn doesn't count as getting rid of it.
    (Until 2026-12-29 each also cost 3 Opinion at turn end, which made one Scandal cost more wins than dirty money could
    buy back.)
    **Breaking News:** when a story gets out, the Scandal turns into its breaking card (`CardData.BreaksInto`), named
    "Breaking:" and what it was. Nobody is hiding it any more, so it is stronger to play and worse to hold:

    | | Hidden | Breaking |
    |---|---|---|
    | Played | clearly below a Basic | around a Basic or better, for 1 Energy |
    | Held at turn end | enemies hit 1 harder | enemies hit 2 harder |
    | Price of its own | a Heckle, a random discard or a tie | none |
    | Blackmail | raises the chance | doesn't count: nothing left to sell |
    | Leaving the deck | only when buried or shredded | by itself when the story dies, and no other way |
    | Debate rewards | one more card from the build | the same |

    | Scandal | Breaking, when played |
    |---|---|
    | Ghost Project | In 2 turns, Sway 8 |
    | Leaked Group Chat | Sway 8, all enemies +2 Hostility |
    | Stapled Ballot | Sway 3 per receptive enemy |
    | Nephew on Payroll | Draw 2, discard 1 |
    | Invalid SALN | Sway 5; the card it was tied to is free and stays |
    | Planted Question | Move up to 2 Hostility from an enemy to another |
    | Envelope Photo | 2 Support per hostile enemy |
    | Kickback Ledger | Sway 2 and 2 Flustered |
    | Family Portrait | 7 Support, all enemies +1 Hostility |

    A story breaks when the press or an ally goes public with it ([`regional-campaign.md`](regional-campaign.md),
    Shakedowns), never on its own.

    **Secrets stay, headlines fade:** a story dies on the third morning after it breaks (`OutreachConfig.StoryDays`), and
    its card leaves the deck. One that breaks on day 2 is gone on day 5; one that breaks on day 5 or later lasts the run.
    The card counts its days down and the morning report names the stories that died.

All three classes' cards were re-typed to this rule on 2026-12-08. The Database window's Checks > Card roles audit
flags any Pressure card with no meter push and any Rhetoric card with one. **Silenced** on the player blocks Rhetoric:
a heckled player can still push but can't defend, draw or set up.

### Shared basics (the "Strike / Defend" layer)

Every class has its own basic pair, mechanically near-identical, no flavor riders (StS approach). Across all three the two basics are functionally:

- **Basic offense** — 1e. Push the opinion meter in your favor (small). The "Strike."
- **Basic defense** — 1e. Gain opinion shield (small). The "Defend."

And every class carries **one default hostility card** (the universal echo-chamber escape valve, established in core doc §4):

- **Hostility card** — 1e. Make one receptive enemy non-receptive (seed hostility). Breaks/ prevents the echo chamber. *(Open: whether this is removable.)*

So each deck = ~4 offense + ~3 defense + 1 hostility + identity cards.

### Nepo Baby — *to be rebuilt*

The current starter (Name Drop ×4, Pull Rank, Daddy's Lawyer ×2, I'm Just Like You ×2, Blow the Allowance) teaches the
retired burn design. Proposed rebuild (2026-12-08): Name Drop x4, Daddy's Lawyer x3, Blow the Allowance (Allowance 3),
Ghostwritten (new, Owed) and Pull Rank. See [`nepo-baby-class.md`](nepo-baby-class.md).

### Celebrity — *spectacle on credit*

Starter (10), from [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md): 3 **Hot Take** (Pressure, 1: Sway 6),
3 **No Comment** (Pressure, 1: 5 Support), 3 **Autograph** (Pressure, 1: -2 Hostility), 1 **Smile and Wave**
(Rhetoric, 1: 5 Support + 5 Glamour). The base plays fine alone; Smile and Wave is the one seed, showing Glamour
lifting the meter on its own. The IOU pole arrives through rewards. Under the card-type rule, No Comment (Support) and
Autograph (calming) are Rhetoric (re-typed 2026-12-08), so Hot Take is the starter's Pressure card that Last Impressions upgrades.

### Faith Leader — *stack to convert*

The engine and status kit are in §7.

#### Starter deck

| Card | Qty | Cost | Effect | Role |
|---|---|---|---|---|
| Rebuke (offense) | 3 | 1e | Small opinion push | basic |
| Pray (defense) | 2 | 1e | Small opinion shield **+ draw a card** | basic *(elevated — setup class needs hand fuel)* |
| Call Out Sin | 1 | 1e | Push one receptive enemy toward hostile | hostility / echo-chamber escape |
| **Guilt** | 5 | 1e | Apply Guilt (doubles your Soothes on it) + counts toward pacify | **identity (stacker)** |
| **Sermon** | 1 | 2e | Harvest: scales with Fanatics present / conversions this turn | **identity (payoff + villain-wanting)** |

**Why this set:** Guilt is present enough that the player learns the **3-Guilt-to-convert** rule directly, and it visibly does a *defensive* job too (so stacking never feels wasted). A first-timer stacks two Guilt, sees the enemy isn't converting yet, adds a third, watches them flip to a Fanatic that joins their next attack — the whole engine taught in one sequence. Sermon shows the harvest/payoff and wants a villain present.

**Echo-chamber immunity:** converts revert to *neutral*, so Faith Leader's engine never floods the row with permanent receptives → can't self-trigger the all-receptive penalty. (Still wants a hostile present on non-converting turns; a Hardened enemy is the ideal permanent villain.)

**Rebuild note (2026-11-21):** five Guilt cards compensated for having no Guilt source. With the relic supplying
Guilt, two or three are enough, and the freed slots can hint at Congregation and Inquisition.

**Rebuild note (2026-11-26):** superseded again. The table above predates the current assets: the origin's starter
today is Pressure, Support, Confession, Guilt and Traitor to the Cause. Under the 2026-11-26 relic the Guilt cards move to
Inquisition's reward pool and one Common Ground joins (§7). The approved starter (2026-12-11) is in
[`faith-leader-class.md`](faith-leader-class.md): Pressure x4, Support x3, Common Ground, Stir the Flock, Call Out Sin.

Tuning flags are in §7.

### Legibility pass (the trim check)

The discipline isn't a card count — it's whether a new player can read the opening hand and know what to do. Quick self-check per deck:

- **Nepo Baby** — the **hardest class by design**, but the starter is legible: three familiar basics plus one seed whose payoff is printed on the card (Sway = the burned card's cost). The difficulty is in the reward pool and the Hostility clock, not the opening hand. ⚠️ watch Pull Rank: a first-timer may spam it and not connect the angrier room to it.
- **Celebrity** — three plain basics plus one Glamour seed whose effect shows on the meter every round. Legible.
- **Faith Leader** — the **any-3-statuses-to-convert** rule is countable and visible (player sees each enemy's stack climb), and each status does an obvious defensive job, so stacking never feels opaque. Legible. ✅ (watch: is the 3-setups-for-1-turn payoff *felt* as worth it? — tuning, not legibility)

**Rule going forward:** design each deck to its fantasy first, then run this legibility pass and trim only what a first-timer can't hold. Count follows from the verb, not the reverse.

### The "potential" layer (kept separate from starters)

Each class's reward pool is its three pillars plus shared glue (§7): **Faith Leader** Congregation, Inquisition, Martyr;
**Celebrity** Star Power, Overpromise, Empty Platitudes; **Nepo Baby** Trust Fund, Owed, Failing Upward. Starters only
teach the relic; rewards reveal the ceiling.

---

## 9. Starting relics *(2026-11-21, set by the 2026-12-11 overhaul)*

Each class's starting ally is its **starting relic**: the upfront mechanic from §7, active from the first turn. Allies
collected during a run are the accumulated relics that warp strategy (`allies.md`).

- **Faith Leader: The Deacon.** Whenever an enemy turns receptive, deal it 3 Sway.
- **Celebrity: Captivating Smile** (the Publicist). Start each battle with 5 Glamour.
- **Nepo Baby: Inside Track.** Skim 1 at the start of your turn.

---

## 10. Metagame (early thoughts — not yet solid)

The game is a card game wrapped in an overworld metagame, not a full campaign RPG. The card battles ARE the game; the overworld is connective tissue.

> **`metagame-campaign.md` is canonical for the campaign layer:** free roam paced by Hours over a 2:1 isometric city (its §1.5, `city-generator.md`). This section keeps the two ideas it inherits.

- **Viral moments** — exceptional good/bad encounters get "remembered" and ripple beyond the battle. To feel meaningful they should spawn **concrete things** (a new ally approaches, a hostile journalist hunts you, a door opens/closes) — not just hidden stat modifiers. A visible "News Cycle" track logging the last few moments could make aftereffects tangible. Compounding moments could build toward momentum bonuses or crisis encounters.
- **Reward scaling** — winning isn't binary; you want to *win well*. Reward quality scales with how many you converted, how many you left hostile, and enemy hostility levels going in. A sloppy win where the meter barely held = scraps.

> **Caution noted:** the metagame is exciting to design but is decoration on a foundation still being built. Lock the single-encounter loop first.

---

## 11. Playtesting Triggers to Watch

1. **Does the core decision show up every turn?** Do players agonize over keeping a villain, or default to converting everyone? If the clean sweep always works, the echo chamber isn't biting.
2. **Is hostility a resource or a problem?** Do players ever *deliberately seed* hostility? If never, half the design is decorative.
3. **Do the three archetypes actually play differently?** Hide the archetype — can you still guess it from the *decisions*? If not, identities aren't deep enough.
4. **Does the read-react loop create real choices?** Or is the optimal response to an intent layout always obvious?

**Designer habits:** separate "what I intended" from "what happened" (confusion is data, not user failure) · watch hands not faces (unplayed cards are as informative as played ones) · instrument everything (log every card play & end-of-turn meter value) · kill darlings (cut statuses that don't earn their complexity) · assume a dominant strategy exists and try to break the game yourself.

---

## Open Threads
- Full enemy roster & complete voice-intent set
- Relic design space (where build variety lives) → proposal in [`allies.md`](allies.md) (2026-11-06)
- What receptive enemies grant (mirror to the hostile-draw reward)
- Whether the default hostility card is removable
