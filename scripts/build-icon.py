#!/usr/bin/env python3
"""Build media/icon-400.png from the mod's hand-drawn World Almanac sprite on a plain parchment background."""
from pathlib import Path
import sys
from PIL import Image

root = Path(__file__).resolve().parent.parent
source = Path(sys.argv[1]) if len(sys.argv) > 1 else root / "StardewQol/assets/almanac.png"
if not source.exists():
    raise SystemExit(f"missing {source}")

almanac = Image.open(source).convert("RGBA")
canvas = Image.new("RGBA", (40, 40), (246, 236, 206, 255))
canvas.alpha_composite(almanac.resize((32, 32), Image.NEAREST), (4, 4))
out = root / "media/icon-400.png"
canvas.resize((400, 400), Image.NEAREST).save(out)
print(f"Wrote {out}")
