# Crookedile — Art Bible & Handoff Spec

> **Kind:** Art · **Status:** Canonical · **Updated:** 2026-12-24
>
> **Summary:** Art direction, resolution spec and generation prompts (portraits, icons, card backs) for artists. Card prompts are in the card-art workbook; the Database window's tabs show empty slots, but not slots filled with stock placeholders.
>
> **Source of truth:** this doc · **Related:** [`crookedile-card-art-prompts.xlsx`](crookedile-card-art-prompts.xlsx) · [`style-mock-prompt.md`](reference/style-mock-prompt.md)

*Canonical art-direction + resolution spec for artists. All sizes are measured from the real assets/prefabs or set as authoring targets; the Database window shows which slots are empty. It can't tell a stock placeholder from final art; this doc says which is which.*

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
  The class still owns the frame trim and cost circle (§3). The built frames use other colours (§10.5, item 1).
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
| Faith Leader | **tamaraw** (Mindoro dwarf buffalo) | Stocky, dark coat, wide curved horns, gold-rimmed glasses, cream barong, woven maroon and gold sash, a black bible with a gold sun |
| Nepo Baby | **monkey** (Philippine long-tailed macaque) | Sunglasses pushed up on his head, gold chain, rings and watch, dark green blazer over a burgundy shirt, a bratty laugh, money he didn't earn |
| Celebrity | **cat** | Sleek and cream-coloured, designer sunglasses, gold hoop earrings, dark teal puffer jacket, styled for a camera. Kept apart from the Cat Tita enemy (Aling Corazon), a frumpy auntie cat |
| The Incumbent | **crocodile** (Philippine crocodile) | The only crocodile, and the final boss: old, heavy, deadpan, in a perfectly tailored barong with a sash. He is the game's title |
| Other bosses | *open* | The weirder the better. Pigs are a candidate |

**The battle poses are each class's look** (decided 2026-12-24): `Assets/Art/AI/Characters/Origins/Poses/`. Class select, its face
buttons and every card prompt dress the class as those poses do.

A player's cards and portraits show their class's animal; opponents in card art are other animals, never the player's.

**Nobody is human** (2026-12-22): every enemy, ally, official and crowd member is an animal.

**Filipinos are Philippine animals:** native and endemic wildlife (tamaraw, Philippine eagle, tarsier, warty pig,
bleeding-heart dove, hornbill, monitor lizard, cockatoo, civet, flying lizard) and the everyday animals of Filipino
life (carabao, askal, cat, chicken, goat, maya). **Foreign animals play foreigners only:** Americans and the diaspora.
No bear, sheep, penguin, gorilla, walrus, chameleon or peacock in a Filipino role (2026-12-13).

### Prompts in other files

The card, portrait, map, UI sprite and battle prompts all use the §0.1 style block, and so does the card-art
workbook (style block, art rules and every card's subject rewritten 2026-12-13 to §3 below). The class outfits in
all 200 written subjects were changed to the battle poses on 2026-12-24. The Google Sheet still has older subjects:
upload the workbook over it, or the next pull brings them back. The music prompt keeps its own jazz direction; it is a sound reference, not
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
| Card badge icon | small | **128×128** fine |

**Unity import settings (so 4K assets don't bloat the Deck):** Max Size 2048, compress (ASTC on the Deck's APU / BC7 fallback), **mipmaps ON for card frames + art** (they scale a lot — mips kill shimmer when downsampled to 800p). White HUD icons and class art keep mips off; the coloured battle icons (`status-`, `intent-`, `badge-`) have them on, because fine detail shimmers at 30 px. `OriginArtImporter` sets both.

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

### 2.0 The layered card: approved 2026-12-24, not in the game yet

The next card is built from separate parts that sit at different depths. As it tilts, the name plate, type banner and
cost badge slide over the face, the figure slides behind the frame, and light runs over the rarer cards' metal. The
working model is in `tools/card_lab/` (open `index.html` through a local web server, or the
[card kit page](https://claude.ai/artifact/MpbGcpSscbgM359uFzgBKz)).

| What | Owned by |
|---|---|
| Outer frame, name plate, banner, cost badge, rules paper, class mark | **Class** colour |
| Inner frame metal, gem, trim lines | **Rarity**: grey Basic, blue Enhanced, gold Rare, red for Scandal and Heckle |
| Inner frame outline and icon | **Type** |
| Glow | **Rarity**: none on Basic, soft on Enhanced, pulsing with glints on Rare |

- **Glow is its own layer**, never painted into a part and never a shader, so the game can pulse it.
- **Gem shape differs per rarity** (stud, diamond, cut gem), so rarity reads without colour.
- **To repaint it:** the kit saves the parts as sprite sheets (class parts, inner frames, small marks) on flat magenta,
  with a prompt for each. All nine, with their prompts, are in `tools/card_lab/sheets/`. Load a repainted sheet back in to see it on the moving card. Repaint the big parts one at a
  time for final art, because a frame cut from a sheet is only about 330 px wide.
- **No text in any part:** names, costs and rules are set by the engine.

§2a and §2b below describe the card the game shows today.

### 2a. Type frames — 5 — `1500 × 2148` — `CardVisualSettings._*Frame`
Same frame silhouette, color + motif per type. Transparent art window (~upper 55% of card), a nameplate strip near the top, a cost orb (top-left), and a lower description panel (semi-opaque so engine text reads on it).

| Slot | Type | Color (intent) | Hex anchor | Motif |
|---|---|---|---|---|
| `_pressureFrame` | Pressure | Green — persuade/de-escalate | `#3FA86B`* | calm laurel / handshake |
| `_rhetoricFrame` | Rhetoric | Red — aggressive | `#C0392B` | sharp, jagged, megaphone |
| `_policyFrame` | Policy | Blue — policy/lean | `#2C6FB5` | ledger / seal / document |
| `_statusFrame` | Heckle (status) | Purple — temporary junk | `#7D4CA8` | dashed/ephemeral border |
| `_curseFrame` | Scandal | Dark crimson — unplayable clog | `#6E1B2E` | torn tabloid / redacted bars |

\* tune in engine; these are direction, not law.

**Built:** all five, each with its own colour and motif (`Assets/Art/AI/Card Front/`, 1060 × 1484). The name banner
(`AI_Name`) and the cost circle (`AI_ Cost`) are separate sprites laid over the frame, so a frame carries neither. Still
wanted: the same frames at 1500 × 2148 for 4K, with the art window in the same place on all five.

### 2b. Rarity overlays — 3 — `1500 × 2148` (mostly transparent) — `CardVisualSettings._*Frame`
Drawn over the type frame. Keep the art window + textbox clear.

| Slot | Rarity | Treatment |
|---|---|---|
| `_basicFrame` | Basic | None or a thin matte border. The plain floor. |
| `_enhancedFrame` | Enhanced | Silver/bronze corner filigree + subtle inner bevel. |
| `_rareFrame` | Rare | Gold frame accents + foil sheen + corner gems. Should read as "rare" at a glance. |

**Current gap:** all three slots are empty, so a card shows no rarity at all. This is the highest-value frame work.

### 2c. Card backs — 4 — `1500 × 2148` — `CardVisualSettings._*CardBack`
Per origin, shown face-down. `_defaultCardBack`, `_faithLeaderCardBack` (religious seal), `_nepoBabyCardBack` (dynastic crest), `_actorCardBack` (celebrity monogram/star). All four slots are filled with stock fantasy backs (`CardBack_01`–`04`); none is ours yet.

---

## 3. Per-card illustration (the art window)

**Where it stands (2026-12-24):** 13 Faith Leader pieces exist in `Assets/Art/AI/Card Art/`, 9 of them on cards, out of 204
cards. All predate the §0.1 look, so all 13 need redoing. Three show humans (Pressure, Call Out The Wicked, Traitor to
the Cause), and Congregation has a white border and a signature.

**Settle the shape first (§10.5, item 2).** The built card shows art in a **square** window and fits the whole picture
inside it, so a tall 1500 × 2148 piece would appear narrow with gaps at the sides. The tall spec below is the original plan.

Real per-card art is authored **full-bleed 1500×2148, portrait**, subject framed in the **art-window safe zone**: roughly `x: 105–1395, y: 165–1200` (upper-center; the old 1000×1432 window scaled ×1.5). Keep critical detail out of the bottom ~45% (textbox) and the top ~8% (nameplate). Confirm the exact window against the frame PSD before final crops.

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

## 4. Status icons — 12 drawn — `128 × 128` — `StatusEffectIconMapSO`

Status, intent and badge icons are one set in **full colour**: a thick dark ink outline, flat colour with light halftone
shading, on transparency (decided 2026-12-23; they were specified as flat white before, and the colour set reads better at
30 px). A status is drawn at 30 px straight on the art behind it, with no box since 2026-12-23, so its own
outline must hold: test it at 30 px on cream and on dark. No weapons, no fantasy armour and no human bodies or hands:
use objects, or an animal's paw, hoof or face.

**In the game since 2026-12-23**, first pass, AI art. The whole set is one sheet,
[`battle-icon-sheet.png`](design/battle-icon-sheet.png); `py tools/icon_cut.py` cuts it into `status-*`, `intent-*` and
`badge-*` in `Assets/Art/AI/UI/Kit/Icons/`. To replace the art, redraw the sheet and run it again.

These are the statuses that cards, enemies, allies or battle rules apply (checked 2026-12-22):

| Status | id | What it does | Subject line |
|---|---|---|---|
| Conviction | `strength` | Sways more | A raised hoof gripping a microphone |
| Guilt | `guilt` | Doubles your Soothes on it; counts toward Convert | A heavy weight on a short chain |
| Fanatic | `fanatic` | Follows your lead | A flag held high with a flame for its emblem |
| Hardened | `hardened` | Can't be made receptive | A solid brick wall |
| Jaded | `jaded` | Needs more Guilt to convert | A cracked halo |
| Cover | `warded` | Blocks the next Hostility change or debuff | An open umbrella |
| Turncoat | `turncoat` | Just betrayed you; Sways more | A mask split down the middle, one half smiling, one snarling |
| Glamour | `glamour` | Raises Opinion each turn | A cut gem with one sparkle. Also flies out of the meter as a sparkle, so keep it simple |
| Flustered | `weakened` | Sways less | Three sweat drops flying off |
| Silenced | `silenced` | Can't play Rhetoric, or skips its action | A microphone with a cross over it |
| Dumbfounded | `poisoned_perception` | Hostility climbs each turn | A cracked pair of star-shaped sunglasses |
| Airtime | `ritual` | Support or Denial every turn | A television with an antenna |

**Don't draw these yet.** They work in code, but nothing in the game applies them: Vulnerable, Frail, Entangled, Exposed,
Smear, Confused, Stunned, Dexterity, Focus, Energized, Plated, Regeneration, Intangible, Thorns, Momentum, Echo and
Devotion. Rattled comes only from the Self Doubt card, which nothing gives out. Draw one when content starts using it; the
Statuses tab's **Used by** column shows when that happens. It counts content only, so Glamour and Turncoat, which the
rules apply, read as unused there. These 18 still show stock fantasy icons (`Assets/Art/Skill and Ability Icons/`).

---

## 5. Enemy intent icons — 10 drawn for 14 slots — `128 × 128` — `EnemyIntentTheme`

One slot per `EnemyMoveType`; every slot is used by at least one campaign enemy. The style is §4's. The icon shader adds
the outline and glow and drops anything under 93% alpha, so author a solid shape with no background, filling the texture.
The theme doesn't recolor icons. In the game since 2026-12-23, from the sheet in §4.

The player sees ten words, not fourteen types, so draw ten shapes and reuse them. Split a shared one later only if players
misread it.

| Player's word | Move types | Means | Subject line |
|---|---|---|---|
| Condemn | Attack, OffensiveBuff, DebuffAttack | Pushes the meter down | A pointing paw thrust down and forward |
| Rebuke | Defend, DefendOpinion | Puts up Denial | A raised flat paw, like a stop sign |
| Rally | Buff, RileOthers | Builds itself up or riles its neighbours | A megaphone with three shout lines |
| Disrupt | Debuff | Weakens you or adds junk to your deck | A scribbled tangle over a sheet of paper |
| Murmur | Idle | Does nothing | A speech bubble with three dots |
| Recruit | SummonMinion | Brings someone in | An open door with a plus sign |
| Cover | Ward | Protects an ally | The Cover status's umbrella in red, so an enemy's plan doesn't look like your own Cover |
| Counter | Counter | Punishes a card type | A sprung mousetrap |
| Calm | Calm | Makes neighbours more receptive | A dove in flight |
| Yield | Yield | Eases off or helps you | A small white flag |

RileOthers shows the word **Win Back** when it tries to turn a receptive enemy; it keeps the Rally shape. Boss moves show
as text rows and need no icon.

---

## 6. Enemy figures: done, 25 enemies in 6 poses

Every enemy has its own waist-up figure on transparency, in six poses. The table is who they are; looks, poses and
gestures are in [`enemy-visuals.md`](enemy-visuals.md).

**Size:** most poses are 700 × 320. Tanod, Bro Milagroso and Doña Agila are 608 × 280, and the Proxy Candidate is
1400 × 640. That is right for 1080p; 4K wants twice the size. The source sheets are only 2172 × 724, so sharper figures
mean new sheets, not a new export.

| Enemy | Stance | Behaviour | Subject line |
|---|---|---|---|
| Loyal Partisan | hostile (2, range −7…5) | The baseline attacker | A stocky askal *(tuta)* in a plain screen-printed campaign shirt, flat tired stare, one fist resting on the desk — loyal out of habit, not passion |
| Spin Doctor | neutral | Shields the meter (Denial) | A lean snake *(ahas)* in an unremarkable grey suit, half-lidded eyes, earpiece, phone face-down, entirely unbothered |
| Heckler | neutral | Silences you | A rooster mid-jeer, beak open, permanent smirk, leaning back with one arm hooked over the chair back |
| Firebrand | hostile | Rallies the row | A wiry fighting cock *(sabungero)* in a sleeveless shirt, coiled forward but calm-faced, about to stand |
| The Bishop | hostile, Hardened | Absolves allies of your statuses | A Philippine hornbill in vestments and a plain pectoral cross, serene, immovable |
| Swing Voter | receptive | Turncoats if provoked | A soft-spoken flying lizard (*Draco*) in an ordinary polo, gliding flaps half open, eyes drifting to one side, hopeful and wary at once |
| The Fixer | neutral | Summons muscle | A watchful monitor lizard *(bayawak)* holding a phone low under the desk, eyes up on you the whole time |
| Curious Student | neutral | Wavers (Change Mind) and talks back (Question Authority) | A young maya (sparrow) in a university lanyard and plain shirt, notebook open, actually listening — the only face in the row that isn't performing |
| The Incumbent | rival boss, a half-body figure opposite the player, not a bust ([`enemy-visuals.md`](enemy-visuals.md) §3) · final boss | Rigged room: his machine (Loyal Partisan, Devotee, Swing Voter, Tandang); moves in `boss-brain.md` | An old, heavy crocodile in a perfectly tailored barong with a sash, three decades of campaign posters behind him; the only crocodile in the game — flat, patient, utterly unimpressed |

**Both enemy sets are the cast** (decided 2026-12-22): the nine above and the animal-named roster in
[`enemy-design-bible.md`](enemy-design-bible.md) §4. All of them are animals. Looks, poses and gestures for every enemy are in
[`enemy-visuals.md`](enemy-visuals.md) §2.

---

## 7. Other icons

### 7.1 HUD icons: done

18 white icons, `icon-*` in `Assets/Art/AI/UI/Kit/Icons/`. Eight are placed (allies, day,
deck, energy, funds, heart, menu, shield). Ten are drawn but not placed: back, broadcast, clock, location, lock, log,
objective, rhetoric, settings and view. Key and controller prompts are Kenney's set, also done.

### 7.2 Card badges: done, `128 × 128`, `CardVisualSettings`

The badge under a card's cost is an icon with its number on it (Owed has no number). Energy costs need no icon; the number
sits on the cost circle.

| Badge | Class | Subject line |
|---|---|---|
| Glamour | Celebrity | The Glamour status icon, the same file (§4) |
| Allowance | Nepo Baby | A credit card with one corner lifted |
| Owed | Celebrity | A torn IOU slip, no lettering |

### 7.3 Map pins: 60 drawn, `128 × 128`, `EncounterData._mapIcon`

Every location in the game's pool has its own icon (since 2026-12-24), in §4's style: `map-*` in
`Assets/Art/AI/UI/Kit/Icons/`. The two Agitators share one, and so do the two envelopes. The set is drawn in code, not
by an image model: `py tools/map_icons.py` holds the shapes and writes the sprites and the sheet,
[`map-icon-sheet.png`](design/map-icon-sheet.png). To add one, add an entry there, run it, and set the encounter's Map
Icon. The Database's Checks tab flags a pool location without one, because its pin is blank.

An icon shows at 34 to 57 px on the cream window of its pin at 1080p, so draw one object, in colours that hold on cream. The
sheet of 24 round place icons, `Assets/Art/AI/Iso/Icons.png`, is **not** to be used for them (decided 2026-12-23).

---

## 8. Priority order for the artist (highest leverage first)

1. **Rarity on the card**: the slots are empty, so rarity doesn't show. Either 3 overlays for today's card (§2b), or the
   layered card (§2.0), which replaces them.
2. **Illustrations for the starter decks**: 15 cards every player sees first. Settle §10.5 item 2 before starting.
3. **The other card illustrations**, Faith Leader first (subjects in the card-art workbook).
4. **88 ally icons** (§10.4): starting and story allies first.
5. **4 card backs** (§2c).
6. **Campaign-map iso set** (§9): the road and ground atlas first, then building face atlases, Campaign HQ as the style
   anchor. Greybox is acceptable until then.

The enemies (§6) are done at 1080p size. The five type frames are built and only need a 4K export. The status, intent, badge and map icons (§4, §5, §7.2,
§7.3) have a usable first pass.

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

### 10.2 Ally icons

Status, intent and badge icons follow §4 instead, with the battle icon sheet as the reference.

Attach two or three icons from `Assets/Art/AI/UI/Kit/Icons/` as the style reference.

```
Flat single-colour silhouette icon, pure white on transparent, no outline weight variation,
no gradient, no text. Must read clearly at 30 px. Centred with ~6% margin. Simple bold shape
with slightly rounded corners. No weapons, no fantasy armour, no human bodies or hands.
SUBJECT: <paste subject line here>
```

*Target 256x256, see §10.4.*

### 10.3 Player origins and card backs

Each origin is its own animal (§0.2); the wardrobe is still the satire. Composition: back to camera at a podium for scene art; three-quarter bust for portraits.

| Origin | Subject line |
|---|---|
| Faith Leader | A composed tamaraw politician, stocky with a dark coat, wide curved horns and gold-rimmed glasses, in a cream barong with a woven maroon and gold sash, a black bible with a gold sun under one arm; calm, patient, unreadable |
| Nepo Baby | A young monkey in a dark green blazer over a burgundy shirt, sunglasses pushed up, a heavy gold chain, a family signet ring and a gold watch, laughing at something nobody else finds funny |
| Celebrity | A sleek cream cat in designer sunglasses indoors, gold hoop earrings and a dark teal puffer jacket, practised half-smile aimed slightly off-camera at where the photographers are |

**Card backs** (`1500x2148`, 4 needed — default + one per origin): Faith Leader = an embossed religious seal; Nepo Baby = a dynastic family crest; Celebrity = a monogram-and-star; default = a campaign rosette with a blank ribbon (no crocodile: he's the antagonist). Flat, symmetrical, single motif, muted two-tone.

### 10.4 Ally icons — 88 to draw — `256 × 256` — `AllyData._icon`

Allies are the run's passive relics. Each gets **one object**, not a face: at the size of a battle chip (30 px) eighty-eight
animal heads look alike, and an object says what the ally is about. Style block §10.2.

**Today** each shows a random crowd animal's head (`Assets/Art/Placeholder/Allies/`, made by `tools/ally_placeholders.py`).

What each ally does is in the Database window's Allies tab, and changes too often to repeat here. Draw them in this order.

**Starting (3)**

| Ally | Subject line |
|---|---|
| The Deacon | A collection basket on a long pole |
| Inside Track | A key on a ring with a blank tag |
| Publicist | A business card held in a cat's paw |

**Story (9)**

| Ally | Subject line |
|---|---|
| Anonymous Tip | A sealed envelope with a question mark |
| Burner Phone | An old flip phone, open |
| Crowd Control | A rope-barrier stanchion with its rope looped |
| Devil's Advocate | A pair of small horns over a speech bubble |
| Fixer's Cousin | A fat folded envelope with banknotes showing |
| Hail Mary | A basketball at the top of its arc |
| Opposition File | A folder with a paper clip and one page sticking out |
| Speechwriter | A fountain pen over three lines |
| The Beef | Two hooves locked in an arm wrestle |

**Elite: Faith Leader and shared (38)**

| Ally | Subject line |
|---|---|
| Advance Team | A folding stage with a flag on it |
| Altar Call | A kneeler under a beam of light |
| Bible Study Group | An open book with three bookmarks |
| Bodyguard | Dark glasses and a coiled earpiece |
| Chief of Staff | A clipboard with a stopwatch clipped on |
| Choir Director | A baton over two music notes |
| Church Bulletin | A folded leaflet with a small cross |
| Church Mother | A folding fan, open |
| Closer | A door shutting on a ray of light |
| Coffee Run | A tray of two takeaway cups |
| Collection Plate | A shallow dish of coins |
| Copy Editor | A pencil striking through a line |
| Debate Coach | A whistle on a cord |
| Devout Believer | A rosary in a loop |
| Good Samaritan | A paw reaching down to another paw |
| Hot Mic | A microphone with a lit warning light |
| Hymnal | A closed book with a music note on the cover |
| Hype Man | A towel spinning overhead |
| Lawyer | Balanced scales |
| Note Taker | A spiral notepad with a pencil |
| Oppo Researcher | A magnifying glass over a document |
| Personal Assistant | A planner with a checked box |
| Pollster | A bar chart on a clipboard |
| Prayer Circle | Five candles in a ring |
| Prayer Warrior | Two hooves pressed together, rays behind |
| Pulpit | A pulpit seen from the front |
| Security Detail | A walkie-talkie |
| Sermon Notes | Three index cards, fanned |
| Social Media Manager | A phone with a heart bubble |
| Spin Doctor | A spinning top |
| Street Preacher | A crate with a megaphone on it |
| Sunday School Teacher | A small chalkboard with a star |
| Teleprompter | A glass prompter panel on a stand |
| The Driver | A steering wheel |
| Usher | A torch casting a beam |
| Warm-Up Act | A stool under a spotlight |
| Witness | An eye above a raised hoof |
| Youth Pastor | An acoustic guitar |

**Elite: Nepo Baby (9)**

| Ally | Subject line |
|---|---|
| Butler | A serving tray with a domed lid |
| Family Office | A safe with its door ajar |
| Legacy Admission | A graduation cap with a crown on it |
| Old Boys' Club | A smoking pipe crossed with a cigar |
| Old Money | A stack of coins under a cobweb |
| Sexton | A shovel in a mound of earth |
| Tipster | A paw cupped beside an ear |
| Trustee | A signet ring pressing a wax seal |
| Yacht Club | A yacht under full sail |

**Elite: Celebrity (12)**

| Ally | Subject line |
|---|---|
| Bail Bondsman | Open handcuffs |
| Business Manager | A calculator with a paper roll |
| Entourage | A ring of small stars around a big one |
| Fan Club | A foam paw with one finger up |
| Ghostwriter | A typewriter under a bedsheet ghost |
| Hype Reel | A film reel |
| Paparazzi | A camera with a bursting flash |
| Red Carpet | A carpet rolling out between two posts |
| Stylist | A comb crossed with scissors |
| Superfan | A ticket stub with a heart |
| Talent Agent | A contract with a star for a seal |
| Viral Team | One phone branching into three |

**Boss (17)**

| Ally | Subject line |
|---|---|
| Archbishop | A tall bishop's mitre |
| Campaign Manager | A chess knight on a map |
| Dark Money Donor | A briefcase leaking coins |
| Debt Collector | A clenched paw holding a bill |
| Family Fortune | A treasure chest with a family crest |
| Firebrand Preacher | An open book on fire |
| Loan Officer | A coin on a fishing hook |
| Manager | A puppet cross-bar with strings |
| Megachurch Board | A long table under a stadium-sized cross |
| Missionary | A suitcase with a cross on it |
| Party Machine | Three meshed gears |
| Prenup | Two rings joined by a padlock |
| Revival Tent | A big striped tent |
| Studio Contract | A clapperboard on a chain |
| Talk Show Host | A desk with a mug and a microphone |
| The Patriarch | A high-backed chair with a cane |
| Tithe Collector | A coin split with a one-tenth slice removed |

### 10.5 Settle before commissioning

1. **Card colours disagree.** The art rules (§0.1, §3 and the workbook) put Pressure on red, Rhetoric on teal, Heckle on
   yellow and black, and Scandal on purple. The built frames (§2a) are green, red, purple and dark crimson, so a Pressure card would
   be red art in a green frame, and red would also be the Rhetoric frame. The layered card (§2.0) ends the clash, because
   its frame takes the class colour. Still open: whether the burst behind the character takes the type or the class colour.
2. **Card art shape.** The specs ask for 1500 × 2148, but the built card shows a square window (§3). **Recommended:** make
   the art square, 1536 × 1536, with the whole picture visible and no quiet lower half.
3. **Encounter pictures:** none of the 62 encounters has one. Decide whether an encounter shows a picture at all before
   drawing any.
4. **One "Enhanced" card is authored as Basic rarity**: Impenetrable Belief sits in `Cards/FaithLeader/Enhanced/` with
   `_rarity: 0`, so it would show as Basic.
5. **The Incumbent** has nine crocodile poses, but the battle only shows Idle: nothing switches a boss's pose yet. The
   other bosses have no animals (§0.2).
6. **Card mechanic text:** the workbook's Mechanic column for Have you no Shame still says it applies Shame, which was
   retired; that column comes from the Google Sheet, so correct it there.
7. **Small faults in finished art**, fix when next redrawn:
   - The "BC" on the Celebrity's jacket reads backwards in the mirrored poses.
   - Nepo Baby's Hit pose laughs instead of recoiling.
   - Loyal Partisan and Spin Doctor look almost the same in Idle and Hostile.
   - Maya and Curious Student are the same bird with the same flower.
   - Spin Doctor and The Fixer look alike side by side (Paying the Favor).
   - The crowd has a bald eagle, a foreign animal in a Filipino crowd (§0.2).

---

## Quick resolution reference

Sizes are **4K-ready** (author at the top of the Steam-Deck→4K range; see §0.5).

| Asset | Size | Format |
|---|---|---|
| Card type frame | 1500 × 2148 | PNG + alpha, transparent art window, mipmaps on |
| Rarity overlay | 1500 × 2148 | PNG + alpha, mostly transparent, mipmaps on |
| Card back | 1500 × 2148 | PNG, mipmaps on |
| Per-card illustration | 1500 × 2148 (full-bleed); shape open, §10.5 | PNG, subject in art-window safe zone, mipmaps on |
| Status icon | 128 × 128 | PNG + alpha, full colour |
| Intent icon | 128 × 128 | PNG + alpha, full colour |
| Enemy pose | 1400 × 640 (most are 700 × 320 today, §6) | PNG + alpha, waist-up |
| Card badge icon | 128 × 128 | PNG + alpha, full colour |
| Ally icon | 256 × 256 | PNG + alpha, white/tintable |
| Iso road / ground atlas | 2048 × 2048, 4 × 4 cells of 512 | PNG albedo + normal, specular, occlusion maps (§9) |
| Iso building face atlas | 2048 × 2048, 2 × 2 cells of 1024 | PNG albedo + normal, specular, occlusion, emission maps; one per building type (§9) |

*(Note: the built type frames are 1060 × 1484. Re-export them at 1500 × 2148 for 4K.)*
