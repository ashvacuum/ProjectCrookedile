# Crookedile — Art Bible & Handoff Spec

> **Kind:** Art · **Status:** Canonical · **Updated:** 2026-12-22
>
> **Summary:** Art direction, resolution spec and generation prompts (portraits, icons, card backs) for artists. Card prompts are in the card-art workbook; the Database window's tabs are the live blank-slot checker.
>
> **Source of truth:** this doc · **Related:** [`crookedile-card-art-prompts.xlsx`](crookedile-card-art-prompts.xlsx) · [`style-mock-prompt.md`](reference/style-mock-prompt.md)

*Canonical art-direction + resolution spec for artists. All sizes are measured from the real assets/prefabs or set as authoring targets; the Database window (Statuses / Intents / Enemies tabs) is the live blank-slot checker.*

**Theme:** Filipino political roguelite satire — you "work a crowd," you don't fight. Tone: glossy campaign-poster sheen over something rotten. Religious-political iconography for Faith Leader (a tamaraw), dynastic luxury for Nepo Baby (a monkey), tabloid-celebrity gloss for Celebrity (a cat). The crocodile is the antagonist (§0.2).

---

## 0.1 Style reference (LOCKED 2026-12-13)

> **Reference of record: the card mocks
> [`docs/design/crookedile-style-g2-heckle-pressure.png`](design/crookedile-style-g2-heckle-pressure.png) and
> [`docs/design/crookedile-style-g2-policy.png`](design/crookedile-style-g2-policy.png)** ("Nepo Baby!", "Accountability
> Now!", "Social Housing Act"). When words and the images disagree, the images win: attach them to every generation
> (edit, image-to-image or style reference) and describe only what changes. They lock the *look*, not the cast: the
> crocodile on "Social Housing Act" is the old casting, and a Faith Leader card now shows a tamaraw (§0.2).
>
> **History:** the flat *Odd Taxi* look (locked 2026-09-06), then the dark detailed-ink battle reference
> (`battle-ui-reference.png`), then the softer hand-drawn G1 battle screen
> ([`crookedile-style-g1.webp`](design/crookedile-style-g1.webp), locked 2026-11-07). G1 still sets the battle
> scene's *layout* (over-the-shoulder podium, the panel, the crowd) and the UI palette below; its rendering is
> replaced by this. Every image prompt in the repo uses the style block below.

**Style block** (paste verbatim into every generation, before the subject):

```
Bold hand-drawn cartoon: thick confident ink outlines, cel-shaded colour with soft gradients, punchy
saturated colour on warm paper. Anthropomorphic animals in human clothes, acted big: exaggerated
expressions and gestures (laughing, pointing, mid-speech) that fill the frame and break its edges.
Behind them, comic-poster energy: radiating bursts, halftone dots, sparkles and doodled accents
(crowns, lightning, stars). Every character is an anthropomorphic animal. Filipino political satire:
likeable on the surface, shady underneath.
```

Negative: `NOT photoreal, NOT 3D, NOT anime, NOT flat vector, NOT grimdark, NOT muted, NOT a still life.`

**What it means in practice:**

- **Line:** thick, confident ink outlines with varied weight; cel shading with a soft gradient, not flat fills.
- **Characters:** the joke is on the face. One character (two at most) acted like a cartoon: laughing with head back,
  pointing straight at the viewer, mid-speech with a hand out. Big in the frame, half-body, allowed to break its edge.
- **Backgrounds:** comic-poster, not a room: a radiating burst, halftone dots, sparkles and small doodles (crowns,
  lightning, stars) in the card's colour. A prop can anchor it (a flag, microphones, a crowd silhouette) but stays
  behind the character.
- **Colour:** saturated and warm, keyed to the card type: Pressure red, Rhetoric teal, Policy navy and gold, Heckle
  yellow and black, Scandal purple.
  The class still owns the frame trim and cost circle (§3).
- **Scenes** (battle, map, screens): G1's composition with this rendering. The battle crowd stays a packed gallery,
  painted looser so it reads as a crowd, never a bare wall.
- **UI:** clean and slightly illustrated, one bold condensed sans-serif.

**UI palette** (unchanged; read off the G1 image; it is WebP, so exact values still need sampling in an image editor):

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

## 0.2 Cast (2026-12-13)

| Who | Animal | Look |
|---|---|---|
| Faith Leader | **tamaraw** (Mindoro dwarf buffalo) | Stocky, dark coat, short upright V horns. Kept apart from The Bishop enemy, a grey carabao with wide swept-back horns |
| Nepo Baby | **monkey** (Philippine long-tailed macaque) | As on the "Nepo Baby!" mock: sunglasses, gold chain, a bratty laugh, money he didn't earn |
| Celebrity | **cat** | Sleek and groomed, styled for a camera. Kept apart from the Cat Tita enemy (Aling Corazon), a frumpy auntie cat |
| The Incumbent | **crocodile** (Philippine crocodile) | The only crocodile, and the final boss: old, heavy, deadpan, in a perfectly tailored barong with a sash. He is the game's title |
| Other bosses | *open* | The weirder the better. Pigs are a candidate |

A player's cards and portraits show their class's animal; opponents in card art are other animals, never the player's.

**Filipinos are Philippine animals:** native and endemic wildlife (tamaraw, Philippine eagle, tarsier, warty pig,
bleeding-heart dove, hornbill, monitor lizard, cockatoo, civet, flying lizard) and the everyday animals of Filipino
life (carabao, askal, cat, chicken, goat, maya). **Foreign animals play foreigners only:** Americans and the diaspora.
No bear, sheep, penguin, gorilla, walrus, chameleon or peacock in a Filipino role (2026-12-13).

### Prompts in other files

The card, portrait, map, UI sprite and battle prompts all use the §0.1 style block, and so does the card-art
workbook (style block, art rules and every card's subject rewritten 2026-12-13 to §3 below). The workbook is the
Google Sheet's copy: upload it over the Sheet, or the next pull brings the old subjects back. The music prompt keeps its own jazz direction; it is a sound reference, not
a visual one.

---

## 0. Global delivery standards (read first)

| Rule | Spec |
|---|---|
| Format | PNG-24 + straight alpha, sRGB. Deliver layered source (PSD/Clip) **and** flattened PNG. |
| Color | sRGB, no embedded ICC weirdness. Frames are color-coded — match the hex per type (below). |
| Transparency | Frames & icons need real alpha (the art/colors show through). No baked background. |
| Trim/padding | Icons: keep a ~6% transparent margin so they don't clip in the badge mask. Frames: full-bleed to the stated size. |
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
│  ① TYPE FRAME (chrome)  │     color-coded border + nameplate + cost orb + textbox,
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
- Text (name, description, cost number) is engine-rendered — **not** baked into art.

---

## 2. Card frames, overlays & backs

### 2a. Type frames — 5 — `1500 × 2148` — `CardVisualSettings._*Frame`
Same frame silhouette, color + motif per type. Transparent art window (~upper 55% of card), a nameplate strip near the top, a cost orb (top-left), and a lower description panel (semi-opaque so engine text reads on it).

| Slot | Type | Color (intent) | Hex anchor | Motif |
|---|---|---|---|---|
| `_pressureFrame` | Pressure | Green — persuade/de-escalate | `#3FА86B`* | calm laurel / handshake |
| `_rhetoricFrame` | Rhetoric | Red — aggressive | `#C0392B` | sharp, jagged, megaphone |
| `_policyFrame` | Policy | Blue — policy/lean | `#2C6FB5` | ledger / seal / document |
| `_statusFrame` | Heckle (status) | Purple — temporary junk | `#7D4CA8` | dashed/ephemeral border |
| `_curseFrame` | Scandal | Dark crimson — unplayable clog | `#6E1B2E` | torn tabloid / redacted bars |

\* tune in engine; these are direction, not law. **Current gap:** all 5 point at placeholder `CardFront_01–03`; only 3 distinct frames exist.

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

### Card art style: an acted character on a comic burst (2026-12-13)

**Reference of record: the card mocks in §0.1.** Each card is one character acting out the card's idea, big in the
art window, against a comic-poster background in the card type's colour.

- **One character, acting.** The card's verb is a pose: Pressure points at you, a Heckle laughs at its target, a
  Policy presents with an open hand. Two characters at most; never a crowd as the subject.
- **Who:** the player's own cards show their class's animal (§0.2). Cards aimed at opponents may show the target, an
  enemy animal, as the butt of the joke.
- **Background:** a radiating burst, halftone and doodled accents in the type colour: Pressure red, Rhetoric teal,
  Policy navy and gold, Heckle yellow and black, Scandal purple. A prop or two (flag, microphones,
  podium, a crowd silhouette) behind the character.
- **Rendering:** the §0.1 style block: thick ink, cel shading, saturated warm colour. No text or letters in the
  illustration; the frame's banner carries the name.
- **Accent:** the class colour goes on the frame trim and cost circle: gold Faith Leader, hot pink Celebrity, emerald
  green Nepo Baby. The type colour is the art's background.
- **Framing:** character in the upper centre two thirds, allowed to break the window's edge; the lower 45% stays quiet
  for the textbox.
- **Check at hand size** (~650px tall). If the gesture doesn't read there, simplify the background.

Per-card subjects, the style block and the assembled prompts are in `docs/crookedile-card-art-prompts.xlsx` (Settings, Art Rules, one tab per class).

---

## 4. Status icons — 29 — `128 × 128` — `StatusEffectIconMapSO`

Flat / single-color silhouette style, readable at a ~32px badge. Author white-on-transparent or single-hue; the map can tint. Source of truth = `StatusRegistry`.

- **Player debuffs:** Flustered, Vulnerable, Frail, Entangled, Exposed, Confused, Silenced, Stunned, Rattled, Smear
- **Player buffs:** Conviction, Dexterity, Focus, Energized, Plated, Regeneration, Intangible, Thorns, Airtime, Momentum, Echo
- **Faith Leader pacify:** Guilt, Jaded (Shame and Doubt retired 2026-10-31; no icons needed)
- **Hostility flags (on enemies):** Hardened, Fanatic, Devotion, Turncoat

Suggested motifs for the FL-relevant ones (these drive readability of our lead class): **Guilt** = downcast weight/chain; **Jaded** = cracked halo / rolling eyes; **Hardened** = stone wall; **Fanatic** = wide-eyed flame; **Turncoat** = flipped/two-face.

---

## 5. Enemy intent icons — 14 — `128 × 128` — `EnemyIntentTheme`
One per `EnemyMoveType`. The icon shader adds the outline and glow and drops anything under 93% alpha, so author a solid
shape with no background, filling the texture. The theme no longer recolors icons.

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
| Ward | Guards allies from hostility shifts | armor (matches the Cover status icon) |
| Counter | Punishes a card type | sprung trap |
| Calm | Lowers other enemies' hostility | dove |
| Yield | Eases off or helps the player | handshake |

---

## 6. Enemy portraits — `1024 × 1024` square bust — `EnemyData._portrait`

Square bust, head-and-shoulders, facing camera from slightly below (they sit at a raised committee panel). The role reads on the face. Animal casting is locked in style-mock v4 for the first seven; the prompt block is §10.1.

| Enemy | Stance | Behaviour | Subject line |
|---|---|---|---|
| Loyal Partisan | hostile (2, range −7…5) | The baseline attacker | A stocky askal *(tuta)* in a plain screen-printed campaign shirt, flat tired stare, one fist resting on the desk — loyal out of habit, not passion |
| Spin Doctor | neutral | Shields the meter (Denial) | A lean snake *(ahas)* in an unremarkable grey suit, half-lidded eyes, earpiece, phone face-down, entirely unbothered |
| Heckler | neutral | Silences you | A rooster mid-jeer, beak open, permanent smirk, leaning back with one arm hooked over the chair back |
| Firebrand | hostile | Rallies the row | A wiry fighting cock *(sabungero)* in a sleeveless shirt, coiled forward but calm-faced, about to stand |
| The Bishop | hostile, Hardened | Absolves allies of your statuses | A heavy-set carabao in modest vestments and a plain pectoral cross, serene, immovable, hands folded on the desk |
| Swing Voter | receptive | Turncoats if provoked | A soft-spoken flying lizard (*Draco*) in an ordinary polo, gliding flaps half open, eyes drifting to one side, hopeful and wary at once |
| The Fixer | neutral | Summons muscle | A watchful monitor lizard *(bayawak)* holding a phone low under the desk, eyes up on you the whole time |
| Curious Student ⚑ | — *(no casting yet)* | — | **Proposed:** a young maya (sparrow) in a university lanyard and plain shirt, notebook open, actually listening — the only face in the row that isn't performing |
| The Incumbent | rival boss above the row · final boss | Rigged room: his machine (2 Loyal Partisans, Swing Voter, Tandang); moves in `boss-brain.md` | An old, heavy crocodile in a perfectly tailored barong with a sash, three decades of campaign posters behind him; the only crocodile in the game — flat, patient, utterly unimpressed |

`docs/enemy-design-bible.md` §4 specifies a **different, animal-named roster** (Askal, Maya, Carabao, Parrot as a Philippine cockatoo, Rat, Cat Tita, Musang, Butiki, Bayawak, Ahas, Tandang, Peacock as a Palawan peacock-pheasant, Agila as a Philippine eagle, Uwak, Gagamba, and Devotees as bleeding-heart doves) across 15 encounters. The nine assets above are the older generic set. Docs are canonical, so **do not commission the nine as final** until the roster question is settled — otherwise you pay for portraits the encounter tables never call. See §10.5.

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
4. **14 intent icons** — needed to read the enemy turn.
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
Bold hand-drawn cartoon: thick confident ink outlines, cel-shaded colour with soft gradients, punchy
saturated colour on warm paper. Anthropomorphic animals in human clothes, acted big: exaggerated
expressions and gestures (laughing, pointing, mid-speech) that fill the frame and break its edges.
Behind them, comic-poster energy: radiating bursts, halftone dots, sparkles and doodled accents
(crowns, lightning, stars). Every character is an anthropomorphic animal. Filipino political satire:
likeable on the surface, shady underneath.
Portrait composition, subject in the upper-centre two-thirds, lower 45% quiet and uncluttered
(a textbox sits there). No text, no letters, no logos, no watermark, no UI frame.
```

Attach the two `docs/design/crookedile-style-g2-*.png` card mocks as style references wherever the tool allows.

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

Each origin is its own animal (§0.2); the wardrobe is still the satire. Composition: back to camera at a podium for scene art; three-quarter bust for portraits.

| Origin | Subject line |
|---|---|
| Faith Leader | A composed tamaraw politician, stocky with a dark coat and short upright V horns, in a plain white barong with a large wooden cross over it, sleeves pressed, a worn bible under one arm; calm, patient, unreadable |
| Nepo Baby | A young monkey in an expensive slim-cut barong, sunglasses pushed up, a heavy gold chain and a family signet ring, a watch too big for him, laughing at something nobody else finds funny |
| Celebrity | A sleek, groomed cat in designer sunglasses indoors, barong worn open over a tee, practised half-smile aimed slightly off-camera at where the photographers are |

**Card backs** (`1500x2148`, 4 needed — default + one per origin): Faith Leader = an embossed religious seal; Nepo Baby = a dynastic family crest; Celebrity = a monogram-and-star; default = a campaign rosette with a blank ribbon (no crocodile: he's the antagonist). Flat, symmetrical, single motif, muted two-tone.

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
3. **The Incumbent** (final boss) has moves, a room (`boss-brain.md`) and a cast (the crocodile, §0.2), but no
   portrait yet. The other bosses have no animals yet (§0.2).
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
