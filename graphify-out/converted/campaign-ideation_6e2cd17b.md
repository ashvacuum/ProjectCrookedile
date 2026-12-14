<!-- converted from campaign-ideation.xlsx -->

## Sheet: README
|  | Crookedile — Campaign Ideation Sheet |
| --- | --- |
|  | A week of campaign content, in the shape the code actually reads. |
|  | How to use |
|  | 1. Fill in the Encounters tab — one row per encounter you want to exist. |
|  | 2. Fill in Event Options for every row whose Type is Event. |
|  | 3. Watch the Day Plan tab: it counts what is eligible each day and flags empty days. |
|  | 4. When a week reads well here, author the assets in Unity and check it in |
|  |    Crookedile -> Encounter Designer (Timeline + Dependencies tabs). |
|  | Colour legend |
|  | Yellow — you fill this in |
|  | Grey — formula, leave alone |
|  | Green — worked example row, overwrite when you start |
|  | Every column maps to a real serialized field — see the Field Map tab for the exact class |
|  | and field name, so nothing ideated here turns out to be unauthorable. |
|  | Fixed facts about the system (as built) |
|  | - A day offers CampaignFlow._locationsPerDay locations (default 3), drawn from the pool. |
|  | - A day gives RunState.MaxHours hours (default 3). Each encounter costs HourCost. |
|  | - The run ends when Day > EncounterPoolData.Days (default 7). |
|  | - Guaranteed entries always appear in their window, ahead of the random picks. |
|  | - OncePerRun entries are excluded once visited; others can repeat. |
|  | - Chaining is a property of a CHOICE only (GoToEncounterOutcome on an EventOption). |
|  |   Encounters have no unconditional 'and then'. |
|  | - The target's TYPE decides what a chain does: point it at a Battle to start a fight. |
## Sheet: Day Plan
| Day Plan — the week at a glance |  |  |  |  |  |  |  |  |  |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Columns E-I are formulas over the Encounters tab. Coverage flags any day the pool cannot fill. |  |  |  |  |  |  |  |  |  |
| Day | Beat / what this day is for | Locations Offered | Hours | Eligible | Battles | Events | Guaranteed | Coverage | Notes / intent |
| 1 | Opening — teach the loop, one clean fight | 3 | 3 |  |  |  |  |  | Guarantee the opener. New players should not roll a dud first day. |
| 2 | First real choice — an event with a cost either way | 3 | 3 |  |  |  |  |  | Introduce Funds/Credibility as a tradeoff before anything gates on them. |
| 3 |  | 3 | 3 |  |  |  |  |  |  |
| 4 | Midpoint — the consequence of day 2 lands | 3 | 3 |  |  |  |  |  | Good day for a HasVisitedEncounter gate to pay off. |
| 5 |  | 3 | 3 |  |  |  |  |  |  |
| 6 | Pressure — hardest non-boss day | 3 | 3 |  |  |  |  |  | Deck should be big enough that a hard fight is winnable but not free. |
| 7 | Election Day — the boss | 3 | 3 |  |  |  |  |  | Guaranteed boss. End Day is replaced by 'Face the boss' — the finale can't be skipped. |
|  | Total encounters authored |  |  |  |  |  |  |  |  |
|  | A day the player can actually fill needs Eligible >= Locations Offered, or the same |  |  |  |  |  |  |  |  |
|  | encounters repeat. OncePerRun entries drop out of the pool once visited, so later days |  |  |  |  |  |  |  |  |
|  | need MORE authored content than early ones, not less. |  |  |  |  |  |  |  |  |
|  |  |  |  |  |  |  |  |  |  |
|  | Hours are the real budget: 3 hours vs 3 locations at 1h each means the player clears the |  |  |  |  |  |  |  |  |
|  | day. Make a location cost 2h and the day becomes a choice instead of a checklist. |  |  |  |  |  |  |  |  |
## Sheet: Encounters
| Encounters |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| One row per encounter asset. Columns map 1:1 to EncounterData + EncounterPoolEntry — see Field Map. |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| Asset Name | Display Name | Type | Blurb (one line, shown under the button) | Hour Cost | First Day | Last Day (0=open) | Drop Weight | Pool Weight (-1=inherit) | Once Per Run | Guaranteed | Is Boss | Enemies / Session | Requirements (hard gate) | Boost If | Boost x | Notes |
| Enc_PlazaHecklers | Hecklers at the Plaza | Battle | A knot of paid hecklers is working the crowd before you even speak. | 1 | 1 | 3 | 1 | -1 | TRUE | TRUE | FALSE | 2x Heckler, 1x Swing Voter |  |  | 2 | Day-1 opener. Guaranteed so the run always starts on a fight. |
## Sheet: Event Options
| Event Options |  |  |  |  |  |  |
| --- | --- | --- | --- | --- | --- | --- |
| One row per option on an Event. Requirements gate it (shown disabled with the reason); Outcomes apply on pick. |  |  |  |  |  |  |
| Event (Asset Name) | Option Label | Requirements | Outcomes | Leads To (chain target) | Result Text | Notes |
| Enc_FixerOffer | Take the envelope |  | AdjustFunds +200; AdjustCredibility -1 |  | You do not count it. That would be rude. | The easy option always costs Credibility. |
| Enc_FixerOffer | Refuse him, loudly |  | AdjustCredibility +1; GoToEncounter | Enc_FixersMen | He smiles, and makes a call. They are waiting outside. | Chain into a Battle — this is how an event starts a fight. |
| Enc_FixerOffer | Remind him what he owes you | HasVisitedEncounter: Enc_PlazaHecklers | AdjustFunds +400 |  | He stops smiling. He pays. | Gated option — locked until the player has done the earlier encounter. |
## Sheet: Reference
| Reference — what you can actually author |  |  |  |
| --- | --- | --- | --- |
| The complete set of RunOutcome and RunRequirement types as built. Anything not here needs new code. |  |  |  |
| Kind | Type name (as it appears in Unity) | What it does | Authoring note |
| Outcome | AdjustFundsOutcome | Signed change to Funds, clamped at zero. | Signed — an option can cost money. |
| Outcome | AdjustCredibilityOutcome | Signed change to Credibility. | Credibility is a meta axis, not a battle one. |
| Outcome | GainCardOutcome | Adds a specific card to the deck. | Pick the card asset directly. |
| Outcome | GainRandomCardOutcome | Adds a random card, filterable. | Uses RunState.Rng — seed-reproducible. |
| Outcome | RemoveCardOutcome | Removes a specific card. | No-ops if the deck doesn't have it. |
| Outcome | UpgradeRandomCardOutcome | Upgrades a random upgradeable card. | Silent no-op if everything is upgraded. |
| Outcome | UpgradeChosenCardOutcome | Opens a picker; player upgrades one. | Picker won't open on an empty candidate list. |
| Outcome | RemoveChosenCardOutcome | Opens a picker; player removes one. | Optionally restricted by CardType. |
| Outcome | GoToEncounterOutcome | Chains straight into another encounter. | TARGET TYPE DECIDES: a Battle target starts a fight. This is the only way an event starts a battle. |
| Outcome | GrantRelicOutcome | Grants a relic. Duplicates ignored. | Relic runtime is built; 5 prototypes exist. |
|  |  |  |  |
| Requirement | HasVisitedEncounter | True once a given encounter has been resolved. | The backbone of unlock chains. |
| Requirement | FundsAtLeast | Funds >= N. | Gate the bribe options. |
| Requirement | CredibilityAtLeast | Credibility >= N. | Gate the options only a clean politician gets. |
| Requirement | HasRelic | Run holds a specific relic. |  |
| Requirement | DayAtLeast | Day >= N. | Prefer the pool's First/Last Day for pure timing. |
| Requirement | (Negate toggle) | Any requirement can be inverted in place. | Mutually exclusive branches cost no extra type. |
|  |  |  |  |
| Where used | Pool entry Requirements | HARD gate — encounter can't appear at all. | Solid arrow in the Dependencies tab. |
| Where used | Pool entry BoostIf | SOFT — multiplies draw weight by Boost x. | Dotted arrow in the Dependencies tab. |
| Where used | EventOption Requirements | Option renders disabled, with the reason. | Locked options stay visible — a gated event shouldn't read as a shorter event. |
## Sheet: Field Map
| Field Map — sheet column to C# field |  |  |  |  |
| --- | --- | --- | --- | --- |
| So a filled-in row can be typed into the Unity inspector without guessing. |  |  |  |  |
| Sheet | Column | C# class | Serialized field | Note |
| Encounters | Asset Name | (the .asset filename) | — | ID is a GUID auto-generated on create; you never type it. |
| Encounters | Display Name | EncounterData | _displayName | Falls back to asset name when blank. |
| Encounters | Blurb | EncounterData | _blurb | Rendered under the location button. |
| Encounters | Hour Cost | EncounterData | _hourCost | Default 1. Above the player's Hours = shown disabled. |
| Encounters | Drop Weight | EncounterData | _dropWeight | The encounter's own chance. 0 or less = never drawn. |
| Encounters | Type | (subclass) | — | BattleEncounterData or EventEncounterData. |
| Encounters | Enemies / Session | BattleEncounterData | _session | A BattleSession. No session = the encounter refuses to start. |
| Encounters | Is Boss | BattleEncounterData | _isBoss | Replaces End Day with 'Face the boss' on that day. |
| Encounters | First / Last Day | EncounterPoolEntry | _firstDay / _lastDay | Last Day 0 = open-ended. |
| Encounters | Pool Weight | EncounterPoolEntry | _weight | -1 = inherit the encounter's own Drop Weight. |
| Encounters | Once Per Run | EncounterPoolEntry | _oncePerRun | Default TRUE. Excluded once visited. |
| Encounters | Guaranteed | EncounterPoolEntry | _guaranteed | Always appears in its window, ahead of random picks. |
| Encounters | Requirements | EncounterPoolEntry | _requirements | ALL must hold or it can't appear. |
| Encounters | Boost If / Boost x | EncounterPoolEntry | _boostIf / _boostMultiplier | Soft nudge, default 2x. |
| Event Options | Option Label | EventOption | _label | The button text. |
| Event Options | Requirements | EventOption | _requirements | Disabled + reason when unmet, never hidden. |
| Event Options | Outcomes | EventOption | _outcomes | Applied in order on pick. |
| Event Options | Result Text | EventOption | _resultText | Shown before returning to the map. |
| Event Options | Leads To | GoToEncounterOutcome | _encounter | One of the Outcomes. Target type decides battle vs event. |
| Day Plan | Locations Offered | CampaignFlow | _locationsPerDay | Inspector field on the CampaignFlow object. Default 3. |
| Day Plan | Hours | RunState | MaxHours | Set from CampaignFlow._maxHours when the run is created. |
| Day Plan | Day count (7) | EncounterPoolData | _days | Run ends when Day exceeds this. |