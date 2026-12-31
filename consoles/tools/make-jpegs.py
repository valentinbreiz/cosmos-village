#!/usr/bin/env python3
"""make-jpegs.py DIR: JPEG files as a homeserver makes them, and what Pillow reads in each (.rgba), for ArtistCheck/JpegCheck.cs."""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

out = Path(sys.argv[1])
out.mkdir(parents=True, exist_ok=True)


def face(width, height):
    image = Image.new("RGB", (width, height))
    image.putdata([(int(127 + 120 * math.sin(x / 9)), int(255 * y / height), int(127 + 120 * math.cos((x + y) / 14))) for y in range(height) for x in range(width)])
    pen = ImageDraw.Draw(image)
    pen.ellipse((width * 0.2, height * 0.2, width * 0.8, height * 0.8), fill=(240, 200, 170))
    pen.rectangle((width * 0.35, height * 0.4, width * 0.42, height * 0.5), fill=(20, 30, 60))
    return image


def keep(name, image, **how):
    path = out / f"{name}.jpg"
    image.save(path, "JPEG", **how)
    Image.open(path).convert("RGBA").tobytes()
    path.with_suffix(".rgba").write_bytes(Image.open(path).convert("RGBA").tobytes())


keep("synapse-96", face(96, 96), quality=80)
keep("odd-97x61", face(97, 61), quality=80)
keep("one-pixel", face(1, 1), quality=80)
keep("444", face(96, 96), quality=90, subsampling=0)
keep("422", face(96, 96), quality=90, subsampling=1)
keep("optimised", face(320, 240), quality=60, optimize=True)
keep("grey", face(96, 96).convert("L"), quality=80)
keep("restarts-444", face(96, 96), quality=80, subsampling=0, restart_marker_blocks=5)
face(96, 96).save(out / "no-progressive.jpg", "JPEG", quality=80, progressive=True)
face(96, 96).convert("CMYK").save(out / "no-four-colours.jpg", "JPEG", quality=80)
