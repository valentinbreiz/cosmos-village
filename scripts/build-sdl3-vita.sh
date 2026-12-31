#!/usr/bin/env bash
# Builds SDL3 for the Vita into kit/sdl3-vita-gxm: SDL 3.4.12, https://github.com/libsdl-org/SDL/releases, in
# downloads/vita, with tools/sdl3-vita.patch. The patch is for its renderer: blends of one's own, the pixels of a
# target read back, the clip kept from one target to the next, indexed vertices and as much room for them as it takes.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
archive="$spike/downloads/vita/SDL3-3.4.12.tar.gz"
source="$spike/kit/sdl3-vita-src" build="$spike/kit/sdl3-vita-build" to="$spike/kit/sdl3-vita-gxm"
sdk="$spike/kit/vitasdk/vitasdk"
echo "f07b958a9ac5020fb7a44cadb957f658b2149c3c8abb4f63145fac9303249db7  $archive" | sha256sum -c --quiet
rm -rf -- "${source:?}" "${build:?}" "${to:?}"
mkdir -p "$source" "$build"
tar xzf "$archive" -C "$source" --strip-components=1
patch -s -d "$source" -p1 < "$spike/tools/sdl3-vita.patch"
box() {
    BOX_PATH="$sdk/bin" BOX_CWD="$build" "$spike/scripts/box.sh" env VITASDK="$sdk" "$@"
}
box cmake -S "$source" -B "$build" -G "Unix Makefiles" -DCMAKE_TOOLCHAIN_FILE="$sdk/share/vita.toolchain.cmake" \
    -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX="$to" \
    -DSDL_SHARED=OFF -DSDL_STATIC=ON -DSDL_TEST_LIBRARY=OFF -DSDL_TESTS=OFF -DSDL_EXAMPLES=OFF
box make -j"$(nproc)"
box make install
rm -rf -- "${build:?}"
