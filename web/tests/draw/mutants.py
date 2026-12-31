#!/usr/bin/env python3
"""mutants.py [JOBS] [ONE_IN]: changes one thing at a time in the C# of the engine's drawing, as
the bundle has it, and runs the tests on each copy. Prints those no test saw. ONE_IN 1 is all.
OF=<another bundle>. AGAIN=<what it printed before>: those alone."""
import os, re, subprocess, sys, tempfile, threading
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get("OF") or os.path.join(HERE, "../../out.js")
JOBS, ONE_IN = int(sys.argv[1]) if len(sys.argv) > 1 else 12, int(sys.argv[2]) if len(sys.argv) > 2 else 1
# What the tests borrow for that class, or never reach: another half's
NOT_MINE = {"GetBuildingEntrance", "RectContains", "ctor", "zoomIn", "zoomOut", "zoomTo", "targetZoom", "resetZoom", "drawWhole", "walkable", "step", "put", "setBuildMode",
    "setSelection", "applyBuildResult", "rollbackBuildPreview", "setMap", "setPresences", "pushBubble", "dispose", "GetCurrentMap", "TilePixelSize", "EnsureLocalPlayerPosition",
    "EnsureCanvasSize", "ResolveSprite", "ResolveDefinition", "LoadTexture", "GetBottomHudInset", "GetTouchStickAnchor"}
BUILD = re.compile(r"Build|Stroke|PickUp|Catalog|AskPage|Terrain|Ground(Before|ByPosition)|Around|Fits|Editable|Plot(For|s)|Overlap|Rect|Wall(Cells)|FrameAmong|CellKey|AcrossOf|DownOf|IdOf")

text = open(OUT, encoding="utf8").read()
start = text.index('Transpose.define("Village.Engine"')
end = text.index("\n    });", start)
mutants, name, at = [], "", start
for line in text[start:end].split("\n"):
    found = re.match(r" +(\w+): function", line)
    if found:
        name = found.group(1)
    code = line.strip()
    if name and name not in NOT_MINE and not found and code not in ("", "{", "}"):
        def put(a, b, new, what):
            mutants.append((name, at + a, at + b, new, what, code))
        for m in re.finditer(r'"(?:[^"\\]|\\.)*"', line):
            if line[:m.start()].endswith("?? "):
                continue    # what Transpose writes for a text that is never null
            put(m.start(), m.end(), '"~' + m.group(0)[1:], "text " + m.group(0))
        bare = re.sub(r'"(?:[^"\\]|\\.)*"', lambda m: "_" * len(m.group(0)), line)
        for m in re.finditer(r"(?<![\w$.])\d+(?:\.\d+)?(?![\w.])", bare):
            if re.match(r"\s*\) \| 0|\)* \| 0", bare[m.end():]) or bare[:m.start()].endswith("| "):
                continue
            put(m.start(), m.end(), "(" + m.group(0) + " + 0.37)" if m.group(0) != "0" else "0.37", "number " + m.group(0))
        for old, new in ((" < ", " <= "), (" <= ", " < "), (" > ", " >= "), (" >= ", " > "), (" === ", " !== "), (" !== ", " === "), (" == ", " != "), (" != ", " == "), (" && ", " || "), (" || ", " && "),
                         (" + ", " - "), (" - ", " + "), (" * ", " / "), (" / ", " * "), ("true", "false"), ("false", "true"), ("Math.max", "Math.min"), ("Math.min", "Math.max"), ("cameraX", "cameraY"), ("cameraY", "cameraX")):
            for m in re.finditer(re.escape(old), bare):
                if old == " + " and re.match(r"1\) \| 0", bare[m.end():]):
                    continue
                put(m.start(), m.end(), new, old.strip() + " to " + new.strip())
        if re.match(r"(ctx|this|Village|build|item|copy|rollback|cells|drawables|lines|people|touch|map|sprite|cells|around|known|byPosition|hall)[.\[][^;]*;$", code):
            put(len(line) - len(line.lstrip()), len(line), "", "gone")
    at += len(line) + 1
mutants = mutants[::ONE_IN]
said = lambda function, what, code: f"{function}: {what}   in   {code[:150]}"
if os.environ.get("AGAIN"):
    before = set(open(os.environ["AGAIN"], encoding="utf8").read().split("\n"))
    mutants = [one for one in mutants if said(one[0], one[4], one[5]) in before]


def seen(mutant):
    """Which test sees it, or None. A copy that never ends, or falls, is seen."""
    function, a, b, new, what, code = mutant
    handle, path = tempfile.mkstemp(suffix=".js", dir=FOLDER)
    with os.fdopen(handle, "w", encoding="utf8") as copy:
        copy.write(text[:a] + new + text[b:])
    try:
        for test in (("build", "draw") if BUILD.search(function) else ("draw", "build")):
            run = subprocess.Popen(["node", os.path.join(HERE, test + ".test.mjs")], env={**os.environ, "BUNDLE": path}, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True)
            late = threading.Timer(240, run.kill)
            late.start()
            try:
                # The first line in red is enough
                for line in iter(run.stdout.readline, ""):
                    if line.startswith("BAD"):
                        return test
                if run.wait():
                    return test
            finally:
                late.cancel()
                run.kill()
                run.stdout.close()
                run.wait()
        return None
    finally:
        os.remove(path)


WORK = os.path.join(HERE, "../../work")
os.makedirs(WORK, exist_ok=True)
FOLDER = tempfile.mkdtemp(prefix="mutants", dir=WORK)
try:
    with ThreadPoolExecutor(JOBS) as pool:
        missed = 0
        for (function, a, b, new, what, code), by in zip(mutants, pool.map(seen, mutants)):
            if by is None:
                missed += 1
                print(said(function, what, code), flush=True)
    print(f"{len(mutants)} mutants, {len(mutants) - missed} seen, {missed} not", flush=True)
finally:
    os.rmdir(FOLDER)
