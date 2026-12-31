#!/usr/bin/env bash
# check.sh: builds the page, then plays the reel and every test in Node on it.
set -euo pipefail
W=$(cd "$(dirname "$0")" && pwd); cd "$W"
./build.sh src out.js
../consoles/tests/reel.sh out.js
tests/all.sh out.js
! grep -v '^exit 0' logs/all.txt
