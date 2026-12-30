#!/usr/bin/env bash
# publish-switch.sh NAME: builds web/native/NAME for the Switch into out/NAME/NAME.nro, in the sandbox of scripts/box.sh.
# For SwitchCheck, tests/reel.sh has to have run: the reel and its numbers go in the .nro.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
if [[ "$1" == SwitchCheck ]]; then
    files="$here/out/romfs-check" site="$here/../reference/dist"
    rm -rf "$files"
    mkdir -p "$files/media" "$files/tilesets"
    cp "$here/out/reel.json" "$here/out/reel.sums" "$site/scene.json" "$files/"
    cp "$site/media/library-atlas.vtex.bin" "$files/media/"
    cp "$site/tilesets/exterior-tileset-0.json" "$files/tilesets/"
fi
NET=1 BOX_PATH="$spike/dotnet" "$spike/scripts/box.sh" \
    env DOTNET_ROOT="$spike/dotnet" DOTNET_CLI_HOME="$spike/dotnet/.cli-home" \
    dotnet publish "$here/$1" -c Release -o "$spike/out/$1"
