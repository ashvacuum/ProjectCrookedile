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

1. **Poll Rating can go below zero**, down to -10, once the rival party is in. A hostile district starts its fights
   behind.
2. **Attack ads are announced in the morning and land that night**, so the player has the day to answer them.
3. **The map decides part of the final fight.** Districts the player leads help against the Incumbent; districts he
   leads hurt. He is retuned so careful bots still win about 10%.
4. **Ads can be bought from anywhere; community work needs the player there.**

## Rules built so far

- Poll Rating is **earned** (debates, clean outreach; it doesn't fade) plus **bought** (dirty outreach; it fades every
  night). 1 point is 1 starting Opinion, capped by fight: standard, elite, boss (`OutreachConfig`).
- Each night a district the player didn't visit that day loses its Machine Presence, bought first. Then bought Poll
  Rating fades everywhere.
- Every change is recorded with its day and reason (`RunState.PollChangesOn`). Today's and yesterday's are kept and
  saved.
- **Morning report:** from Day 2, the day opens with every district, highest first: how far it moved since yesterday
  morning, why, and where it stands. It counts as read when closed.

## Starting numbers for the next steps (to be tested)

| What | Cost | Effect |
|---|---|---|
| Ads | ₱20,000, dearer for each extra ad in that district that day | +4 bought, fading 2 a night |
| Community work | 2 hours, in the district the player is in | +3 earned, doesn't fade |
| Rival attack ads | — | From 1 district at -3, up to 3 districts at -5 by Day 6, mostly the player's strongest |

## Build order

- [x] **1. Show it:** ratings on the map labels, a popup per district, the head start on the location card, the
  morning report. No rule changes.
- [ ] **2. Spend on it:** ads and community work. The playtest bots learn both.
- [ ] **3. The rival party:** attack ads and their warnings, ratings below zero, the effect on the final fight, and a
  balance pass.
- [ ] **4. Outreach events:** at least one per district, better ones as Familiarity rises. Fills Affluent Subdivision
  and Exclusive Village, which have little or nothing today.
- [ ] **5. Notoriety:** the price of dirty money.
