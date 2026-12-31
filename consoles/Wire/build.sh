#!/usr/bin/env bash
# build.sh [linux|switch|vita|3ds ...]: builds wire.c and mbedTLS 3.6.8 into out/wire/NAME/libwire.a, and for linux libwire.so.
# mbedTLS: https://github.com/Mbed-TLS/mbedtls/releases, in downloads/mbedtls. Taken apart into kit/mbedtls-src.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
archive="$spike/downloads/mbedtls/mbedtls-3.6.8.tar.bz2" source="$spike/kit/mbedtls-src"
if [[ ! -d "$source/library" ]]; then
    echo "bc54b818e87f49c0b3281dd85d24adaede0e63b4e822e3fbd49c005a38b9595b  $archive" | sha256sum -c --quiet
    mkdir -p "$source"
    tar xjf "$archive" -C "$source" --strip-components=1
fi

compile() { # NAME GCC AR FLAGS...
    local name="$1" gcc="$2" ar="$3" out="$spike/out/wire/$1"
    shift 3
    mkdir -p "$out"
    rm -f -- "$out"/*
    cd "$out"
    for file in "$source"/library/*.c "$here/wire.c"; do echo "$file"; done |
        xargs -P "$(nproc)" -I{} sh -c 'out=$1; shift; exec "$@" -c "$out" -o "$(basename "$out" .c).o"' _ {} \
            "$gcc" -O2 -Wall -ffunction-sections -fdata-sections -I"$source/include" -I"$here" '-DMBEDTLS_CONFIG_FILE="wire_config.h"' "$@"
    "$ar" rcs libwire.a ./*.o
    if [[ "$name" == linux ]]; then
        "$gcc" -shared -o libwire.so ./*.o -lpthread
    fi
    rm -f -- ./*.o
    ls -l "$out" | tail -n +2
}

if [[ "${1:-}" == compile ]]; then  # in the sandbox, or the container
    shift
    compile "$@"
    exit
fi
for name in "${@:-linux switch vita 3ds}"; do for one in $name; do
    echo "== $one =="
    mkdir -p "$spike/out/wire/$one"
    case "$one" in
        linux) compile linux gcc ar -fPIC;;
        switch)
            kit="$spike/dotnet/libnx-toolchain/opt/devkitpro"
            "$spike/scripts/box.sh" bash "$here/build.sh" compile switch "$kit/devkitA64/bin/aarch64-none-elf-gcc" "$kit/devkitA64/bin/aarch64-none-elf-ar" \
                -march=armv8-a+crc+crypto -mtune=cortex-a57 -mtp=soft -fPIE -ftls-model=local-exec -D__SWITCH__ -I"$kit/libnx/include";;
        vita)
            sdk="$spike/kit/vitasdk/vitasdk"
            "$spike/scripts/box.sh" env VITASDK="$sdk" bash "$here/build.sh" compile vita "$sdk/bin/arm-vita-eabi-gcc" "$sdk/bin/arm-vita-eabi-ar" \
                -mcpu=cortex-a9 -mthumb -mfpu=neon -mfloat-abi=hard;;
        3ds)
            podman run --rm --network none -v "$source:$source:ro" -v "$here:$here:ro" -v "$spike/out/wire:$spike/out/wire" docker.io/devkitpro/devkitarm:20260610 \
                bash "$here/build.sh" compile 3ds /opt/devkitpro/devkitARM/bin/arm-none-eabi-gcc /opt/devkitpro/devkitARM/bin/arm-none-eabi-ar \
                -march=armv6k -mtune=mpcore -mfloat-abi=hard -mtp=soft -mword-relocations -D__3DS__ -I/opt/devkitpro/libctru/include;;
        *) echo "linux, switch, vita or 3ds, not $one" >&2; exit 1;;
    esac
done; done
