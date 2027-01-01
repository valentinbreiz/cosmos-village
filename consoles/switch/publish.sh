#!/usr/bin/env bash
# publish.sh [Village|Check]: builds the game for the Switch into out/switch/Village.nro, in the sandbox of scripts/box.sh.
# Check goes into out/switch-check/Check.nro. ../tests/reel.sh has to have run: the reel and its numbers go in the .nro.
# VERSION=1.2.3: what the menu of the console says of it.
# LAB=DIR: with roots.pem and site.txt of that directory, for a village on one's own machine (../tests/lab.sh).
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
consoles="$(cd -- "$here/.." && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
site="$spike/web/reference/dist"
name="${1:-Village}"
out="$spike/out/switch"
if [[ "$name" == Check ]]; then
    out+=-check files="$consoles/out/romfs-check"
    rm -rf "$files"
    mkdir -p "$files/media" "$files/tilesets"
    cp "$consoles/out/reel.json" "$consoles/out/reel.sums" "$site/scene.json" "$files/"
    cp "$site/media/library-atlas.vtex.bin" "$files/media/"
    cp "$site/tilesets/exterior-tileset-0.json" "$files/tilesets/"
elif [[ "$name" == Village ]]; then
    files="$consoles/out/romfs"
    rm -rf "$files"
    mkdir -p "$files/media" "$files/tilesets" "$files/fonts" "$files/gui"
    cp "$site/scene.json" "$files/"
    cp "$site/media/library-atlas.vtex.bin" "$files/media/"
    cp "$site/tilesets/exterior-tileset-0.json" "$files/tilesets/"
    cp "$consoles"/fonts/* "$files/fonts/"
    cp "$site"/gui/*.png "$files/gui/"
    cp "${LAB:-$consoles/Wire}"/roots.pem "$files/"
    if [[ -n "${LAB:-}" ]]; then cp "$LAB/site.txt" "$files/"; fi
    "$consoles/Wire/ready.sh" switch
else
    echo "Village or Check, not $name" >&2; exit 1
fi
rm -rf -- "${out:?}"
NET=1 BOX_PATH="$spike/dotnet" "$spike/scripts/box.sh" \
    env DOTNET_ROOT="$spike/dotnet" DOTNET_CLI_HOME="$spike/dotnet/.cli-home" \
    dotnet publish "$here/$name" -c Release -o "$out" ${VERSION:+"-p:LibnxVersion=$VERSION"}
