# Player visual-novel pose prompt

> **Kind:** Reference · **Status:** Draft · **Updated:** 2026-12-24
>
> **Summary:** Image-edit prompt for the VN-style pose and expression set of every player origin: nine shared slots, one image per battle reaction, generated on a green screen and keyed to alpha, swapped on the half-body figure at the left of the battle screen.
>
> **Source of truth:** this doc · **Related:** [`art-bible.md`](../art-bible.md) · [`ui-elements.md`](../ui-elements.md)

The battle shows the player as a visual-novel half body against the left edge (`Player Info Panel` > `Character`,
cut at the thigh by the screen bottom). VN "animation" is mostly a sprite swap per reaction plus small tweens
(bob, hop, shake) done in code. This prompt makes the swaps.

**How to run it.** Always start from the character image as the base: never generate a pose from text alone, or
the model redesigns the character. One image per pose, never a grid: a model drifts across a sheet. Use image edit (or
image-to-image) with the origin's current full-body art attached as the base image (`FaithLeader.png`, `NepoBaby.png`
or `Celebrity.png` in `Assets/Art/AI/Characters/Origins/`), and the two `docs/design/crookedile-style-g2-*.png` card
mocks as style references. Paste the base block, then one pose line from that origin's table. Generate Idle first,
then make every other pose as an edit *of the Idle result*, so outfit, scale and framing stay identical.

---

## Base block

The same block for every origin.

```
Use the attached character image as the base. Edit that image; do not draw a new one. Keep the
character's design, proportions, canvas size and position exactly as they are in the base, and
change only the pose and expression described below.

Bold hand-drawn cartoon: thick confident ink outlines, cel-shaded colour with soft gradients, punchy
saturated colour on warm paper. Anthropomorphic animals in human clothes, acted big: exaggerated
expressions and gestures. Filipino political satire: likeable on the surface, shady underneath.

Visual-novel character sprite of the SAME character as the base image: same animal, same face,
same ears, horns and hair, same outfit, same props, same colours, same line weight. Do not redesign
anything. Full body from head to shoes, standing, three-quarter view facing LEFT, exactly the scale
and position of the base image: head near the top edge, feet near the bottom edge, body centred.
Only the pose and the face change. Background: one flat, solid, pure green (#00FF00) from edge to
edge, like a green screen, with no gradient, no texture, no checkerboard, no shadow on the ground,
no scenery and no burst. Keep green out of the character, and draw a clean edge with no glow.
No text, no letters, no logo, no watermark, no frame.
Portrait canvas 832x1456 px.
POSE: <paste one pose line>
```

Negative: `NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT a different outfit, NOT a checkerboard, NOT a gradient background, NOT cropped.`

**Transparency.** Don't ask the model for a transparent background. It can't give real alpha, so it paints a
checkerboard or a colour instead. The block asks for a flat green screen; key it out afterwards:

```
py tools/key_background.py <generated.png> Assets/Art/AI/Characters/Origins/<Origin>_<Slot>.png
```

If the result keeps a green rim, or eats into the character, the model shaded the green: regenerate, or tune `CLEAR`
and `SOLID` at the top of the tool.

The game crops the figure at the thigh, so the face and hands carry every pose: keep gestures above the belt.

## Pose slots

Every origin gets the same nine slots, so one set of code swaps them all. Files are `<Origin>_<Slot>.png`, for example
`NepoBaby_Hit.png`.

| Slot | Plays on |
|---|---|
| Idle | default, between events |
| Talk | a Rhetoric card is played |
| Attack | Pressure or Heckle card |
| Persuade | a Policy card is played |
| Smug | an enemy turns receptive or is converted |
| Hit | a push lands on the meter |
| Worried | the resting pose while Opinion is under a quarter |
| Win | victory |
| Lose | defeat |

In game, `PlayerSlotUI` swaps them: the origin's `Poses` in `OriginDatabase` replace its Portrait in battle. A card,
Hit or Smug pose is held for a moment (tunable on the Player Info Panel), then the figure returns to rest. Win or
Lose stays up once the battle ends. A slot left empty shows Idle. Each swap is a short dissolve with a small pop in
size, like a visual novel's sprite change, and the figure breathes slowly at rest. A push of 20 or more either way
is a courtroom-drama beat: the screen shakes and flashes and Attack or Hit is held longer. There's no blink: it
read badly, so the sheets' blink frames are skipped.

## Faith Leader pose lines

A tamaraw with wide curved horns and gold-rimmed glasses, in a cream barong with a woven maroon and gold sash, a black
bible with a gold sun held in one arm. Calm, patient, unreadable; the satire is the
piety.

| Slot | Pose line |
|---|---|
| Idle | Calm and patient, bible held against his chest, eyes half-lidded, faint knowing smile |
| Talk | Idle pose, mouth open mid-sentence, free hand raised palm-out at chest height |
| Attack | Leaning in, free arm pointing straight ahead past the viewer, brows down, stern preacher glare |
| Persuade | Free hand raised in a blessing, eyes closed, serene, a little smug |
| Smug | Chin up, eyes sideways toward the viewer, satisfied closed-mouth grin |
| Hit | Flinching back, eyes squeezed shut, horns tilted away, bible clutched tight, teeth gritted |
| Worried | Sweat drop on the brow, ears flat, nervous sidelong glance, fingers tight on the bible |
| Win | Both arms raised, bible held high, head back, laughing |
| Lose | Head bowed, shoulders slumped, bible hanging at his side, eyes closed |

## Nepo Baby pose lines

A young macaque in a dark green blazer over a burgundy shirt, sunglasses pushed up on his head, a heavy gold chain, a
signet ring and a gold watch, one hand in a pocket, tail out behind. Bratty and carefree; he has never been told no.

| Slot | Pose line |
|---|---|
| Idle | Relaxed slouch, one hand in his pocket, the ringed hand loose at his side, bored lopsided smirk |
| Talk | Idle pose, mouth open mid-brag, the ringed hand flicked up palm-out at chest height |
| Attack | Leaning in, ringed finger jabbing straight ahead past the viewer, sneering, brows up as if the target is beneath him |
| Persuade | Waving the ringed hand grandly like handing out favours, big easy grin, eyes half-closed |
| Smug | Sunglasses pulled down over his eyes with one finger, chin up, toothy grin |
| Hit | Recoiling with a yelp, mouth wide in outrage, sunglasses knocked crooked, tail bristled |
| Worried | Clutching the gold chain with both hands, eyes darting sideways, sweat drops, nervous grin |
| Win | Head thrown back laughing, both arms up, ringed hand spread wide, tail curled up behind him |
| Lose | Arms crossed tight, pouting, eyes squeezed shut, sunglasses fallen down his nose |

## Celebrity pose lines

A sleek cream cat in dark sunglasses, gold hoop earrings, a dark teal puffer jacket over a cream top, a gold chain, a
designer bag on one shoulder, one hand in a pocket. Styled for a camera; every move is for the photographers.

| Slot | Pose line |
|---|---|
| Idle | Cool and still, one hand adjusting the sunglasses, the other in a pocket, practised closed-mouth half-smile |
| Talk | Idle pose, mouth open mid-line, free hand gesturing elegantly at shoulder height |
| Attack | Sunglasses lowered with one finger, eyes narrowed over the rims straight past the viewer, sharp cutting smirk |
| Persuade | Blowing a kiss toward the viewer, the other hand on the bag strap, eyes closed, camera-ready smile |
| Smug | Hand on one hip, chin up, looking back over one shoulder toward the viewer, satisfied grin |
| Hit | Flinching back, a hand up shielding the face from a camera flash, ears flat, mouth open in shock |
| Worried | Clutching the bag strap with both hands, ears back, glancing sideways, tight forced smile |
| Win | One arm up in a winner's wave to the crowd, sunglasses pushed up on the head, wide open grin |
| Lose | Turning half away, sunglasses on and one hand covering the face, ears drooped |

## Cutting the results

Drop the generated singles and sheets in `Assets/Art/AI/Characters/Origins/`, list each one under its origin in
`ORIGINS` at the top of `tools/pose_cut.py` (with its slot names left to right), then run:

```
py tools/pose_cut.py
```

It writes `Origins/Poses/<Origin>_<Slot>.png`: each figure is cut out as its own box, with the parts of neighbouring
figures that fall in that box cleared. Sheet labels and the faint coloured haze round the edges are dropped. Every pose faces right, toward the crowd (`FLIP` lists the ones that came out facing left), and goes onto one 1100x1640 canvas, scaled to its origin's base art with its feet at the same spot, so swapping
poses doesn't make the figure jump. Idle is the origin's base art on the same canvas.

## Checking a result

- Lay it over the neutral pose at 50% opacity: the head, shoulders and feet line up, or the swap will jump. Regenerate
  rather than nudge by hand.
- Same palette and line weight as the neutral; no new accessories.
- Clean alpha edges, no paper texture or halo around the figure. The current Nepo Baby and Celebrity art has a red and
  yellow fringe on its edges; ask for clean edges, and don't let an edit copy the fringe.
- It reads at the game's crop: cover everything below the belt and check the pose still says what it should.
