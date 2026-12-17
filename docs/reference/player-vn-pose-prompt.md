# Player visual-novel pose prompt

> **Kind:** Reference · **Status:** Draft · **Updated:** 2026-12-17
>
> **Summary:** Image-edit prompt for the player's VN-style pose and expression set, one image per battle reaction, swapped on the half-body figure at the left of the battle screen.
>
> **Source of truth:** this doc · **Related:** [`art-bible.md`](../art-bible.md) · [`ui-elements.md`](../ui-elements.md)

The battle shows the player as a visual-novel half body against the left edge (`Player Info Panel` > `Character`,
cut at the thigh by the screen bottom). VN "animation" is mostly a sprite swap per reaction plus small tweens
(bob, hop, shake) done in code. This prompt makes the swaps.

**How to run it.** Always start from the character image as the base: never generate a pose from text alone, or
the model redesigns him. One image per pose, never a grid: a model drifts across a sheet. Use image edit (or
image-to-image) with the origin's current full-body art attached as the base image, for example
`Assets/Art/AI/Characters/Origins/FaithLeader.png`, and the two `docs/design/crookedile-style-g2-*.png` card mocks as
style references. Paste the base block, then one pose line. Generate the neutral pose first, then make every other pose
as an edit *of the neutral result*, so outfit, scale and framing stay identical.

---

## Base block

```
Use the attached character image as the base. Edit that image; do not draw a new one. Keep his
design, proportions, canvas size and position exactly as they are in the base, and change only
the pose and expression described below.

Bold hand-drawn cartoon: thick confident ink outlines, cel-shaded colour with soft gradients, punchy
saturated colour on warm paper. Anthropomorphic animals in human clothes, acted big: exaggerated
expressions and gestures. Filipino political satire: likeable on the surface, shady underneath.

Visual-novel character sprite of the SAME character as the base image: same animal, same face,
same horns, same outfit, same props, same colours, same line weight. Do not redesign anything.
Full body from head to shoes, standing, three-quarter view facing LEFT, exactly the scale and position
of the base image: head near the top edge, feet near the bottom edge, body centred. Only the pose and
the face change. Transparent background, no shadow on the ground, no scenery, no burst, no text,
no letters, no logo, no watermark, no frame.
Portrait canvas 832x1456 px, PNG with alpha.
POSE: <paste one pose line>
```

Negative: `NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT a different outfit, NOT a background, NOT cropped.`

The game crops him at the thigh, so the face and hands carry every pose: keep gestures above the belt.

## Pose lines

Faith Leader wording; for another origin keep the action and swap the prop (Nepo Baby's phone or chain, the
Celebrity's sunglasses).

| File | Plays on | Pose line |
|---|---|---|
| `FaithLeader_Idle.png` | default, between events | Calm and patient, bible held against his chest, eyes half-lidded, faint knowing smile |
| `FaithLeader_Blink.png` | a blink every few seconds over Idle | Identical to the neutral pose in every pixel except both eyes closed |
| `FaithLeader_Talk.png` | a card is played (alternates with Idle while it resolves) | Neutral pose, mouth open mid-sentence, free hand raised palm-out at chest height |
| `FaithLeader_Point.png` | Pressure or Heckle card | Leaning in, free arm pointing straight ahead past the viewer, brows down, stern preacher glare |
| `FaithLeader_Bless.png` | Rhetoric or Policy card, Support gained | Free hand raised in a blessing, eyes closed, serene, a little smug |
| `FaithLeader_Smug.png` | an enemy turns receptive, Opinion jumps | Chin up, eyes sideways toward the viewer, satisfied closed-mouth grin |
| `FaithLeader_Hit.png` | a push lands on the meter | Flinching back, eyes squeezed shut, horns tilted away, bible clutched tight, teeth gritted |
| `FaithLeader_Worried.png` | Opinion in the losing quarter | Sweat drop on the brow, ears flat, nervous sidelong glance, fingers tight on the bible |
| `FaithLeader_Win.png` | victory | Both arms raised, bible held high, head back, laughing |
| `FaithLeader_Lose.png` | defeat | Head bowed, shoulders slumped, bible hanging at his side, eyes closed |

## Checking a result

- Lay it over the neutral pose at 50% opacity: the head, shoulders and feet line up, or the swap will jump. Regenerate
  rather than nudge by hand.
- Same palette and line weight as the neutral; no new accessories.
- Clean alpha edges, no paper texture or halo around the figure.
- It reads at the game's crop: cover everything below the belt and check the pose still says what it should.
