#!/usr/bin/env bash
# all.sh OUT.js: every test in Node of the C# against the JavaScript of the site.
set -uo pipefail
W=$(cd "$(dirname "$0")/.." && pwd); B=$(realpath "$1"); L=$W/logs; mkdir -p "$L"; cd "$W"
WHOLE=1 BUNDLE=$B timeout 200 node work/engine/tests/engine-whole.test.mjs 2>&1 | tail -n 1
{ ls work/*/tests/*.test.mjs | grep -v -e stride-seats -e work/page/ -e engine-whole; echo work/engine/tests/stride-seats.test.mjs; } |
    BUNDLE=$B LOGS=$L xargs -P 10 -I{} sh -c 'l=$LOGS/$(echo {} | tr / _).log; timeout 380 node {} > $l 2>&1; echo "exit $? | $(tail -n 1 $l | cut -c1-120)"' | sort > "$L/all.txt"
grep -v '^exit 0' "$L/all.txt"
grep -oE '[0-9]+ the same, [0-9]+ different' "$L/all.txt" | awk '{s+=$1; d+=$4} END {printf "%d tests, %.0f the same, %d different\n", NR, s, d}'
