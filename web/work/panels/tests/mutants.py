#!/usr/bin/env python3
"""mutants.py: one small thing changed in a copy of the bundle at a time. A test that stays green is a test that sees nothing."""
import concurrent.futures, os, pathlib, shutil, subprocess, sys

P = pathlib.Path(__file__).resolve().parent.parent
TEXT = (P / "out.js").read_text()
# (the test, the class it is in, what is there, what comes instead)
MUTANTS = [
    ("stay", "Stay", "Level: 30", "Level: 31"),
    ("stay", "Stay", "Seconds: 12", "Seconds: 11"),
    ("stay", "Stay", "this._sound.muted = false", "this._sound.muted = true"),
    ("stay", "Stay", '["pointerup", "click", "keydown"]', '["pointerup", "click"]'),
    ("stay", "Stay", "if (this._sound.paused && this._inside && this._wanted)", "if (this._sound.paused && this._inside)"),
    ("minimap", "Minimap", "Radius: 7", "Radius: 7.01"),
    ("minimap", "Minimap", "High: 13", "High: 12"),
    ("minimap", "Minimap", "LaterMs: 1500", "LaterMs: 1501"),
    ("minimap", "Minimap", "Steers: 18", "Steers: 18.5"),
    ("minimap", "Minimap", "Tries: 50", "Tries: 51"),
    ("minimap", "Minimap", "return a.y - b.y;", "return b.y - a.y;"),
    ("minimap", "Minimap", "OfATile: 0.36", "OfATile: 0.37"),
    ("palette", "Palette", "Preview: 56", "Preview: 55"),
    ("palette", "Palette", "HouseScale: 0.5", "HouseScale: 0.51"),
    ("palette", "Palette", "Too fast: wait a moment.", "Too fast: wait."),
    ("palette", "Palette", "let alone = answer.count + walls === 1", "let alone = answer.count === 1"),
    ("palette", "Palette", ".trim().toLowerCase()", ".toLowerCase()"),
    ("palette", "Palette", "footprintWidth: 1", "footprintWidth: 2"),
    ("objects", "Objects", "AtHand: 3", "AtHand: 2.75"),
    ("objects", "Objects", "SaidMs: 4500", "SaidMs: 4400"),
    ("objects", "Objects", "Clear: 2.2", "Clear: 2.3"),
    ("objects", "Objects", "if (distance <= 1)", "if (distance <= 0.75)"),
    ("objects", "Objects", "if (asked !== this._moves)", "if (false)"),
    ("objects", "Objects", "away.delete(Village.Objects.KeyOf(own.x, own.y));", ""),
]


def run(n):
    test, kind, there, instead = MUTANTS[n]
    start = TEXT.index('Transpose.define("Village.%s", {' % kind)
    end = TEXT.index("\n    });\n", start)
    part = TEXT[start:end]
    if part.count(there) < 1:
        return n, None, "not there"
    file = P / "mut" / ("%d.js" % n)
    file.write_text(TEXT[:start] + part.replace(there, instead, 1) + TEXT[end:])
    done = subprocess.run(["node", str(P / "tests" / (test + ".test.mjs"))], env={**os.environ, "BUNDLE": str(file)}, capture_output=True, text=True)
    return n, done.returncode, (done.stdout.strip().splitlines() or [done.stderr[-200:]])[-1]


shutil.rmtree(P / "mut", ignore_errors=True)
(P / "mut").mkdir()
green = 0
with concurrent.futures.ThreadPoolExecutor(6) as pool:
    for n, code, last in pool.map(run, range(len(MUTANTS))):
        seen = code == 1 and " different" in last
        green += not seen
        print("%s  %s: %s -> %s   (%s)" % ("red  " if seen else "GREEN", MUTANTS[n][1], MUTANTS[n][2], MUTANTS[n][3], last), flush=True)
shutil.rmtree(P / "mut")
print("%d mutants, %d not seen" % (len(MUTANTS), green))
sys.exit(1 if green else 0)
