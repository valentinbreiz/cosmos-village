#!/usr/bin/env python3.13
"""PNG files of every kind, with the pixels they hold: what ArtistCheck reads.

    tools/make-pngs.py OUT_DIR
"""
import pathlib
import random
import struct
import sys
import zlib

out = pathlib.Path(sys.argv[1])
out.mkdir(parents=True, exist_ok=True)
dice = random.Random(3)


def chunk(name, body):
    return struct.pack(">I", len(body)) + name + body + struct.pack(">I", zlib.crc32(name + body))


def row_as(how, row, above, step):
    made = bytearray()
    for i, one in enumerate(row):
        left = row[i - step] if i >= step else 0
        up = above[i]
        corner = above[i - step] if i >= step else 0
        near = left + up - corner
        paeth = min((left, up, corner), key=lambda x: abs(near - x))
        made.append((one - (0, left, up, (left + up) // 2, paeth)[how]) & 255)
    return bytes([how]) + bytes(made)


def png(name, kind, width, height, rows, rgba, extra=(), bits=8, laced=0, level=6, pieces=1):
    step = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}[kind]
    raw, above = b"", bytes(len(rows[0]))
    for y, row in enumerate(rows):
        raw += row_as(y % 5, row, above, step)
        above = row
    packed = zlib.compress(raw, level)
    size = max(1, len(packed) // pieces + 1)
    body = b"".join(chunk(b"IDAT", packed[i:i + size]) for i in range(0, len(packed), size))
    head = struct.pack(">IIBBBBB", width, height, bits, kind, 0, 0, laced)
    file = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", head) + b"".join(chunk(n, b) for n, b in extra) + chunk(b"tEXt", b"a\0b") + body + chunk(b"IEND", b"")
    (out / (name + ".png")).write_bytes(file)
    if rgba is not None:
        (out / (name + ".rgba")).write_bytes(rgba)


def some(width, height, step):
    # Slopes, so that packing finds something, and noise
    return [bytes((x * 3 + y * 5 + n * 40 + (dice.randrange(256) if (x // 8 + y // 8) % 3 == 0 else 0)) & 255 for x in range(width) for n in range(step)) for y in range(height)]


for level in (0, 1, 6, 9):
    rows = some(61, 43, 4)
    png(f"rgba-{level}", 6, 61, 43, rows, b"".join(rows), level=level, pieces=1 + level)
rows = some(37, 29, 3)
png("rgb", 2, 37, 29, rows, b"".join(row[i:i + 3] + b"\xff" for row in rows for i in range(0, len(row), 3)))
hole = rows[4][9:12]
png("rgb-hole", 2, 37, 29, rows, b"".join(row[i:i + 3] + (b"\0" if row[i:i + 3] == hole else b"\xff") for row in rows for i in range(0, len(row), 3)), [(b"tRNS", bytes((0, hole[0], 0, hole[1], 0, hole[2])))])
rows = some(40, 31, 1)
png("grey", 0, 40, 31, rows, b"".join(bytes((v, v, v, 255)) for row in rows for v in row))
png("grey-hole", 0, 40, 31, rows, b"".join(bytes((v, v, v, 0 if v == 77 else 255)) for row in rows for v in row), [(b"tRNS", b"\0\x4d")])
colours = bytes(dice.randrange(256) for _ in range(768))
holes = bytes(dice.randrange(256) for _ in range(100))
png("palette", 3, 40, 31, rows, b"".join(colours[v * 3:v * 3 + 3] + (holes[v:v + 1] or b"\xff") for row in rows for v in row), [(b"PLTE", colours), (b"tRNS", holes)])
rows = some(33, 27, 2)
png("grey-alpha", 4, 33, 27, rows, b"".join(bytes((row[i], row[i], row[i], row[i + 1])) for row in rows for i in range(0, len(row), 2)))
rows = some(1, 1, 4)
png("one-pixel", 6, 1, 1, rows, b"".join(rows))
rows = some(8, 8, 4)
png("no-interlaced", 6, 8, 8, rows, None, laced=1)
png("no-16-bits", 6, 4, 8, rows, None, bits=16)
png("no-palette", 3, 8, 8, some(8, 8, 1), None)
png("no-colour-of-it", 3, 8, 8, some(8, 8, 1), None, [(b"PLTE", b"\1\2\3")])
large = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 30000, 30000, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(b"")) + chunk(b"IEND", b"")
(out / "no-too-large.png").write_bytes(large)
print(len(list(out.glob("*.png"))), "files")
