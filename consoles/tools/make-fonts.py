#!/usr/bin/env python3.13
"""Puts the three fonts of the game in consoles/fonts, with their licences.

    tools/make-fonts.py [LIBERATION_DIR]

Liberation Sans is copied as it is. Fusion Pixel is the page's WOFF2, opened by
fontTools (it needs brotli) and written again as a TrueType file: same tables,
and its pairs of letters once more in a `kern` table, which Ttf.cs reads.
"""
import pathlib
import shutil
import sys

from fontTools.ttLib import TTFont, newTable
from fontTools.ttLib.tables._k_e_r_n import KernTable_format_0

here = pathlib.Path(__file__).resolve().parent.parent
fonts, dist = here / "fonts", here.parent / "web/dist"
liberation = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "/usr/share/fonts/truetype/liberation")

fonts.mkdir(exist_ok=True)
for name in ("LiberationSans-Regular.ttf", "LiberationSans-Bold.ttf"):
    shutil.copyfile(liberation / name, fonts / name)
shutil.copyfile("/usr/share/doc/fonts-liberation/copyright", fonts / "LiberationSans-OFL.txt")

font = TTFont(dist / "fusion-pixel.woff2")
if "glyf" not in font:
    sys.exit("Fusion Pixel has no TrueType outlines")
font.flavor = None


def pairs_of(font):
    """Every pair of the kern feature, the first table that has it first, as a browser reads them."""
    gpos, pairs = font["GPOS"].table, {}
    wanted = sorted({n for one in gpos.FeatureList.FeatureRecord if one.FeatureTag == "kern" for n in one.Feature.LookupListIndex})
    letters = set(font.getBestCmap().values())
    for table in (t for n in wanted for t in gpos.LookupList.Lookup[n].SubTable):
        table = table.ExtSubTable if table.LookupType == 9 else table
        if table.LookupType != 2:
            continue
        for at, left in enumerate(table.Coverage.glyphs):
            if left not in letters:
                continue
            if table.Format == 1:
                found = [(one.SecondGlyph, one.Value1) for one in table.PairSet[at].PairValueRecord]
            else:
                row = table.Class1Record[table.ClassDef1.classDefs.get(left, 0)].Class2Record
                found = [(right, row[table.ClassDef2.classDefs.get(right, 0)].Value1) for right in letters]
            for right, value in found:
                pairs.setdefault((left, right), getattr(value, "XAdvance", 0) or 0)
    return {pair: value for pair, value in pairs.items() if value}


pairs = pairs_of(font)
print(len(pairs), "pairs")
if len(pairs) > 10920:
    sys.exit("too many pairs for a table of the old form")
kern = newTable("kern")
kern.version = 0
old = KernTable_format_0()
old.coverage, old.tupleIndex, old.kernTable = 1, None, pairs
kern.kernTables = [old]
font["kern"] = kern
font.save(fonts / "FusionPixel.ttf")
shutil.copyfile(dist / "fusion-pixel-OFL.txt", fonts / "FusionPixel-OFL.txt")
for file in sorted(fonts.iterdir()):
    print(file.name, file.stat().st_size)
