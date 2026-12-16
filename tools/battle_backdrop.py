"""Draws the battle backdrop: warm dusk gradient, sunburst rays, halftone corners, vignette.

Procedural stand-in until the painted battle scene exists (art-bible §0.1). Run: py tools/battle_backdrop.py
"""

import math

from PIL import Image, ImageDraw, ImageFilter

W, H = 1920, 1080
OUT = "Assets/Art/UI/battle-backdrop.png"
TOP, BOTTOM = (98, 54, 62), (34, 22, 32)  # warm brick-plum to the guide's plum ink
RAY = (255, 186, 96)
CX, CY = W / 2, H * 0.34  # burst centre, behind the enemy row

img = Image.new("RGB", (W, H))
px = img.load()
for y in range(H):
    t = y / (H - 1)
    row = tuple(round(a + (b - a) * t) for a, b in zip(TOP, BOTTOM))
    for x in range(W):
        px[x, y] = row

rays = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(rays)
n, reach = 28, W * 1.2
for i in range(n):
    a0 = 2 * math.pi * i / n
    a1 = a0 + math.pi / n
    d.polygon(
        [(CX, CY), (CX + reach * math.cos(a0), CY + reach * math.sin(a0)), (CX + reach * math.cos(a1), CY + reach * math.sin(a1))],
        fill=13,
    )
glow = Image.new("L", (W, H), 0)
ImageDraw.Draw(glow).ellipse((CX - 700, CY - 450, CX + 700, CY + 450), fill=60)
glow = glow.filter(ImageFilter.GaussianBlur(220))
img.paste(Image.new("RGB", (W, H), RAY), mask=rays)
img.paste(Image.new("RGB", (W, H), RAY), mask=glow)

dots = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(dots)
step = 22
for y in range(0, H, step):
    for x in range(0, W, step):
        # dots grow toward the four corners
        k = max(abs(x - W / 2) / (W / 2), abs(y - H / 2) / (H / 2))
        r = max(0.0, (k - 0.72) / 0.28) * step * 0.42
        if r > 0.6:
            ox = step / 2 if (y // step) % 2 else 0
            d.ellipse((x + ox - r, y - r, x + ox + r, y + r), fill=34)
img.paste(Image.new("RGB", (W, H), (20, 12, 16)), mask=dots)

vig = Image.new("L", (W, H), 255)
ImageDraw.Draw(vig).ellipse((-W * 0.15, -H * 0.2, W * 1.15, H * 1.2), fill=0)
vig = vig.filter(ImageFilter.GaussianBlur(160)).point(lambda v: v * 0.75)
img.paste(Image.new("RGB", (W, H), (14, 8, 12)), mask=vig)

img.save(OUT)
print("wrote", OUT)
