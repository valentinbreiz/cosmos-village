#!/usr/bin/env bash
# all.sh [BUNDLE.js]: every test of the panels, then what none of them ran.
set -uo pipefail
P=$(cd "$(dirname "$0")/.." && pwd); B=$(realpath "${1:-$P/out.js}"); bad=0
rm -rf "$P/cov"; mkdir "$P/cov"
for t in stride-seats stay minimap palette objects; do
    NODE_V8_COVERAGE="$P/cov/$t" BUNDLE="$B" node "$P/tests/$t.test.mjs" > "$P/cov.txt" 2>&1 || bad=1
    grep -v '^stride, seats:\|^[a-z]*: [0-9]* the same' "$P/cov.txt" | cut -c1-700 | head -40
    tail -1 "$P/cov.txt" | cut -c1-700
done
node "$P/tests/coverage.mjs"
rm -rf "$P/cov" "$P/cov.txt"
exit $bad
