# UI sprite sheet prompts

> **Kind:** Reference · **Status:** Draft · **Updated:** 2026-12-13
>
> **Summary:** Image prompts for the UI kit's sprite sheets (panels, buttons, round pieces, bars, ornaments, icons) in the 2026-12-13 UI style guide's weathered comic-poster look.
>
> **Source of truth:** this doc · **Related:** [`../ui-elements.md`](../ui-elements.md) · [`../art-bible.md`](../art-bible.md)

**Reference:** the Project Crookedile UI style guide (2026-12-13), to be saved as
`docs/design/crookedile-ui-style-guide.png`. Attach it to every generation, with the card mocks
(`docs/design/crookedile-style-g2-*.png`) when the tool takes more than one image. The look: bright and charismatic on
the surface, grimy underneath. Weathered cream paper with torn edges, thick black ink outlines, tape, stamps and coffee
stains, punchy campaign colours on top of a darker undertone.

Each sheet covers one group of [`ui-elements.md`](../ui-elements.md); generating them separately keeps the shapes
consistent within a sheet. Every prompt is self-contained: paste one whole block per generation. Save results beside
this file as `ui-sheet-a.png` … `ui-sheet-f.png`.

## Palette (read off the style guide; confirm by sampling)

| Role | Hex |
|---|---|
| Ink (every outline) | `#1E1814` |
| Paper cream, the main surface | `#F3E6C8` |
| Paper shade (stains, wear, torn-edge fibre) | `#D9C49A` |
| Mustard yellow (primary buttons, highlights) | `#F2B935` |
| Campaign red (hostile, warnings, banners) | `#D9483B` |
| Teal (support, positive) | `#2E9C9A` |
| Sky blue (approval fill) | `#7FC6E0` |
| Plum (undertone panels) | `#3B2A3C` |
| Olive (undertone) | `#5E7A3A` |
| Khaki (undertone) | `#9C8A5A` |
| Slate (undertone) | `#55667D` |
| Deep teal (undertone) | `#1F4E5F` |
| Accent pink · yellow · green | `#E85CA8` · `#F5C93A` · `#7BD34E` |

## Layout

Every sheet is a PNG with a fully transparent background, on an exact grid of equal cells. Each element is centred in
its own cell with at least 24 px of empty space to the cell border, so cells never touch and Unity can slice them
apart. Empty cells stay fully transparent.

| Sheet | Canvas | Grid | Cell |
|---|---|---|---|
| A: panels and boxes | 2048 × 1024 | 4 × 4 | 512 × 256 |
| B: buttons and tabs | 2048 × 1024 | 4 × 4 | 512 × 256 |
| C: round pieces and tags | 1024 × 1024 | 4 × 4 | 256 × 256 |
| D: bars | 2048 × 512 | 2 × 4 | 1024 × 128 |
| E: ornaments | 1024 × 1024 | 4 × 4 | 256 × 256 |
| F: icons | 768 × 384 | 6 × 3 | 128 × 128 |

**If the tool can't make transparency:** ask for a flat pure magenta `#FF00FF` background instead (it is in no element)
and say so when handing the sheet over; it gets keyed out before import.

**Rules that make a sheet usable (in every prompt):** front-on, no perspective or tilt; the torn, worn edge is a fine
pattern that repeats evenly along the middle of every side, and anything one-off (tape, a stain, a corner star) sits in
a corner only, so the shape can stretch; the centre of every panel and button is plain paper with only faint grain; no
text, letters, numbers or logos anywhere; no drop shadow outside a shape (the game adds the hard offset shadow).

---

## Sheet A: panels and boxes

> Create a game UI sprite sheet for Project Crookedile, a satirical Filipino political card game, matching the attached
> UI style guide exactly: weathered cream paper with gently torn edges, thick confident black ink outlines, tape and
> coffee stains, punchy campaign colours over a darker undertone. This is a production asset sheet, not an
> illustration.
>
> **Canvas and grid.** Exactly 2048 × 1024 pixels with a fully transparent background (alpha 0) everywhere outside the
> shapes: no background colour, no vignette, no shadow on the background. An invisible grid of 4 columns × 4 rows of
> 512 × 256 pixel cells; do not draw it. Centre each element in its cell with at least 24 pixels of transparent space
> around it. Nothing crosses into a neighbouring cell. Unlisted cells stay empty and transparent.
>
> **Row 1, column 1: paper panel.** A rectangle about 460 × 200 pixels of cream paper #F3E6C8 with a 5 pixel black ink
> outline #1E1814. The edges are lightly torn: a fine, even, repeating ragged line along each side, with a thin band of
> paper fibre #D9C49A just inside. A strip of translucent masking tape across the top-left corner and a faint ring-shaped
> coffee stain in the bottom-right corner. The centre is plain paper with only a faint grain.
>
> **Row 1, column 2: paper panel, clean.** The same paper panel with no tape and no stain, the same torn edge and
> outline.
>
> **Row 1, column 3: dark board.** A rectangle about 460 × 200 pixels in plum #3B2A3C with a faint scuffed texture, a
> 5 pixel black ink outline, and a fine 3 pixel mustard line #F2B935 inset 10 pixels that follows the edge. Straight
> edges, slightly worn corners. Plain centre.
>
> **Row 1, column 4: sticky note.** A square note about 200 × 200 pixels in pale yellow #F5E7A8 with a black ink
> outline, a slightly curled bottom-right corner, and a strip of tape across the top edge.
>
> **Row 2, column 1: dialogue box.** A rounded speech-box about 460 × 180 pixels of cream paper with a 5 pixel black
> ink outline and 24 pixel rounded corners, no tail. Plain centre.
>
> **Row 2, column 2: dialogue tail.** Only the speech-bubble tail, a curved wedge about 80 × 70 pixels in the same
> cream with the same outline on its two outer sides and no outline on the side that joins the box.
>
> **Row 2, column 3: name banner.** A ribbon banner about 440 × 90 pixels in campaign red #D9483B with a 5 pixel black
> ink outline and notched (swallowtail) ends, slightly torn. Plain centre for a name.
>
> **Row 2, column 4: name banner, cream.** The same banner in cream paper.
>
> **Row 3, column 1: card label.** A rectangle about 440 × 120 pixels of cream paper like a pasted-on label, a 4 pixel
> ink outline, two small strips of tape at its top corners.
>
> **Row 3, column 2: tooltip.** A small rounded box about 360 × 140 pixels in dark slate #55667D with a 4 pixel ink
> outline and a fine cream line #F3E6C8 inset 6 pixels. Plain centre.
>
> **Row 3, column 3: divider.** A hand-inked horizontal rule about 460 × 24 pixels: a slightly wavering black line
> 4 pixels thick with a small ink star at its centre.
>
> **Row 3, column 4: redaction bar.** A rough black marker stroke about 400 × 60 pixels, as if redacting a document,
> with dry-brush ends.
>
> **Style rules.** Front-on, no perspective or tilt. The torn edge is a fine pattern repeating evenly along the middle
> of every side; tape, stains and stars sit in corners only, so each shape can stretch. No drop shadow outside a shape,
> no glow. No text, letters, numbers, logos or watermarks. NOT photoreal, NOT glossy, NOT 3D, NOT anime.

Feeds: Panel Frame (paper and dark board), the Popup Shell, the event dialogue box, name plates, Tag tooltips, the
location card.

## Sheet B: buttons and tabs

> Create a game UI sprite sheet for Project Crookedile, a satirical Filipino political card game, matching the attached
> UI style guide exactly: weathered cream paper with gently torn edges, thick black ink outlines, punchy campaign
> colours. This is a production asset sheet, not an illustration.
>
> **Canvas and grid.** Exactly 2048 × 1024 pixels with a fully transparent background everywhere outside the shapes.
> An invisible grid of 4 columns × 4 rows of 512 × 256 pixel cells; do not draw it. Centre each element in its cell
> with at least 24 pixels of transparent space around it. Nothing crosses into a neighbouring cell. Unlisted cells stay
> empty and transparent.
>
> **Row 1: primary button, three states left to right.** Each is a torn-paper label about 440 × 140 pixels in mustard
> yellow #F2B935 with a 5 pixel black ink outline, lightly torn short ends and straight long edges, a 6 pixel paler band
> #F8D57A along the inside of the top edge. Column 1, normal. Column 2, pressed: a deeper mustard #D99E22 with the paler
> band along the bottom edge instead, so it reads as pushed in. Column 3, disabled: faded khaki #9C8A5A, no band, the
> outline dark grey #4A4238. No text, no icon. Column 4: empty.
>
> **Row 2: secondary button, three states.** Each is a torn-paper label about 400 × 110 pixels in cream paper #F3E6C8
> with a 4 pixel black ink outline. Column 1, normal. Column 2, pressed: shaded paper #D9C49A. Column 3, disabled: grey
> paper #C8C0B0 with a grey outline. No text. Column 4: empty.
>
> **Row 3: big call-to-action label.** Column 1: a large torn-paper label about 460 × 200 pixels in mustard yellow with
> a 6 pixel black ink outline, tilted only in its torn ends (the label itself stays level), with two strips of tape at
> its corners, like the style guide's END TURN. Column 2: the same in campaign red #D9483B. No text. Columns 3 and 4:
> empty.
>
> **Row 4: tabs and icon button.** Column 1, tab active: a rounded-top tab about 320 × 100 pixels in mustard yellow with
> a 4 pixel ink outline and a flat bottom edge. Column 2, tab inactive: the same tab in cream paper. Column 3: a square
> icon button about 120 × 120 pixels in cream paper with a 4 pixel ink outline and slightly torn corners, empty
> centre. Column 4: the same square button in mustard yellow.
>
> **Style rules.** Front-on, no perspective. Every state of a button keeps the exact same shape, size and outline
> weight. Wear and torn detail stays in the outer 24 pixels; the centre is plain. No drop shadow outside a shape. No
> text, letters, numbers, logos or watermarks. NOT photoreal, NOT glossy, NOT 3D.

Feeds: Button / Primary, Button / Secondary, End Turn and Start Campaign, tabs, the burger and other icon buttons.

## Sheet C: round pieces and tags

> Create a game UI sprite sheet for Project Crookedile, a satirical Filipino political card game, matching the attached
> UI style guide exactly: thick black ink outlines, weathered paper, punchy campaign colours. This is a production
> asset sheet, not an illustration.
>
> **Canvas and grid.** Exactly 1024 × 1024 pixels with a fully transparent background everywhere outside the shapes.
> An invisible grid of 4 columns × 4 rows of 256 × 256 pixel cells; do not draw it. Centre each element in its cell with
> at least 24 pixels of transparent space around it. Unlisted cells stay empty and transparent.
>
> **Row 1, left to right:** a counter, a circle 180 pixels across in cream paper with a 6 pixel ink outline and an
> empty centre; a cost badge, a circle 120 pixels across in mustard yellow with a 5 pixel ink outline and a slightly
> torn rim, empty centre; a portrait ring, a circle 200 pixels across drawn as a 10 pixel cream paper ring with ink
> outlines on both sides and a transparent centre; a stamp, a circle 180 pixels across drawn as a rough double ring in
> campaign red #D9483B like a rubber stamp, transparent centre, no words.
>
> **Row 2, left to right:** a resource chip, a rounded rectangle 200 × 90 pixels in cream paper with a 4 pixel ink
> outline; a status pill, a pill shape 200 × 70 pixels in pale paper #F3E6C8 with a 4 pixel ink outline (it is tinted
> in game); a tag pill, the same pill in dark slate #55667D with a fine cream inner line; a small round chip, a circle
> 100 pixels across in cream paper with a 4 pixel ink outline.
>
> **Row 3, left to right:** a pip filled, a circle 70 pixels across in mustard yellow with a 4 pixel ink outline; a pip
> empty, the same circle as an ink outline only with a pale paper centre; a map pin, a teardrop pin about 110 × 150
> pixels in campaign red with a 5 pixel ink outline and an empty round cream centre; the same map pin in mustard yellow.
>
> **Row 4, left to right:** a you-are-here marker, a sky-blue #7FC6E0 circle 90 pixels across with a thick cream ring
> and an ink outline; a heart pip, a small heart 70 pixels across in campaign red with an ink outline; the same heart
> as an empty ink outline; empty.
>
> **Style rules.** Front-on, round shapes truly round, no perspective. No drop shadow outside a shape, no glow. No
> text, letters, numbers, logos or watermarks. NOT photoreal, NOT glossy, NOT 3D.

Feeds: Counter, the card cost badge, portrait rings, Chip and Status Chip, Tag, End Turn and turn pips, map pins, the
player marker, health pips.

## Sheet D: bars

> Create a game UI sprite sheet for Project Crookedile, a satirical Filipino political card game, matching the attached
> UI style guide exactly: thick black ink outlines, weathered paper, punchy campaign colours. This is a production
> asset sheet, not an illustration.
>
> **Canvas and grid.** Exactly 2048 × 512 pixels with a fully transparent background everywhere outside the shapes. An
> invisible grid of 2 columns × 4 rows of 1024 × 128 pixel cells; do not draw it. Centre each element in its cell with
> at least 20 pixels of transparent space around it. Unlisted cells stay empty and transparent.
>
> **Row 1, column 1: meter trough.** A long rounded bar 960 × 80 pixels: a dark plum #3B2A3C inside, a 5 pixel black
> ink outline, slightly worn ends. Plain centre.
>
> **Row 1, column 2: meter fill.** A long bar 950 × 64 pixels in flat pale paper #F7F0DE with a faint brushed texture,
> no outline (it is tinted sky blue, red or teal in game).
>
> **Row 2, column 1: meter marker.** A bold arrowhead pointing up, about 70 × 70 pixels, mustard yellow with a 5 pixel
> ink outline, at the left of the cell. **Row 2, column 2: segmented bar.** A bar 600 × 44 pixels split into eight
> equal segments by ink lines, dark plum inside, a 4 pixel ink outline.
>
> **Row 3, column 1: health strip.** A bar 600 × 56 pixels in cream paper with a 4 pixel ink outline and slightly torn
> ends, plain inside. **Row 3, column 2: name tab.** A torn paper tab 420 × 70 pixels in cream paper with a 4 pixel ink
> outline and a strip of tape at its left end.
>
> **Row 4, column 1: timer bar.** A thin bar 700 × 36 pixels in dark slate with a 3 pixel ink outline. **Row 4, column
> 2:** empty.
>
> **Style rules.** Front-on, perfectly level, no perspective. Ends may be worn; the long middle repeats evenly so bars
> can stretch. No drop shadow outside a shape. No text or numbers. NOT photoreal, NOT glossy, NOT 3D.

Feeds: Bar (the Opinion meter and Credibility), the Hostility bar, the turn and timer bars, name tabs.

## Sheet E: ornaments

> Create a game UI ornament sheet for Project Crookedile, a satirical Filipino political card game, matching the
> attached UI style guide exactly: thick black ink outlines, weathered paper, a grimy undertone. This is a production
> asset sheet, not an illustration.
>
> **Canvas and grid.** Exactly 1024 × 1024 pixels with a fully transparent background everywhere outside the shapes. An
> invisible grid of 4 columns × 4 rows of 256 × 256 pixel cells; do not draw it. Centre each element in its cell with
> at least 24 pixels of transparent space around it. Unlisted cells stay empty and transparent.
>
> **Row 1:** a strip of translucent masking tape about 200 × 60 pixels, torn at both ends; a second tape strip at a 30
> degree angle; a coffee ring stain about 180 pixels across in pale brown, translucent; a paper clip in steel grey with
> an ink outline.
>
> **Row 2:** a spiky comic burst star about 180 pixels across in mustard yellow with a 5 pixel ink outline; a hand-drawn
> crown doodle in mustard with an ink outline; a small five-point ink star; a cluster of three sparkles in cream with
> ink outlines.
>
> **Row 3:** a single fingerprint in faded ink; a barcode strip about 200 × 80 pixels in black ink, slightly worn; a red
> pushpin with an ink outline; a short length of red string with a frayed end, curving.
>
> **Row 4:** a megaphone doodle in campaign red with an ink outline; a lightning bolt in mustard with an ink outline;
> a small torn paper corner in cream; empty.
>
> **Style rules.** Front-on. No drop shadow, no glow. No text, letters, numbers, logos or watermarks. NOT photoreal,
> NOT glossy, NOT 3D.

Feeds: decoration on panels and the title screen, the intel board, energy and approval motifs.

## Sheet F: icons

> Create a game UI icon sheet for Project Crookedile, matching the attached UI style guide: bold, simple, flat
> silhouettes. This is a production asset sheet, not an illustration.
>
> **Canvas and grid.** Exactly 768 × 384 pixels with a fully transparent background everywhere outside the icons, no
> backing circle or square. An invisible grid of 6 columns × 3 rows of 128 × 128 pixel cells; do not draw it. Centre
> each icon in a 96 × 96 pixel area of its cell. Nothing crosses into a neighbouring cell.
>
> **Every icon** is one flat colour, cream #F3E6C8, with no outline, no shading and no second colour, drawn with a
> consistent 10 pixel stroke and rounded ends, so all icons read as one set.
>
> **Row 1:** a lightning bolt (energy); a map pin; a clipboard with a check (tasks); two overlapping cards (deck); two
> people (contacts); an eye (intel).
>
> **Row 2:** a gear (options); three horizontal lines (menu); an arrow pointing left (back); radio waves around a dot
> (echo chamber); a sun (day); a clock face (time).
>
> **Row 3:** a megaphone; a heart; a shield; a coin with a bold P cut out of its centre (funds); a scroll (log); a
> padlock (locked).
>
> **Style rules.** No text other than the P on the coin, no logos or watermarks. NOT photoreal, NOT glossy, NOT
> emoji-style, NOT 3D, NOT painterly.

Feeds: the overworld's bottom bar (Map, Tasks, Deck, Contacts, Intel, Options), Chip icons, resource and status tags,
the LOG and menu buttons. Icons are cream so Unity can tint them.

---

## Bringing a sheet into Unity

1. Save the PNG in `Assets/Art/AI/UI/Kit/Source/` (AI art lives under `Assets/Art/AI/`; key out a magenta background first if the tool couldn't make transparency).
2. Import: Texture Type **Sprite (2D and UI)**, Sprite Mode **Multiple**, Mesh Type **Full Rect**, Alpha Is
   Transparency on, no mipmaps, compression as [`art-bible.md`](../art-bible.md) §0.5.
3. Sprite Editor: **Slice → Automatic**; the transparent padding keeps every element separate. If a shape comes out in
   pieces, use **Grid By Cell Size** with the cell size from the Layout table and trim by hand. Name each sprite after
   its element (`button-primary-normal`, `panel-paper`, …).
4. Set **9-slice borders** on everything that stretches and use those sprites as Image Type **Sliced**. Start from
   these and adjust until the torn edge and corner detail sit outside the stretch:

   | Sprite | Border (left, right, top, bottom) |
   |---|---|
   | Paper panel, clean panel, dark board | 40 all sides |
   | Dialogue box, card label, tooltip | 32 all sides |
   | Name banner | 60 left and right, 20 top and bottom |
   | Primary and secondary button (all states) | 36 left and right, 24 top and bottom |
   | Big call-to-action label | 56 all sides |
   | Tabs | 32 left and right, 24 top, 8 bottom |
   | Status pill, tag pill, resource chip | 36 left and right, 0 top and bottom |
   | Meter trough, segmented bar, health strip, timer bar | 24 left and right, 0 top and bottom |
   | Name tab | 48 left, 24 right, 0 top and bottom |

5. Wire the sprites into the element prefabs from [`ui-elements.md`](../ui-elements.md). Button states go in the
   Button's **Sprite Swap** transition (normal, pressed, disabled; the game tints for hover).
