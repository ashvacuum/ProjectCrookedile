# Allies — the run's build-warping layer

> **Kind:** Design · **Status:** Built · **Updated:** 2026-12-29
>
> **Summary:** What allies are for, where a run gets them (a starting ally per class, events, elite wins, boss wins), how they're lost, class pools, and a starter roster. Allies are fully built: sources, event losses, ally-gated events and the Faith Leader boss pool. Only events take allies, apart from a one-charge ally, who leaves once used.
>
> **Source of truth:** this doc · **Related:** [`core-design.md`](core-design.md) · [`metagame-campaign.md`](metagame-campaign.md) · [`campaign-encounters.md`](campaign-encounters.md) · [`naming-glossary.md`](naming-glossary.md)

Allies are what the design docs call **relics**; the code name is Ally (`AllyData`, `RunState.Allies`,
`RecruitAllyOutcome`, `HasAlly`; see `naming-glossary.md`). `core-design.md` §9 names them "the real depth layer" and
leaves the design space open. This doc fills it.

---

## 1. What an ally is for

An ally is a person in your campaign's orbit (a fixer, a driver, a pollster, a pastor) who changes **how you play
for the rest of the run**. That is the build-warping layer, not a flat stat bump. "Draw 1 at battle start" is the
weakest kind of ally and most of today's roster is that kind.

Every ally does one of three jobs:

1. **Pays off a setup.** It rewards a plan the player builds: "the first conversion each battle gives that Fanatic
   +1 stack", "your first Policy each battle costs 0". Battles are judged by how well a setup pays off, so allies
   should widen that gap, not shrink it.
2. **Shapes the map.** Travel, encounter duration, Funds, entry windows. Traffic is meant to shape choices
   (`metagame-campaign.md`), and these allies are the counterplay.
3. **A deal with a cost.** A strong upside with a political downside: "+1 energy each turn, but each battle starts
   with one enemy at +2 Hostility". Only boss rewards carry costs (§2).

**Constraints**

- Every number is tunable data on the ally asset, never a constant.
- No ally hands out cheap or repeatable Hostility reduction: reducers are scarce by design. **Exception: Faith
  Leader** (decided 2026-12-08), whose class verb is calming: her allies may calm once per battle (e.g. Church Mother,
  Soothe 3 at battle start) or pay off enemies turning receptive, but never calm every turn. See
  [`faith-leader-class.md`](faith-leader-class.md) (Allies).
- The pool is justified by Faith Leader first. Nepo Baby and Celebrity are provisional; their pools follow their
  designs.
- Each ally has an authored description. The generated text is a fallback, not the card.

## 2. Where allies come from

| Source | What you get | Pool | Status |
|---|---|---|---|
| Story events | One named ally, fixed by the event (`RecruitAllyOutcome`) | Hand-wired per event | **Built** |
| Elite win | One at random (`AllyDatabase` sets how many), claimed with a Recruit button on the reward screen | Elite pool for your class, minus allies you hold | **Built** |
| Boss win | Pick 1 of 3 on the battle's reward screen ("Choose an ally"), on top of the full Credibility restore | Boss and elite pools for your class: a **mix** of pure and costly allies. Boss-pool allies appear only here | **Built** |
| Community reward | Pick 1 of 3 for the third investment in a district ([`regional-campaign.md`](regional-campaign.md)) | Elite pool for your class, minus allies you hold | **Built** |
| Shop | Hire 1 of the shop's `AllyCounter` board (3 by default) for Funds, priced by rarity | Generic allies (no class) from the shop and elite pools, minus allies you hold | **Built**. No Shop-pool allies are authored yet, so for now it is the 28 generic elite allies (decided 2026-12-24) |

- **Elites** are the hard optional fights against a named rival you choose to take on (decided 2026-12-15): Barangay
  Tanod (map, days 5-6), Merienda at Aling Corazon's (Merienda Invitation, days 4-6), The Televangelist (The Healing
  Crusade, days 3-5) and The Dynast (An Audience with Doña Agila, days 5-6), moved later on 2026-12-24. Marked by `BattleEncounterData.IsElite`
  (next to `IsBoss`; the encounter CSV's `is elite` column sets it). Their four rows in `Game Encounter Pool` carry
  pool weight 4. A careful playtest-bot campaign fights 2.7 of them on average (3.0 before the move). A loss costs the elite Credibility range on `OriginDatabase`.
- **Boss offers mix pure and costly allies.** Of the three offered, at least one is pure and at least one carries a
  cost when the pool allows it, so the pick is a real decision rather than an obvious one.
- Offers never repeat an ally the run holds. An empty pool offers fewer choices, never a duplicate.
- Story allies stay hand-wired: they're narrative, and the event's text names them.
- Ordinary fights keep rewarding cards only.

## 3. Losing allies

Any ally can be lost. Politics runs on loyalty, and losing a friend should hurt the way a Turncoat does in battle:
painful, memorable, recoverable.

- **Event outcomes** can take an ally away: a named one ("Sell out your source" loses Anonymous Tip) or a random
  one, through `LoseAllyOutcome` (built).
- **Only events take allies, with one exception.** A one-charge ally leaves the run once it's used, through
  `LoseAllyEffect`; Hail Mary is the only one (decided 2026-12-22). Losing a battle never costs an ally; there is no
  run-wide loss rule (decided 2026-12-16).
- **Allies open events.** A pool row or an option can require an ally (`HasAlly`, built), so who you've recruited
  changes what the campaign offers: the `Game Encounter Pool` and Leaked Group Chat already gate on one.
- A lost ally returns to its pool, so a run can meet them again.
- The map says who left and why. The run summary only counts the allies recruited.

## 4. Class pools

Pools are **mostly class-specific**. Each ally carries an origin tag, the way class cards do; an untagged ally is
shared. Roughly two thirds of each class's elite and boss pools are its own, plus a small shared set (map and economy
allies, mostly).

### 4.1 Starting allies (built)

Each class starts the run with one **starting ally**, its innate passive, the way Slay the Spire's starter passive
is a relic. The old origin passives were converted in place (2026-11-06). One system holds every persistent passive: it shows in the same ally bar, follows the
same save path, and a boss ally can be designed to upgrade or replace it.

Each starting ally carries its class's relic, so the relic is a person. The class docs own the relic text.

| Class | Starting ally | Note |
|---|---|---|
| Faith Leader | The Deacon: whenever an enemy turns receptive, deal it 3 Sway | Relic in [`faith-leader-class.md`](faith-leader-class.md); was +1 energy on your first turn |
| Nepo Baby | Inside Track: Skim 1 at the start of your turn | Relic in [`nepo-baby-class.md`](nepo-baby-class.md); replaced Personal Assistant, now a shared elite ally (core-design.md §9) |
| Celebrity | Publicist, carrying Captivating Smile: start each battle with 5 Glamour | Relic in [`celebrity-glamour-iou.md`](celebrity-glamour-iou.md); was "every enemy starts Exposed" |

`OriginDatabase` names each class's `StartingAlly`; `RunState.Create` recruits it, so it sits in `RunState.Allies`
with every other ally and saves the same way. A battle with no run (the playtest bot's standalone fights) uses the
origin's starting ally; `BattleManager.ConfigureForSimulation` can pass other allies or none (play-mode tests pass
none). The ally assets live in `Assets/Data/Allies/` and kept their old asset GUIDs. A run saved before save schema v4
gets its starting ally back on load; from v4 on, a missing starting ally was lost and stays lost.

## 5. Starter roster

Faith Leader first. Names and numbers are placeholders to tune.

### Faith Leader — elite pool (built)

Only allies that touch a Faith Leader pillar (Guilt, Fanatics, conversion) carry the class tag; generic ones sit in
the shared elite pool below.

| Ally | Effect | Job |
|---|---|---|
| Prayer Circle | At battle start, a random hostile enemy gains 1 Guilt | Setup payoff |
| Choir Director | Each enemy you convert gains 1 Conviction for the battle, so that Fanatic pushes harder | Setup payoff |
| Collection Plate | Each conversion: gain 3 Support | Setup payoff |
| Testimony | Each conversion: raise Opinion by 3 | Setup payoff |

Choir Director stands in for "the Fanatic follows a turn longer" until the Fanatic numbers settle (§6.2). Cut for now:
Confessor (Guilt on a hostile enemy gains 1 Support) and Altar Server (first Policy each battle costs 0).

### Faith Leader — boss pool (built, mixed)

| Ally | Effect | Cost |
|---|---|---|
| Megachurch Board | The conversion Policy (Gospel) is in play every battle (`PutPolicyInPlayEffect` at battle start) | Your Guilt cards cost +1 (cards in the deck at battle start whose effects apply Guilt) |
| Firebrand Preacher | Fanatics push +3 (each convert gains 3 Conviction) | A disillusioned Fanatic goes to +3 Hostility instead of neutral |
| Revival Tent | The first enemy you convert each battle needs no conversion Policy | none |
| Tithe Collector | +3,000 Funds at each turn start while every enemy is Receptive, paid at once (not banked to day end yet) | none |

Revival Tent deliberately bends the rule that conversion happens only while a conversion Policy is in play. It is a
boss reward, so the exception is earned (kept, decided 2026-11-21). Megachurch Board stacks with a Gospel the player
plays, the same as two copies (decided 2026-11-21).

### Celebrity — elite pool (built)

Glamour, Debt and Signature Line payoffs.

| Ally | Effect |
|---|---|
| Paparazzi | Battle start: gain 3 Glamour |
| Fan Club | Every 3rd turn: gain 3 Glamour |
| Stylist | When an enemy turns hostile: gain 2 Glamour |
| Red Carpet | First turn: gain 3 Glamour and draw 1 |
| Ghostwriter | First turn: add a Signature Line to your hand |
| Hype Reel | Every 3rd card you play adds a Signature Line to your hand |
| Viral Team | Each token-generating effect (Signature Line, Movie Quote) creates one more (`ExtraTokenCopiesEffect`) |
| Business Manager | Turn start with Debt: gain 2 Support |
| Bail Bondsman | When Debt goes unpaid: gain 3 Support |

Viral Team adds one copy per generating effect, not per card, so an effect that makes two Signature Lines makes three.
Junk (Scandals, Heckles) is never copied.

### Nepo Baby — elite pool (built)

Burn, Replay, Pull, Return and Calm payoffs. None reward Hostility, and none reduce it (`nepo-baby-class.md` §3).

| Ally | Effect |
|---|---|
| Trust Fund | The first card you exhaust each turn draws 1 |
| Yacht Club | Exhausting a printed-cost 2+ card: gain 1 AP, once per turn |
| Old Boys' Club | Exhausting a printed-cost 3+ card: +1 Conviction until end of turn |
| Sexton | Each card you exhaust: gain 2 Support |
| Old Money | Every 3rd turn: the next non-Policy card resolves twice |
| Butler | First turn: pull a card of your choice from the draw pile, no Hostility cost |
| Legacy Admission | Turn 4: take a card back from exhaust; every enemy gains 2 Hostility |
| Family Office | Turn start with no hostile enemy: gain 3 Support |

### Shared pool

| Ally | Pool | Effect | Cost |
|---|---|---|---|
| The Driver | Elite | −25% travel time | none |
| Personal Assistant (built) | Elite | Once per battle, you may redraw your opening hand | none |
| Spin Doctor (built) | Elite | HQ's heal restores 20% of max Credibility instead of 10% | none |
| Hype Man (built) | Elite | Each Rhetoric you play: +1 Conviction until end of turn | none |
| Pulpit (built) | Elite | Your first Pressure each turn: +2 Conviction until end of turn | none |
| Sermon Notes (built) | Elite | First turn: +2 Conviction until end of turn | none |
| Altar Call (built) | Elite | When an enemy turns receptive: +1 Conviction until end of turn | none |
| Usher (built) | Elite | Battle start: gain 4 Support | none |
| Sunday School Teacher (built) | Elite | Each Policy you play: gain 2 Support | none |
| Hymnal (built) | Elite | End your turn with an empty hand: gain 3 Support | none |
| Youth Pastor (built) | Elite | First turn: draw 2 | none |
| Church Bulletin (built) | Elite | Battle start: skim 3 | none |
| Bible Study Group (built) | Elite | Every 4th card you play draws 1 | none |
| Chief of Staff (built) | Elite | −25% encounter time | none |
| Coffee Run (built) | Elite | Every 3rd turn: +1 AP | none |
| Advance Team (built) | Elite | Turn 2: +1 AP | none |
| Teleprompter (built) | Elite | First turn: the next non-Policy card resolves twice | none |
| Closer (built) | Elite | When an enemy leaves the fight: +1 AP | none |
| Bodyguard (built) | Elite | The first time your Support drops each battle: gain 4 Support | none |
| Lawyer (built) | Elite | The first time the meter moves against you each turn: gain 2 Support | none |
| Pollster (built) | Elite | Turn start at or below half Opinion: gain 3 Support | none |
| Security Detail (built) | Elite | From turn 3, Support no longer expires between turns | none |
| Note Taker (built) | Elite | The first card you discard each turn draws 1 | none |
| Oppo Researcher (built) | Elite | Turn 3: return a card from discard to hand | none |
| Copy Editor (built) | Elite | First turn: upgrade a card in hand for this battle | none |
| Social Media Manager (built) | Elite | Every 5th card you play: raise Opinion by 2 | none |
| Warm-Up Act (built) | Elite | Battle start: +1 Conviction for the battle | none |
| Debate Coach (built) | Elite | Each Pressure you play: gain 1 Support | none |
| Hot Mic (built) | Elite | When an enemy turns hostile: +1 Conviction until end of turn | none |
| Campaign Manager (built) | Boss | Card rewards show 4 choices instead of 3 (`ExtraCardRewardChoicesPassive`) | none |
| Party Machine (built) | Boss | +1 energy each turn | Each battle starts with one random enemy at +2 Hostility |
| Dark Money Donor (built) | Boss | +100,000 Funds now (`AllyData` on-recruit outcomes) | −10 max Credibility |
| Speechwriter (built) | Story (Pop Quiz Debate Prep: "Hire the speechwriter", 25,000 Funds) | Once per battle, at your turn start, discard any number of cards and draw that many | none |

### Existing story allies

These keep their events and gain a class tag.

| Ally | Effect today | Granted by |
|---|---|---|
| Anonymous Tip | Battle start: draw + Support | Leaked Group Chat, Whistleblower |
| Burner Phone | Battle start: draw | Leaked Group Chat |
| Opposition File | Battle start: draw | Data Leak Offer |
| Crowd Control | Opinion when an enemy turns receptive | Endorsement Offer |
| The Beef | Support on Hostility changes | Endorsement Offer |
| Fixer's Cousin | Makes a card free every Nth play | Old Friend, New Ask |
| Hail Mary | One charge: when Opinion drops to 10% or less, even to 0, raises it by 10 and leaves | Old Friend, New Ask |
| Devil's Advocate | Riles the room when enemies turn receptive | Focus Group Invite ("Hire the holdout") |
| The Driver | −25% travel time | the shared elite pool |

Demo target: about 15–18 allies across the pools.

## 6. Open calls

1. **Fanatic tweaks** (Choir Director, Firebrand Preacher) depend on the Fanatic numbers still open in
   `needs-detailing.md` §1.
2. **Revival Tent:** keep the conversion-without-Policy exception, or not?
3. **Can a starting ally be lost?** Proposed: exempt from an event's random loss, but a boss ally may replace it by name (the
   Slay the Spire starter-relic upgrade).

## 7. What building it takes

- **Built:** `AllyData.Pool` (Starting, Story, Elite, Boss, Shop), `AllyData.Origin` (null = shared) and `HasCost`, which the
  boss offer reads; `BattleEncounterData.IsElite`. Story allies await their class tags. Every ally has a source: a pool or a named event option.
- An ally pick after elite and boss wins, reusing the card-pick screen; the bot harness mirrors it.
- `LoseAllyOutcome` (named or random), and `LoseAllyEffect` from inside a battle; saves already store allies by ID, so a removal needs no schema change.
- New effects only where the building blocks fall short: "a Policy starts in play" (built: `PutPolicyInPlayEffect`), "card rewards show +N" (built: `ExtraCardRewardChoicesPassive`), the two
  Fanatic tweaks. Every other ally above composes from existing triggers, conditions and effects.
- **Built:** the Database window's Allies tab shows pool, class and cost columns, filters by pool, and warns on an
  empty authored description.
