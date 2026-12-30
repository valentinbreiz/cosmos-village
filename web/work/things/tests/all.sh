#!/usr/bin/env bash
# all.sh [BUNDLE.js]: every test of Things, then what none of them ran, then how long a picture of the screen takes.
set -uo pipefail
P=$(cd "$(dirname "$0")/.." && pwd); B=$(realpath "${1:-$P/out.js}"); bad=0
for t in stride-seats items acts bag body; do BUNDLE="$B" node "$P/tests/$t.test.mjs" | cut -c1-700 | tail -40 || bad=1; done
BUNDLE="$B" node "$P/tests/coverage.mjs"
BUNDLE="$B" node "$P/tests/things.bench.mjs"
exit $bad
