# Road and ground atlas generation prompts

> **Kind:** Reference · **Status:** Draft · **Updated:** 2026-12-08
>
> **Summary:** Prompts and the edge contract for the 4 × 4 road/ground atlas the city renderer draws: top-down flat squares that tile, rotate and connect.
>
> **Source of truth:** this doc; slot order in `CityMapView.RoadPieces` and `RoadSurfacePreviewSetup.TILE_NAMES`; avenue pieces and prompts in [`avenue-atlas-prompts.csv`](avenue-atlas-prompts.csv) · **Related:** [`art-bible.md`](../art-bible.md) · [`city-generator.md`](../city-generator.md) · [`iso-tile-prompt.md`](iso-tile-prompt.md) · [`style-mock-prompt.md`](style-mock-prompt.md)

Replaces the ground and road section of `iso-tile-prompt.md`, which still asks for 256×128 diamonds. The map no longer
uses diamond sprites: the renderer takes a **flat, top-down square** from the atlas and the mesh projects it into the
diamond (`art-bible.md` §9). Ask an image model for a diamond and the piece is unusable.

## 0. Why the first atlas could not ship

The current `RoadSurfaceAtlas` reads well as a sheet and fails as tiles:

- **Edges do not agree.** Road width, curb position and sidewalk depth differ per cell, so a straight next to a corner
  steps sideways at the seam. A tile set is only as good as its edges.
- **Dashes land anywhere.** The centre line's phase differs per piece, so a run of straights shows a dash cut in half at
  every seam.
- **Pieces the game does not need** (pavement corner, pavement T, sidewalk corner, curb ramp): every road piece already
  carries its own sidewalks, so a land cell beside a road is plain pavement.
- **Wrong size, no gutter:** 1254 px instead of 2048, content drawn right up to cell lines.

Everything below exists to fix the first two. Prompts alone will not hold pixel numbers, so each piece is generated
**from a layout guide** (§3) and checked against the contract (§5) before it goes in the atlas.

## 1. The edge contract (512 px cell, read this before anything)

Image orientation: **north is up**, so the unrotated pieces match `CityMapView.RoadPieces`. Measured from the cell's
own top-left corner, pixels 0–511. Every piece rotates and mirrors in the renderer, so every rule is symmetric.

**A road edge** (an edge a road crosses) is always, from either corner:

| Band | Pixels | Content |
|---|---|---|
| Sidewalk | 0–96 | concrete slabs, joints every 64 px along the road, one joint at 48 across |
| Curb | 96–112 | raised curb, cream concrete, the only inked line along the road |
| Carriageway | 112–400 | asphalt, 288 px wide, centred |
| Curb | 400–416 | |
| Sidewalk | 416–512 | |

- **Centre line:** dashed, 8 px wide, on pixel 256. Dashes 64 long, gaps 64, at **32–96, 160–224, 288–352, 416–480**
  along the road. Every edge falls mid-gap, so any two pieces meet with a whole gap.
- **No lane-edge lines.** The curb is the edge.

**A land edge** (no road crosses it) on a road piece is sidewalk slab, joints every 64 px, flush to the pixel edge.

**Land cells** (pavement and lots) are slabs 128 × 128, joints at 0, 128, 256, 384, 512 on both axes, so they line up
with road sidewalks (which joint every 64). Nothing on a land cell crosses its edge: cracks, stains and weeds stop at
least 24 px inside it.

**Junctions:** where roads meet, the square 112–400 on both axes is the junction box: plain asphalt, no markings.
Sidewalk islands left in the cell corners are 112 × 112 squares whose inner corner is rounded (radius 48 on the curb).

**Gutter:** the renderer insets each cell by 1%, so the outermost ~5 px are not shown. Paint through to the edge anyway;
never leave a border, a frame or a cell line.

## 2. The prompt blocks

Assemble every generation as **§2.1 technical + §2.2 style + §2.3 negative + the piece line from §4**, with that
piece's guide image (§3) attached as the layout/structure reference.

### 2.1 Technical block (verbatim)

> Seamless game texture tile, a single **square**, viewed **straight down from directly above** — a flat orthographic
> top-down plan, like a map, with no camera angle at all. The square fills the whole image edge to edge with no border,
> frame or margin. **Follow the attached layout guide exactly**: every band, curb, line and island stays where the guide
> puts it, same widths, same positions; only the surface detail is yours. **Flat, even, shadowless lighting** — no light
> direction, no cast shadows, no highlights; the game lights it. Soft dark contact lines in crevices and along curb
> bases are fine.

### 2.2 Style block (verbatim, the §0.1 look)

> Hand-drawn 2D: confident ink outlines with varied weight on curbs, slab joints and markings; softly painted fills
> with visible brushwork, two tones per surface at most. Rich but slightly muted colour: warm grey-blue asphalt, cream
> and pale ochre concrete, faded mustard-yellow road paint, olive weeds. Filipino city street, understated and
> lived-in: patched asphalt, hairline cracks, a tuft of grass in a slab joint — texture, not clutter.

### 2.3 Negative block (verbatim)

> NOT isometric, NOT a diamond, NOT perspective, NOT a tilted or angled view, NOT 3D render, NOT a scene or landscape,
> NOT a sheet of several tiles, NOT a border, frame or grid lines around the image, NOT vehicles, people, animals or
> litter, NOT text, signs, arrows or numbers, NOT cast shadows or a light direction, NOT photoreal, NOT grimdark, NOT
> glowing edges, NOT anything crossing the edge that the guide does not put there.

## 3. Layout guides

A guide is the piece drawn as flat colour blocks at 512 × 512 on the contract above: asphalt grey, curb white,
sidewalk tan, centre-line dashes yellow, land slab joints as thin black lines. Use it as the image-to-image / structure
reference (strength high enough that the bands do not move). Paint them once in any editor and keep them beside this
file as `road_guide_<slot>.png`; they are the real spec, this doc is their explanation.

Faster route once one piece is right: **generate only Straight from the prompt**, accept it, then build Corner, T,
Cross and Dead end by cutting and rotating its bands in an editor and asking the model only to repaint the junction
box and the rounded curbs (inpaint). Line weight and colour then match by construction.

## 4. The pieces (atlas slot = row, column)

Row and column count from the top-left. Slots marked **used** are drawn by `CityMapView` today; the rest show in the
road surface preview and are ready for when the renderer picks variants.

| Slot | Piece | Piece line (goes after the three blocks) |
|---|---|---|
| 0,0 | **Straight** (used) | A straight two-lane street running top to bottom, sidewalks on the left and right. |
| 0,1 | **Corner** (used) | A street that enters at the bottom edge and leaves at the right edge, turning in a smooth quarter circle: carriageway is the ring between 112 and 400 px from the bottom-right corner, centre line dashed along the 256 px arc, a 112 px sidewalk island with a rounded curb in the bottom-right corner, sidewalk along the top and left. |
| 0,2 | **T junction** (used) | A street running left to right with a side street leaving at the bottom edge: sidewalk along the top, the junction box plain, sidewalk islands with rounded curbs in both bottom corners. |
| 0,3 | **Cross** (used) | A four-way crossroads: streets leave at all four edges, the junction box plain, a rounded sidewalk island in each corner. |
| 1,0 | Crosswalk | The Straight, with a zebra crossing of six white bars across the carriageway between 192 and 320 px; no centre dashes under the bars. |
| 1,1 | **Dead end** (used) | A street entering at the bottom edge and ending in a rounded cul-de-sac: the carriageway's top end is a half circle of radius 144 whose top is at 112 px, curb and sidewalk wrapping around it; centre dashes stop before the curve. |
| 1,2 | Driveway | The Straight, with a dropped curb on the right side between 192 and 320 px: the curb slopes down to a concrete apron across the sidewalk. |
| 1,3 | Manhole | The Straight, with one round iron manhole cover, 80 px, in the right lane at the cell's middle. |
| 2,0 | **Pavement plain** (used) | Plain concrete paving: 4 × 4 square slabs, joints on the 128 px grid, slight colour variation slab to slab. |
| 2,1 | **Pavement cracked** (used) | The same paving, two slabs cracked and one patched with darker cement. |
| 2,2 | Pavement stained | The same paving with a faded oil stain and a dried puddle mark on interior slabs. |
| 2,3 | Pavement weedy | The same paving with grass and small weeds in several interior joints. |
| 3,0 | Grass lot | Rough grass with bare patches, no paving. |
| 3,1 | Dirt lot | Packed brown dirt with tyre ruts and gravel, no paving. |
| 3,2 | Grass verge | Concrete paving on the bottom half, a strip of rough grass on the top half, the boundary straight across at 256 px. |
| 3,3 | Storm drain | The Straight, with a barred iron storm-drain grate set into the right curb at the cell's middle. |

The 2,2 to 3,1 slots replace the first atlas's pavement corner, pavement T, curb ramp and sidewalk corner, so
`RoadSurfacePreviewSetup.TILE_NAMES` needs those four names changed to match. Lots (3,0 and 3,1) meet pavement with a
hard edge, which is fine: they stand for whole vacant lots.

Not in this atlas: avenues, coast and diagonals (`city-generator.md` §5 backlog). Avenues will get their own atlas on
the same contract: one avenue cell is half a road, sidewalk 0–112 on its outer edge and carriageway to its inner edge,
where a painted median line runs; the renderer mirrors it for the other cell.

## 5. Acceptance check (every piece, before it goes in the atlas)

1. **Top-down and square** — no diamond, no angle, no border.
2. **Edges** — lay the piece beside the accepted Straight in every rotation it will meet: curbs, carriageway and slab
   joints line up to the pixel; a dash never straddles the seam.
3. **Self-tiling** — Straight repeated end to end, and every land cell repeated in a 3 × 3 at random rotations, shows no
   seam.
4. **Flat-lit** — no light direction, no cast shadow (the shader adds both).
5. **In place** — build **Crookedile → Art → Build Road Surface Preview** and the day/night city, and look at it lit at
   several times of day.

## 6. Assembling the atlas and its maps

Place the 16 accepted 512 px pieces into a 2048 × 2048 albedo, slots as §4, no spacing between cells. Save as
`RoadSurfaceAtlas_Albedo.png` beside the material (the preview and `CityMapView` read that path).

Derive the other maps from the finished albedo, never generate them independently (they must match pixel for pixel):

| Map | What is bright |
|---|---|
| Normal | from a height pass: curbs and slab tops high, joints and cracks low, asphalt flat |
| Occlusion (R) | white everywhere, darkening in joints, cracks, curb bases and around grates |
| Specular (R) | metal (manholes, grates) high, road paint medium, asphalt low, concrete and grass near zero |

A height-from-albedo tool (Materialize, Laigter, Substance Sampler) does normal and occlusion in one pass; specular is
quickest painted by hand as a mask over the four metal and paint features.
