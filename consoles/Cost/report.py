"""report.py STEPS PERF_MAP FRAMES [LINES]: what a frame costs, by who and by method, from what steps.c wrote and .NET's map."""

import bisect
import collections
import re
import sys

steps, perf, frames, *rest = sys.argv[1:]
frames = int(frames)
lines = int(rest[0]) if rest else 45
counts, maps, at_maps = [], [], False
for line in open(steps):
    if line.startswith("maps"):
        at_maps = True
    elif line.startswith("pid"):
        break
    elif at_maps:
        words = line.split()
        low, high = (int(x, 16) for x in words[0].split("-"))
        maps.append((low, high, words[5].split("/")[-1] if len(words) > 5 else ""))
    else:
        address, times = line.split()
        counts.append((int(address, 16), int(times) / frames))

methods = []
for line in open(perf, errors="replace"):
    start, size, name = line.rstrip("\n").split(" ", 2)
    methods.append((int(start, 16), int(size, 16), name))
methods.sort()
starts = [m[0] for m in methods]
map_starts = [m[0] for m in maps]


def who(address):
    n = bisect.bisect_right(starts, address) - 1
    if n >= 0 and address < methods[n][0] + methods[n][1]:
        name = re.sub(r"\[(Optimized|FullOpts|PreJIT|MinOptJitted|Tier.*?)\]$", "", methods[n][2])
        found = re.match(r".*? \[(.*?)\](.*)$", name)
        return (found.group(1), found.group(2)) if found else ("stubs", name)
    n = bisect.bisect_right(map_starts, address) - 1
    if n >= 0 and address < maps[n][1]:
        return maps[n][2] or "stubs", ""
    return "?", ""


owners, names = collections.Counter(), collections.Counter()
for address, times in counts:
    owner, name = who(address)
    # A console compiles nothing while it runs
    if owner != "libclrjit.so":
        owners[owner] += times
        names[f"{owner} {name}"] += times
total = sum(owners.values())
print(f"{total / 1e6:.2f} million instructions a frame:", ", ".join(f"{k} {v / 1e6:.2f}" for k, v in owners.most_common(6)))
for name, n in names.most_common(lines):
    print(f"{n / 1e3:9.1f}k {100 * n / total:5.1f}%  {name[:170]}")
