"""Names what profile-3ds.py saw. Usage: report-3ds.py SAMPLES NM_OUTPUT [LINES]"""

import bisect
import collections
import sys

addresses, names = [], []
for line in open(sys.argv[2], encoding="utf-8"):
    parts = line.split(maxsplit=2)
    if len(parts) == 3 and parts[1] in "tTwW":
        addresses.append(int(parts[0], 16) & ~1)
        names.append(parts[2].strip())


def name(address: int) -> str:
    at = bisect.bisect_right(addresses, address) - 1
    return names[at] if at >= 0 and address - addresses[at] < 200000 else hex(address)


here, callers, all_of = collections.Counter(), collections.defaultdict(collections.Counter), 0
for line in open(sys.argv[1], encoding="utf-8"):
    pc, lr = (int(part, 16) for part in line.split()[:2])
    what = name(pc)
    here[what] += 1
    callers[what][name(lr)] += 1
    all_of += 1
print(all_of, "samples")
for what, many in here.most_common(int(sys.argv[3]) if len(sys.argv) > 3 else 40):
    of = ", ".join(f"{one} {count}" for one, count in callers[what].most_common(3) if one != what)
    print(f"{100 * many / all_of:5.1f}%  {what[:90]}   < {of[:150]}")
