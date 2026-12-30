#!/usr/bin/env bash
# Runs a managed Windows program with the Windows .NET 11 runtime under Wine,
# in the sandbox. Usage: wine-dotnet.sh FILE.dll [ARGS...]
# The Wine prefix is private to the spike (home/.wine). There is no display.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
exec "$spike/scripts/box.sh" env WINEDEBUG=-all WINEDLLOVERRIDES="mshtml=;winemenubuilder.exe=d" XDG_RUNTIME_DIR="/run/user/$(id -u)" \
    DOTNET_ROOT="Z:$spike/kit/dotnet-win" DOTNET_EnableWriteXorExecute=0 \
    wine "$spike/kit/dotnet-win/dotnet.exe" "$@"
