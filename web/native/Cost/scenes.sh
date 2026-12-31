#!/usr/bin/env bash
# scenes.sh [LINES]: cost.sh on the scenes that cost the most and on some that do not, LINES methods for each.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
dotnet build "$here/Cost.csproj" -c Release -v q --nologo -clp:ErrorsOnly >&2
names=()
while read -r name start; do
    names+=("$name")
    mkdir -p "$here/out"
    BUILT=1 "$here/cost.sh" "$start" "${1:-0}" "$here/out/$name" > "$here/out/$name.txt" 2>&1 &
done <<'SCENES'
square 1 26 25 22 0 1
storm 1 60 30 23 2 1
far 1 100 45 19 1 0.5
castle 7 23 40 22 0 1
club 3 11 12 14 0 1
SCENES
wait
for name in "${names[@]}"; do
    echo "== $name: $(cut -c1-150 "$here/out/$name.txt")"
done
