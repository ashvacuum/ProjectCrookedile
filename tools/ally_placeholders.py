"""Placeholder ally icons from the audience art: one crowd animal's head and shoulders per ally.

Every ally asset in Assets/Data/Allies gets Assets/Art/Placeholder/Allies/<asset name>.png (256 x 256). The animal and
its expression are seeded by the name, so a rerun redraws the same icon. Run from the project root:

    py tools/ally_placeholders.py

ponytail: placeholders until the allies get drawn icons; delete the folder and clear each ally's Icon then.
"""

import hashlib
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

CHARS = Path("Assets/Art/AI/Characters")
ALLIES = Path("Assets/Data/Allies")
OUT = Path("Assets/Art/Placeholder/Allies")
SIZE = 256
CELL = 256  # both sheets are 6 x 4 cells of 256: 8 species, two per row, three expressions each

# The bright audience sheets.
SHEETS = [
    "Filipino Animal Audience Sprite Sheet.png",
    "Cartoon Crowd Reaction Sprite Sheet.png",
]


def seed(name: str, salt: str) -> int:
    return int(hashlib.md5((salt + name).encode()).hexdigest(), 16)


def main_figure(img: Image.Image) -> Image.Image:
    """Keeps only the largest solid shape, so stray reaction marks and the sticker shadow drop out."""
    a = np.array(img)
    solid = a[:, :, 3] > 200
    h, w = solid.shape
    seen = np.zeros_like(solid)
    best: list = []
    for y in range(0, h, 4):
        for x in range(0, w, 4):
            if not solid[y, x] or seen[y, x]:
                continue
            region, queue = [], deque([(y, x)])
            seen[y, x] = True
            while queue:
                cy, cx = queue.popleft()
                region.append((cy, cx))
                for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                    if 0 <= ny < h and 0 <= nx < w and solid[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        queue.append((ny, nx))
            if len(region) > len(best):
                best = region
    keep = np.zeros_like(solid)
    ys, xs = zip(*best)
    keep[list(ys), list(xs)] = True
    # Grow the cut a pixel so the outline keeps its antialiasing.
    grown = keep.copy()
    grown[1:, :] |= keep[:-1, :]
    grown[:-1, :] |= keep[1:, :]
    grown[:, 1:] |= keep[:, :-1]
    grown[:, :-1] |= keep[:, 1:]
    a[:, :, 3] = np.where(grown, a[:, :, 3], 0)
    return Image.fromarray(a)


def icon(name: str, sheets: list) -> Image.Image:
    sheet = sheets[seed(name, "sheet") % len(sheets)]
    kind = seed(name, "species") % 8
    expression = seed(name, "face") % 3
    row, col = kind // 2, (kind % 2) * 3 + expression
    figure = main_figure(sheet.crop((col * CELL, row * CELL, (col + 1) * CELL, (row + 1) * CELL)))
    figure = figure.crop(figure.getbbox())

    # Head and shoulders: the top of the figure, centred, filling the icon.
    scale = 1.2
    figure = figure.resize((round(figure.width * scale), round(figure.height * scale)), Image.LANCZOS)
    canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    canvas.alpha_composite(figure, (SIZE // 2 - figure.width // 2, 8))
    return canvas


def main() -> None:
    sheets = [Image.open(CHARS / f).convert("RGBA") for f in SHEETS]
    OUT.mkdir(parents=True, exist_ok=True)
    allies = sorted(p.stem for p in ALLIES.glob("*.asset"))
    for name in allies:
        icon(name, sheets).save(OUT / f"{name}.png")
    print(f"{len(allies)} icons in {OUT}")


if __name__ == "__main__":
    main()
