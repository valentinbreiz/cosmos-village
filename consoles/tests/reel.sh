#!/usr/bin/env bash
# reel.sh OUT.js: one long scene (2400 steps, every map, the hours, the weathers, people, things, animals, the tools) played by
# the JavaScript of the site, by the C# in a browser's engine and by the C# as .NET: what each draws and says is the same, line by line.
set -euo pipefail
here=$(cd "$(dirname "$0")/.." && pwd)
bundle=$(realpath "$1")
WHOLE=1 BUNDLE="$bundle" node "$here/tests/reel.mjs" "$here/out"
dotnet build "$here/Desk/Desk.csproj" -c Release -v:q -nologo >/dev/null
"$here/Desk/bin/Release/net11.0/Desk" reel "$here/../web/reference/dist" "$here/out"
python3 -I "$here/tests/compare.py" "$here/out"
