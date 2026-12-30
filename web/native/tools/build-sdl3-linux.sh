#!/usr/bin/env bash
# Builds SDL3 for this PC into kit/sdl3-linux, from the sources of the Switch's
# (kit/sdl3-switch-src). It knows no desktop: it cannot open a window.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../../.." && pwd)"
kit="$spike/kit/sdl3-linux"
build="$kit/build"
box() {
    BOX_CWD="$build" "$spike/scripts/box.sh" "$@"
}
rm -rf -- "${kit:?}"
mkdir -p "$build"
box cmake -S "$spike/kit/sdl3-switch-src" -B "$build" -G "Unix Makefiles" \
    -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX="$kit" -DCMAKE_INSTALL_LIBDIR=lib \
    -DSDL_SHARED=ON -DSDL_STATIC=OFF -DSDL_TEST_LIBRARY=OFF -DSDL_TESTS=OFF -DSDL_EXAMPLES=OFF -DSDL_DISABLE_INSTALL_DOCS=ON \
    -DSDL_UNIX_CONSOLE_BUILD=ON -DSDL_X11=OFF -DSDL_WAYLAND=OFF -DSDL_KMSDRM=OFF -DSDL_VULKAN=OFF -DSDL_GPU=OFF \
    -DSDL_AUDIO=OFF -DSDL_CAMERA=OFF -DSDL_HAPTIC=OFF -DSDL_HIDAPI=OFF -DSDL_JOYSTICK=OFF \
    -DSDL_OFFSCREEN=ON -DSDL_OPENGLES=ON
box make -j"$(nproc)"
box make install
rm -rf -- "${build:?}"
