"""Turns a built village (CosmosVps, village/build.py) into one file for consoles.

Usage: pack-village.py DIST ATLAS.png OUT.bin [REFERENCE.png]

DIST is the directory build.py writes, ATLAS the picture it was built with.
OUT holds the commons: ground, what stands, lamps, windows, collisions, and the
pictures on pages of 1024 pixels, the largest texture a 3DS takes. REFERENCE is
the whole map as the packed data draws it at noon, to compare with the web's.

The artwork is LimeZu's: OUT may go in a game with a credit, never on its own.
"""

import json
import math
import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

TILE = 16
PAGE = 1024
SHEET = 128
LIGHTS = {
    "amber": (255, 186, 92), "warm": (255, 206, 138), "fire": (255, 150, 66), "screen": (130, 200, 255),
    "pane": (255, 196, 112), "orb": (255, 62, 104), "ghost": (96, 236, 160), "spell": (178, 112, 255), "moon": (74, 80, 104),
}
GLASS = {"ghost": (126, 206, 160)}
COLOURS = list(LIGHTS)
RAIN = [
    ("near", 42, 7, 0.2), ("far", 48, 4, 0.2),
    ("near", 74, 12, 0.62), ("far", 90, 7, 0.62),
]
PUDDLES = [
    [(4, 7), (2, 13), (0, 18), (1, 18), (3, 14), (6, 7)],
    [(6, 6), (3, 14), (1, 19), (0, 21), (2, 17), (5, 9), (7, 4)],
    [(2, 8), (0, 14), (0, 15), (2, 11), (4, 5)],
    [(8, 9), (5, 15), (1, 21), (0, 23), (1, 20), (4, 12)],
]


def imul(a: int, b: int) -> int:
    return (a * b) & 0xFFFFFFFF


def chance(n: int, salt: int) -> float:
    """sky.js, chance."""
    h = imul(n & 0xFFFFFFFF, 0x9E3779B1) ^ imul(salt + 1, 0x85EBCA77)
    h = imul(h ^ (h >> 15), 0x2C1B3C6D)
    h = imul(h ^ (h >> 12), 0x297A2D39)
    return ((h ^ (h >> 15)) & 0xFFFFFFFF) / 4294967296


def js_round(value: float) -> int:
    return math.floor(value + 0.5)


class Pages:
    """Pictures side by side on shelves, a free pixel between them."""

    def __init__(self) -> None:
        self.waiting: list[Image.Image] = []
        self.offsets: list[tuple[int, int]] = []
        self.places: list[tuple[int, int, int, int, int]] = []
        self.pages: list[Image.Image] = []
        self.together: set[int] = set()

    def add(self, picture: Image.Image, together: bool = False) -> int:
        """Keeps the drawn part of a picture. Answers its number. Those said to be together go on the first page."""
        if together:
            self.together.add(len(self.waiting))
        box = picture.getchannel("A").getbbox() or (0, 0, 1, 1)
        self.waiting.append(picture.crop(box))
        self.offsets.append(box[:2])
        return len(self.waiting) - 1

    def pack(self) -> None:
        order = sorted(range(len(self.waiting)), key=lambda n: (n not in self.together, -self.waiting[n].height, -self.waiting[n].width, n))
        shelves: list[list[int]] = []  # page, top, height, next free column
        self.places = [(0, 0, 0, 0, 0)] * len(self.waiting)
        for n in order:
            wide, high = self.waiting[n].size
            shelf = next((s for s in shelves if s[2] >= high and s[3] + wide + 1 <= PAGE), None)
            if shelf is None:
                page = next((p for p in range(len(self.pages))
                             if max(s[1] + s[2] + 1 for s in shelves if s[0] == p) + high <= PAGE), None)
                if page is None:
                    self.pages.append(Image.new("RGBA", (PAGE, PAGE)))
                    page = len(self.pages) - 1
                top = max((s[1] + s[2] + 1 for s in shelves if s[0] == page), default=0)
                shelf = [page, top, high, 0]
                shelves.append(shelf)
            self.pages[shelf[0]].paste(self.waiting[n], (shelf[3], shelf[1]))
            self.places[n] = (shelf[0], shelf[3], shelf[1], wide, high)
            shelf[3] += wide + 1


def luminosity(colour):
    return 0.3 * colour[0] + 0.59 * colour[1] + 0.11 * colour[2]


def with_luminosity(colour, light):
    """The W3C's SetLum: the blend mode "color" of a canvas."""
    more = light - luminosity(colour)
    out = [value + more for value in colour]
    grey, least, most = luminosity(out), min(out), max(out)
    if least < 0:
        out = [grey + (value - grey) * grey / (grey - least) for value in out]
    if most > 1:
        out = [grey + (value - grey) * (1 - grey) / (most - grey) for value in out]
    return out


def soft_light(under, over):
    if over <= 0.5:
        return under - (1 - 2 * over) * under * (1 - under)
    curve = ((16 * under - 12) * under + 4) * under if under <= 0.25 else math.sqrt(under)
    return under + (2 * over - 1) * (curve - under)


def lit_glass(picture: Image.Image, colour: str) -> Image.Image:
    """weather.js, drawPanes: the glass in the colour of a lamp."""
    lamp = [value / 255 for value in GLASS.get(colour, LIGHTS[colour])]
    out = Image.new("RGBA", picture.size)
    for y in range(picture.height):
        for x in range(picture.width):
            pixel = picture.getpixel((x, y))
            mixed = with_luminosity(lamp, luminosity([value / 255 for value in pixel[:3]]))
            mixed = [soft_light(u, o) for u, o in zip(mixed, (1, 0xF2 / 255, 0xC8 / 255))]
            out.putpixel((x, y), tuple(js_round(max(0, min(1, value)) * 255) for value in mixed) + (255,))
    return out


def rain_sheet(name: str, many: int, long: int, lean: float, side: int) -> Image.Image:
    sheet = Image.new("RGBA", (SHEET, SHEET))
    for n in range(many):
        x = math.floor(chance(n, 40) * SHEET)
        y = math.floor(chance(n, 41 if name == "near" else 42) * SHEET)
        size = max(2, js_round(long * (0.7 + 0.5 * chance(n, 43))))
        for step in range(size):
            alpha = js_round(255 * (0.45 + 0.55 * (step + 1) / size))
            at = ((x + js_round(step * lean * side)) % SHEET, (y + step) % SHEET)
            sheet.putpixel(at, (0xCF, 0xE2, 0xF4, max(alpha, sheet.getpixel(at)[3])))
    # Kept whole at its edges: it is laid beside itself
    for corner in ((0, 0), (SHEET - 1, SHEET - 1)):
        if sheet.getpixel(corner)[3] == 0:
            sheet.putpixel(corner, (0xCF, 0xE2, 0xF4, 1))
    return sheet


def puddle(shape: int, size: int) -> Image.Image:
    rows, less = PUDDLES[shape], 2 - size
    out = Image.new("RGBA", (26, 9))
    for y, (start, wide) in enumerate(rows):
        across = wide - 4 * less
        if y < less or y >= len(rows) - less or across < 2:
            continue
        for x in range(start + 2 * less, start + 2 * less + across):
            out.putpixel((x, y), (84, 112, 150, 158))
        if y == less + 1:
            for x in range(start + 2 * less + 3, start + 2 * less + 3 + max(2, across // 3)):
                if x < 26:
                    out.putpixel((x, y), (186, 208, 230, 230))
    return out


def token(zoom: int) -> Image.Image:
    """village.js, drawCharacter without a picture: a guest, at that many screen pixels to one of the artwork."""
    smooth, px = 8, 32 * zoom // 2
    radius, line = 0.36 * px, max(2, px * 0.07)
    size = math.ceil(2 * (radius * 1.3 + line))
    big = Image.new("RGBA", (size * smooth, size * smooth))
    draw, middle = ImageDraw.Draw(big), size * smooth / 2

    def ellipse(cy, across, down, colour):
        draw.ellipse([middle - across * smooth, cy - down * smooth, middle + across * smooth, cy + down * smooth], fill=colour)

    ellipse(middle + radius * 0.95 * smooth, radius * 0.8, radius * 0.32, (0, 0, 0, 71))
    ellipse(middle, radius + line / 2, radius + line / 2, (255, 255, 255, 255))
    ellipse(middle, radius - line / 2, radius - line / 2, (0x2D, 0x73, 0xD5, 255))
    return big.resize((size, size), Image.BOX)


def main() -> None:
    dist, atlas_path, out_path = Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3])
    scene = json.loads((dist / "scene.json").read_text(encoding="utf-8"))
    tileset = json.loads((dist / "tilesets/exterior-tileset-0.json").read_text(encoding="utf-8"))
    walk = json.loads((dist / "walk.json").read_text(encoding="utf-8"))["maps"]["1"]
    atlas = Image.open(atlas_path).convert("RGBA")
    commons = next(m for m in scene["maps"] if m["id"] == "1")
    forest = commons["forest"]
    definitions = {d["Key"]: d for d in tileset["definitions"]}
    bases = {item["key"]: item.get("base") for item in scene["buildCatalog"]}
    wide, high = commons["width"], commons["height"]
    pages = Pages()

    def cut(x, y, w, h):
        return atlas.crop((x, y, x + w, y + h))

    def sprite(key):
        d = definitions[key]
        return d["X"] * TILE, d["Y"] * TILE, max(1, d["Width"]) * TILE, max(1, d["Height"]) * TILE

    # The ground, as the engine paints it once: village.js, ensureStaticLayer
    ground = Image.new("RGBA", (wide * TILE, high * TILE), commons["backgroundColor"])
    base = cut(*sprite(commons["baseTileDefinitionKey"]))
    for y in range(high):
        for x in range(wide):
            ground.alpha_composite(base, (x * TILE, y * TILE))
    floor = {mark: cut(*sprite(key)) for mark, key in forest["floor"]["keys"].items()}
    for rows in forest["floor"]["layers"]:
        for y, row in enumerate(rows):
            for x, mark in enumerate(row):
                if mark != "." and mark in floor:
                    ground.alpha_composite(floor[mark], (x * TILE, y * TILE))
    for item in sorted(commons["groundTiles"], key=lambda g: g["zIndex"]):
        x, y, w, h = sprite(item["definitionKey"])
        ground.alpha_composite(cut(x, y, w, h), (int(item["x"] * TILE), int((item["y"] + item["height"]) * TILE) - h))
    tiles: dict[bytes, int] = {}
    index = []
    for y in range(high):
        for x in range(wide):
            pixels = ground.crop((x * TILE, y * TILE, (x + 1) * TILE, (y + 1) * TILE)).tobytes()
            index.append(tiles.setdefault(pixels, len(tiles)))

    # What stands, in the order the engine draws it: village.js, drawWorldSorted
    standing = []
    for n, item in enumerate(commons["decorations"]):
        standing.append((item["definitionKey"], item["x"], item["y"], item["width"], item["height"], item["zIndex"],
                         f'{item["id"]}{item["x"]:g}{item["y"]:g}', None, (0, 0, 0, n)))
    for n, (key, x, y) in enumerate(forest["standing"]):
        w, h = forest["sizes"][key]
        standing.append((key, x, y, w, h, 1, f"forest{x:g}{y:g}", None, (1, math.floor(y / 8), math.floor(x / 8), n)))
    for n, b in enumerate(commons["buildings"]):
        standing.append((b["spriteKey"], b["x"], b["y"], b["width"], b["height"], 0, b["id"],
                         b.get("frontY") or b["y"] + b["height"], (2, 0, 0, n)))
    kinds: dict[str, int] = {}
    kind_rows, objects, lamps, windows = [], [], [], []
    for key, x, y, w, h, z, name, front, order in standing:
        if key.startswith("wall:"):
            raise SystemExit(f"a wall stands on the commons: {key}")
        sx, sy, sw, sh = sprite(key)
        if key not in kinds:
            frames = tileset["frames"].get(key)
            places = [(frames["x"] * TILE + n * frames["step"] * TILE, frames["y"] * TILE) for n in range(frames["count"])] if frames else [(sx, sy)]
            numbers = [pages.add(cut(px, py, sw, sh)) for px, py in places]
            sway = tileset["sway"].get(key)
            kinds[key] = len(kind_rows)
            kind_rows.append((numbers[0], len(numbers), frames["ms"] if frames else 0, sh, sway))
        if front is None:
            if z == 2:
                depth = y - 1
            elif bases.get(key):
                depth = max(y + (top + down) / 4 for _, top, _, down in bases[key]) + 0.25
            else:
                depth = y + h
        else:
            depth = front
        # A building is drawn from its left edge, a piece in the middle of its ground
        left = x * TILE if front is not None else x * TILE + (w * TILE - sw) / 2
        top = (y + h) * TILE - sh
        objects.append((depth, order, kinds[key], left, top, x, y, name, key))
        if key in tileset["lamps"]:
            lamp = tileset["lamps"][key]
            lx, ly = x * TILE + (w - lamp["size"][0]) * TILE / 2, (y + h - lamp["size"][1]) * TILE
            for dx, dy, reach, colour, flickers in lamp["at"]:
                lamps.append((lx + dx, ly + dy, reach, COLOURS.index(colour), 1 if flickers else 0, x, y))
    objects.sort(key=lambda o: (o[0], o[1]))
    glass: dict[tuple, int] = {}
    for n, (_, _, _, left, top, _, _, name, key) in enumerate(objects):
        panes = tileset["panes"].get(key)
        if not panes:
            continue
        seed = 7
        for letter in str(name):
            seed = (seed * 31 + ord(letter)) & 0xFFFFFFFF
        sx, sy, _, _ = sprite(key)
        for number, rects in enumerate(panes):
            for rect in rects:
                dx, dy, w, h = rect[:4]
                colour = rect[4] if len(rect) > 4 else "pane"
                own_colour = len(rects[0]) > 4
                at = (sx + dx, sy + dy, w, h, colour)
                if at not in glass:
                    glass[at] = pages.add(lit_glass(cut(*at[:4]), colour), True)
                windows.append((n, left + dx, top + dy, w, h, glass[at], COLOURS.index(colour),
                                (seed + number * 101) & 0xFFFFFFFF, (2 if own_colour else 0) | (1 if len(panes) == 1 else 0)))

    # Where water stays: weather.js, hollows
    stone = {(g["x"], g["y"]) for g in commons["groundTiles"] if g["definitionKey"] == "floor.limestone"}
    hollows = []
    for x, y in sorted(stone, key=lambda at: (at[1], at[0])):
        n = x * 517 + y
        if chance(n, 20) < 0.1 and (x + 1, y) in stone:
            hollows.append((x * TILE + math.floor(chance(n, 23) * 7), y * TILE + math.floor(chance(n, 24) * 7),
                            math.floor(chance(n, 21) * 4), 0.25 + chance(n, 22) * 0.55))

    special = [pages.add(Image.new("RGBA", (4, 4), "white"), True)]
    special += [pages.add(token(zoom), True) for zoom in (1, 2, 3)]
    for shape in range(4):
        special += [pages.add(puddle(shape, size), True) for size in range(3)]
    for name, many, long, lean in RAIN:
        for side in (-1, 1):
            number = pages.add(rain_sheet(name, many, long, lean, side), True)
            if pages.waiting[number].size != (SHEET, SHEET):
                raise SystemExit("a sheet of rain lost its edges")
            special.append(number)

    disc = Image.new("RGBA", (13, 13))
    ImageDraw.Draw(disc).ellipse([0, 0, 12, 12], fill="white")
    special.append(pages.add(disc, True))

    font = ImageFont.truetype(str(dist / "fusion-pixel.woff2"), 12)
    glyphs = []
    for code in [*range(32, 127), *range(0xC0, 0x180), 0xB0, 0x2019]:
        letter = chr(code)
        picture = Image.new("L", (16, 16))
        ImageDraw.Draw(picture).text((1, 1), letter, font=font, fill=255)
        picture = picture.point(lambda value: 255 if value > 127 else 0)
        white = Image.new("RGBA", picture.size, "white")
        white.putalpha(picture)
        glyphs.append((code, pages.add(white, True), js_round(font.getlength(letter))))
    pages.pack()

    quarters = walk["quarters"]
    if len(quarters) != high * 4 or len(quarters[0]) != wide * 4:
        raise SystemExit("walk.json does not go by quarters of a tile")

    out = bytearray(b"VLG1")

    def put(form, *values):
        out.extend(struct.pack("<" + form, *values))

    put("HHHHHff", PAGE, len(pages.pages), wide, high, len(tiles), commons["spawnTile"]["x"], commons["spawnTile"]["y"])
    for n in index:
        put("H", n)
    put("H", len(pages.places))
    for (page, x, y, w, h), (ox, oy) in zip(pages.places, pages.offsets):
        put("HHHHHhh", page, x, y, w, h, ox, oy)
    put("H", len(special))
    for n in special:
        put("H", n)
    put("H", len(kind_rows))
    for first, count, ms, tall, sway in kind_rows:
        sway = sway or {"top": 0, "rows": 0, "reach": 0}
        put("HHHHHHfff", first, count, ms, tall, sway["top"], sway["rows"], sway["reach"], sway.get("least", 0), sway.get("slide", 0))
    put("H", len(objects))
    for depth, _, kind, left, top, x, y, _, _ in objects:
        put("fHhhff", depth, kind, int(left), int(top), x, y)
    put("H", len(lamps))
    for x, y, reach, colour, flickers, ix, iy in lamps:
        put("ffHBBff", x, y, reach, colour, flickers, ix, iy)
    put("H", len(COLOURS))
    for colour in COLOURS:
        put("BBB", *LIGHTS[colour])
    put("H", len(windows))
    for n, x, y, w, h, picture, colour, seed, flags in windows:
        put("HhhHHHBBI", n, int(x), int(y), w, h, picture, colour, flags, seed)
    put("H", len(hollows))
    for x, y, shape, at in hollows:
        put("hhHf", int(x), int(y), shape, at)
    put("H", len(glyphs))
    for code, picture, advance in glyphs:
        put("HHH", code, picture, advance)
    for row in quarters:
        for x in range(0, len(row), 8):
            put("B", sum(1 << bit for bit, mark in enumerate(row[x:x + 8]) if mark == "#"))
    for pixels in tiles:
        out.extend(pixels)
    for page in pages.pages:
        out.extend(page.tobytes())
    out_path.write_bytes(out)
    print(f"{len(tiles)} tiles of ground, {len(objects)} pieces of {len(kind_rows)} kinds, {len(lamps)} lamps, "
          f"{len(windows)} panes, {len(hollows)} puddles, {len(pages.places)} pictures on {len(pages.pages)} pages, "
          f"{len(out) / 1e6:.1f} MB")

    if len(sys.argv) > 4:
        for depth, _, kind, left, top, _, _, _, _ in objects:
            number = kind_rows[kind][0]
            page, x, y, w, h = pages.places[number]
            picture = pages.pages[page].crop((x, y, x + w, y + h))
            at = (int(left) + pages.offsets[number][0], int(top) + pages.offsets[number][1])
            if -at[0] < w and -at[1] < h and at[0] < ground.width and at[1] < ground.height:
                cropped = picture.crop((max(0, -at[0]), max(0, -at[1]), w, h))
                ground.alpha_composite(cropped, (max(0, at[0]), max(0, at[1])))
        ground.save(sys.argv[4])


if __name__ == "__main__":
    main()
