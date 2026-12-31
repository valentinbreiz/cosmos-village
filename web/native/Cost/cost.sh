#!/usr/bin/env bash
# cost.sh "MAP X Y HOUR WEATHER ZOOM" [LINES] [OUT]: how many instructions a frame of the game takes on this machine, before SDL
# has it, and in which methods: the mean of 8 frames. The code is what .NET makes of it here at its best (x64): a console's
# differs, by a quarter or so.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
spike="$(cd -- "$here/../../.." && pwd)"
unset DISPLAY WAYLAND_DISPLAY
export SDL_VIDEO_DRIVER=offscreen LIBGL_ALWAYS_SOFTWARE=1 __EGL_VENDOR_LIBRARY_FILENAMES=/usr/share/glvnd/egl_vendor.d/50_mesa.json
export SDL_HINT_EGL_DEVICE="${SDL_HINT_EGL_DEVICE:-1}"
out="${3:-$here/out/one}" frames=8
rm -rf -- "${out:?}"
mkdir -p "$out/files"
ln -s "$here/../../reference/dist/scene.json" "$here/../../reference/dist/media" "$here/../../reference/dist/tilesets" "$here/../fonts" "$out/files/"
gcc -O2 -o "$out/steps" "$here/steps.c"
[[ -n "${BUILT:-}" ]] || dotnet build "$here/Cost.csproj" -c Release -v q --nologo -clp:ErrorsOnly >&2
export DOTNET_TieredCompilation=0 DOTNET_ReadyToRun=0 DOTNET_PerfMapEnabled=1 DOTNET_PerfMapJitDumpPath="$out" TMPDIR="$out"
"$out/steps" "$out/steps.txt" $((frames * 2)) dotnet "$here/bin/Release/net11.0/Cost.dll" "$out/files" "$1" 200 "$frames" \
    "$spike/kit/sdl3-linux/lib/libSDL3.so" 2> "$out/log.txt" || { cat "$out/log.txt"; exit 1; }
pid="$(sed -n 's/^pid //p' "$out/steps.txt")"
map="$(find "$out" /tmp -maxdepth 1 -name "perf-$pid.map" 2>/dev/null | head -1)"
python3 -I "$here/report.py" "$out/steps.txt" "$map" "$frames" "${2:-45}"
rm -f -- "$map" "$out"/jit-*.dump
