# Regional Campaign

> **Kind:** Design · **Status:** Partly built · **Updated:** 2026-12-31
>
> **Summary:** Poll Rating per district: how the player sees it, spends money and hours on it, and how the rival party fights back. Agreed plan, starting numbers and build order.
>
> **Source of truth:** this doc · **Related:** [`metagame-campaign.md`](metagame-campaign.md) · [`campaign-encounters.md`](campaign-encounters.md) · [`naming-glossary.md`](naming-glossary.md) · [`ui-elements.md`](ui-elements.md)

Every district except HQ has a **Poll Rating**: how much its voters like the player. It adds starting Opinion to
fights there. This feature puts it on the map, gives Funds and hours a use in every district, and gives the player a
rival who fights for the same voters.

## Decisions (agreed 2026-12-28)

1. **Poll Rating can go below zero**, down to -10. A hostile district starts its fights behind. In now for what the
   player does (lost debates, refused Favors, snubs); the rival party's ads join it in step 3. Staying away never
   takes a district below 0.
2. **Attack ads are announced in the morning and land that night**, so the player has the day to answer them.
3. **The map decides part of the final fight.** Districts the player leads help against the Incumbent; districts he
   leads hurt. He is retuned so careful bots still win about 10%.
4. **Ads can be bought from anywhere; community work needs the player there.**

## Rules built so far

- Poll Rating is **earned** (debates, clean outreach; it doesn't fade) plus **bought** (dirty outreach; it fades every
  night). Each point is 1.5 starting Opinion, up to 15 in any fight, elites and bosses included (`OutreachConfig`).
- Below 0 it takes starting Opinion instead: the lowest rating, -10, takes 15.
- Each night a district the player didn't visit that day loses its Machine Presence, bought first, stopping at 0. Then
  bought Poll Rating fades everywhere.
- Every change is recorded with its day and reason (`RunState.PollChangesOn`). Today's and yesterday's are kept and
  saved.
- **Morning report:** from Day 2, the day opens with every district, highest first, as a two-sided bar that moves
  from yesterday morning's rating to today's, one reason at a time. It counts as read when closed.
- **Battle opening:** the Opinion Meter opens at the battle's own start, a banner says what the district thinks of the
  player ("HOME CROWD!" or "TOUGH CROWD!"), and the meter moves by it. A district at 0 says nothing.
- **Ads** (`RunState.TryRunAd`): Funds for bought Poll Rating, in any district but HQ, from anywhere, at any hour. Each
  ad in a district makes the next one there dearer until the next day.
- **Community work** (`RunState.TryCommunityWork`): hours for earned Poll Rating in the district the player is in. The
  clock runs, so late stops can arrive meanwhile.
- **Dirty moves** (`RunState.TryPlayDirty`): money or votes at once, in the district the player is in, each move once a
  day. Every one adds its own Scandal to the deck. They are a list on `OutreachConfig` (`DirtyMove`: a name, a price and
  any outcomes an event can give), behind "Play dirty" in the district's popup.
- **A Scandal buys something for the build**, not only money or votes: a **key card** or a **key ally**. Both come from
  the pillar the deck leans on most (`PillarConfig`: each class's three pillars, their key cards and key allies). A deck
  with no build yet is offered one from each pillar, so the pick starts one. The key card arrives already upgraded.
- **Scandals steer debate rewards to the build:** each one carried makes one more card of a debate's offer come from the
  pillar the deck leans on, at the rarity rolled (`CardDatabase.GenerateRewardOffer`). A clean run's offers stay random.
- **A fixed debate can be skipped** (`RunState.SkipDebate`): it counts as won for the district's Poll Rating, and
  its reward card is still offered at the base tier, but it pays no Funds and brings no ally. Bosses can't be fixed.
- **Scandals are the player's Notoriety.** There is no second meter: the count is the Scandals in the deck, and enemies
  latch onto the ones held in a fight ([`core-design.md`](core-design.md), Card types).
- **Shakedowns** (`RunState.RollShakedown`): people take advantage of a candidate with Scandals. On the way into a
  place where one waits, their event may open first; the visit follows it. The chance rises with the hidden Scandals carried
  (20%, 40%, then 60%), at most one stops the player a day, and bosses are never held up. Every one has an answer that
  costs no Funds. Each hush payment raises the next price. They are a list on `OutreachConfig` (`Shakedown`).
- **Breaking a story** (`RunState.BreakStory`): the blackmailer has the story on one hidden Scandal, picked at random
  and named in the event. When the press or an ally goes public with it, that Scandal becomes Breaking News
  ([`core-design.md`](core-design.md), Card types): stronger, no longer something to be blackmailed over, and out of
  the deck by itself after three days (`OutreachConfig.StoryDays`).
- **Debates:** a win raises the district's Poll Rating and a loss lowers it: 3 for a standard fight, 5 for an elite, 8
  for a boss.
- **Investing** (`RunState.CanInvestIn`): the day's first community work or won debate invests in the district it
  happens in. One a day over the whole map, so the player picks a community to stand by. Ads never count: money buys a
  rating, not trust. A loss doesn't use up the day, and neither does a district with nothing left to give.
  `OutreachConfig` can switch debate wins off.
- **Familiarity** (Unknown, Acquainted, Established, Trusted) rises a level with each investment; some outreach events
  raise it too. It never falls. It opens better event options.
- **Community rewards:** each investment earns that district's next reward. Familiarity from events earns none, and
  costs none. As soon as the map would open (`CampaignController.OfferReward`) the district levels up on screen: its
  Poll Rating, then a bar of its rewards with the next one ahead, then the pick. A card can be skipped. The
  rewards are a list of outcomes on `OutreachConfig`, so they can be anything an event can give.
- Ads and community work are choices in the district's popup, reached from its map label or its row in Poll Ratings and the morning
  report (the gamepad's way in). The numbers are on `OutreachConfig`.

| What | Cost | Effect |
|---|---|---|
| Ads | ₱20,000, then ₱10,000 more for each extra ad in that district that day | +4 bought, fading 2 a night |
| Community work | 2 hours, in the district the player is in | +3 earned, doesn't fade; can be the day's investment |

| Dirty move | Price | Effect | Scandal |
|---|---|---|---|
| Shake down a contractor | free | +₱100,000 and an upgraded key card | Ghost Project |
| Troll farm | ₱20,000 | +3 bought there each morning for 3 days (more mornings add up) and an upgraded key card | Leaked Group Chat |
| Vote buying | ₱40,000 | +8 bought there at once and a key ally | Stapled Ballot |
| Nephew on the payroll | free | a key ally | Nephew on Payroll |
| Undeclared gift | free | +₱60,000 and an upgraded key card | Invalid SALN |
| Fix a debate | ₱30,000 | skip one debate and still pick its reward card | Planted Question |

| Who stops you | Where | What they want | What refusing costs |
|---|---|---|---|
| The press | news stops | ₱40,000 to hold the story, or ₱100,000 to bury a Scandal for good | 5 Poll Rating there, and the story breaks. Calling the bluff: half the time nothing, else 3 Poll Rating everywhere and it breaks |
| An auditor | Civic Center | ₱30,000 | an hour of paperwork |
| A donor | Business District | a small Favor | 5 Poll Rating there |
| One of your allies, once a run | HQ | ₱30,000 | the ally leaves and the story breaks. A class's starting ally never asks |
| The fixer | his back room | a big Favor, for burying a Scandal | nothing |

Clean money is short so that this tempts: starting Funds, win Funds and honest donors were cut on 2026-12-28, and the
dirty options in events (a bribe, a kickback, a donor's favour) were raised
([`campaign-encounters.md`](campaign-encounters.md) §9).

| Investment in a district | Reward |
|---|---|
| 1st | Choose 1 of 3 Enhanced cards |
| 2nd | Choose 1 of 3 Rare cards |
| 3rd | Choose 1 of 3 allies, from the elite pool for the class |

## Starting numbers for the next steps (to be tested)

| What | Cost | Effect |
|---|---|---|
| Rival attack ads | — | From 1 district at -3, up to 3 districts at -5 by Day 6, mostly the player's strongest |

## Build order

- [x] **1. Show it:** ratings on the map labels, a popup per district, the head start on the location card, the
  morning report. No rule changes.
- [x] **2. Spend on it:** ads and community work. Careful playtest bots buy ads for the fight they are walking into,
  keeping ₱100,000 for shops, and do community work with hours nothing else fits
  (`PlaytestConfig.PollSpends` turns either off, to measure what it adds; `PlaytestConfig.PollPlan` sets how
  freely they buy ads and whether they do community work first).
- [x] **2b. Reward coming back:** community work or a won debate invests in a district, one a day, for cards or an ally.
- [x] **2c. Dirty moves:** shakedowns, troll farms and vote buying, Scandals enemies latch onto, and less clean money.
  `PollPlan.PlayDirty` and `PollPlan.MostScandals` set whether playtest bots do it and when they stop.
- [x] **2d. Scandals worth taking:** key cards, key allies and skipped debates for them, and Scandals that can be played.
- [ ] **3. The rival party:** attack ads from both sides and their warnings, the Incumbent's own rating per district, the
  effect on the final fight, and a balance pass.
- [ ] **4. Outreach events:** at least one per district, better ones as Familiarity rises. Fills Affluent Subdivision
  and Exclusive Village, which have little or nothing today.
- [ ] **5. Notoriety events:** what comes looking for a candidate who carries enough Scandals. Shakedowns are built;
  still open: events that only a notorious candidate gets offered.
