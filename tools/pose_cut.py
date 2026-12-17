"""Cuts the player origins' VN pose art into one registered PNG per pose slot.

The poses arrive as single images and as sheets of several figures, at different scales, with labels under the sheet
figures and a faint coloured haze round every edge. For each source this keeps only pixels at least FAINT opaque,
finds the figures as connected shapes (labels, in the sheet's bottom band, are dropped; small loose bits such as a
heart or a sparkle join the nearest figure), and cuts a box round each figure with everything else in the box cleared,
so a neighbour's stray hand never comes along. Each figure is then scaled to its origin's base art (the median figure
height of a source stands for its standing height) and placed on one canvas with its feet on a shared anchor, so the
game can swap poses without the figure jumping.

    py tools/pose_cut.py            writes Assets/Art/AI/Characters/Origins/Poses/<Origin>_<Slot>.png
    py tools/pose_cut.py --check    self-check of the figure finder
"""

import sys
from collections import deque

import numpy as np
from PIL import Image

SRC = "Assets/Art/AI/Characters/Origins/"
OUT = SRC + "Poses/"
FAINT = 32  # alpha below this is haze and is dropped
LABEL_BAND = 0.86  # shapes starting below this share of a sheet's height are labels
MIN_FIGURE = 0.02  # a shape with at least this share of the source's opaque pixels is a figure, not a loose bit
CANVAS = (1100, 1640)  # every pose of every origin, so one portrait rect fits them all
FEET = (550, 1600)  # where the bottom centre of the feet lands on the canvas

# Every pose faces RIGHT, toward the crowd, so swaps never turn the figure round. These came out facing left and are
# mirrored on the way through.
FLIP = {"FaithLeader": {"Idle"}, "Celebrity": {"Persuade", "Hit", "Worried"}}

# Per origin: the base art (Idle; sets the scale) and the sources, each with the slot names of its figures left to right.
# None skips a figure (the sheets' first frame is a blink, which the game doesn't use).
ORIGINS = {
    "FaithLeader": (
        "FaithLeader.png",
        [
            ("Cel-Shaded Buffalo Priest Character.png", ["Talk"]),
            ("Carabao Priest’s Pointed Command.png", ["Attack"]),
            ("Calmly Speaking Buffalo with Book.png", ["Persuade"]),
            ("Water-Buffalo Priest Emotion Sprite Sheet.png", ["Smug", "Hit", "Worried", "Win", "Lose"]),
        ],
    ),
    "NepoBaby": (
        "NepoBaby.png",
        [
            (
                "monkey_sprite_sheet_transparent_cleaned.png",
                [None, "Talk", "Attack", "Persuade", "Smug", "Hit", "Worried", "Win", "Lose"],
            ),
        ],
    ),
    "Celebrity": (
        "Celebrity.png",
        [
            (
                "Stylish Cat Character Pose Sticker Sheet.png",
                [None, "Talk", "Attack", "Persuade", "Smug", "Hit", "Worried", "Win", "Lose"],
            ),
        ],
    ),
}


def shapes(mask: np.ndarray) -> list:
    """4-connected shapes of a boolean mask, as arrays of (y, x)."""
    seen = np.zeros_like(mask)
    found = []
    h, w = mask.shape
    for y0, x0 in zip(*np.nonzero(mask)):
        if seen[y0, x0]:
            continue
        seen[y0, x0] = True
        queue, pts = deque([(y0, x0)]), []
        while queue:
            y, x = queue.popleft()
            pts.append((y, x))
            for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    queue.append((ny, nx))
        found.append(np.array(pts))
    return found


def figures(rgba: np.ndarray, sheet: bool) -> list:
    """The figures of a source, left to right, each as its own cleaned RGBA crop."""
    alpha = rgba[..., 3]
    # Found on a half-size mask for speed, then mapped back to full-size pixels.
    small = alpha[::2, ::2] >= FAINT
    parts = shapes(small)
    total = sum(len(p) for p in parts)
    h = small.shape[0]
    if sheet:
        parts = [p for p in parts if p[:, 0].min() < h * LABEL_BAND]
    big = [p for p in parts if len(p) >= total * MIN_FIGURE]
    loose = [p for p in parts if len(p) < total * MIN_FIGURE]
    groups = [[p] for p in sorted(big, key=lambda p: p[:, 1].mean())]
    centres = [g[0][:, 1].mean() for g in groups]
    for p in loose:
        groups[int(np.argmin([abs(p[:, 1].mean() - c) for c in centres]))].append(p)

    out = []
    for group in groups:
        keep = np.zeros_like(small)
        for p in group:
            keep[p[:, 0], p[:, 1]] = True
        # Grow by a pixel at half size so the antialiased rim of the figure stays.
        grown = keep.copy()
        grown[1:] |= keep[:-1]
        grown[:-1] |= keep[1:]
        grown[:, 1:] |= keep[:, :-1]
        grown[:, :-1] |= keep[:, 1:]
        full = np.repeat(np.repeat(grown, 2, 0), 2, 1)[: alpha.shape[0], : alpha.shape[1]]
        ys, xs = np.nonzero(full & (alpha >= FAINT))
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        crop = rgba[y0:y1, x0:x1].copy()
        a = crop[..., 3]
        a[~full[y0:y1, x0:x1] | (a < FAINT)] = 0
        a[a >= 240] = 255  # the sources store "opaque" as 252-253, which shows the backdrop through
        out.append(crop)
    return out


def feet(crop: np.ndarray) -> tuple:
    """Bottom centre of the feet: the opaque columns in the lowest 4% of the figure."""
    a = crop[..., 3] > 128
    rows = np.nonzero(a.any(1))[0]
    bottom = rows.max()
    band = a[max(0, bottom - int(crop.shape[0] * 0.04)) : bottom + 1]
    xs = np.nonzero(band.any(0))[0]
    return (xs.min() + xs.max()) / 2, bottom


def place(crop: np.ndarray, scale: float, flip: bool = False) -> Image.Image:
    img = Image.fromarray(crop, "RGBA")
    if flip:
        img = img.transpose(Image.FLIP_LEFT_RIGHT)
    img = img.resize((max(1, round(img.width * scale)), max(1, round(img.height * scale))), Image.LANCZOS)
    fx, fy = feet(np.asarray(img))
    canvas = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    left, top = round(FEET[0] - fx), round(FEET[1] - fy)
    if left < 0 or top < 0 or left + img.width > CANVAS[0] or top + img.height > CANVAS[1]:
        print(f"    warning: clipped ({left}, {top}, {img.width}x{img.height})")
    canvas.alpha_composite(img, (max(0, left), max(0, top)), (max(0, -left), max(0, -top)))
    return canvas


def run() -> None:
    import os

    os.makedirs(OUT, exist_ok=True)
    for origin, (base_file, sources) in ORIGINS.items():
        base = figures(np.asarray(Image.open(SRC + base_file).convert("RGBA")), sheet=False)[0]
        target = base.shape[0]
        print(origin, "Idle from", base_file)
        flips = FLIP.get(origin, set())
        place(base, 1.0, "Idle" in flips).save(f"{OUT}{origin}_Idle.png")
        for file, names in sources:
            figs = figures(np.asarray(Image.open(SRC + file).convert("RGBA")), sheet=len(names) > 1)
            if len(figs) != len(names):
                raise SystemExit(f"{file}: found {len(figs)} figures, expected {len(names)}")
            scale = target / float(np.median([f.shape[0] for f in figs]))
            for fig, name in zip(figs, names):
                if name is None:
                    continue
                print(f"  {name} from {file} at {scale:.2f}x")
                place(fig, scale, name in flips).save(f"{OUT}{origin}_{name}.png")


def check() -> None:
    img = np.zeros((40, 60, 4), dtype=np.uint8)
    img[4:30, 4:20, 3] = 255  # figure 1
    img[4:30, 30:50, 3] = 255  # figure 2
    img[4:6, 21:23, 3] = 255  # a loose bit nearer figure 1
    img[36:40, 30:50, 3] = 255  # a label in the bottom band
    img[10, 55, 3] = 10  # haze
    figs = figures(img, sheet=True)
    assert len(figs) == 2, len(figs)
    assert figs[0].shape[1] > 16, "the loose bit joins figure 1"
    assert figs[1].shape[0] == 26, "the label is dropped"
    print("ok")


if __name__ == "__main__":
    check() if sys.argv[1:] == ["--check"] else run()
