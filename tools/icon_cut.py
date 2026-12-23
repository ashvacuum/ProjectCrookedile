"""Cuts the battle icon sheet into the single sprites the game uses.

The sheet is a grid of 6 x 4 icons on transparency, stored slightly see-through with a faint haze round each
edge. Each icon is boxed by the empty rows and columns round it, cleaned, and centred on a square with a small margin.
One file each, not an atlas: the intent icon's shader (UIIconOutline) needs a sprite that fills its texture.

    py tools/icon_cut.py            writes Assets/Art/AI/UI/Kit/Icons/{status,intent,badge}-*.png
    py tools/icon_cut.py --check    self-check of the row and column finder
"""

import sys

import numpy as np
from PIL import Image

SRC = "docs/design/"
OUT = "Assets/Art/AI/UI/Kit/Icons/"
COLUMNS = 6
FAINT = 32  # alpha below this is haze and is dropped
OPAQUE = 240  # alpha from here up is meant to be solid
SIZE, MARGIN = 128, 4

SHEET = "battle-icon-sheet.png"
ICONS = """
    status-conviction status-guilt status-fanatic status-hardened status-jaded status-cover
    status-turncoat status-glamour status-flustered status-silenced status-dumbfounded status-airtime
    intent-condemn intent-rebuke intent-rally intent-disrupt intent-murmur intent-recruit
    intent-cover intent-counter intent-calm intent-yield badge-allowance badge-owed
""".split()


def runs(filled: np.ndarray) -> list:
    """The (start, end) of each unbroken stretch of True."""
    edges = np.flatnonzero(np.diff(np.concatenate(([0], filled.astype(np.int8), [0]))))
    return list(zip(edges[::2], edges[1::2]))


def cut(rgba: np.ndarray) -> list:
    """Every icon of the grid, row by row, each as its own cleaned crop."""
    solid = rgba[..., 3] >= 128
    out = []
    for top, bottom in runs(solid.any(1)):
        columns = runs(solid[top:bottom].any(0))
        if len(columns) != COLUMNS:
            raise SystemExit(f"row at {top}: found {len(columns)} icons, expected {COLUMNS}")
        for left, right in columns:
            rows = np.flatnonzero(solid[top:bottom, left:right].any(1))
            crop = rgba[top + rows[0] : top + rows[-1] + 1, left:right].copy()
            alpha = crop[..., 3]
            alpha[alpha < FAINT] = 0
            alpha[alpha >= OPAQUE] = 255
            out.append(crop)
    return out


def centred(crop: np.ndarray) -> Image.Image:
    image = Image.fromarray(crop, "RGBA")
    scale = (SIZE - 2 * MARGIN) / max(image.size)
    image = image.resize([max(1, round(side * scale)) for side in image.size], Image.LANCZOS)
    canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    canvas.paste(image, ((SIZE - image.width) // 2, (SIZE - image.height) // 2))
    return canvas


def run() -> None:
    crops = cut(np.asarray(Image.open(SRC + SHEET).convert("RGBA")))
    if len(crops) != len(ICONS):
        raise SystemExit(f"{SHEET}: found {len(crops)} icons, expected {len(ICONS)}")
    for crop, name in zip(crops, ICONS):
        centred(crop).save(f"{OUT}{name}.png")


def check() -> None:
    sheet = np.zeros((60, 120, 4), dtype=np.uint8)
    for i in range(COLUMNS):
        sheet[5:25, i * 20 + 3 : i * 20 + 15, 3] = 250
        sheet[35:50, i * 20 + 3 : i * 20 + 15, 3] = 250
    sheet[24, 3:15, 3] = 10  # haze inside the box
    icons = cut(sheet)
    assert len(icons) == 12, len(icons)
    assert icons[0].shape[:2] == (19, 12) and icons[0][..., 3].min() == 255, "haze trimmed, rest solid"
    print("ok")


if __name__ == "__main__":
    check() if sys.argv[1:] == ["--check"] else run()
