"""Cuts the enemy pose sheets and the panel furniture into the sprites the battle's audience panel uses.

A pose sheet is a grid: one row per enemy, six poses across (SHEETS names them). Each figure is cut out by
`pose_cut.figures`, which drops the faint haze round the art, then registered on one canvas: the flat cut at its waist
sits on the bottom edge, and it is slid sideways until it best overlaps the enemy's Idle, so a pose swap moves only what
the pose moves. The sheets face right; every pose is mirrored to face left, toward the player.

The furniture sheet becomes a desk front that tiles (its side outlines trimmed), an angled cap for each end of the
panel, the desk-top props and a chair.

    py tools/enemy_cut.py            writes Assets/Art/AI/Characters/Enemies/<Enemy>_<Slot>.png and Panel/*.png
    py tools/enemy_cut.py --check    self-check of the row finder and the registration
"""

import os
import sys
from multiprocessing import Pool

import numpy as np
from PIL import Image

from pose_cut import figures

SRC = "docs/design/"
OUT = "Assets/Art/AI/Characters/Enemies/"
SOLID = 128  # alpha at which a pixel counts as part of a figure when finding rows
CANVAS = (700, 320)  # sheet pixels; every pose of an ordinary enemy, so one portrait rect fits them all
SLIDE = 90  # how far, in sheet pixels, a pose may be slid to line up with Idle

# Sheet -> (enemy, slots of poses 4 to 6) for each row. Poses 1 to 3 are always Idle, Hostile, Receptive. Slot names are
# EnemyPose's; a slot no pose has falls back in EnemyPoses.Get, so each pose goes to the slot this enemy's moves use.
SHEETS = {
    "enemy-multi-character-pose-strip-sheet-test-02.png": [
        ("Askal", "Condemn Rally Soothe"),
        ("Maya", "Condemn Persuade Rally"),
        ("Rat", "Condemn Persuade Rally"),
    ],
    "enemy-pose-batch-01-maya-kumare-aling-corazon-tanod.png": [
        ("Maya Kumare", "Condemn Defend Rally"),
        ("Aling Corazon", "Condemn Defend Rally"),
        ("Barangay Tanod", "Condemn Defend Rally"),
    ],
    "enemy-pose-batch-02-bishop-butiki-bayawak.png": [
        ("The Bishop", "Rally Defend Soothe"),
        ("Butiki", "Condemn Defend Persuade"),
        ("Bayawak", "Condemn Defend Persuade"),
    ],
    "enemy-pose-batch-03-fixer-ahas-spin-doctor.png": [
        ("The Fixer", "Recruit Condemn Persuade"),
        ("Ahas", "Condemn Defend Persuade"),
        ("Spin Doctor", "Condemn Defend Persuade"),
    ],
    "enemy-pose-batch-04-devotee-parrot-uwak.png": [
        ("Devotee", "Condemn Defend Soothe"),
        ("Parrot", "Persuade Defend Rally"),
        ("Uwak", "Condemn Defend Persuade"),
    ],
    "enemy-pose-batch-05-musang-tandang-loyal-partisan.png": [
        ("Musang", "Condemn Defend Persuade"),
        ("Tandang", "Condemn Defend Rally"),
        ("Loyal Partisan", "Condemn Defend Rally"),
    ],
    "enemy-pose-batch-06-heckler-firebrand-swing-voter.png": [
        ("Heckler", "Condemn Defend Persuade"),
        ("Firebrand", "Rally Defend Condemn"),
        ("Swing Voter", "Condemn Defend Rally"),
    ],
    "enemy-pose-batch-07-curious-student-bro-dona-agila.png": [
        ("Curious Student", "Condemn Defend Rally"),
        ("Bro Milagroso", "Condemn Defend Soothe"),
        ("Dona Agila", "Condemn Defend Recruit"),
    ],
    "enemy-pose-batch-08-proxy-candidate.png": [
        ("Proxy Candidate", "Condemn Defend Persuade"),
    ],
}

# Size on the canvas next to an ordinary enemy. The canvas shrinks or grows instead of the art, so nothing is resampled.
# Elites loom over the row; the Proxy Candidate has a sheet to herself, drawn at twice the others' size.
SIZE = {"Bro Milagroso": 1.15, "Dona Agila": 1.15, "Barangay Tanod": 1.15, "Proxy Candidate": 0.5}

FURNITURE = "enemy-panel-desk-modules-test-02.png"
PIECES = {  # left, top, right, bottom
    "Desk": (557, 194, 981, 489),
    "Desk Cap Left": (25, 194, 146, 489),
    "Desk Cap Right": (1391, 194, 1511, 489),
    "Desk Props": (584, 60, 962, 198),
    "Chair": (600, 539, 940, 978),
}


def rows(alpha: np.ndarray, count: int) -> list:
    """(top, bottom) of each figure row, split where the art between two rows is thinnest."""
    solid = (alpha >= SOLID).any(1)
    edges = np.flatnonzero(np.diff(np.r_[0, solid.astype(int), 0]))
    bands = [(int(a), int(b)) for a, b in zip(edges[::2], edges[1::2]) if b - a > 20]
    if len(bands) != count:
        raise SystemExit(f"found {len(bands)} rows, expected {count}")
    cuts = [0] + [(a[1] + b[0]) // 2 for a, b in zip(bands, bands[1:])] + [alpha.shape[0]]
    return list(zip(cuts, cuts[1:]))


def on_canvas(crop: np.ndarray, left: int, size: tuple) -> np.ndarray:
    """The crop standing on the bottom edge of an empty canvas; anything past an edge is cut off."""
    canvas = np.zeros((size[1], size[0], 4), dtype=np.uint8)
    h, w = crop.shape[:2]
    x0, x1 = max(0, left), min(size[0], left + w)
    top = size[1] - h
    canvas[max(0, top) :, x0:x1] = crop[max(0, -top) :, x0 - left : x1 - left]
    return canvas


def waist(crop: np.ndarray) -> int:
    """Middle of the flat cut the figure stands on."""
    xs = np.flatnonzero((crop[-12:, :, 3] >= SOLID).any(0))
    return int(xs.min() + xs.max()) // 2


def slide(idle: np.ndarray, crop: np.ndarray, size: tuple, reach: int) -> int:
    """Left edge that lines the crop up with Idle: the smallest colour difference over both figures."""
    start = size[0] // 2 - waist(crop)
    flat = idle[..., :3].astype(int) * (idle[..., 3:] >= SOLID)

    def off(left: int) -> float:
        c = on_canvas(crop, left, size)
        return float(np.abs(c[..., :3].astype(int) * (c[..., 3:] >= SOLID) - flat)[::2, ::2].sum())

    coarse = min(range(start - reach, start + reach + 1, 6), key=off)
    return min(range(coarse - 5, coarse + 6), key=off)


def cut_row(job: tuple) -> str:
    sheet, band, name, slots = job
    art = np.asarray(Image.open(SRC + sheet).convert("RGBA"))[band[0] : band[1]]
    figs = figures(art, sheet=False)
    names = ["Idle", "Hostile", "Receptive"] + slots.split()
    if len(figs) != len(names):
        raise SystemExit(f"{sheet}, {name}: found {len(figs)} figures, expected {len(names)}")
    grow = 1 / SIZE.get(name, 1)
    size = tuple(round(side * grow / 4) * 4 for side in CANVAS)  # multiples of 4, so the textures can be compressed
    idle = on_canvas(figs[0], size[0] // 2 - waist(figs[0]), size)
    note = ""
    for fig, slot in zip(figs, names):
        left = size[0] // 2 - waist(fig) if slot == "Idle" else slide(idle, fig, size, round(SLIDE * max(1, grow)))
        if left < 0 or left + fig.shape[1] > size[0] or fig.shape[0] > size[1]:
            note += f"  {slot} clipped"
        pose = Image.fromarray(on_canvas(fig, left, size), "RGBA").transpose(Image.FLIP_LEFT_RIGHT)
        pose.save(f"{OUT}{name}_{slot}.png")
    return f"{name}: {', '.join(names)}{note}"


def run() -> None:
    os.makedirs(OUT + "Panel", exist_ok=True)
    furniture = Image.open(SRC + FURNITURE).convert("RGBA")
    for name, box in PIECES.items():
        piece = np.array(furniture.crop(box))
        a = piece[..., 3]
        a[a < 32] = 0
        a[a >= 240] = 255
        Image.fromarray(piece, "RGBA").save(f"{OUT}Panel/{name}.png")
    jobs = []
    for sheet, enemies in SHEETS.items():
        alpha = np.asarray(Image.open(SRC + sheet).convert("RGBA"))[..., 3]
        jobs += [(sheet, band, *enemy) for band, enemy in zip(rows(alpha, len(enemies)), enemies)]
    with Pool(min(6, os.cpu_count() or 1)) as pool:
        for line in pool.imap(cut_row, jobs):
            print(line)


def check() -> None:
    alpha = np.zeros((100, 60), dtype=np.uint8)
    alpha[5:40, 10:50] = 255
    alpha[44:95, 10:50] = 255
    alpha[41, 5] = 90  # haze between the rows
    assert rows(alpha, 2) == [(0, 42), (42, 100)], rows(alpha, 2)

    body = np.zeros((50, 40, 4), dtype=np.uint8)
    body[10:, 5:35] = (200, 80, 40, 255)
    body[10:20, 12:20] = (20, 20, 20, 255)
    reach = np.zeros((50, 70, 4), dtype=np.uint8)
    reach[:, :40] = body
    reach[-12:, 35:70] = (200, 80, 40, 255)  # an arm on the desk moves the middle of the cut, not the body
    size = (200, 80)
    idle = on_canvas(body, 100 - waist(body), size)
    assert slide(idle, reach, size, 40) == 100 - waist(body), "the body lines up, whatever the arm does"
    print("ok")


if __name__ == "__main__":
    check() if sys.argv[1:] == ["--check"] else run()
