"""Builds the class select's art from the untouched sources, so every class is framed the same way.

    py tools/class_art.py

Reads Assets/Art/AI/Characters/Origins/Source/ and writes, per class, into Assets/Art/AI/Characters/Origins/:
  <Class>.png       the full-length portrait: the character trimmed, scaled to one height, feet on one baseline,
                    centred on a 1024 x 1536 (2:3) canvas, mirrored to face the class select's details.
  <Class>_Face.png  the class button icon: a 512 x 512 bust in the art's own facing, the whole head (horns,
                    ears, whiskers) always inside, the chin at the same height in every icon and the shoulders
                    filling the bottom, so it sits on the class name.

New art: add its source to Source/, then an entry below: the region of the source holding that character, and its
head box (left, top, right, chin) in source pixels.
"""

from pathlib import Path

from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "Assets/Art/AI/Characters/Origins"
SOURCE = ART / "Source"

PORTRAIT = (1024, 1536)
PORTRAIT_FILL = 0.97  # the character's height as a share of the canvas; the rest is headroom
PORTRAIT_FOOT = 0.995  # where the feet stand, as a share of the canvas height
ICON = 512
ICON_CHIN = 0.68  # the chin's height in the icon, as a share from the top
ICON_HEAD = 0.58  # the head's height (top to chin) as a share of the icon, unless its width needs more room
ICON_SIDE = 0.10  # room either side of the head's widest point, as a share of the head's width

CLASSES = {
    "FaithLeader": {"source": "FaithLeader_Source.png", "region": None, "head": (305, 2, 700, 195)},
    "Celebrity": {"source": "CelebrityNepoBaby_Source.png", "region": (150, 0, 720, 1024), "head": (330, 8, 592, 195)},
    "NepoBaby": {"source": "CelebrityNepoBaby_Source.png", "region": (790, 0, 1440, 1024), "head": (950, 8, 1195, 213)},
}


def opaque_box(image):
    return image.getchannel("A").point(lambda a: 255 if a > 16 else 0).getbbox()


def portrait(source, region):
    if region:
        source = source.crop(region)
    figure = source.crop(opaque_box(source))
    scale = PORTRAIT[1] * PORTRAIT_FILL / figure.height
    figure = figure.resize((round(figure.width * scale), round(figure.height * scale)), Image.LANCZOS)
    canvas = Image.new("RGBA", PORTRAIT, (0, 0, 0, 0))
    x = (PORTRAIT[0] - figure.width) // 2
    y = round(PORTRAIT[1] * PORTRAIT_FOOT) - figure.height
    canvas.alpha_composite(figure, (x, y))
    return ImageOps.mirror(canvas)


def icon(source, head):
    left, top, right, chin = head
    side = max((chin - top) / ICON_HEAD, (right - left) * (1 + 2 * ICON_SIDE))
    cx = (left + right) / 2
    box = (round(cx - side / 2), round(chin - side * ICON_CHIN), round(cx + side / 2), round(chin + side * (1 - ICON_CHIN)))
    # Crops past the source's edge come back transparent, so a head near the top keeps its horns.
    bust = Image.new("RGBA", (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    bust.alpha_composite(source.crop(box))
    return bust.resize((ICON, ICON), Image.LANCZOS)


def main():
    for name, spec in CLASSES.items():
        source = Image.open(SOURCE / spec["source"]).convert("RGBA")
        portrait(source, spec["region"]).save(ART / f"{name}.png")
        icon(source, spec["head"]).save(ART / f"{name}_Face.png")
        print(f"{name}: portrait and icon written")


if __name__ == "__main__":
    main()
