#!/usr/bin/env bash
# Builds a Switch project of this directory into out/NAME/NAME.nro. Usage: publish-switch.sh NAME
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)"
NET=1 BOX_PATH="$spike/dotnet" "$spike/scripts/box.sh" \
    env DOTNET_ROOT="$spike/dotnet" DOTNET_CLI_HOME="$spike/dotnet/.cli-home" \
    dotnet publish "$spike/consoles/runtime/$1" -c Release -o "$spike/out/$1"
