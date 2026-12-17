"""Keys the flat green-screen background out of a generated character image, writing a PNG with real alpha.

Image models rarely give real transparency (asked for it, they paint a checkerboard or a colour), so the pose prompt
asks for a flat pure green (#00FF00) background instead. Pixels near that green become transparent, the band between
SOLID and CLEAR fades for an antialiased edge, and green spill on the fringe is pulled out.

    py tools/key_background.py <in.png> [out.png]     (out defaults to overwriting in)
    py tools/key_background.py --check                 (self-check)
"""

import sys

import numpy as np
from PIL import Image

KEY = np.array([0, 255, 0], dtype=np.float32)
CLEAR = 90  # colour distance from the key at or under which a pixel is fully transparent
SOLID = 170  # colour distance at or over which a pixel is fully opaque


def key(rgb: np.ndarray) -> np.ndarray:
    """RGB uint8 array in, RGBA uint8 array out."""
    px = rgb.astype(np.float32)
    dist = np.sqrt(((px - KEY) ** 2).sum(axis=-1))
    alpha = np.clip((dist - CLEAR) / (SOLID - CLEAR), 0.0, 1.0)
    # Despill: green above the brighter of red and blue is the screen bleeding in.
    r, g, b = px[..., 0], px[..., 1], px[..., 2]
    px[..., 1] = np.minimum(g, np.maximum(r, b))
    return np.dstack([px, alpha * 255]).round().astype(np.uint8)


def check() -> None:
    img = np.zeros((3, 1, 3), dtype=np.uint8)
    img[0, 0] = (0, 255, 0)  # screen
    img[1, 0] = (40, 30, 30)  # dark coat
    img[2, 0] = (120, 200, 90)  # green-spilled fringe
    out = key(img)
    assert out[0, 0, 3] == 0, "screen must be clear"
    assert out[1, 0, 3] == 255 and tuple(out[1, 0, :3]) == (40, 30, 30), "character must be untouched"
    assert 0 < out[2, 0, 3] < 255 and out[2, 0, 1] <= 120, "fringe must be partial and despilled"
    print("ok")


if __name__ == "__main__":
    if sys.argv[1:] == ["--check"]:
        check()
    else:
        src = sys.argv[1]
        dst = sys.argv[2] if len(sys.argv) > 2 else src
        Image.fromarray(key(np.asarray(Image.open(src).convert("RGB"))), "RGBA").save(dst)
        print("wrote", dst)
