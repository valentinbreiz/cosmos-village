#!/usr/bin/env bash
# publish-vita.sh NAME: builds web/native/NAME (Vita, VitaCheck, VitaArtist) for the Vita into out/NAME/Village.vpk.
# For VitaCheck, tests/reel.sh has to have run: the reel and its numbers go in the .vpk. For VitaArtist, ArtistCheck/check.sh record.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
site="$here/../reference/dist"
files=("$site/scene.json=scene.json" "$site/media/library-atlas.vtex.bin=media/library-atlas.vtex.bin"
    "$site/tilesets/exterior-tileset-0.json=tilesets/exterior-tileset-0.json")
if [[ "$1" == VitaCheck ]]; then
    files+=("$here/out/reel.json=reel.json" "$here/out/reel.sums=reel.sums")
    title=NAOT00301
    export LINK=""
else
    for font in "$here"/fonts/*.ttf; do
        files+=("$font=fonts/$(basename "$font")")
    done
    title=NAOT00300
    if [[ "$1" == VitaArtist ]]; then
        title=NAOT00302
        files+=("$here/ArtistCheck/tapes/drawings.json=drawings.json")
    fi
    export IMPORTS="SDL3 ScePower SceSysmem" LINK="$spike/kit/sdl3-vita-gxm/lib/libSDL3.a"
fi
LINK+=" $here/Vita/fmod.c -Wl,--wrap=fmod"
SOURCE="$here/$1" OUT="$spike/out/$1" HEAP_MIB=32 GC_SEGMENT_MIB=32 GC_GEN0_MIB=16 FILES="${files[*]}" exec "$spike/scripts/publish-vita.sh" Village "$title"
