# Crookedile — Enemy Visuals: Looks, Poses & Face-off

> **Kind:** Art · **Status:** Proposal · **Updated:** 2026-12-27
>
> **Summary:** What every enemy looks like and acts like, the pose and motion list they share, and the staging of the audience panel and boss face-off.
>
> **Source of truth:** this doc for looks, poses and furniture; behaviour stays in [`enemy-design-bible.md`](enemy-design-bible.md) · **Related:** [`art-bible.md`](art-bible.md) · [`boss-brain.md`](boss-brain.md) · [`player-vn-pose-prompt.md`](reference/player-vn-pose-prompt.md)

Rendering follows the locked style block in [`art-bible.md`](art-bible.md) §0.1. Gameplay poses and battle staging need a separate production treatment from card illustrations: retain the same ink, warm paper, saturated palette and soft cel shading, but use a quiet debate-room setting and stable silhouettes so expressions read at small size. The current multi-character pilot sheet covers Askal, Maya and Rat ([pilot sheet](design/enemy-multi-character-pose-strip-sheet-test-02.png)). Eight more transparent pose-strip sheets cover the remaining enemies: [batch 1](design/enemy-pose-batch-01-maya-kumare-aling-corazon-tanod.png), [batch 2](design/enemy-pose-batch-02-bishop-butiki-bayawak.png), [batch 3](design/enemy-pose-batch-03-fixer-ahas-spin-doctor.png), [batch 4](design/enemy-pose-batch-04-devotee-parrot-uwak.png), [batch 5](design/enemy-pose-batch-05-musang-tandang-loyal-partisan.png), [batch 6](design/enemy-pose-batch-06-heckler-firebrand-swing-voter.png), [batch 7](design/enemy-pose-batch-07-curious-student-bro-dona-agila.png), and [batch 8](design/enemy-pose-batch-08-proxy-candidate.png). The [revised face-off exploration](design/enemy-pose-podium-style-exploration-04.png) removes both lecterns to match the current staging. These are direction studies, not production art, but the game uses them for now: `tools/enemy_cut.py` cuts them into `Assets/Art/AI/Characters/Enemies/<Enemy>_<Slot>.png`, all poses of one enemy on one canvas with the body in the same place, facing left toward the player. The figures are about 230 px tall in the sheets, so they show at native size at 1080p and soften above it. Final enemy pose assets are isolated transparent sprites with shared crop and scale, while the audience panel is a separate modular background layer.

**How to read the tables.** Looks marked **(set)** come from the art bible. Everything else is a proposal: the
animal comes from the enemy bible, the outfit, attitude and gesture are new here.

**Roster (decided 2026-12-22):** both enemy sets stay, and **nobody in the game is human**. Every enemy, whatever its
name, is drawn as the animal listed here.

---

The [multi-character pose strip sheet test](design/enemy-multi-character-pose-strip-sheet-test-02.png) uses Askal, Maya and Rat, with six poses each. The Incumbent is excluded because he needs his full face-off pose suite. It uses isolated transparent sprites without furniture and is a layout study, not production art.

## 1. Shared poses

Enemies sit behind the panel, so the face, shoulders, arms and hands carry the acting. Build each character around a
consistent base silhouette; pose variants preserve head scale, seat position, desk line, lighting and costume details.
Use `<Enemy>_<Slot>.png` names.

**Built (2026-12-23):** `EnemyData` holds the Portrait (its Idle) and a pose set (`EnemyPoses`), with the fallbacks below;
`EnemyMoveData.Pose` picks a move's pose from its type. Every enemy but The Incumbent has Idle, Hostile, Receptive and
three action poses. Hit, Surprised and Taunt have no art or slot yet. Five moves still use a fallback: Guilt Trip
(Aling Corazon), Change Mind and Question Authority (Curious Student), Family Name (Doña Agila), Sermonize (The Bishop).

| Slot | Shows when | What changes | Priority |
|---|---|---|---|
| Idle | Resting, stance Neutral | Calm or unreadable face, hands at rest | 1 |
| Hostile | Resting, stance Hostile | Brows down, shoulders forward, hands tense | 2 |
| Receptive | Resting, stance Receptive | Open face, shoulders down, one hand inviting | 2 |
| Condemn | Direct attack resolves | Character-specific attack gesture; §2 gives the signature | 3 |
| Defend | Rebuke, Cover, Counter is waiting | Brace, block or protective lean; keep the target readable | 3 |
| Persuade | Win Back or Disrupt resolves | Point, beckon or lean toward the target | 3 |
| Rally | Rally resolves | Broad arm / wing gesture toward the row | 3 |
| Recruit | Recruit resolves | Open gesture toward the empty seat | 3 |
| Soothe | Calm or Yield resolves | Open low hands, relaxed face | 3 |
| Hit | A push lands | Optional flinch, eyes shut; code shake and flash can cover this | Optional |
| Surprised | A large swing, interruption or summon | Eyes wide, recoil; use as a brief reaction then return to stance | Optional |
| Taunt | A win, successful disruption or scripted boast | Smirk, laugh or dismissive gesture; character-specific | Optional |

Use an action pose only when body language helps identify the move. A move may reuse a fitting pose, but effects alone
should not carry a major change in intent. Missing action poses fall back to Hostile for forceful moves, Receptive for
persuasion / calming, and Idle for other cases. Optional reactions fall back to the current stance. Idle, Hostile and
Receptive must be told apart **at slot size without a stance tag**. Test each set that way.
### Motion done in code

| Moment | Motion | State |
|---|---|---|
| Hit | Shake that grows with the push, white flash in the figure's outline | Built (`EnemySlotUI.PlayHit`) |
| Hostility rises | Blink, red flash, jitter, swell | Built (`PlayAngered`) |
| Hostility falls | Green tint, slow sink and settle | Built (`PlayCalmed`) |
| Speaks | Speech bubble above the intent | Built; lines exist for the Chismosa Pair's moves only |
| Stance changes | Dissolve to the new resting pose, small pop, as the player's figure does | Built (`EnemySlotUI`) |
| Acts | Hop toward the player, swap to the matching action pose, hold, return; an attack lunges at the player as it lands | Built (`PlayMove`, `BattleFeedbackController.Lunge`) |
| At rest | Slow breathing, out of step between neighbours | Built |
| Summoned (Proxy Candidate, the Fixer's muscle) | Rises from behind the panel into the seat | Built (`PlayRise`) |
| Converted to Fanatic | Stays in Receptive, with an effect on top. No extra pose | Pose built; the effect is needed |
| Rival acts or is hit | The player figure's pose swaps, hop, shake and breathing, mirrored | Needed with the face-off (§3); the boss portrait has no motion |

### Action effects (anime staging)

The pose carries the gesture; shared effects clarify impact and target. The *staging* is anime; the *drawing* stays in
the locked cartoon style (art bible §0.1). None are built.

| Action pose | Used for | Effect support |
|---|---|---|
| Condemn | Condemn, direct attacks | Lunge, speed lines, impact burst |
| Defend | Rebuke, Cover, Counter waiting | Barrier in front of the enemy for Rebuke or ally for Cover; slow glint while Counter waits |
| Persuade | Win Back, Disrupt | Speed lines to Win Back target; dark tilt and wavy lines for Disrupt |
| Rally | Rally | Rising aura and angry vein mark; affected enemies jolt |
| Recruit | Recruit | Speed lines point to the empty seat, then newcomer rises into it |
| Soothe | Calm, Yield | Petals, sparkles and warm glow |
| Idle / Receptive | Murmur | Small speech cue; no special action pose needed |
- **Cut-in:** for the heaviest moves of the elites and The Incumbent, a diagonal strip of the face slides across the
  screen. Crop it from the matching action pose.
- **Heavy push:** 20 or more already shakes and flashes the screen (`ScreenImpact`). Add to that beat, don't stack a second.
- **Pace:** about half a second for a normal move, since up to five enemies act in a turn. A cut-in plays at most once a
  turn and a click skips it.
- **Comfort:** a setting to turn flashes and shakes down. There isn't one yet.
- **Readability:** effects never cover the intent icon, the stance tag or the Opinion Meter.
- **New sprites (8):** speed lines, barrier, aura, vein mark, dark backdrop, wavy lines, petals, sweat drop. The burst and
  the sparkle/glint can start from the UI kit's `starburst` and `sparkles`.

## 2. Enemy looks

### Street and barangay

| Enemy | Animal | Look | Attitude | Signature gesture |
|---|---|---|---|---|
| Askal | Askal (street dog), lean, tan, one torn ear | Faded basketball jersey, towel round the neck | Barks first, thinks later. Receptive: tongue out, tail up | Barks over the panel, both paws on the desk |
| Rat | Small grey city rat | Oversized hoodie, cracked phone, earbuds | Bored; paid per comment | Thumbs a phone furiously without looking up |
| Maya | Maya (sparrow), small and round | House dress, hair clip, folding fan | Delighted by bad news | Whispers behind the fan, eyes on you |
| Maya Kumare | Maya, taller, darker cap | Curlers, reading glasses on a chain, big market bag | The one who "already heard" | Clicks her tongue, wagging one wingtip |
| Aling Corazon | Cat, frumpy auntie **(set)** | Floral duster, cardigan, gold bracelet, coffee cup | Sweet voice, sharp memory | Hand to her heart, wounded, guilt-tripping the row |
| Barangay Tanod | Stocky brindle native Aspin, broad-shouldered | Tanod vest, whistle, flashlight | Dutiful and firm; harder to move the longer he stands | Blows the whistle with one palm out: stop |
| Butiki | House gecko, pale, big eyes | Plain office polo, ID lace, a pen he never uses | Agrees with whoever spoke last | Shrugs, one hand pointing each way |
| Devotee | Luzon bleeding-heart dove, red patch on the chest | White blouse, brown scapular, small candle | Sincere, and that's the trap | Sings with eyes closed, wings clasped |

### Media and online

| Enemy | Animal | Look | Attitude | Signature gesture |
|---|---|---|---|---|
| Parrot | Philippine cockatoo (katala), white, red under-tail | Bright streetwear, ring light, phone on a stick | Always live, never listening | Swings the phone round to film you, crest up |
| Uwak | Crow, glossy black | Black hoodie, laptop with stickers, energy drink | Enjoys the pile-on | Slams a key, cackling |
| Musang | Civet, masked face | Rumpled press vest, notepad, small recorder | Friendly until the quote is on tape | Thrusts the recorder at your face |
| Tandang | Rooster, **old and fat**, big red comb | Half-open batik shirt, headphones, desk radio mic | In love with his own voice | Leans into the mic, one wing chopping the air |

### Handlers and muscle

| Enemy | Animal | Look | Attitude | Signature gesture |
|---|---|---|---|---|
| Bayawak | Monitor lizard, **thick-necked** | Tight black shirt, earpiece, no neck to speak of | Says nothing, looms | Cracks his knuckles, leaning over the panel |
| Ahas | Snake, **emerald, hooded eyes** | Silk blouse, clutch bag, gold ring on the tail tip | Never the one in front | Slides behind a neighbour, hands on their shoulders |
| The Fixer | Monitor lizard, **thin and watchful (set)** | Short-sleeved barong, phone held low under the desk | Has already made the call | Snaps his fingers without looking away |
| Spin Doctor | Snake, **lean, brown (set)** | Unremarkable grey suit, earpiece, phone face-down | Entirely unbothered | Turns a chart upside down and smiles |

### The political room

| Enemy | Animal | Look | Attitude | Signature gesture |
|---|---|---|---|---|
| Loyal Partisan | Askal, **stocky, dark coat (set)** | Plain screen-printed campaign shirt | Loyal out of habit, not passion | Thumps the desk with one fist, face unchanged |
| Heckler | Rooster, **young, scruffy (set)** | Loose shirt, arm hooked over the chair back | Permanent smirk | Cups his beak and jeers |
| Firebrand | Fighting cock, **wiry (set)** | Sleeveless shirt, taped wrists | Coiled, calm-faced, about to stand | Stands on his chair, fist up, facing the row |
| Swing Voter | Flying lizard (*Draco*) **(set)** | Ordinary polo, gliding flaps half open | Hopeful and wary at once | Flaps snap open, betrayed |
| Curious Student | Young maya (proposed in the art bible) | University lanyard, plain shirt, open notebook | The only one really listening | Raises a hand, already asking |
| The Bishop | Philippine hornbill, black and cream, large curved bill | Modest vestments, plain pectoral cross | Serene and immovable | Raises two wing-fingers in absolution over the row |

### Elites and boss

Elites sit larger than the row and overlap its edges. The Incumbent stands opposite the player (§3).

| Enemy | Animal | Look | Attitude | Signature gesture |
|---|---|---|---|---|
| Bro Milagroso | Palawan peacock-pheasant, metallic blue | White suit, gold trim, headset mic; tail feathers fan like a stage set | Televised love, itemised | Tail snaps open, arms wide, light behind him |
| Doña Agila | Philippine eagle, shaggy crest like set hair | Terno with butterfly sleeves, pearls, cane | Looks at the room as inherited property | Spreads one wing over the seat beside her |
| Proxy Candidate | Eagle fledgling, fluffy | Her family's campaign shirt, far too big; sash slipping | Didn't ask for this | Holds out a flyer with her face on it |
| The Incumbent | Philippine crocodile, old and heavy; the only one **(set)** | Perfectly tailored barong, sash | Flat, patient, unimpressed | Taps the mic once. The room goes quiet |

### Keeping lookalikes apart

Bold words in the tables are the difference to protect. Pairs that share a room matter most.

| Pair | Same room? | Tell them apart by |
|---|---|---|
| Heckler / Firebrand | **Yes** (Interview Battle) | Heckler slouches back, loose feathers; Firebrand is upright, trimmed and taped |
| Spin Doctor / The Fixer | **Yes** (Paying the Favor) | Suit against barong; upright neck against hunched shoulders |
| Bayawak / Ahas | **Yes** (Bouncer and Handler, Collection Day) | Wide block against thin curve |
| Maya / Maya Kumare | **Yes** (Chismosa Pair, Debate Session) | Fan against curlers and glasses; short against tall |
| Bayawak / The Fixer | No | Bulk; the phone |
| Ahas / Spin Doctor | No | Emerald and silk against brown and grey |
| Askal / Loyal Partisan | No | Lean and tan against stocky and dark |
| Tandang / the other roosters | No | Age, belly, headphones |
| Barangay Tanod / The Bishop | No | Stocky brindle dog against black-and-cream hornbill |

## 3. Battle staging

The audience panelists sit behind their shared raised desk in the middle background. The player and rival face one
another in the foreground with no podium, lectern, table or desk in front of either figure. Keep their hands visible
for pose swaps. The panel desk is plain where name, stance and hostility UI appear; teal chairs sit behind it and
modular left, middle and right sections fit four or five seats.

### Audience panel modules

**Built (2026-12-23)** from the [separate desk modules and chair](design/enemy-panel-desk-modules-test-02.png) (an [earlier study](design/enemy-panel-desk-modules-test.png) has the chair baked in).
Each enemy slot (`BaseEnemyPrefab`) is one seat: chair, figure, then its stretch of desk with the labels on the front. `EnemyRowPanel`
sets the seats side by side, puts the desk's ends on the first and last, shifts the row right to clear the player's figure, and
narrows the seats when five enemies or a boss leave less room. A gold outline of the figure's own shape (`Target Outline`, behind the
picture) marks the enemy under the targeting arrow or the one a gamepad is reading, and nobody the rest of the time. The player's
figure draws in front of the desk (`Player Info Panel` comes after `Enemy Panel` on the battle canvas); the hand, effects and popups
draw over both. The loose props (microphone, bottle, folder) are cut but not
placed: most poses hold their own, and they would cover the hands.

Use the left end once, repeat the middle section for additional panelists, and finish with the right end. Each module
represents one seat, so the panel can extend from two to five enemies. Keep the desk lip and baseline aligned across
all joins; leave the center front clear for name, stance and hostility UI. Desk microphones, water bottles and folders
sit above the clear UI area. The middle section must tile cleanly on both edges.
### Boss face-off (decided 2026-12-22)

In a boss fight the rival leaves the enemy row and stands opposite the player: you on the left, him on the right, both
as close-up half bodies, with the audience behind the panel between you, listening. The Incumbent faces left toward the
player; the player's origin faces right. Both figures are cut at the thigh by the screen bottom and shown at comparable
scale. Neither has foreground furniture.

Every other fight is the player against the crowd, with nobody on the right.

**Built (2026-12-22):** the layout, with his portrait as a framed stand-in (`BossPodium` prefab). **Art test (2026-12-24):**
separate transparent sprites for Idle, Talk, Attack, Persuade, Smug, Hit, Worried, Win and Lose now live at
`Assets/Art/AI/Characters/Enemies/The Incumbent_<Slot>.png`. Idle is assigned to both the Incumbent `EnemyData` and
`BossData` portrait fields. **Still to build:** runtime pose switching, breathing and final face-off sizing. The boss panel
currently displays one portrait; when pose switching is added, hide the Portrait Frame and size the Portrait like the
player's `Character` (1043 × 1555 on the shared canvas), mirrored.

- **Poses:** the player's nine slots, so both figures work the same way
  ([`player-vn-pose-prompt.md`](reference/player-vn-pose-prompt.md)). Proposed triggers:

| Slot | Plays when |
|---|---|
| Idle | Between events |
| Talk | A move that builds Denial or himself resolves |
| Attack | A move that pushes the meter down resolves |
| Persuade | A move on the audience resolves (rile, cover) |
| Smug | An audience member turns hostile |
| Hit | Your push lands on the meter |
| Worried | Resting while Opinion is above the win line |
| Win / Lose | You lose / you win |

- **Audience:** the row keeps its shared desk, with no throne or centre seat. It has to fit four or five seats between the
  two figures.
- **Intents:** his two or three moves, in order, sit beside his head on the side facing the crowd.
- **Keep clear:** End Turn and the Discard and Exhaust counters sit at the bottom right, over his body. His face and
  hands must stay clear of those controls.
- **Elites:** undecided. They stay in the row for now and may move to the face-off later.
## 4. Delivery and order

- **Canvas:** 1024 × 1024, transparent, facing the camera from slightly below, body cut at the desk line with **hands in
  frame**. Every pose for one enemy shares scale, seat position, crop, lighting and costume construction, or the swap
  jumps. Keep action gestures inside a common safe frame; intentional lean or arm reach may extend into reserved space.
- **Pose construction:** establish one approved Idle design per character first. Derive stance and reaction poses from
  it so identity, clothing and proportions stay stable. Then design action poses against the same base guide. Don't
  combine unrelated poses into a single sprite sheet unless individual images are also delivered.
- **Pass 1:** settle the style with three pilots that stress different silhouettes: Askal, Maya and Rat.
  For Askal and Maya, make Idle, Hostile, Receptive and two action poses (Condemn plus one distinct role action). For
  The Incumbent, make Idle and Attack from the face-off set (§3), on the player's 1100 × 1640 canvas. Include the
  modular audience-panel pieces. Review at actual UI size before expanding.
- **Pass 2:** complete Idle, Hostile and Receptive for campaign enemies, then approve each silhouette against its
  same-room lookalikes in §2.
- **Pass 3:** add action poses only for moves each enemy actually uses. Start with Condemn, then add Defend,
  Persuade, Rally, Recruit and Soothe where the encounter roster needs them. Use shared effects from §1 for impact;
  don't create a unique pose for every card or move when the same gesture reads clearly.
- **Pass 4:** add optional Hit, Surprised and Taunt reactions where a specific encounter needs the extra acting.
  Production art for The Bishop is deferred until an encounter needs it; this strip is a style study.

This staged plan replaces the earlier 104-image estimate: the final count depends on which enemies actually use each
action and reaction slot. The pose set and the
action-pose lookup exist (§1), so new art only needs to be assigned on the `EnemyData`.
## 5. To confirm

1. **Hands in frame.** The art bible asks for a head-and-shoulders bust on a painted background. The gestures here
   need a waist-up cut on transparency.
2. **The proposed looks**, everything in §2 not marked **(set)**.
