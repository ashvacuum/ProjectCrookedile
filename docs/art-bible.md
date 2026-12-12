# Crookedile — Art Bible & Handoff Spec

> **Kind:** Art · **Status:** Canonical · **Updated:** 2026-12-12
>
> **Summary:** Art direction, resolution spec and generation prompts (portraits, icons, card backs) for artists. Card and card-frame prompts are in the card-art workbook; the Database window's tabs are the live blank-slot checker.
>
> **Source of truth:** this doc · **Related:** [`crookedile-card-art-prompts.xlsx`](crookedile-card-art-prompts.xlsx) · [`style-mock-prompt.md`](reference/style-mock-prompt.md)

*Canonical art-direction + resolution spec for artists. All sizes are measured from the real assets/prefabs or set as authoring targets; the Database window (Statuses / Intents / Enemies tabs) is the live blank-slot checker.*

**Theme:** Filipino political roguelite satire — you "work a crowd," you don't fight. Tone: glossy campaign-poster sheen over something rotten. Religious-political iconography for Faith Leader, dynastic luxury for Nepo Baby, tabloid-celebrity gloss for Celebrity.

---

## 0.1 Style reference (LOCKED 2026-11-07)

> **Reference of record: [`docs/design/crookedile-style-g1.webp`](design/crookedile-style-g1.webp)**, the battle screen generated from the G1 prompt in
> [`ui-look-prompts.md`](reference/ui-look-prompts.md). When words and the image disagree, the image wins: attach it to
> every generation (edit, image-to-image or style reference) and describe only what changes.
>
> **History:** the flat *Odd Taxi* look (locked 2026-09-06) and then the dark detailed-ink battle reference
> (`battle-ui-reference.png`, briefly the reference on 2026-11-07) were both replaced by this. Every image prompt in the
> repo uses the style block below.

**Style block** (paste verbatim into every generation, before the subject):

```
Hand-drawn 2D: confident thick ink outlines with varied weight, characters drawn like an animated cartoon
with strong expressive acting and clear silhouettes, set against softly painted atmospheric backgrounds with
visible brushwork. Rounded, appealing anthropomorphic animals with a sly satirical edge: likeable on the
surface, shady underneath. Warm lighting, rich but slightly muted colour: mustard, teal, brick red, cream,
olive. Filipino political satire.
```

Negative: `NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark.`

**What it means in practice:**

- **Line:** thick, confident ink outlines with varied weight. Silhouettes read at a glance.
- **Characters:** acted like animation: clear poses and expressions (accusing, arms crossed, a sideways glance).
  Rounded and appealing, with the satire in the details. Our crocodile stays heavy-set, older, deadpan, in a plain
  barong, never a cute mascot.
- **Backgrounds:** softly painted with visible brushwork, looser than the characters.
- **Light and colour:** warm, rich but slightly muted: mustard, teal, brick red, cream, olive.
- **Composition (battle scene):** over-the-shoulder podium view, the player back to camera, the opponents behind a
  raised wooden panel. **Behind them is the crowd:** a packed public gallery, painted looser and softer so it reads as a
  crowd, never a bare wall.
- **UI:** clean and slightly illustrated, one bold condensed sans-serif.

**Palette** (read off the reference image; it is WebP, so exact values still need sampling in an image editor):

| Role | Colour in the reference |
|---|---|
| Support, Draw counter, the player's side of the Opinion bar | teal |
| Denial, Discard counter, the hostile side of the bar, HOSTILE tags | brick red |
| Energy counter, End Turn, intent number badges | mustard |
| UI pills, name plates, cards | cream with dark ink outlines |
| Neutral tags | warm grey; receptive tags green |
| Desks, gallery rails | warm painted wood |
| Light | soft warm daylight from above; the back of the gallery is lighter, not shadowed |

**Known misses to prompt against** (both appeared in the reference render):

- **Literal sign text:** the model painted prompt words on the crowd's signs ("FANS", "HOMEMADE SIGNS"). Ask for signs
  with short Filipino campaign slogans, or blank signs, and never quote describing words near "signs".
- **Humans in the cast:** the swing voter and several of the crowd came out human. Say "every character, officials and
  crowd alike, is an anthropomorphic animal".

### Prompts in other files

The card, portrait, map, UI sprite and battle prompts all use the §0.1 style block, and so does the card-art
workbook's style block (2026-11-07). The music prompt keeps its own jazz direction; it is a sound reference, not
a visual one.

---

## 0. Global delivery standards (read first)

| Rule | Spec |
|---|---|
| Format | PNG-24 + straight alpha, sRGB. Deliver layered source (PSD/Clip) **and** flattened PNG. |
| Color | sRGB, no embedded ICC weirdness. Frames are color-coded — match the hex per type (below). |
| Transparency | Frames & icons need real alpha (the art/colors show through). No baked background. |
| Trim/padding | Icons: keep a ~6% transparent margin so they don't clip in the badge mask. Frames: delivered as pieces cut from a sprite sheet, each trimmed to its own bounds (§2a). |
| Naming | Match the data slot exactly (tables below). `snake_case` or the existing `Character_NN` style. One concept per file. |
| Pivot | Center pivot unless noted. |
| Authoring scale | Author at the **target size** in each table (already ~1.5–2× display); the prefab RectTransform scales down. Don't author below target. |

---

## 0.5 Platform & resolution targets (Steam Deck → 4K)

**Display range we must cover:** Steam Deck native **1280×800 (16:10)** up to docked **3840×2160 (16:9)** — a 3× linear span *and* an aspect-ratio change. Also expect 1080p/1440p docked.

**DPI is not the lever.** A Unity game renders to the framebuffer pixel count, ignoring OS DPI scaling. UI size is driven by the **CanvasScaler**, not DPI. Physical PPI (Deck ~206–226, a 4K 27" monitor ~163) only affects perceived sharpness and minimum legible text — it does **not** change how assets are authored.

**The one rule that sets every target: author for the top of the range (4K).** Downscaling is crisp; upscaling is soft. Size each asset to its **largest on-screen pixel size at 4K**, and the Deck simply downsamples it cleanly.

| Asset | Largest 4K display (approx) | → Author target |
|---|---|---|
| Inspected/zoomed card | ~75% of 2160 = ~1620px tall | **1500×2148** (was 1000×1432) |
| Hand card | ~30% = ~650px tall | covered by the same 1500×2148 |
| Enemy portrait (inspect) | ~500–700px | **1024×1024** (was 512) |
| Status/intent badge | ~55–90px even at 4K | **128×128 stays fine** (256 only if shown large) |
| Resource/cost icon | small | **128×128** fine |

**Unity import settings (so 4K assets don't bloat the Deck):** Max Size 2048, compress (ASTC on the Deck's APU / BC7 fallback), **mipmaps ON for card frames + art** (they scale a lot — mips kill shimmer when downsampled to 800p). Icons can keep mips off.

**CanvasScaler:** Scale With Screen Size · Reference **1920×1080** (or 2560×1440) · Match Width-Or-Height **0.5**. Sprites then scale with the canvas across the whole 1280×800 → 4K range; you never touch per-device sizes.

**Aspect ratio is the real gotcha, not resolution.** 16:10 (Deck) is taller than 16:9 (docked). Design every screen inside a **16:9 safe zone**, let 16:10 reveal a little extra top/bottom (don't hard-code 16:9). Anchor HUD to edges, the card hand to bottom-center — never to absolute pixels.

**Steam Deck "Verified" art-adjacent must-haves:** native 16:10 (no forced letterbox), text legible at arm's length on 7" (keep body text ≳ 24px at the 1080p reference — test on-device), 60fps at 1280×800 (watch **alpha overdraw** from the stacked transparent card layers), and full controller navigation.

---

## 1. Card anatomy (how the layers compose)

A card is **4 stacked UI Images + text**, bottom to top. Understanding this tells the artist what must be transparent where.

```
┌─────────────────────────┐  ← all layers are 1500 × 2148, same silhouette
│  ① TYPE FRAME (chrome)  │     color-coded border + crest + ribbons + textbox,
│   ┌─────────────────┐   │     with a TRANSPARENT ART WINDOW cut out of the middle
│   │ ② CARD ART      │   │  ← per-card illustration shows through the window
│   │   (full-bleed)  │   │
│   └─────────────────┘   │
│  ③ RARITY OVERLAY       │  ← gems/foil/corner flourish ON TOP of the frame (mostly transparent)
│  name · cost · textbox  │  ← ④ text rendered by the engine (not art)
└─────────────────────────┘
   (card BACK ④ is a separate full sprite, shown when the card is face-down)
```

- **Type frame** = the colored chrome. Same silhouette across all 5 types, recolored + light motif change. Has the transparent art window.
- **Card art** sits *behind* the frame and shows through the window — so author it **full-bleed 1500×2148** with the subject in the art-window safe zone (upper-center, see §3).
- **Rarity overlay** sits *on top* of the frame — mostly transparent, just adds the rarity treatment (gem, foil sheen, corner filigree).
- **Cost badge** is its own sprite on top of the frame's top-left corner (§2a), not part of the frame.
- Text (name, description, cost number) is engine-rendered — **not** baked into art.

---

## 2. Card frames, overlays & backs

### 2a. Type frames, class versions and the cost badge — `1500 × 2148`

**Direction of record: the concept sheets of 2026-12-12** (Card Type Concepts, Celebrity, Faith Leader, Nepo Baby).
Hand-painted storybook chrome: thick dark outlines, gold filigree, aged cream parchment. The rule is **hybrid**:

- **Type sets the shape.** One silhouette for every card; the type adds its crest and default colour.
- **Class sets the colour and trim** on Policy, Rhetoric and Pressure: palette plus small corner motifs.
- **Scandal and Heckle have one fixed look** whatever the class.

Layout, top to bottom: an empty hexagon socket top-left (the cost badge sits there), the type crest breaking above
the top edge, a cream title ribbon, the **transparent art window** (~upper 55%), a narrow target band under it
(the engine writes "1 Target", "All"), the cream parchment text panel, and the type plate along the bottom edge
(the engine writes the type name). Every ribbon, band and plate is blank: all text is engine-rendered.

**Type frames** (the defaults, and the only frames Scandal and Heckle ever use):

| Slot | Type | Crest | Default colour | Hex anchor | Trim |
|---|---|---|---|---|---|
| `_pressureFrame` | Pressure (attack) | Lightning bolt | Crimson | `#A3202B` | Gold lightning flourishes |
| `_rhetoricFrame` | Rhetoric (skill) | Speech bubble | Deep teal | `#1F7A7A` | Curled scroll flourishes |
| `_policyFrame` | Policy (persistent) | Columned government building in a laurel wreath | Royal blue | `#2C4F9E` | Laurel sprigs |
| `_statusFrame` | Heckle (fixed) | Megaphone | Mustard yellow | `#E0A82E` | Jagged comic-burst edges, shout lines |
| `_curseFrame` | Scandal (fixed) | Folded newspaper | Oxblood | `#6E1B2E` | Torn, taped edges with tabloid clippings tucked behind |

**Class versions** of Policy, Rhetoric and Pressure (9 frames):

| Class | Policy | Rhetoric | Pressure | Corner motifs |
|---|---|---|---|---|
| Celebrity | Navy + gold | Cool blue-teal + gold | Crimson + gold | Gold stars, spotlight glints, camera flashes |
| Faith Leader | Royal blue + gold | Warm gold + cream, brown linework | Crimson + gold | Small crosses, halo sunbursts, laurel |
| Nepo Baby | Royal purple + gold | Violet + cream | Deep purple + magenta | Crowns, gold chains |

Celebrity's palette: navy `#1F3366`, blue-teal `#237E86`, cream `#EFE3C8`, gold `#D9A93A`. Hexes are direction, not
law: tune in engine.

**Cost badge**: a chunky flat-topped hexagon, thick gold bevelled rim (no class or type colour), empty cream centre
(the engine draws the number). One badge for every class and type.

**Generating them:** each frame is made as a **sprite sheet**: one 1536 × 1024 image with the card body on the left
and its parts laid out separately on the right, all at one scale. The prompts are on the workbook's **Frames** tab.
The Pressure sheet comes first; every other sheet attaches it (or a type sheet, for a class version) and asks for a
recolour only, so shapes and scale never drift. A detailed style block matters: without it the parts come back
thin and flat.

**Pieces for animation.** Frames are used as separate pieces, so cards can move their parts (Rares most of all).
Each piece is trimmed to its own bounds and packed in a sprite atlas, never a full-card transparent layer: stacked
full-card layers are the overdraw the Deck can't afford.

| Piece | Comes from | Pivot | Rare behaviour (direction) |
|---|---|---|---|
| Body: border, art window, text panel | each sheet | centre | Holds still; everything else moves against it |
| Crest | each type sheet (class sheets keep the symbol) | bottom centre | Bobs or sways; pops off and lands again when played |
| Title banner | Pressure sheet only, shared | centre | Small stretch on draw |
| Target band, type plate | each sheet | centre | Slide in; pulse when the target changes |
| Corner ornament | each sheet, mirrored to all four corners | its corner | Unfurls on draw, twitches on hover |
| Cost badge | Pressure sheet only, shared | centre | Spins or punches when the cost changes |
| Rare extras: gems, shine mask | rarity | their own | Glint; a shine sweeps across the gold |

The shine mask is a black-and-white image marking the body's gold, cut in the image editor by selecting the gold
colour.

**Making the pieces:** cut each part from its sheet with a box selection and export it trimmed. Positions on the
sheet don't matter, since each piece is placed once in the card prefab; only scale does, so check the banner is
about as wide as the body before cutting. The body comes out about 980 px tall, enough for the Deck and 1080p; a
4K 1500 × 2148 card needs it upscaled about 2.2× or repainted.

**In the game (2026-12-12):** Heckle and Scandal use their sheets: the body is the type frame and
`CardVisualSettings` holds each type's `FramePieces` (crest, target band, type plate, corner), which the card prefab
shows on its Crest, Target Band, Type Plate and four Corner images, hiding any piece a type lacks. The target band
replaces the plain name ribbon. Pieces live in `Assets/Art/AI/Card Frames/<Type>/` next to their sheet.

**Gaps:** Pressure, Rhetoric and Policy still use the old placeholder frames, and the banner and cost badge wait for
the final Pressure sheet. There are no class slots, so the 9 class versions need a class × type lookup in code
before they can show. The frame slot tooltips still describe the old colours (Pressure green, Rhetoric red). The
white card name is hard to read on Heckle's yellow band. A waving ribbon needs a frame-by-frame animation or a small
shader, since a UI Image can't bend.

### 2b. Rarity overlays — 3 — `1500 × 2148` (mostly transparent) — `CardVisualSettings._*Frame`
Drawn over the type frame. Keep the art window + textbox clear.

| Slot | Rarity | Treatment |
|---|---|---|
| `_basicFrame` | Basic | None or a thin matte border. The plain floor. |
| `_enhancedFrame` | Enhanced | Silver/bronze corner filigree + subtle inner bevel. |
| `_rareFrame` | Rare | Gold frame accents + foil sheen + corner gems. Should read as "rare" at a glance. |

**Current gap:** all 3 reuse the pressure-frame placeholder — no visual rarity difference exists yet. This is the highest-value frame work.

### 2c. Card backs — 4 — `1500 × 2148` — `CardVisualSettings._*CardBack`
Per origin, shown face-down. `_defaultCardBack`, `_faithLeaderCardBack` (religious seal), `_nepoBabyCardBack` (dynastic crest), `_actorCardBack` (celebrity monogram/star). These exist (`CardBack_01/02`) but only 2 distinct.

---

## 3. Per-card illustration (the art window)

The `Character_NN` sprites are **placeholders** (random assignment). Real per-card art is authored **full-bleed 1500×2148, portrait**, subject framed in the **art-window safe zone**: roughly `x: 105–1395, y: 165–1200` (upper-center; the old 1000×1432 window scaled ×1.5). Keep critical detail out of the bottom ~45% (textbox) and the top ~8% (nameplate). Confirm the exact window against the frame PSD before final crops.

### Card art style: hand-drawn still life

**Reference of record: the cards in `docs/design/crookedile-style-g1.webp`** (2026-11-07). Follow their small hand-drawn
illustrations inside ink-outlined frames. Those cards carry no type colour, and that is fine: the game applies type
colour on the frame (`CardVisualSettings`), so the art itself never needs to.

The art carries the card's meaning so the description text can stay small. Earlier reference prompt: *an empty church pew, a single lit candle, a neatly folded barong draped over the backrest, nobody in the room.*

- **Still life.** Two to four ordinary objects that imply a moment: someone just left, something is about to happen. The room tells the joke; nothing explains it.
- **One quiet twist** on about a third of cards: one impossible detail played straight (a shadow that kneels, steam shaped like sheep). Magical realism, never fantasy: no wands, sparkles, runes or creatures.
- **Figures** on about a third of cards, one or two at most: plain silhouettes, hands at the frame edge, or grounded anthropomorphic animals in ordinary clothes. Never a crowd, never the focus.
- **Rendering:** pen-and-ink line drawing on cream paper, like the reference cards: confident outlines, light hatching,
  no colour fill. Colour lives only on the frame and the cost circle. Objects and silhouettes must read as bold shapes
  at hand size.
- **Accent:** class and type colour go on the frame (§2a), not in the drawing.
- **Framing:** subject in the upper centre two thirds; the lower 45% stays quiet for the textbox.
- **Check at hand size** (~650px tall). If the moment doesn't read there, cut an object.

Per-card subjects, the style block and the assembled prompts are in `docs/crookedile-card-art-prompts.xlsx` (Settings, Art Rules, one tab per class).

---

## 4. Status icons — 29 — `128 × 128` — `StatusEffectIconMapSO`

Flat / single-color silhouette style, readable at a ~32px badge. Author white-on-transparent or single-hue; the map can tint. Source of truth = `StatusRegistry`.

- **Player debuffs:** Weakened, Vulnerable, Frail, Entangled, Exposed, Confused, Silenced, Stunned, Rattled, Smear
- **Player buffs:** Conviction, Dexterity, Focus, Energized, Plated, Regeneration, Intangible, Thorns, Ritual, Momentum, Echo
- **Faith Leader pacify:** Guilt, Jaded (Shame and Doubt retired 2026-10-31; no icons needed)
- **Hostility flags (on enemies):** Hardened, Fanatic, Devotion, Turncoat

Suggested motifs for the FL-relevant ones (these drive readability of our lead class): **Guilt** = downcast weight/chain; **Jaded** = cracked halo / rolling eyes; **Hardened** = stone wall; **Fanatic** = wide-eyed flame; **Turncoat** = flipped/two-face.

---

## 5. Enemy intent icons — 10 — `128 × 128` — `EnemyIntentTheme`
Author neutral **white**; the theme recolors per intent. One per `EnemyMoveType`.

| Icon | Means | Motif |
|---|---|---|
| Attack | Pressure/debuff to the player | downward fist / shout |
| Defend | Gains shield / self-heal | raised guard |
| Buff | Self-buff only | up-arrow aura |
| Debuff | Debuffs player, no damage | tangling hand |
| OffensiveBuff | Attacks AND self-buffs | fist + aura |
| DebuffAttack | Debuffs AND deals damage | fist + tangle |
| SummonMinion | Spawns an enemy | beckoning hand / +figure |
| Idle | Does nothing | zzz / folded arms |
| DefendOpinion | Gains Denial (shields meter) | shield over a meter bar |
| RileOthers | Raises other enemies' hostility | shout radiating to neighbors |

---

## 6. Enemy portraits — `1024 × 1024` square bust — `EnemyData._portrait`

Square bust, head-and-shoulders, facing camera from slightly below (they sit at a raised committee panel). The role reads on the face. Animal casting is locked in style-mock v4 for the first seven; the prompt block is §10.1.

| Enemy | Stance | Behaviour | Subject line |
|---|---|---|---|
| Loyal Partisan | hostile (2, range −7…5) | The baseline attacker | A stocky bulldog *(tuta)* in a plain screen-printed campaign shirt, flat tired stare, one fist resting on the desk — loyal out of habit, not passion |
| Spin Doctor | neutral | Shields the meter (Denial) | A lean snake *(ahas)* in an unremarkable grey suit, half-lidded eyes, earpiece, phone face-down, entirely unbothered |
| Heckler | neutral | Silences you | A rooster mid-jeer, beak open, permanent smirk, leaning back with one arm hooked over the chair back |
| Firebrand | hostile | Rallies the row | A wiry fighting cock *(sabungero)* in a sleeveless shirt, coiled forward but calm-faced, about to stand |
| The Bishop | hostile, Hardened | Absolves allies of your statuses | A heavy-set carabao in modest vestments and a plain pectoral cross, serene, immovable, hands folded on the desk |
| Swing Voter | receptive | Turncoats if provoked | A soft-spoken chameleon in an ordinary polo, eyes drifting to one side, hopeful and wary at once |
| The Fixer | neutral | Summons muscle | A watchful monitor lizard *(bayawak)* holding a phone low under the desk, eyes up on you the whole time |
| Curious Student ⚑ | — *(no casting yet)* | — | **Proposed:** a young maya (sparrow) in a university lanyard and plain shirt, notebook open, actually listening — the only face in the row that isn't performing |
| The Incumbent ⚑ | rival boss above the row · final boss | Rigged room: his machine (2 Loyal Partisans, Swing Voter, Tandang); moves in `boss-brain.md` | **Proposed:** an old, heavy crocodile in a perfectly tailored barong with a sash, three decades of campaign posters behind him; your own species thirty years further in — flat, patient, utterly unimpressed |

`docs/enemy-design-bible.md` §4 specifies a **different, animal-named roster** (Askal, Maya, Carabao, Parrot, Rat, Cat Tita, Musang, Butiki, Bayawak, Ahas, Tandang, Peacock, Agila, Uwak, Gagamba) across 15 encounters. The nine assets above are the older generic set. Docs are canonical, so **do not commission the nine as final** until the roster question is settled — otherwise you pay for portraits the encounter tables never call. See §10.5.

*(Elites — Televangelist, Dynast — come with the boss pass; not yet built.)*

---

## 7. Resource / cost icons — `128 × 128`
Small icons rendered next to the cost number. Author white/tintable.
- **Action Points** (energy) — the universal cost. Lightning/peso-spark.
- **Glamour** — Celebrity's status. Camera-flash/spotlight.
- **Debt** — Celebrity's IOU. A torn IOU slip.

---

## 8. Priority order for the artist (highest leverage first)
1. **3 rarity overlays** — currently identical; biggest readability win, tiny scope.
2. **5 distinct type frames** — only 3 exist; the color taxonomy is core to reading a hand.
3. **FL pacify status icons** (Guilt/Jaded) + the 26 others — gameplay legibility for our lead class.
4. **10 intent icons** — needed to read the enemy turn.
5. **7 prototype enemy portraits.**
6. **Per-card illustrations** — Faith Leader 15 first (subjects in the card-art workbook), others as their lists lock.
7. **Campaign-map iso set** (§9) — starts when the campaign layer needs to look like anything; the road and ground atlas first, then building face atlases, Campaign HQ as the style anchor. Greybox is acceptable until then, so this stays last.

---

## 9. Campaign map — 2:1 isometric half-cube city *(revised 2026-11-23)*

The campaign overworld is a city on a 2:1 isometric grid, generated each run (`city-generator.md`). Ground, roads and
buildings are **meshes lit in the shader**, not sprites: a ground or road cell is a flat diamond, and a building is a
half-cube (a roof and the two front walls). Artists paint **flat, face-on textures** into atlases; the mesh does the
projection and the shader does the lighting. It wears the §0.1 look: thick ink outlines and softly painted fills.

### Projection — one angle, no exceptions
**True 2:1 dimetric:** plan rotated 45°, camera elevation **30°**, **orthographic**; the diamond's edges then run at
26.565° (`atan(0.5)`) on screen. A square
ground footprint draws as a diamond exactly twice as wide as tall. Because textures are painted face-on and projected
by the mesh, the angle is fixed by code and cannot drift between assets.

### Grid
One cell = **1 × 0.5 world units**, which is **256 × 128 px** on screen at PPU 256; a 4K screen reads ~15 cells across.
Footprints are W × L cells, not only square; a W × L footprint's base is `(W + L) · 128` px wide by `(W + L) · 64` tall.

### Atlases
Every atlas is a square PNG with matching maps, all the same size and cell layout:

| Map | Content | Import |
|---|---|---|
| Albedo | the painted colour, **flat-lit** (no baked light direction or cast shadow; soft contact darkening is fine) | sRGB |
| Normal | tangent-space normal map | Normal map |
| Specular | mask in R: where highlights may appear | linear |
| Occlusion | mask in R: crevices and corners | linear |
| Emission | mask in R: lit windows, signs (buildings only) | linear |

| Atlas | Layout | Cell content |
|---|---|---|
| **Road / ground** | 4 × 4 cells, **512 px** each (2048 atlas) | a top-down square of ground; the mesh turns it into the diamond. Each piece is drawn once; the renderer rotates and mirrors it. The piece list is in `city-generator.md` §5 |
| **Building face** | 2 × 2 cells, **1024 px** each (2048 atlas) | roof (top-left), left wall (top-right), right wall (bottom-left); bottom-right is spare. One atlas per building type |
| **Stacked building face** (towers) | same | roof (top-left), ground floor front (top-right), **upper floor** (bottom-left), ground floor side (bottom-right). The upper floor tiles up and sideways and is repeated once per storey on both walls; the ground floor's top edge meets its bottom edge. Emission shows the windows lit; the shader switches a seeded share of upper-floor bays off. Material rects: Left = top-right, Right = bottom-right, Upper = bottom-left |

Keep a **gutter of about 4%** of the cell inside each cell's edge with the content continuing into it: the shader
insets its samples so neighbouring cells never bleed.

Import: Max Size **2048**, Filter Bilinear, mipmaps off, Wrap Clamp. The Crookedile/Art preview builders set these.

### Lighting and shadows
Lighting comes from the shader and follows the campaign clock (`city-generator.md` §6). Never paint a light direction
or a cast shadow into an albedo: it would fight the moving key light.

### Checking a piece
Build the previews from the **Crookedile → Art** menu (half-cube, road surface, day/night city) and look at the piece in
place, lit, at several times of day.

### Naming
`iso_ground_<atlas>`, `iso_road_<atlas>`, `iso_bldg_<name>` per building type, each with `_Albedo`, `_Normal`,
`_Specular`, `_Occlusion`, `_Emission` suffixes.

### Scope
≈**20–40 distinct building types** before a generated city stops reading as a few assets copy-pasted. That count, not
the tooling, is the campaign map's schedule. Placeholder colours stand in for missing pieces until then.

---

## 10. Generation prompts

Paste the style block first, then the subject line. Card illustrations are not here: their style block and every card's
subject line are in [`crookedile-card-art-prompts.xlsx`](crookedile-card-art-prompts.xlsx) (Settings tab + one tab per
class), following the rules in §3.

### 10.1 Portraits (style block)

Paste this base block, then the portrait ending below it.

```
Hand-drawn 2D: confident thick ink outlines with varied weight, characters drawn like an animated cartoon
with strong expressive acting and clear silhouettes, set against softly painted atmospheric backgrounds with
visible brushwork. Rounded, appealing anthropomorphic animals with a sly satirical edge: likeable on the
surface, shady underneath. Warm lighting, rich but slightly muted colour: mustard, teal, brick red, cream,
olive. Filipino political satire.
Portrait composition, subject in the upper-centre two-thirds, lower 45% quiet and uncluttered
(a textbox sits there). No text, no letters, no logos, no watermark, no UI frame.
```

Attach `docs/design/crookedile-style-g1.webp` as a style reference with it wherever the tool allows.

*Midjourney tail:* `--ar 7:10 --style raw --s 150 --no text,letters,watermark,frame`
*Gemini / ChatGPT tail:* `Render at 1500x2148 px, portrait, PNG.`

Swap its last two sentences (composition + "No text...") for:

```
Square bust portrait, head-and-shoulders, facing camera from slightly below (they sit at a
raised committee panel). Plain softly painted warm background, no scenery. The role reads on the face.
```

*Midjourney tail:* `--ar 1:1 --style raw --s 150` · *target 1024x1024.*

### 10.2 Ally, status and intent icons

```
Flat single-colour silhouette icon, pure white on transparent, no outline weight variation,
no gradient, no text. Must read clearly at 32 px. Centred with ~6% margin. Simple bold shape.
SUBJECT: <paste subject line here>
```

*Target 128x128 (ally icons 256x256 — see §10.4).*

### 10.3 Player origins and card backs

All three are the same crocodile (*buwaya*) — the wardrobe is the satire. Composition: back to camera at a podium for scene art; three-quarter bust for portraits.

| Origin | Subject line |
|---|---|
| Faith Leader | A composed crocodile politician in a plain white barong with a large wooden cross over it, sleeves pressed, a worn bible under one arm; calm, patient, unreadable |
| Nepo Baby | A young crocodile in an expensive slim-cut barong with a heavy gold family signet ring and a watch too big for him, bored posture, phone face-down on the lectern |
| Celebrity | A crocodile in designer sunglasses indoors, barong worn open over a tee, practised half-smile aimed slightly off-camera at where the photographers are |

**Card backs** (`1500x2148`, 4 needed — default + one per origin): Faith Leader = an embossed religious seal; Nepo Baby = a dynastic family crest; Celebrity = a monogram-and-star; default = the crocodile silhouette. Flat, symmetrical, single motif, muted two-tone.

### 10.4 Ally icons

Allies are passive relics, not row bodies. Suggest **256×256**, flat single-colour silhouette (block §10.2), so they
read in a relic tray at ~48 px.

| Ally | Rarity | Mechanic | Subject line |
|---|---|---|---|
| The Beef | Basic | Every 3rd time an enemy's hostility rises, gain 3 Support | Two crossed forearms braced against each other, shoulders squared |
| Crowd Control | Basic | When an enemy turns receptive (first 3 turns), meter +2 | A rope-barrier stanchion with the rope looped neatly, a crowd shape behind it |
| Devil's Advocate | Enhanced | When the room tips receptive, re-radicalise a random hostile by 10 | A single raised hand in a room of lowered ones |
| Fixer's Cousin | Enhanced | Every 5th card played, one card becomes free | A folded envelope of cash passed under a table edge |
| Hail Mary | Rare | Once per battle, while the meter is critically low, meter +10 | A thrown basketball frozen at the top of its arc, the hoop far off at the edge of frame |
| Anonymous Tip | — | see the asset | *not written yet* |
| Burner Phone | — | see the asset | *not written yet* |
| Opposition File | — | see the asset | *not written yet* |
| The Driver | — | see the asset | *not written yet* |

### 10.5 Settle before commissioning

1. **The enemy roster is two different sets** (§6). It decides whether you commission 9 portraits or ~15.
2. **Three "Enhanced" cards are authored as Basic rarity**: Holier Than Thou, Impenetrable Belief and Sermon sit in
   `Cards/FaithLeader/Enhanced/` with `_rarity: 0`, so they'd get the plain overlay.
3. **The Incumbent** (final boss) has moves and a room now (`boss-brain.md`) but no portrait or casting yet.
4. **Card mechanic text:** the workbook's Mechanic column for Have you no Shame still says it applies Shame, which was
   retired; that column comes from the Google Sheet, so correct it there.

---

## Quick resolution reference

Sizes are **4K-ready** (author at the top of the Steam-Deck→4K range; see §0.5).

| Asset | Size | Format |
|---|---|---|
| Card type frame | 1500 × 2148 | PNG + alpha, transparent art window, mipmaps on |
| Rarity overlay | 1500 × 2148 | PNG + alpha, mostly transparent, mipmaps on |
| Card back | 1500 × 2148 | PNG, mipmaps on |
| Per-card illustration | 1500 × 2148 (full-bleed) | PNG, subject in art-window safe zone, mipmaps on |
| Status icon | 128 × 128 | PNG + alpha, flat/tintable |
| Intent icon | 128 × 128 | PNG + alpha, white/tintable |
| Enemy portrait | 1024 × 1024 | PNG, square bust |
| Resource/cost icon | 128 × 128 | PNG + alpha, white/tintable |
| Iso road / ground atlas | 2048 × 2048, 4 × 4 cells of 512 | PNG albedo + normal, specular, occlusion maps (§9) |
| Iso building face atlas | 2048 × 2048, 2 × 2 cells of 1024 | PNG albedo + normal, specular, occlusion, emission maps; one per building type (§9) |

*(Note: the existing placeholder frames/backs are 1000×1432. New art should be authored at 1500×2148 — same 1:1.43 ratio, just 4K-capable. The current per-card `Character_` placeholders are 2048² source, already plenty.)*
