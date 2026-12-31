#!/usr/bin/env bash
# net.sh OPENSSL: the network of the consoles on this PC. Its rules against the JavaScript of the site, wire.c alone, then all of it
# against invented servers (net.py), in the sandbox, without a network. OPENSSL: one of 3.4 or later. ../Wire/build.sh linux first.
set -euo pipefail
here=$(cd "$(dirname "$0")/.." && pwd)
spike=$(cd "$here/.." && pwd)
openssl=$(realpath "$1")
desk="$here/Desk/bin/Release/net11.0/Desk"
dotnet build "$here/Desk/Desk.csproj" -c Release -v:q -nologo -clp:ErrorsOnly
node "$here/tests/rules.mjs" "$here/out/rules.json"
"$desk" rules "$here/out/rules.json"
"$spike/scripts/box.sh" /usr/bin/python3 -I "$here/Wire/wire.test.py" "$openssl" | tail -n 1
"$spike/scripts/box.sh" env DOTNET_ROOT="$HOME/.dotnet" /usr/bin/python3 -I "$here/tests/net.py" "$openssl" "$desk" "$spike/web/reference/dist"
