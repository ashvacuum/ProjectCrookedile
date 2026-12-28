"""Draws the battle backdrop's three layers in greys and white: the wall (gradient, halftone corners, vignette), the
sunburst rays and the glow. `BattleBackdropUI` colours them by the crowd's mood and turns the rays.

Procedural stand-in until the painted battle scene exists (art-bible §0.1). Run: py tools/battle_backdrop.py
"""

import math

from PIL import Image, ImageDraw, ImageFilter

W, H = 1920, 1080
OUT = "Assets/Art/UI/battle-"
CX, CY = W / 2, H * 0.34  # burst centre, behind the enemy row; the Rays and Glow objects sit on the same point

# The wall: white at the top to grey at the bottom, so a tint reads as the colour of its brightest part.
wall = Image.new("L", (1, H))
wall.putdata([round(255 - (255 - 98) * y / (H - 1)) for y in range(H)])
wall = wall.resize((W, H))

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
wall.paste(40, (0, 0, W, H), dots)

vig = Image.new("L", (W, H), 255)
ImageDraw.Draw(vig).ellipse((-W * 0.15, -H * 0.2, W * 1.15, H * 1.2), fill=0)
vig = vig.filter(ImageFilter.GaussianBlur(160)).point(lambda v: v * 0.75)
wall.paste(26, (0, 0, W, H), vig)
wall.convert("RGB").save(OUT + "backdrop.png")


def white(alpha):
    layer = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    layer.putalpha(alpha)
    return layer


# The rays: a square turning about its own middle, drawn large and scaled down for smooth edges.
S = 4096
rays = Image.new("L", (S, S), 0)
d = ImageDraw.Draw(rays)
n, reach = 28, S
for i in range(n):
    a0 = 2 * math.pi * i / n
    a1 = a0 + math.pi / n
    d.polygon(
        [(S / 2, S / 2)] + [(S / 2 + reach * math.cos(a), S / 2 + reach * math.sin(a)) for a in (a0, a1)],
        fill=255,
    )
white(rays.resize((1024, 1024), Image.LANCZOS)).save(OUT + "rays.png")

# The glow: a soft light 2000 x 1500 on screen, full in the middle and gone at its edge.
G = 512
glow = Image.new("L", (G, G))
glow.putdata(
    [
        round(255 * (0.5 + 0.5 * math.cos(math.pi * min(1.0, math.hypot(x - G / 2 + 0.5, y - G / 2 + 0.5) / (G / 2)))))
        for y in range(G)
        for x in range(G)
    ]
)
white(glow).save(OUT + "glow.png")
print("wrote", OUT + "backdrop.png, rays.png and glow.png")
