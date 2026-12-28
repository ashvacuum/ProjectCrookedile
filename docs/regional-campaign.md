# Regional Campaign

> **Kind:** Design · **Status:** Partly built · **Updated:** 2026-12-28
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
  night). 1 point is 1 starting Opinion, capped by fight: standard, elite, boss (`OutreachConfig`).
- Below 0 it takes starting Opinion instead, under the same caps.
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
- **Familiarity** (Unknown, Acquainted, Established, Trusted) is what continued investment builds. The day's first
  community work in a district raises it one level there, so trust takes coming back on another day; some outreach events
  raise it too. Ads never do: money buys a rating, not trust. It never falls.
- **Familiarity rewards:** each level pays once per district, however it was reached. The pick opens as soon as the map
  would (`CampaignController.OfferReward`). A card can be skipped. What each level gives is an outcome on
  `OutreachConfig`, so it can be anything an event can give.
- Ads and community work are choices in the district's popup, reached from its map label or its row in Poll Ratings and the morning
  report (the gamepad's way in). The numbers are on `OutreachConfig`.

| What | Cost | Effect |
|---|---|---|
| Ads | ₱20,000, then ₱10,000 more for each extra ad in that district that day | +4 bought, fading 2 a night |
| Community work | 2 hours, in the district the player is in | +3 earned, doesn't fade; Familiarity up a level, once a day per district |

| Familiarity | Reward, once per district |
|---|---|
| Acquainted | Choose 1 of 3 Enhanced cards |
| Established | Choose 1 of 3 Rare cards |
| Trusted | Choose 1 of 3 allies, from the elite pool for the class |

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
- [x] **2b. Reward coming back:** community work raises Familiarity, and each level gives cards or an ally.
- [ ] **3. The rival party:** attack ads and their warnings, the effect on the final fight, and a
  balance pass.
- [ ] **4. Outreach events:** at least one per district, better ones as Familiarity rises. Fills Affluent Subdivision
  and Exclusive Village, which have little or nothing today.
- [ ] **5. Notoriety:** the price of dirty money.
