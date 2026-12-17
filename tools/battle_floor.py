"""Draws the battle floor: the hall's wooden boards between the stage and the crowd gallery.

Procedural stand-in until the painted battle scene exists (art-bible §0.1), like tools/battle_backdrop.py. Its top edge
follows the crowd's arc (CrowdStripUI: ends rise CURVE canvas units above the middle), so the rail along the front row
covers the seam. Placed as Player Canvas/Crowd/Floor, bottom of the screen up to EDGE.
ponytail: the arc is baked in. Rerun with the new numbers after retuning the crowd's Curve or position.

Run: py tools/battle_floor.py
"""

from PIL import Image, ImageDraw, ImageFilter

W, H = 1920, 600  # canvas units: full width, screen bottom up to above the arc's ends
OUT = "Assets/Art/UI/battle-floor.png"
EDGE = 441  # rail line at the middle of the arc, canvas units above the screen bottom
CURVE = 140  # CrowdStripUI._curve
FAR, NEAR = (168, 104, 62), (58, 32, 30)  # lit boards by the gallery, shadowed boards at the stage
INK = (34, 20, 22)
VP = (W / 2, -1400)  # the boards run toward the gallery and meet far above it
PLANK = 120  # board width at the screen bottom


def edge(x: float) -> float:
    """The floor's top edge, in image pixels from the top."""
    nx = (x - W / 2) / (W / 2)
    return H - (EDGE + CURVE * nx * nx)


img = Image.new("RGB", (W, H))
px = img.load()
top = min(edge(0), edge(W))
for y in range(H):
    t = max(0.0, (y - top) / (H - top))
    t = t**0.8
    row = tuple(round(a + (b - a) * t) for a, b in zip(FAR, NEAR))
    for x in range(W):
        px[x, y] = row

d = ImageDraw.Draw(img)
# Board seams, radiating from the vanishing point.
count = int(W / PLANK * 2.4)
for i in range(-count, count + 1):
    bx = W / 2 + i * PLANK
    d.line([VP, (bx, H)], fill=INK, width=3)
    # End joints, staggered per board, further apart nearer the stage.
    k = 0.37 + 0.29 * (i % 3)
    while k < 1.0:
        y = top + (H - top) * k
        t = (y - VP[1]) / (H - VP[1])
        x0 = VP[0] + (bx - VP[0]) * t
        x1 = VP[0] + (bx + PLANK - VP[0]) * t
        d.line([(x0, y), (x1, y)], fill=INK, width=2)
        k += 0.22 + 0.25 * k

# Stage light pooled in the middle, falling off to the sides and the bottom.
light = Image.new("L", (W, H), 0)
ImageDraw.Draw(light).ellipse((W * 0.18, top - 160, W * 0.82, H * 0.9), fill=70)
img.paste(Image.new("RGB", (W, H), (255, 186, 96)), mask=light.filter(ImageFilter.GaussianBlur(150)))
dark = Image.new("L", (W, H), 255)
ImageDraw.Draw(dark).ellipse((-W * 0.1, top - 300, W * 1.1, H * 1.6), fill=0)
img.paste(Image.new("RGB", (W, H), (14, 8, 12)), mask=dark.filter(ImageFilter.GaussianBlur(140)).point(lambda v: v * 0.8))

# The gallery's shadow just under the rail.
shadow = Image.new("L", (W, H), 0)
sd = ImageDraw.Draw(shadow)
for x in range(0, W, 4):
    e = edge(x)
    sd.rectangle((x, e, x + 4, e + 46), fill=120)
img.paste(Image.new("RGB", (W, H), (20, 12, 14)), mask=shadow.filter(ImageFilter.GaussianBlur(14)))

# Halftone in the bottom corners, as on the backdrop.
dots = Image.new("L", (W, H), 0)
dd = ImageDraw.Draw(dots)
step = 22
for y in range(0, H, step):
    for x in range(0, W, step):
        k = max(abs(x - W / 2) / (W / 2), y / H)
        r = max(0.0, (k - 0.78) / 0.22) * step * 0.4
        if r > 0.6:
            ox = step / 2 if (y // step) % 2 else 0
            dd.ellipse((x + ox - r, y - r, x + ox + r, y + r), fill=40)
img.paste(Image.new("RGB", (W, H), (20, 12, 16)), mask=dots)

# Cut along the arc; everything above it is transparent.
alpha = Image.new("L", (W * 4, H * 4), 0)
ImageDraw.Draw(alpha).polygon(
    [(x * 4, edge(x) * 4) for x in range(0, W + 1, 8)] + [(W * 4, H * 4), (0, H * 4)], fill=255
)
img.putalpha(alpha.resize((W, H), Image.LANCZOS))
img.save(OUT)
print("wrote", OUT)
