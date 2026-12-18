#!/usr/bin/env python3
"""Draw the World Almanac sprite and build media/icon-400.png from it.

The sprite is a 16x16 hand-placed pixel grid in Stardew Valley's outline and palette: a green cloth book with a
gold sun on the cover. It is written to StardewQol/assets/almanac.png (the in-game item and recipe icon) and the
icon is the same grid at an integer 20x scale on a plain sky-blue square, so no pixel is resampled.
"""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parent.parent

PALETTE = {
    ".": (0, 0, 0, 0),
    "K": (42, 28, 22, 255),    # outline
    "D": (31, 92, 54, 255),    # spine
    "G": (47, 128, 76, 255),   # cover
    "L": (92, 172, 112, 255),  # cover highlight
    "Y": (250, 208, 80, 255),  # sun
    "O": (218, 150, 36, 255),  # sun rays and shade
    "P": (246, 236, 206, 255), # pages
    "Q": (210, 190, 146, 255), # page shade
}

SPRITE = [
    "................",
    "..KKKKKKKKKKKK..",
    ".KDLGGGGGGGGGGK.",
    ".KDGGGGGGGGGGGK.",
    ".KDGGGGGOGGGGGK.",
    ".KDGGGOYYYOGGGK.",
    ".KDGGGYYYYYGGGK.",
    ".KDGGOYYYYYOGGK.",
    ".KDGGGYYYYOGGGK.",
    ".KDGGGOYYOOGGGK.",
    ".KDGGGGGOGGGGGK.",
    ".KDGGGGGGGGGGGK.",
    ".KDGGGGGGGGGGGK.",
    ".KPPPPPPPPPPPPK.",
    ".KQQQQQQQQQQQQK.",
    "..KKKKKKKKKKKK..",
]
assert len(SPRITE) == 16 and all(len(row) == 16 for row in SPRITE)

sprite = Image.new("RGBA", (16, 16))
for y, row in enumerate(SPRITE):
    for x, key in enumerate(row):
        sprite.putpixel((x, y), PALETTE[key])

assets = root / "StardewQol/assets/almanac.png"
sprite.save(assets)

canvas = Image.new("RGBA", (20, 20), (170, 208, 224, 255))
canvas.alpha_composite(sprite, (2, 2))
icon = root / "media/icon-400.png"
canvas.resize((400, 400), Image.NEAREST).save(icon)
print(f"Wrote {assets} and {icon}")
