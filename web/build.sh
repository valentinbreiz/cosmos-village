#!/usr/bin/env bash
# build.sh SRC OUT.js: the C# of SRC as one JavaScript file, its runtime included, checked by node.
set -euo pipefail
W=$(cd "$(dirname "$0")" && pwd); S=$(realpath "$1"); O=$(realpath -m "$2"); case "$O" in "$W"/*) ;; *) echo "write under $W" >&2; exit 1;; esac
[ -f "$S/obj/project.assets.json" ] || NET=1 "$W/tps.sh" "$S" dotnet restore -v:q
"$W/tps.sh" "$S" tps Village.csproj -c Release --with-runtime --no-incremental -o "$O" > "$O.log" 2>&1 || { grep -E 'error' "$O.log" | sed "s#$S/##" | sort -u | head -${ERRORS:-60}; echo "FAILED: $(grep -cE ': error' "$O.log") errors"; exit 1; }
{ grep -E 'warning' "$O.log" || true; } | sed "s#$S/##" | sort -u | head -20
cp "$O" "$O.check.cjs"; node --check "$O.check.cjs"; rm "$O.check.cjs"; echo "OK $O ($(stat -c %s "$O") bytes)"
