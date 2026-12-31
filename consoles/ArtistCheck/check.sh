#!/usr/bin/env bash
# The artist against Chromium: check.sh [record] drawings|tapes|png|jpeg|text|habits [RENDERER] [WHICH]
# What is seen, theirs and the difference are in out/seen. MOST=1024: small textures only. MOST=512: all as on a 3DS.
# `record` plays the drawings and the scenes in the browser again first. Never opens a window.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
unset DISPLAY WAYLAND_DISPLAY
export SDL_VIDEO_DRIVER=offscreen LIBGL_ALWAYS_SOFTWARE=1
export __EGL_VENDOR_LIBRARY_FILENAMES=/usr/share/glvnd/egl_vendor.d/50_mesa.json
# Mesa lists the graphics card first, for which it has no driver here, then the processor
export SDL_HINT_EGL_DEVICE="${SDL_HINT_EGL_DEVICE:-1}"
if [[ "${1:-}" == record ]]; then
    shift
    node "$here/browser/drawings.mjs"
    node "$here/browser/scenes.mjs"
fi
[[ -d "$here/out/pngs" ]] || python3.13 -I "$here/../tools/make-pngs.py" "$here/out/pngs"
[[ -d "$here/out/jpegs" ]] || /usr/bin/python3 -I "$here/../tools/make-jpegs.py" "$here/out/jpegs"
dotnet build "$here/ArtistCheck.csproj" -c Release -v q --nologo -clp:ErrorsOnly
exec dotnet "$here/bin/Release/net11.0/ArtistCheck.dll" "$@"
