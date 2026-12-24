"""Cut the audience faces out of their painted backdrops.

The crowd sheets are a 6x4 grid of 256 px busts on a blurred brown backdrop. Every bust has a dark ink outline, so
the backdrop is what a fill reaches from a cell's top edge and sides without crossing ink (thickened by GAP to close
breaks in thin lines) or a light shirt. Each cell is filled on its own, and a stretch of its side is seeded only if it
has the backdrop's colour, because a bust the cell cuts off has no outline there to keep the fill out. The fill then
creeps back up to the true ink line to drop the halo. The bottom band of each cell is never cleared: the busts are cut
there with no ink, and the crowd row in front covers it. The lower half is softened and shaded toward that cut so it
sinks behind the row ahead.

    py tools/crowd_cutout.py <sheet.png> <out.png>
"""

import sys

import numpy as np
from PIL import Image, ImageFilter

CELL = 256
INK = 40  # luma at or below this is outline
LIGHT = 200  # luma at or above this is shirt, beak or highlight
GAP = 2  # pixels the ink is thickened by, closing breaks up to twice this wide
SIDE_MATCH = 25  # RGB distance from the backdrop within which a stretch of a cell's side is backdrop, not a cut-off bust
SIDE_RUN = 6  # shortest stretch of a side, in pixels between inks, worth seeding
CUT_BAND = 0.86  # from this share of a cell's height down, nothing is cleared: the bust is cut there with no ink
SHADE_FROM, SHADE_TO = 0.4, 0.88  # the lower half sinks into shadow between these shares of a cell's height
SHADE = 0.75  # how dark the bottom gets: 0 = untouched, 1 = black
SOFTEN = 2.5  # blur radius, in pixels, blended in over the same ramp


def grow(mask: np.ndarray, within: np.ndarray, steps: int = -1) -> np.ndarray:
    """Spread mask through 4-connected pixels of within: until it stops, or for a number of steps."""
    while steps != 0:
        grown = mask.copy()
        grown[1:, :] |= mask[:-1, :]
        grown[:-1, :] |= mask[1:, :]
        grown[:, 1:] |= mask[:, :-1]
        grown[:, :-1] |= mask[:, 1:]
        grown &= within
        if (grown == mask).all():
            break
        mask = grown
        steps -= 1
    return mask


def cutout(src: str, dst: str) -> float:
    rgb = np.asarray(Image.open(src).convert("RGB")).astype(np.int32)
    luma = (rgb[..., 0] * 299 + rgb[..., 1] * 587 + rgb[..., 2] * 114) // 1000
    h, w = luma.shape
    ink = luma <= INK
    thick_ink = ~grow(ink, np.ones_like(ink), GAP) if GAP else ~ink
    passable = thick_ink & (luma < LIGHT)
    band = np.zeros_like(passable)
    for y in range(0, h, CELL):
        band[y + int(CELL * CUT_BAND) : y + CELL, :] = True
    passable &= ~band

    def side_seeds(cell, cols) -> np.ndarray:
        # The stretches between inks down one side; the first starts at the top, so it is backdrop and sets the colour.
        open_rows = np.append(thick_ink[cell][:, cols].all(axis=1), False)
        seeds, backdrop, start = np.zeros((CELL, 2), dtype=bool), None, None
        for row, is_open in enumerate(open_rows):
            if is_open and start is None:
                start = row
            elif not is_open and start is not None:
                if row - start >= SIDE_RUN:
                    colour = np.median(rgb[cell][start:row, cols].reshape(-1, 3), axis=0)
                    backdrop = colour if backdrop is None else backdrop
                    seeds[start:row] = np.linalg.norm(colour - backdrop) <= SIDE_MATCH
                start = None
        return seeds

    creep = ~ink & (luma < LIGHT) & ~band
    reach = np.zeros_like(passable)
    for y in range(0, h, CELL):
        for x in range(0, w, CELL):
            cell = np.s_[y : y + CELL, x : x + CELL]
            seeds = np.zeros((CELL, CELL), dtype=bool)
            seeds[:2, :] = True
            for cols in (slice(0, 2), slice(CELL - 2, CELL)):
                seeds[:, cols] |= side_seeds(cell, cols)
            filled = grow(seeds & passable[cell], passable[cell])
            reach[cell] = grow(filled, creep[cell], GAP + 1)

    # The lower half softens and darkens toward the cut, so it sinks behind the row in front.
    local = (np.arange(h) % CELL) / CELL
    ramp = np.clip((local - SHADE_FROM) / (SHADE_TO - SHADE_FROM), 0.0, 1.0)
    ramp = (ramp * ramp * (3 - 2 * ramp))[:, None, None]
    soft = np.asarray(Image.fromarray(rgb.astype(np.uint8)).filter(ImageFilter.GaussianBlur(SOFTEN))).astype(np.float32)
    shaded = (rgb * (1 - ramp) + soft * ramp) * (1 - SHADE * ramp)

    alpha = np.where(reach, 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([shaded.clip(0, 255).astype(np.uint8), alpha]), "RGBA").save(dst)
    return reach.mean()


if __name__ == "__main__":
    print(f"cleared {cutout(sys.argv[1], sys.argv[2]):.0%}")
