#!/usr/bin/env python3
"""compare.py FOLDER: reel.txt (the browser's side) against reel.net.txt (.NET). Code 1 if a line differs.

Numbers inside a colour are compared to 12 digits, as all the others already are:
the sine of a browser and the one of .NET are not the same to the last bit."""
import json
import re
import sys
from pathlib import Path


LONG = re.compile(r"\d+\.\d{11,}(?:e-?\d+)?")


def steps(path):
    all_, now = [], None
    for line in path.read_text(encoding="utf-8", errors="surrogatepass").split("\n"):
        if line.startswith("## "):
            now = []
            all_.append(now)
        elif now is not None and line:
            now.append(LONG.sub(lambda found: repr(float(f"{float(found.group()):.12g}")), line) if line.startswith(("fill", "stroke")) else line)
    return all_


def last(lines):
    starts = [i for i, line in enumerate(lines) if line.startswith("clearRect(0, 0")]
    return lines[starts[-1]:] if starts else lines


folder = Path(sys.argv[1])
done, a, b = json.loads((folder / "reel.json").read_text()), steps(folder / "reel.txt"), steps(folder / "reel.net.txt")
lines, wrong, shown = 0, 0, 0
for n, (x, y) in enumerate(zip(a, b)):
    if done[n]["do"] == "images":
        # A page loads the atlas twice, by its short and its whole address, .NET once: one of its frames comes sooner. The last is the same
        x, y = last(x), last(y)
    lines += len(x)
    if x == y:
        continue
    wrong += 1
    if shown < 8:
        shown += 1
        at = next((i for i, (p, q) in enumerate(zip(x, y)) if p != q), min(len(x), len(y)))
        print(f"step {n} {json.dumps(done[n])[:120]}: line {at} of {len(x)} and {len(y)}")
        for i in range(max(0, at - 2), at):
            print("      ", x[i][:200])
        print("  web  ", x[at][:200] if at < len(x) else "-")
        print("  .net ", y[at][:200] if at < len(y) else "-")
print(f"{len(a)} steps and {len(b)}, {lines} lines, {wrong} steps that differ")
sys.exit(1 if wrong or len(a) != len(b) else 0)
