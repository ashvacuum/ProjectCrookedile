# UI Elements Build List

> **Kind:** Tracking · **Status:** Living · **Updated:** 2027-01-01
>
> **Summary:** The battle UI broken into reusable prefabs, smallest first, plus the mock's unbuilt features, the screens outside battle and the build order.
>
> **Source of truth:** this doc · **Related:** [`art-bible.md`](art-bible.md) · [`ui-vfx.md`](ui-vfx.md)

*Target layout: [`design/battle-ui-reference.png`](design/battle-ui-reference.png). Each element is one prefab, so a
style change is made once and reaches every use. Build top to bottom: every level is assembled only from the levels
above it.*

**Rules**

- Style variations are **prefab variants** of one base (Secondary button is a variant of Primary), so restyling the
  base restyles them all.
- Text style is not a prefab. Labels, numbers and titles use **TMP style sheet** styles (next to the existing
  `Keyword` style), so one edit restyles every text.
  Added 2026-12-12 to the default sheet: `UI Number`, `UI Label`, `UI Title`, `UI Body`, `UI Button`,
  `UI Button Light` (cream, gold and ink from the art bible).
- A finished element replaces every hand-built copy listed under "Replaces". Tick it only when no copy is left.
- Prefabs are look only. Behaviour stays on the panel scripts, which all subclass `UIPanel` (battle panels
  `BattlePanel`) and wire themselves, so swapping a hand-built copy for a prefab needs no binding code. Checked
  2026-11-21 after the UIPanel rework: no element below is built yet.

---

## 1. Basic pieces

- [x] **Button / Primary**: large mustard button with a label.
  Replaces `End Turn Button` (`Player Info Panel`). Used by: End Turn.
  Built 2026-12-12: `Prefabs/UI/Elements/Button Primary`, greybox mustard on Unity's rounded sprite. Restyled
  2026-12-13 from UI sheet B (`Art/AI/UI/Kit/`, AI art; cut from `Kit/Source/ui-sheet-b.png`): a yellow torn-paper label, 9-sliced
  at 1/2.4 scale, a hard ink drop shadow, and a warm darken for focus and press (Secondary: cream paper, ink label).
  2026-12-17: the button is a `KitButton`, which keeps the hover tint but shows the kit's pressed and disabled art
  (`button-primary-pressed`/`-disabled`, `button-secondary-pressed`/`-disabled`).
  Sheets C and D (same folder) give Counter its cream medallion, Bar and Hostility Bar the plum trough and paper
  fill, and Map Pin a teardrop (red for battles, yellow for events, green for shops, via `LocationPinsView`'s pin sprites).
  Sheet F's 18 icons are in `Kit/Icons/` as white glyphs to tint with `Image.color` (energy, location, objective,
  deck, allies, view, settings, menu, back, broadcast, day, clock, rhetoric, heart, shield, funds, log, lock); the
  campaign burger uses `icon-menu` in ink, and its Credibility bar the sheet D trough and fill.
  Sheet E's 15 ornaments are in `Kit/Ornaments/` in full colour (tape, tape-diagonal, coffee-ring, paperclip,
  starburst, crown, star, sparkles, fingerprint, barcode, pushpin, red-string, megaphone, bolt, torn-corner).
  Placed 2026-12-17 (each outside its panel's layout): a pushpin on the event popup (`ChoicePopup/Frame`) and a
  paperclip on the campaign Location Card.
  Kit placed 2026-12-17: stat icons on the campaign HUD (Day sun, Credibility heart, Funds peso, Deck cards), on
  class select (Credibility, Funds, Energy, each wrapped in a row with its icon) and on the battle HUD (shields
  beside Support and Denial, allies on Carrying); `tab-active`/`tab-inactive` on the Settings tab bar; `cta-yellow`
  on End Turn and Start Campaign; `panel-paper-taped` on the campaign's Day Actions panel, with ink text and
  mustard buttons. Still unplaced: the back, broadcast, location, lock, objective, rhetoric, view and clock icons,
  `cta-red`, `panel-paper`, `sticky-note`, `label-taped`, `strip-taped`, `redaction`, `stamp-ring`,
  `medallion-yellow`, the hearts, `dot-yellow`, `bar-segmented`, `bar-slate`, the icon buttons and the other
  ornaments.
  Sheet A's 12 panels are in the kit (panel-paper, panel-paper-taped, panel-board, sticky-note, dialogue-box,
  dialogue-tail, banner-red, banner-cream, label-taped, tooltip, divider, redaction). Panel Frame and Popup Shell use
  `panel-board`, the plum board with a gold inner rule, tiled so its scuffs keep their scale on big panels; cream text
  stays readable on it. The cream paper pieces wait for panels whose text turns ink.
- [x] **Button / Secondary** (variant of Primary): small button.
  Replaces `Confirm` (`CardChoicePanel`, `BattleResultPanel`), `Continue Btn`, `Cancel Button` and `Close Btn`
  (`CardZonePanel`).
  Used by: every popup, LOG.
  Built 2026-12-12 (`Button Secondary`, a variant of Primary). In use: Save & Quit (`main.unity`), so `BattleUI` no
  longer builds it in code; the popup buttons (`Close Btn`, `Cancel Button`, `Confirm`, `Continue Btn`) followed the
  same day. `Discard` and the Win screen's `Confirm Button` were dead (nothing wired them) and are gone.
- [x] **Counter**: round frame, a number, a small label underneath.
  Replaces `Deck`, `Discard`, `Exhaust` (hand-made button + text each) and the `AP` text.
  Used by: Draw (bottom left), Discard and Exhaust (bottom right, beside End Turn).
  Built 2026-12-12 (`Counter`) in `Player Info Panel`, whose root stretches over the whole screen so End Turn
  anchors to the bottom-right corner at any aspect. 2026-12-15: the Energy counter is gone (the pips carry
  energy), Draw stays in the `Counters` row bottom-left, and Discard and Exhaust moved to a `Pile Counters` row
  just left of End Turn. `CardZoneBar` hands the Draw and Discard buttons to `CardFlyAnimator` at runtime, so
  cards fly to wherever the piles sit.
- [x] **Chip**: icon with a number.
  Replaces `StatusEffectUI`. Used by: status chips, the class resource tray, carried items (top left).
  Built 2026-12-12. `Status Chip` is its variant carrying `StatusEffectIconUI`; both status rows use it and
  `StatusEffectUI` is deleted.
  Compact the same day: a 30x30 tile the icon fills, the number as a badge in the lower right (TMP style
  `UI Badge`, a dark `<mark>` behind cream text, hidden with the number). Chips with no icon (ally and Policy
  initials, "+N") centre their text instead. The status icons are the coloured battle set since 2026-12-23
  (`status-*` in `Kit/Icons/`, art-bible §4).
  Statuses have no box since 2026-12-23: `Status Chip` and the Status Row's "+N" drop the `Chip` background, the icon
  fills the 30 px and takes the hover, and the number is outlined (`LilitaOne SDF Outline Small`). Ally and Policy
  chips keep the box.
- [x] **Tag**: coloured pill with text.
  Replaces `Stance Badge`, the enemy `Name` text. Used by: stance tag (HOSTILE / NEUTRAL / RECEPTIVE), name plate.
  Built 2026-12-12: the enemy slot's `Name Tag` (parchment) and `Stance Tag` (coloured by `EnemySlotUI`, keeping its
  TMPAnimator grow).
- [x] **Bar**: background, fill, optional text.
  Replaces the bars in `OpinionBarContainer`. Used by: Opinion bar, both halves of the Hostility Bar.
  Built 2026-12-12 and used by the Hostility Bar. The Opinion Meter keeps its own width-sized segments (fill, Support,
  Denial in one layout group, which a filled Bar can't express) but takes the Bar's look: dark track, gold edge.
- [ ] **Panel Frame**: 9-sliced dark walnut with a fine gold edge.
  Replaces the background Image of every panel. Used by: every panel and popup.
  Built 2026-12-12 (greybox: Unity's rounded sprite plus an Outline until the 9-slice kit lands). Behind the scroll
  areas of `CardZonePanel` and `CardChoicePanel`, now inside the Popup Shell, and `BattleLogPanel`. Left:
  `TooltipPanel`.

- **Style-guide pass, 2026-12-16** (every screen): the last greybox sprites are kit pieces. Chips
  and Ally Row chips use `tooltip` (navy, cream rim; statuses dropped theirs 2026-12-23); Tag uses `pill`, Intent Tag and boss intent rows `pill-navy`;
  scrollbars are a `pill-navy` track with a mustard `pill` handle; map pin hour plates are `pill-navy` (names dropped theirs 2026-12-24), district
  labels `tag`; the boss name plate is the cream `tag` with ink text; the campaign clock, location-card tags and SOON tags are tinted `pill`s.
  The kit's 9-slice borders count toward an Image's layout size, so on a plate that sizes itself to its text
  (district label, location-card tags) the sprite sits on a layout-ignoring `Plate` child instead.
  Event popups (`ChoicePopup`, `Shop Panel`, the reward screen) follow the guide's dialogue scene: the title on a
  `banner-red` tab that hugs it, the story text in ink on a cream `dialogue-box`. Popup frames, the location card, the
  main menu panel and the class details carry tape strips (`Ornaments/tape`) over their top corners; the class details
  now sit on a `panel-board` so they read over the city, and the main menu wordmark is mustard.

## 2. Groups

- [x] **Intent Tag**: icon, plus the push when the move lowers the meter. Its text rebuilds when the pop-in ends: TMP meshed at zero
  scale draws solid quads instead of glyphs (2026-12-17).
  Replaces `EnemyIntent` (`BaseEnemyPrefab`).
  Since 2026-12-22 it has no pill and no words: the move-type icon stands alone, plus the push when there is
  one ("-4", in red). `UIIconOutline.shader` cuts the icon out of its haze and adds a dark outline and a pulsing gold glow; tune
  them on `Assets/Materials/Intent Icon Outline.mat`. Hover opens the move, the meaning of its icon and its keywords; boss
  intents keep their full rows.
- [x] **Speech Bubble** (2026-12-17): a cream `dialogue-box` with a `dialogue-tail`, beside the enemy portrait
  (and the boss portrait, fed by its first intent row). When an enemy's intent changes it says the move's **Line**
  (`EnemyMoveData`, empty = no bubble) after a short random stagger, holds 3 s and fades (`SpeechBubble`). Lines are
  written for the Chismosa Pair's moves (Maya, Maya Kumare, the shared Heckler's Cue); the other moves are blank.
- [x] **Status Row**: layout group of Chips, at most two shown. Replaces `Status Effect Panel` (player) and
  `StatusEffectPanel` (enemy).
  Built 2026-12-12 (`Status Row`): Status Chips in application order, the first `_maxShown` (2) visible and a "+N"
  chip for the rest; hovering the row shows them all, each chip keeping its tooltip. Enemy slots fold this way;
  the player's row shows every status, wrapping four to a line (`_maxShown` 0 in a grid).
- [x] **Hostility Bar**: two Bars meeting at a centre zero mark. The receptive fill (green) grows left, the hostile
  fill (red) grows right (`EnemySlotUI._receptiveFill` / `_hostileFill`). Replaces the enemy's `Resolve` block,
  whose `HP Bar` and `ComposureBar` are those two fills under their old names. Built 2026-12-12 and in the enemy slot.
- [x] **Opinion Meter**: Bar, round Support badge (left), round Denial badge (right), "OPINION 62" readout and the
  win/lose line. Replaces `OpinionMeter` (`Enemy Panel`).
  Built 2026-12-12 in place in `Enemy Panel`: mustard fill, cream Support and red Denial segments, Counter badges with
  the Support and Denial numbers, a gold Judgment tick, and a readout row ("50 / 120", "22 more to win", the turn
  countdown). The readout drops the word Opinion, and only the countdown says Judgment. The gold tick is the win
  indicator; the text shows only while the meter is hovered (a controller gets it by focusing the meter) (2026-12-12).
  It counts what is still missing: "22 more to win" below the win line, then "30 more to landslide" up to a full
  meter (2026-12-28).
  Restyled 2026-12-16 to the UI style guide: teal fill (the player's side) on a brick-red `pill` track (the hostile
  side), a mustard `marker` arrow on the fill's edge, taller than the track so the
  track's shape cuts it off and drawn over the Support and Denial segments, which start at its tip (2026-12-28), a cream `banner-cream` "OPINION" title, and the Support and
  Denial medallions tinted teal and red. Below 30% the fill turns mustard as the warning. The segments are clipped to the
  track's shape (a `Mask` on the track), inset 5 from its rim, and share one gloss strip (`Art/UI/bar-shade.png`). The turn readout sits in a
  `pill-navy` (`Turn Pill`, which fits its text and hides with it through `OpinionMeterUI._turnsPlate`). It grows
  left, towards the title, so on the last turn it says only "Judgment this turn" (2027-01-01).
- [x] **Scroll List**: scroll view with its scrollbars. Replaces the copies in `CardChoicePanel`, `CardZonePanel`
  and `Discard`.
  Built 2026-12-12: vertical only, a 220x330 card grid that grows with its rows, a slim walnut and gold scrollbar.
- [x] **Popup Shell**: Panel Frame, title, Scroll List, Secondary buttons. `CardChoicePanel`, `CardZonePanel`,
  `Discard` and the battle result screen become variants of it (the result screen is now the reward `ChoicePopup`, 2026-12-15).
  Built 2026-12-12 as a nested prefab rather than a variant base: Frame, Title, Subtitle, Body, and a Buttons row
  bottom right. Each popup holds an instance and points its own fields at the shell's parts, so restyling the shell
  restyles them all. `CardZonePanel` and `CardChoicePanel` put a Scroll List in the Body; the battle result's Win and
  Lose screens use a small frame with their title and Continue. `CardZonePanel` now opens through `UIRouter` like
  the others. `Discard` had no script and is deleted.

## 3. Screen sections

- [x] **Enemy Slot** (`BaseEnemyPrefab`): Intent Tag, portrait, name Tag, stance Tag, Hostility Bar, Status Row.
  Built 2026-12-12 from those pieces; a boss stands opposite the player instead (below).
  Aiming (2026-12-23): the arrow shows only for a card that acts on or reads one enemy (`CardData.NeedsChosenEnemy`),
  and only those cards say "1 Target". Sway moves the shared meter, so a card that only Sways is lifted and released; its
  target strip says "Opinion". The rest name the group they reach, or "Self" (`BattleEffect.Reach`).
- [x] **Boss Figure** (`BossPodium`, 2026-12-22; replaces the centred Boss Slot): in a boss fight the rival is a close-up
  against the right edge, facing the player's figure. His moves stack in execution order beside his head (move and effect
  on the left, order and locked targets on the right) and his name and bundle sit top right. `EnemyRowPanel` narrows the
  audience to the gap between the two (Face Off Width, 780; fits five). The figure draws behind End Turn and the pile
  counters, and stays on stage when `ResultStage` clears the HUD. Framed stand-in portrait until his poses exist
  ([`enemy-visuals.md`](enemy-visuals.md) §3).
- [x] **Top Bar**: carried-item Chips, Opinion Meter, "TURN 4 · JUDGMENT IN 8" readout (`Base Phase Panel`), LOG
  button. LOG shows and hides `BattleLogPanel`: the scrolling battle record, each card play or enemy action with
  its outcomes indented under it.
  Built 2026-12-12: "Carrying" row top left (`CarriedAlliesPanel`), the Opinion Meter with the turn readout in its
  readout row, and a LOG button next to Save & Quit. `BattleLogPanel` stays active so it records while closed (a
  CanvasGroup hides it); it drops down under LOG in a Panel Frame. `Base Phase Panel` stays as the fading turn
  banner.
- [x] **Player HUD**: resource tray of Chips above the hand, the Draw counter with the energy pips under it
  (bottom left), Discard and Exhaust beside End Turn (bottom right).
  Built 2026-12-12, compact for Steam Deck (72 counters, 200x56 End Turn). Decided the same day: the tray shows
  Policies in play as permanent buffs inside the player's status row under the character (Policies first in the
  order played, then statuses, wrapping with nothing folded); the pips count unspent energy. 2026-12-15: the pips moved under
  the Draw counter and replaced the Energy counter. 2026-12-16: a lightning bolt with a large "3/3" readout (`EnergyReadoutUI`)
  and an ENERGY label sits right of the Draw counter, as in the style guide; the pips under Draw are gone.
  Enemy slots the same day: the name plate is the cream `tag`, the stance tag a tinted `pill` (hostile brick red,
  neutral warm grey, receptive green) and the intent tag a `pill-navy`. The battle backdrop is
  a procedural stand-in for the painted scene, in three layers drawn without colour by `tools/battle_backdrop.py`:
  `Art/UI/battle-backdrop.png` (the wall, with halftone corners), `battle-rays.png` and `battle-glow.png`.
  `BattleBackdropUI` colours them (2026-12-28) by the crowd's mood: dusk at the Opinion the battle started with, cold blue as it runs out, gold
  toward a win, and red with faster rays in an echo chamber. It also reacts: a gain of Opinion throws gold light and
  spins the rays on, a loss (or each heckle as it lands) throws red and jerks them back, as far as the change is large;
  an enemy turning Hostile or Receptive does the same more gently, and so do the chamber breaking and the battle's
  end. Hits in quick succession hold the light up rather than flash it. The moods and strengths are on the component.
  Player plate (2026-12-16), top left of `Player Info Panel`: the origin's Icon (its face) masked in a
  `portrait-frame`, its display name on a `banner-red`, and a PLAYER label, filled by `PlayerSlotUI` at battle
  start. The Carrying row moved under it, and the hint and tutorial cards start lower to clear both.
  Player figure (2026-12-17): a visual-novel half body against the left edge, cut off at the thigh by the
  screen bottom. Only the `Character` image is enlarged (offset down and left inside `PlayerSlot`);
  `PlayerSlot` keeps its small rect on his chest, so VFX and floating text still land there.
  Poses (2026-12-17): the figure is the origin's VN pose set (`OriginDatabase` Poses,
  [`player-vn-pose-prompt.md`](reference/player-vn-pose-prompt.md)), swapped by `PlayerSlotUI` on battle moments.
  `Character` is now 1043x1555 at (-98, -415), sized for the shared 1100x1640 pose canvas, so Idle stands where
  the old portrait did. Poses dissolve into each other with a small pop in size, and the figure breathes at rest.
  Big moments (2026-12-17): a push of 20 or more either way (`PlayerSlotUI` Big Push) is a courtroom-drama beat.
  `ScreenImpact` shakes the screen and flashes it white, and the Attack or Hit pose is held longer. The shake shifts
  the main camera's view, so the whole battle canvas moves without disturbing any panel's tweens.
  Opening (2027-01-01): `HudEntrance` slides the HUD in once the loading screen opens. A card choice asked before that,
  such as an ally's Skim, waits for it and opens over the dealt hand.
  Battle result (2026-12-17): when the battle ends `ResultStage` clears the stage, sliding the top HUD (enemies,
  the boss's moves, player plate, carried allies, menu, log, turn banner) up and off and the bottom HUD (hand,
  counters, energy, End Turn) down and off. The Opinion Meter and the player's figure stay, lifted above the dimmer so
  they stay bright while the crowd darkens (a popup opened over the result, such as the card picker, covers them). The
  meter has the screen for a second before the result opens (`PostBattleFlow` Meter Hold), so what ended the battle is
  seen (2027-01-01). `ResultBanner` then posts the result word on a kit strip above the rewards
  panel (whose title becomes Rewards or Salvage). Under the centred body text, `ResultSummary` lays out HP
  (Credibility, a green heart; a loss counts it down with the red cost beside it), the campaign's Funds (gold peso, with the reward
  beside it until it is claimed, when the balance counts up; outside a run, just the coins on offer) and the card
  (cards icon) in one centred row, each an icon and a 32 pt number; items that don't apply hide. A win: `cta-yellow`, a heavy accelerating slam with a shake and a
  flash, a starburst and sparkles popping in behind, and TMPEffects letters growing and fading in, then holding still. A loss: `cta-red`,
  a slower thud with no flash, letters dropping and fading in, and the strip drooping as if a tape came loose.
  Shield arrows (2026-12-17): teal chevrons slide without stop inside the Support segment of the Opinion bar
  (`OpinionMeterUI` Shield Arrows), so the shield reads as a live barrier.
  Transitions (2026-12-17): panels come and go like a visual novel's text box. `UITransition` fades a panel in as
  it drifts up into place and out as it sinks a little, on unscaled time, taking no clicks once it starts to leave.
  Every `UIView` (routed screens and popups) uses it, as do the Day Actions panel, the Location Card, the main menu
  and class select; the router's dimmer fades with it. Scene changes were already covered by `LoadingScreen`.
  Taped panels are posted instead: they slap down from 1.12x to their own size, then their `Tape L` and `Tape R`
  pop on one after the other (`UITransition` Slap and Tapes). On: Settings, card choice, card zone, post-battle
  rewards, and the campaign's Location Card, allies view, event popup and shop, plus the title's confirm popup.
  Damage numbers (2026-12-17): `FloatingText` arcs like an old MMO's. A number swells as it leaps up, then shrinks
  as it arcs over and drops back, drifting to a random side and fading.
  Crowd (2026-12-17): `Player Canvas/Crowd`, right after `Backdrop`, so it draws behind everything else.
  `CrowdStripUI` packs rows of audience busts across the screen behind the enemies, each row higher, smaller
  and darker until the back rows are silhouettes. The rows bend into an arc: their ends rise and grow, as the
  sides of the gallery come round toward the stage. Members left of centre look right and those right of it are
  mirrored, so the whole gallery looks at the stage. `BattleEncounterData` Crowd Size (default 0.7) sets the share
  of seats filled, front rows first; a battle outside a campaign is packed. Each member wears its cheer, neutral
  or angry face by the Opinion Meter's share, give or take its own temper, and hops when its face changes. In an echo
  chamber (2026-12-28) every face is angry and members heckle in comic sound lettering, no bubble (`Comic Shout`, Bangers
  with its ink outline): the word pops up tilted, each letter bobs on its own at 12 drawings a second, and it drifts off.
  Three go up when the chamber forms and one every second or so after; at turn end three fly into the meter, which drops by
  each one's share as it hits. The words are the audience's, so their layer (`Crowd Shouts`) is drawn right after the crowd,
  behind the enemies, the boss and the meter, and only a seat clear of them shouts. The words, colours and timings
  are on `CrowdStripUI`; the meter's `Echo Chamber Tag` states the cut to gains and what this turn's end will cost, and on your turn that slice of
  the fill flashes orange with its number (built by `OpinionMeterUI`); each heckle that lands takes its piece of it.
  The same slice flashes purple for what the enemies' Crowd Murmurs will take as the enemy turn ends, and a pink one past
  the fill shows what Glamour will add then (2026-12-31); while there is Support it keeps to the bar's lower half. Both go
  by the stacks held now, and stay away on the last turn, when Judgment comes first.
  The `Echo Banner` (`EchoBannerUI`) says "ECHO CHAMBER!" in the same lettering across the screen, with the rule on a
  strip below it, when the chamber forms and at the start of each of your turns it still stands. It is drawn over the
  enemies and under the hand, and takes no clicks. A
  wood rail, one tilted piece per front seat, follows the arc and covers the front row's cut. Below it, `Crowd/Floor`
  is the hall's boards in fake 3D perspective, running from the screen bottom up to the rail
  (`Art/UI/battle-floor.png`, drawn by `tools/battle_floor.py`). The arc is baked into the image, so rerun the tool
  after retuning the crowd's Curve or moving the crowd. Faces come from
  `Art/AI/Characters/Crowd/Crowd Animals A/B.png`: the two audience sheets cut out of their backdrops by
  `tools/crowd_cutout.py`, which clears only colours close to the backdrop's so pale clothes stay whole, and also softens and shades each bust's lower half so it sinks behind the row ahead,
  and sliced as `animal_mood`. The penguin is left out because a foreign animal
  can't play a Filipino role.
- **Card**: one prefab (`CardPrefab Pressure`) with a variant per type that changes nothing but its name.
  Rebuilt 2026-12-24 as separate parts at their own depths (`CardFace`): a hovered card turns towards the pointer, or sways
  under the gamepad, and its name ribbon, target strip and cost badge slide over the face. Class, rarity and type pick the
  sprites from `CardVisualSettings`. The strip under the art names the target ("Self" when it is nobody else) and the plate
  at the bottom names the type. Poster look since later the same day (`art-bible.md` §2.0).

---

## 4. Mock features with no code yet

Sections 1–3 restyle what the battle already does. These four appear in the mock but nothing in the game feeds them;
each waits on its open question below.

- [x] **Carried allies**: the "CARRYING" row of ally Chips in the Top Bar, each with a tooltip (`RunState.Allies`).
  Built 2026-12-12: the ally's icon, or its initials without one; hover shows name and description.
- [x] **Class resource tray**: the Chips above the hand ("Congregation", "Tithe Drive" in the mock).
  Built 2026-12-12 as Policy chips in the player's status row (`PolicyTrayUI`): a Chip per Policy in play, card
  art or initials, the count for repeats (like a status stack), the card's text on hover.
- [x] **Energy pips**: the diamonds under the Draw counter (beside End Turn until 2026-12-15).
  Built 2026-12-12 (`EnergyPipsUI`): one per point of max energy (more while bonus energy is up), lit while unspent.
  Removed 2026-12-17: the bolt's "3/3" readout carries energy alone.
- [x] **Opinion chevrons**: the arrow run on the Opinion Meter where Support meets Denial.
  Built 2026-12-16 (`OpinionMeterUI.PlayChevrons`): every Opinion shift streams the chevron strip out of the fill's new
  edge the way the push went, gold for a gain, brick for a drop, more pulses for a bigger push.

## 5. Outside the battle

- [ ] **Campaign scene**: give `campaign.unity` a `UIRouter` and rebuild its HUD and popups (events, ally pick, card
  reward) from the same elements. Replaces `CampaignFlow`'s IMGUI header readout.
  Target look: [`design/campaign-map-mock.png`](design/campaign-map-mock.png) (2026-12-13). The illustrated city map fills the
  screen, **without the character at the desk** in the foreground; whether that map is the iso city restyled or a
  painted backdrop is undecided. Top bar: logo, Day (the mock's `12 / 30` reads `x / 7`, the vertical slice's length from the pool), Credibility, Funds,
  Deck, then the day's timeline (10 AM to 9 PM, NOW and AFTER ROUTE marks, traffic-hatched stretch) and an Hours
  Left dial. A traffic banner under it ("Carmageddon: bridges +2h, everything else +1h"); no data names a day's
  traffic yet (traffic is per-road windows plus rain), so the banner waits on that. Districts as parchment
  labels; each location a pin with an icon and its travel hours. Selecting a pin opens a card at the bottom: art, type
  tag (Battle), district, first-visit and traffic notes, name, a two-line pitch, Travel + Activity = Total hours,
  arrival time, and a "Go: spend 5h" button. Class resource chips sit under it.
  The map stays the procedural iso city (2026-12-13); only the UI follows the mock.
  - [x] Top bar (64 tall), built 2026-12-13 in a uGUI `HUD Canvas`, departing from the mock on purpose: no logo and
    no day timeline. Left to right: the burger menu, Day `x / 7`, the clock (`CampaignClockUI`: large time with a
    blinking colon on a plate tinted by the hour, the text outlined by the `ArchivoBlack-Regular SDF Outline` material),
    the Hours Left dial, the Credibility bar (the run's health, the long bar, in the Opinion Meter's look: readout above
    the left end, caption on the right, mustard fill in a dark gold-edged track), Funds and Deck (`CampaignTopBar`).
    Replaces `CampaignFlow`'s IMGUI header.
  - [x] Burger menu (`CampaignMenu`, button at the bar's right end, options centred on screen), a router popup: View Deck opens the battle's `CardZonePanel` (the scene carries
    the card Pooler for it), View Allies opens `AlliesView` (an `Ally Row` per ally: icon or initials, name, what it
    does), Poll Ratings opens `PollRatingView`, Save & Quit saves through `CampaignFlow` and quits. The campaign scene now has a `UIRouter`, a dimmer and a
    Popups layer, ready for the other popups.
  - [x] Location pins, built 2026-12-13 (`LocationPinsView`, prefab `Map Pin`): name, the encounter's Map
    Icon (art-bible §7.3) and travel time. Since 2026-12-24 the name has no pill, only an ink outline and a drop shadow
    (`LilitaOne SDF Map Label`), and there are no initials; an elite's pin wears a crown *(2026-12-31)*; where names overlap, only the front one shows. Each stands on its own random
    building inside its district's area (`CampaignCity.TryGetLocationPosition`, seeded by run, day and location); a
    pin whose district is off-screen waits at the nearest edge. Pins scale with the square root of the zoom, between 0.8 (their 20-unit text at 16, the Steam Deck floor) and 1.35. The map's zoom springs to each wheel notch in log space, around the point under the cursor, overshooting a touch before it settles. Clicking selects (the location card shows it); a pin that can't be entered now is dimmed but still selectable.
    District names are uGUI parchment labels (prefab `District Label`, placed by `CampaignMapView`) hanging below their
    building, the current district's in gold. The playtest list is gone.
  - [x] Poll Rating on the map, built 2026-12-28 ([`regional-campaign.md`](regional-campaign.md)). It is always a
    `PollBar` (prefab `Poll Bar`), two-sided like the hostility bar: right of the middle green, left of it red, a full
    side at the rating that gives the most starting Opinion (10 points, 15 Opinion). A move shows as its own piece at the bar's
    end, bright green won or bright red lost. The exact number is only in the district's popup. Each district has an icon
    (`DistrictData`, from the map icon sheet).
    - District labels (`DistrictLabel`): icon, name, bar; HQ has no bar. When the rating changes the bar moves there
      and marks the moved part for a moment. Pressing a label opens the district in `ChoicePopup`: earned and bought
      rating, the starting Opinion it gives by fight, what tonight will take, Familiarity, the next community reward and how to earn it,
      and two ways to raise it. A community reward opens over the map with the district levelling up
      (`CommunityRewardView`): its Poll Rating moves by what the player did there today, then its reward bar fills to the
      reward just earned. Every reward the district gives stands along that bar (`Reward Stop`), and a line says what the
      next one is and how to earn it. Choose reward goes on to the pick: new cards in the card picker (it can be
      skipped), allies in `ChoicePopup`, each naming the district.
      Run ads keeps the popup open for another; Community work closes it and runs the clock. A choice that isn't
      possible stays listed with the reason. A battle's location card says "Poll Rating: start with +6 Opinion", green, or red when behind.
    - In battle, the `Community Banner` (`CommunityBannerUI`, lettering and strip shared with the Echo Banner through
      `BattleBannerUI`) opens a fight in a district that isn't at 0: "HOME CROWD!" in green or "TOUGH CROWD!" in red,
      the district's icon and "Civic Center backs you: start with +6 Opinion". The Opinion Meter holds that part back
      (`OpinionMeterUI.CountHeadStart`) and moves by it as the banner lands. The battle log repeats the line.
    - `PollRatingView` lists every district (`Poll Row`: icon, name, bar, reasons), highest first. The bars start
      where they stood, then each reason's icon pops in with a + or - badge and moves its bar; a key at the bottom names
      the icons. It opens by itself each morning from Day 2 with yesterday's changes, and any time from the menu's
      Poll Ratings with today's so far. Reason icons and names are set on the view. Pressing a row closes the list and
      opens that district's popup, which is how a gamepad reaches it.
  - [x] Gamepad map control (`CampaignGamepadInput`, actions in the project's `Campaign` map), aimed from the screen's
    centre: left stick pans (WASD too), right stick or triggers zoom, Start opens the menu (its focused option is lit;
    B closes). A centre reticle shows while the pad is in control; moving the mouse hands back. In every scene the mouse
    cursor is hidden while a pad is in use, and a move of 2 pixels, a click or a scroll brings it back
    (`InputDeviceActivity`), so a nudged desk doesn't take the button prompts away. Aim assist: within 220
    units of the centre a pin slows the stick and, once the stick is let go, drifts under the reticle; within 70 it
    locks, which selects it and opens its card, and Submit presses the card's Go. A push past 0.6 breaks the lock.
  - [x] Location card (`LocationCard`, bottom centre), built 2026-12-13. Selecting a pin opens it: a click, or the
    gamepad's lock. It shows the picture, a Battle, Elite, Event or Shop tag, the district, FIRST VISIT while the run hasn't been
    there, traffic and ally notes, the name, the blurb, Travel (+ Wait when it isn't open yet) + Activity = Total, the
    arrival and finish times, and Go ("Go: spend 1h45"; A on a pad). A location that can't be entered keeps Go off
    and says why in red. Its × closes it. The selected pin grows 1.25x and bobs (no ring: Unity's Outline stamps copies of the pin art); pins stand
    16 units above their building so the pad reticle sits clear of the travel badge. An elite's card also says what losing
    costs ("Losing costs 30 to 50 Credibility", 2026-12-31). An event whose choice leads to an elite looks like any other
    event: that one is meant to be a trap. Named traffic for the day (the
    mock's "Carmageddon") will join the card's notes once data names it.
  - [x] Popups on `UIRouter`, built 2026-12-13: one `ChoicePopup` (title, optional picture, body, optional result line,
    then the choices in a list that grows to 520 and then scrolls) shows events, their results and ally picks.
    Card choices open the battle's `CardPickerPanel` (prefab `CardChoicePanel`), the same
    rendered cards as View Deck, unskippable: no Cancel, and Escape and the pad's B do nothing. The picker and the pile viewer size their frame to the cards they show (`CardWindow`), centred, up to a full page that scrolls. Each choice carries a detail line (an option's outcomes, or "Needs ..." on a
    locked one, which stays listed but can't be pressed), since a pad can't hover for a tooltip. The first open choice
    is selected and the list follows the selection; Escape doesn't close it. Wait and End Day (or facing the boss) sit
    in `DayActionsPanel`, bottom right, with a note line for news and hints; on a pad X waits and Y ends the day. A
    full day plays on a gamepad. UI Toolkit is gone from the campaign (its style sheet and runtime theme deleted).
  - [x] Deck changes on the map (`CampaignTopBar.ShowDeckChanges`), built 2026-12-28: every card an event, HQ night or shop
    gives, takes or upgrades plays with the battle's own animations (`CardFlyAnimator`, the scene's Card Animator). A new
    card pops up in the middle, holds and flies into the Deck count, as a heckle does; a removed one burns away, as an
    exhausted one does; an upgraded one burns away to its upgrade, which flies into the deck. The count changes as each
    lands or burns. Picking a card to upgrade, on the map or in battle, opens a before-and-after page: the card, an
    arrow, the upgraded card, then Upgrade or Back.
  - [x] Run summary (`RunSummaryView`), built 2026-12-29: every campaign run, won, lost or abandoned from its menu, ends
    on it. The class stands on the left in its Win or Lose pose; the panel says what ended the run and where, then
    counts up days, battles won and money earned as headlines and twelve smaller counts under them (elites, bosses,
    landslides, conversions, cards played, deck size, money spent and left, allies, community work, dirty moves,
    Scandals still in the deck), then any cards unlocked for the next run. Final deck opens the card viewer; Main menu
    is the only way on, and Escape does nothing. It opens on the campaign scene over the run's own city, so a run lost in battle goes
    there first. Starting over from the title screen's New Run skips it.
  - [ ] Run summaries in the progression screens (someday, decided 2026-12-29): past runs readable from the main menu,
    beside Collection and Stats. It needs ended runs saved with the profile; today only the last one is kept, in
    memory, until it is shown.
  - [x] You are here (`PlayerMarker`), built 2026-12-13: a blue dot with a white rim and a pulsing halo, like a maps
    app, on the run's current district building, where every trip's travel is counted from. Off-screen it waits at
    the nearest edge with a pointer aimed at the real spot. It draws above the pins. Pins kept at an edge now keep
    their whole name plate on screen.
  - [ ] Named traffic for the day, on or beside the location card, once data names it.
- [x] **Main menu and class select**, built 2026-12-13 in `title.unity`, now the first scene (`TitleFlow`,
  `MainMenuPanel`, `ClassSelectPanel`). The run's procedural city drifts behind both (`CampaignCity.ShowBackdrop`).
  Menu: Continue with "Faith Leader · Day 3 · 72 Credibility" while a run is saved, New Run (asks before abandoning a
  saved run, which ends it as a loss), Collection, Stats and Settings greyed as SOON, Quit, the profile name. Class
  select: the chosen class's portrait (or initials on its colour), name, pitch, Credibility, Funds, Energy, starting
  ally and View Starter Deck (the rendered-card viewer); the class's intro (`OriginDatabase` Intro, flavour rather than
  rules) outlined over the backdrop just above the class buttons; class buttons along the bottom switch on focus and A
  on one starts as it (a mouse click only selects); Start Campaign creates the run and loads the campaign; B or Back
  returns. Played end to end on a gamepad: New Run, class, start, Save & Quit, Continue. The campaign's Save & Quit and the run
  summary return here. Class colours set in `OriginDatabase` from the art bible. The figure is the class's battle Idle pose, screen-tall behind everything and turned to face the details, which are outlined text with no plate. Choosing a class reveals it: it slides in
  from the right as a black silhouette (eased, OutBack) and then fills in with colour. **Send-off** (2026-12-24): starting
  the campaign clears everything drawn over the figure, dissolves it into its Win pose with a small pop, then brings it
  toward the screen until the face fills the centre, where the loading screen's iris closes. A second press does
  nothing. Timings are on `ClassSelectPanel` under Send-off. The still portraits and face icons come from
  `tools/class_art.py`, which rebuilds them from `Art/AI/Characters/Origins/Poses/<Class>_Idle.png`: each `<Class>.png` portrait is the
  character trimmed, scaled to one height with the feet on one line, centred on a 1024 x 1536 canvas and mirrored
  to face the details; each `<Class>_Face.png` is a 512 x 512 bust in the art's own facing, the whole head inside
  and the chin at one height, sitting on the class name in its button. `OriginArtImporter` imports everything in
  that folder alike (sprite, no mipmaps, high-quality compression). New art: add the Idle pose and one entry (facing,
  head box) to the script.
- [x] **First-fight hints** (replaces the "How it works" overlay, per [`ftue.md`](ftue.md) §5): `HintPanel`, built
  2026-12-16 on its own overlay canvas, styled from the popup frame; the first fight's three hints (L1–L3).

---

## Build order

Code can run ahead of art: every element is built with greybox sprites, and the 9-slice kit and icons drop into the
base prefabs later (art-bible §0.5 for sizes).

1. **Basic pieces** (§1) and the TMP text styles. Move `CardZonePanel` onto `UIView` at the same time, so every
   battle popup goes through `UIRouter` (dimmer, ESC, input blocking) before Popup Shell wraps them.
2. **Groups** (§2), then make the four popups Popup Shell variants.
3. **Screen sections** (§3) swapped into `main.unity`. LOG opens a uGUI `BattleLogPanel`; its IMGUI debug draw goes.
4. **Mock features** (§4), once their questions are answered.
5. **Steam Deck layout**: check every section at 1280×800 (16:10). Focus visuals done 2026-12-12: up from the hand
   enters the board, where `BattleGamepadInput` moves a gold ring over intents, allies, the meter, the pile counters
   and the HUD buttons, sending the pointer enter a mouse would, so every hover read-out works; Submit presses a
   button, Cancel or down past the bottom returns to the hand. Figures (2026-12-24): up from the hand lands on the
   nearest enemy, and focusing an enemy, the player or the boss's rival outlines the figure in gold, unfolds its
   status row and lists every status it has with stacks and text (the player's Policies first), kept current while it
   shows. A figure with none says so. Aiming a card shows each target's list the same way. Single status and Policy
   chips are no stop of their own on a pad; the mouse still hovers them. A figure opts in through `IReadableFigure`
   (`FigureReading.cs`). A list taller than the screen wraps into a second column. Layout check at
   1280×800 done 2026-12-13: nothing collides; text under ~12 px on the Deck (16 at the 1080p reference) was raised.
   Hovered cards grow 1.5× (was 1.2×) and the card's target line is 11 pt; the tooltip is 240 wide, grows with its
   text (its background sits on a layout-ignoring child), title 18 and body 15; counter labels 17 with 36 between
   counters; the meter's Support and Denial labels 20; stance tags 16; intent tags 130 wide so labels keep full size;
   the battle log opens below the meter at 460×560. Cards at rest stay small: the hover pose carries their text.
6. **Outside the battle** (§5).

## Cleanup

- [x] Delete the player's `Resolve` block (`Hp bar`, `ComposureImage`, `ResolveText`) from `Player Info Panel`.
  HP and composure are gone; no script references it.
- [x] Replace the IMGUI draws (`BattleLogPanel`, `CampaignFlow`): IMGUI receives no input under the Input System,
  so neither can be clicked. `BattleLogPanel` done 2026-12-12 (the `battlelog` cheat now toggles the uGUI panel);
  `CampaignFlow`'s header replaced by the Top Bar 2026-12-13.

## Open questions

- **LOG:** a Secondary button, or its own small icon-button style?
- ~~**End Turn pips:** what do they count?~~ Unspent energy (2026-12-12).
- ~~**Opinion chevrons:** this turn's projected push from enemy intents, or momentum?~~ The last push, as moving
  chevrons (2026-12-16).
- ~~**Resource tray:** what each class shows.~~ Policies in play, as permanent buffs in the player's status row
  (2026-12-12), next to class statuses such as Glamour.
- ~~**Campaign scene:** part of this UI push, or its own track after the battle UI?~~ Built in this push (2026-12-13).
