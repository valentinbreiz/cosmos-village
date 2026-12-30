#!/usr/bin/env bash
# Builds the village for the Vita into out/VillageVita/VillageVita.vpk.
# assets/village.bin comes from tools/pack-village.py.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
IMPORTS="SDL3" LINK="$spike/kit/sdl3-vita/lib/libSDL3.a" HEAP_MIB=32 \
    FILES="$spike/assets/village.bin=village.bin" exec "$spike/scripts/publish-vita.sh" VillageVita NAOT00200
