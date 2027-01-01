#!/usr/bin/env bash
# publish.sh [Village|Check|Drawings]: builds the game for the Vita into out/vita/Village.vpk.
# The two others go into out/vita-check and out/vita-drawings. For Check, ../tests/reel.sh has to have run: the reel and its
# numbers go in the .vpk. For Drawings, ../ArtistCheck/check.sh record.
# VERSION=1.2.3: the console has 01.02 of it.
# LAB=DIR: with roots.pem and site.txt of that directory, for a village on one's own machine (../tests/lab.sh).
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
consoles="$(cd -- "$here/.." && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
site="$spike/web/reference/dist"
name="${1:-Village}"
out="$spike/out/vita"
files=("$site/scene.json=scene.json" "$site/media/library-atlas.vtex.bin=media/library-atlas.vtex.bin"
    "$site/tilesets/exterior-tileset-0.json=tilesets/exterior-tileset-0.json")
[[ -d "$here/$name" ]] || { echo "Village, Check or Drawings, not $name" >&2; exit 1; }
if [[ "$name" == Check ]]; then
    out+=-check
    files+=("$consoles/out/reel.json=reel.json" "$consoles/out/reel.sums=reel.sums")
    title=NAOT00301
    export LINK=""
else
    for font in "$consoles"/fonts/*.ttf; do
        files+=("$font=fonts/$(basename "$font")")
    done
    for picture in "$site"/gui/*.png; do
        files+=("$picture=gui/$(basename "$picture")")
    done
    title=NAOT00300
    if [[ "$name" == Drawings ]]; then
        out+=-drawings title=NAOT00302
        files+=("$consoles/ArtistCheck/tapes/drawings.json=drawings.json")
    fi
    files+=("${LAB:-$consoles/Wire}/roots.pem=roots.pem")
    if [[ -n "${LAB:-}" ]]; then files+=("$LAB/site.txt=site.txt"); fi
    export IMPORTS="SDL3 ScePower SceSysmem wire" LINK="$spike/kit/sdl3-vita-gxm/lib/libSDL3.a $("$consoles/Wire/ready.sh" vita)"
fi
LINK+=" $here/fmod.c -Wl,--wrap=fmod"
SOURCE="$here/$name" OUT="$out" HEAP_MIB=32 GC_SEGMENT_MIB=32 GC_GEN0_MIB=16 FILES="${files[*]}" exec "$spike/scripts/publish-vita.sh" Village "$title"
