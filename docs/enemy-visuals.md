# Crookedile — Enemy Visuals: Looks, Poses, Podium & Panel

> **Kind:** Art · **Status:** Proposal · **Updated:** 2026-12-22
>
> **Summary:** What every enemy looks like and acts like, the pose and motion list they share, and the design of the player's podium, the enemy panel and the rival's podium.
>
> **Source of truth:** this doc for looks, poses and furniture; behaviour stays in [`enemy-design-bible.md`](enemy-design-bible.md) · **Related:** [`art-bible.md`](art-bible.md) · [`boss-brain.md`](boss-brain.md) · [`player-vn-pose-prompt.md`](reference/player-vn-pose-prompt.md)

Rendering follows the locked style block in [`art-bible.md`](art-bible.md) §0.1. Gameplay poses and podium props need a separate production treatment from card illustrations: retain the same ink, warm paper, saturated palette and soft cel shading, but use a quiet debate-room setting and stable silhouettes so expressions read at small size. See the initial [pose and podium style exploration](design/enemy-pose-podium-style-exploration.png). It is a direction study, not production art; the final enemy pose assets must be isolated transparent sprites with a shared crop and scale, while the podium props are separate transparent layers.

**How to read the tables.** Looks marked **(set)** come from the art bible. Everything else is a proposal: the
animal comes from the enemy bible, the outfit, attitude and gesture are new here.

**Roster (decided 2026-12-22):** both enemy sets stay, and **nobody in the game is human**. Every enemy, whatever its
name, is drawn as the animal listed here.

---

## 1. Shared poses

Enemies sit behind the panel, so only the face, arms and hands act. Every enemy gets the same slots, named
`<Enemy>_<Slot>.png`. None of these exist yet.

| Slot | Shows when | What changes | Priority |
|---|---|---|---|
| Idle | Resting, stance Neutral | Closed or unreadable face, hands at rest | 1 |
| Hostile | Resting, stance Hostile | Brows down, body leaning at the player | 2 |
| Receptive | Resting, stance Receptive | Open face, shoulders dropped, leaning in to listen | 2 |
| Act | Its turn: the move resolves | The enemy's **signature gesture** (§2) | 3 |
| Hit | The player's push lands on it | Flinch, eyes shut | Optional: the shake and flash already sell it |

An empty slot shows Idle, so an enemy can ship with one image and gain the rest later. Idle, Hostile and Receptive must
be told apart **at slot size without the stance tag**. Test each set that way.

### Motion done in code

| Moment | Motion | State |
|---|---|---|
| Hit | Shake that grows with the push, white flash | Built (`EnemySlotUI.PlayHit`) |
| Hostility rises | Blink, red flash, jitter, swell | Built (`PlayAngered`) |
| Hostility falls | Green tint, slow sink and settle | Built (`PlayCalmed`) |
| Speaks | Speech bubble beside the portrait | Built; lines exist for the Chismosa Pair's moves only |
| Stance changes | Dissolve to the new resting pose, small pop, as the player's figure does | Needed with the poses |
| Acts | Hop toward the player, swap to Act, hold, return | Needed; today only the intent icon pulses |
| At rest | Slow breathing, out of step between neighbours | Needed |
| Summoned (Proxy Candidate, the Fixer's muscle) | Rises from behind the panel into the seat | Needed |
| Converted to Fanatic | Stays in Receptive, with an effect on top. No extra pose | Needed |
| Rival acts or is hit | The player figure's pose swaps, hop, shake and breathing, mirrored | Needed with the face-off (§3); the boss portrait has no motion |

### Action effects (anime staging)

One Act pose serves every move an enemy has, so the effect around it says which kind of move it is. The *staging* is
anime; the *drawing* stays in the locked cartoon style (art bible §0.1). Effects are shared by every enemy. None are
built.

| Move shown as | Effect over the Act pose |
|---|---|
| Condemn | Lunge at the player, speed lines, impact burst |
| Rebuke, Cover | The pose holds still and a barrier slams down: in front of the enemy for Rebuke, the ally for Cover |
| Rally | Rising aura and an angry vein mark; the enemies it riles jolt |
| Win Back | Speed lines from the enemy to its target, vein mark on the target |
| Disrupt | Dark tilted backdrop, a glint in the eye, wavy lines toward the player |
| Counter | While waiting: a slow glint. If it fires: the Condemn effect. If it fizzles: sweat drop |
| Recruit | Speed lines pointing at the empty seat, then the newcomer rises into it |
| Calm, Yield | Petals, sparkles, warm glow |
| Murmur | Sweat drop, no Act pose |

- **Cut-in:** for the heaviest moves of the elites and The Incumbent, a diagonal strip of the face slides across the
  screen. Crop it from the Act pose.
- **Heavy push:** 20 or more already shakes and flashes the screen (`ScreenImpact`). Add to that beat, don't stack a second.
- **Pace:** about half a second for a normal move, since up to five enemies act in a turn. A cut-in plays at most once a
  turn and a click skips it.
- **Comfort:** a setting to turn flashes and shakes down. There isn't one yet.
- **Readability:** effects never cover the intent icon, the stance tag or the Opinion Meter.
- **New sprites (8):** speed lines, barrier, aura, vein mark, dark backdrop, wavy lines, petals, sweat drop. The burst and
  the sparkle/glint can start from the UI kit's `starburst` and `sparkles`.

## 2. Enemy looks

### Street and barangay

| Enemy | Animal | Look | Attitude | Signature gesture (Act) |
|---|---|---|---|---|
| Askal | Askal (street dog), lean, tan, one torn ear | Faded basketball jersey, towel round the neck | Barks first, thinks later. Receptive: tongue out, tail up | Barks over the panel, both paws on the desk |
| Rat | Small grey city rat | Oversized hoodie, cracked phone, earbuds | Bored; paid per comment | Thumbs a phone furiously without looking up |
| Maya | Maya (sparrow), small and round | House dress, hair clip, folding fan | Delighted by bad news | Whispers behind the fan, eyes on you |
| Maya Kumare | Maya, taller, darker cap | Curlers, reading glasses on a chain, big market bag | The one who "already heard" | Clicks her tongue, wagging one wingtip |
| Aling Corazon | Cat, frumpy auntie **(set)** | Floral duster, cardigan, gold bracelet, coffee cup | Sweet voice, sharp memory | Hand to her heart, wounded, guilt-tripping the row |
| Carabao | Carabao, huge, **short blunt horns** | Barangay tanod vest, whistle, flashlight | Slow, dutiful, harder to move the longer he stands | Blows the whistle with one palm out: stop |
| Butiki | House gecko, pale, big eyes | Plain office polo, ID lace, a pen he never uses | Agrees with whoever spoke last | Shrugs, one hand pointing each way |
| Devotee | Luzon bleeding-heart dove, red patch on the chest | White blouse, brown scapular, small candle | Sincere, and that's the trap | Sings with eyes closed, wings clasped |

### Media and online

| Enemy | Animal | Look | Attitude | Signature gesture (Act) |
|---|---|---|---|---|
| Parrot | Philippine cockatoo (katala), white, red under-tail | Bright streetwear, ring light, phone on a stick | Always live, never listening | Swings the phone round to film you, crest up |
| Uwak | Crow, glossy black | Black hoodie, laptop with stickers, energy drink | Enjoys the pile-on | Slams a key, cackling |
| Musang | Civet, masked face | Rumpled press vest, notepad, small recorder | Friendly until the quote is on tape | Thrusts the recorder at your face |
| Tandang | Rooster, **old and fat**, big red comb | Half-open batik shirt, headphones, desk radio mic | In love with his own voice | Leans into the mic, one wing chopping the air |

### Handlers and muscle

| Enemy | Animal | Look | Attitude | Signature gesture (Act) |
|---|---|---|---|---|
| Bayawak | Monitor lizard, **thick-necked** | Tight black shirt, earpiece, no neck to speak of | Says nothing, looms | Cracks his knuckles, leaning over the panel |
| Ahas | Snake, **emerald, hooded eyes** | Silk blouse, clutch bag, gold ring on the tail tip | Never the one in front | Slides behind a neighbour, hands on their shoulders |
| The Fixer | Monitor lizard, **thin and watchful (set)** | Short-sleeved barong, phone held low under the desk | Has already made the call | Snaps his fingers without looking away |
| Spin Doctor | Snake, **lean, brown (set)** | Unremarkable grey suit, earpiece, phone face-down | Entirely unbothered | Turns a chart upside down and smiles |

### The political room

| Enemy | Animal | Look | Attitude | Signature gesture (Act) |
|---|---|---|---|---|
| Loyal Partisan | Askal, **stocky, dark coat (set)** | Plain screen-printed campaign shirt | Loyal out of habit, not passion | Thumps the desk with one fist, face unchanged |
| Heckler | Rooster, **young, scruffy (set)** | Loose shirt, arm hooked over the chair back | Permanent smirk | Cups his beak and jeers |
| Firebrand | Fighting cock, **wiry (set)** | Sleeveless shirt, taped wrists | Coiled, calm-faced, about to stand | Stands on his chair, fist up, facing the row |
| Swing Voter | Flying lizard (*Draco*) **(set)** | Ordinary polo, gliding flaps half open | Hopeful and wary at once | Flaps snap open, betrayed |
| Curious Student | Young maya (proposed in the art bible) | University lanyard, plain shirt, open notebook | The only one really listening | Raises a hand, already asking |
| The Bishop | Carabao, grey, **wide swept-back horns (set)** | Modest vestments, plain pectoral cross | Serene and immovable | Raises two fingers in absolution over the row |

### Elites and boss

Elites sit larger than the row and overlap its edges. The Incumbent stands opposite the player (§3).

| Enemy | Animal | Look | Attitude | Signature gesture (Act) |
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
| Carabao / The Bishop | No | Short blunt horns against wide swept-back ones |

## 3. Furniture

Layout comes from the G1 battle mock ([`crookedile-style-g1.webp`](design/crookedile-style-g1.webp)). Its crocodile
player is the old casting. None of these pieces exist as art yet.

### Player's podium

- **Shape:** waist-high wooden lectern with a slanted top, seen from behind and to one side. The player's hand can rest on it.
- **Details:** one gooseneck mic with a dent, a glass of water, a water ring in the varnish, loose cue cards.
- **Condition:** borrowed and overused. Layers of old campaign stickers half scraped off the side.
- **Class prop (optional, small):** Faith Leader a collection envelope; Nepo Baby car keys; Celebrity a compact mirror.
- **Limits:** a separate transparent sprite in front of the figure. It must not cover the hand of cards or the energy counters.

### Enemy panel

- **Shape:** one long raised wooden desk across the room, square panels on the front, a thin lip on top. Teal
  high-backed chairs behind it.
- **Details:** a desk mic per seat, folders, sweating water bottles, one wall fan. The seal on the front is worn blank.
- **Build:** left end, repeating middle, right end, so it fits two to five seats. Portraits sit *behind* it and are cut by the lip.
- **Limits:** the front stays plain where the name tag, stance tag and Hostility Bar sit.

### Boss face-off (decided 2026-12-22)

In a boss fight the rival leaves the enemy row and stands **opposite the player**: you on the left, him on the right,
both as close-up half bodies, with the audience behind the panel between you, listening.
Every other fight is the player against the crowd, with nobody on the right.

**Built (2026-12-22):** the layout, with his old portrait as a framed stand-in (`BossPodium` prefab). **Still to build:** his
poses, breathing and reactions. When his pose art arrives, hide the Portrait Frame and size the Portrait like the
player's `Character` (1043 × 1555 on the shared canvas), mirrored.

- **Figure:** as the player's, cut at the thigh by the screen bottom, against the right edge. **He faces left**, toward you
  and the crowd. He is as large as the player, or a little larger.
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

- **Audience:** the row goes back to a plain panel with no throne in the middle. It has to fit four or five seats between
  the two figures.
- **Intents:** his two or three moves, in order, sit beside his head on the side facing the crowd.
- **Keep clear:** End Turn and the Discard and Exhaust counters sit at the bottom right, over his body. His face, hands and
  lectern top must stay above them.
- **Elites:** undecided. They stay in the row for now and may move to the face-off later.

### Rival's podium (boss fights)

- **Shape:** a lectern facing the player's across the room, angled the opposite way. Grander and taller than yours, but no
  longer a centre seat or throne.
- **The Incumbent's:** dark polished narra, brass trim, a cluster of six network mics, a fresh sash of flowers,
  three decades of his own posters layered underneath and peeling at the corner.
- **Idea to keep:** the player's podium is worn and borrowed; his is spotless and has never moved.
- **Limits:** a separate transparent sprite in front of the figure. It never rises past his chest.

No readable text on any of it: image models garble signs (art bible §0.1).

## 4. Delivery and order

- **Canvas:** 1024 × 1024, transparent, facing the camera from slightly below, body cut at the desk line with **hands in
  frame**. All slots of one enemy share scale and position, or the swap jumps.
- **Method:** finish Idle first, then make every other slot as an edit of it, as the player poses are made.

| Pass | What | Images |
|---|---|---|
| 1 | Player's podium, enemy panel (3 pieces), rival's podium | 5 |
| 2 | Idle for the 24 enemies in campaign fights, plus The Incumbent | 25 |
| 3 | Hostile and Receptive for the 24; Hostile only for The Incumbent, who is never won over | 49 |
| 4 | Act for all 25 | 25 |

That is **104 images** without Hit, plus the 8 shared effect sprites in §1, which go with pass 4. Left out until an encounter needs it: **The Bishop**, who is in no encounter.

Passes 3 and 4 need a small code change first: `EnemyData` holds one portrait, with no pose set.

## 5. To confirm

1. **Hands in frame.** The art bible asks for a head-and-shoulders bust on a painted background. The gestures here
   need a waist-up cut on transparency.
2. **The proposed looks**, everything in §2 not marked **(set)**.
