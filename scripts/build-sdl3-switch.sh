#!/usr/bin/env bash
# Builds SDL3 for the Switch into kit/sdl3-switch, from kit/sdl3-switch-src:
# devkitPro/SDL, branch switch-sdl-3.4, commit c329016c0e33, where setup.sh puts
# tools/sdl3-switch.patch: without it a finger on the screen is never told of.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
build="$spike/kit/sdl3-switch-build"
kit="$spike/dotnet/libnx-toolchain/opt/devkitpro"
box() {
    BOX_CWD="$build" "$spike/scripts/box.sh" env DEVKITPRO="$kit" "$@"
}
rm -rf -- "${build:?}" "$spike/kit/sdl3-switch"
mkdir -p "$build"
box cmake -S "$spike/kit/sdl3-switch-src" -B "$build" -G "Unix Makefiles" \
    -DCMAKE_TOOLCHAIN_FILE="$spike/tools/switch.cmake" -DDEVKITPRO="$kit" \
    -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX="$spike/kit/sdl3-switch" \
    -DSDL_OPENGL=OFF -DSDL_SHARED=OFF -DSDL_STATIC=ON -DSDL_TEST_LIBRARY=OFF -DSDL_TESTS=OFF -DSDL_EXAMPLES=OFF
box make -j"$(nproc)"
box make install
