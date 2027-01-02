#!/usr/bin/env bash
# setup.sh [switch|vita|3ds|web ...]: what a clone lacks to build these versions, in kit/, dotnet/, web/tool and web/reference/dist.
# The CI runs it, and so does whoever has a new clone. Every download is held to its SHA-256, and what is there already stays:
# after a change of version below, take its directory away first.
#
# Wants Linux x64, the .NET SDK 11.0.101 in ~/.dotnet, bubblewrap, curl, unzip, python3; for the Switch PowerShell, zstd and cmake;
# for the Vita Wine and cmake; for the 3DS podman.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
site=https://chat.gocosmos.org/village
llvm=https://github.com/GerardSmit/runtimelab/releases/download/v11.0.1-llvm.5
llvm_source=https://raw.githubusercontent.com/GerardSmit/runtimelab/7bf4008f905b0087634e185f068de189ba175b73
devkitarm=sha256:116afba8df8453961de2936ffab20dd441edf4d682856c1ec8b0e53d7ed0bbf5

fetch() { # FILE SHA256 URL: into downloads/FILE
    local file="$spike/downloads/$1"
    if ! sha256sum -c --status <<< "$2  $file" 2> /dev/null; then
        echo "   $1"
        mkdir -p "$(dirname "$file")"
        curl -fLsS --retry 5 --retry-all-errors -o "$file.part" "$3"
        sha256sum -c --quiet <<< "$2  $file.part" || { echo "$3 is not what it was" >&2; exit 1; }
        mv -- "$file.part" "$file"
    fi
}

unpack() { # FILE DIRECTORY [tar's options]: downloads/FILE into the new DIRECTORY, whole or not at all
    local file="$spike/downloads/$1" to="$spike/$2"
    shift 2
    rm -rf -- "${to:?}.part"
    mkdir -p "$to.part"
    case "$file" in
        *.zip|*.nupkg) unzip -q "$file" -d "$to.part";;
        *) tar --no-same-owner -xf "$file" -C "$to.part" "$@";;
    esac
    mv -- "$to.part" "$to"
}

# The pictures of LimeZu and the maps are not in the repository: they are the site's. ../consoles/art.sha256 is what the game was
# played with. Other sums there mean that the site has other maps since: try the game with them, then write their sums
art() {
    local sum file to="$spike/web/reference/dist"
    while read -r sum file; do
        if [[ ! -f "$to/$file" ]]; then
            mkdir -p "$(dirname "$to/$file")"
            curl -fLsS --compressed --retry 5 --retry-all-errors -o "$to/$file" "$site/$file"
        fi
        sha256sum -c --quiet <<< "$sum  $to/$file" || { echo "$file is not the one of consoles/art.sha256: see setup.sh" >&2; exit 1; }
    done < "$spike/consoles/art.sha256"
}

mbedtls() {  # taken apart by consoles/Wire/build.sh
    [[ -d "$spike/kit/mbedtls-src/library" ]] || fetch mbedtls/mbedtls-3.6.8.tar.bz2 bc54b818e87f49c0b3281dd85d24adaede0e63b4e822e3fbd49c005a38b9595b \
        https://github.com/Mbed-TLS/mbedtls/releases/download/mbedtls-3.6.8/mbedtls-3.6.8.tar.bz2
}

setup_switch() {
    local sdl=c329016c0e338ab4397ad930f83330c9fe058348
    art; mbedtls
    if [[ ! -d "$spike/kit/libnx" ]]; then
        fetch workload-zip/NativeAOT.Libnx.Workload.linux-x64.zip 0d76255a3239c727f2a9520662c3157885d4d4d9ab3c7f32043d667a5c816aee \
            https://github.com/YingFengTingYu/NativeAOT_libnx/releases/download/v11.0.1-preview.4/NativeAOT.Libnx.Workload.linux-x64.zip
        unpack workload-zip/NativeAOT.Libnx.Workload.linux-x64.zip kit/libnx
    fi
    # A copy of the SDK with the port in it, and devkitA64 with the sums of kit/libnx/devkitpro.linux-x64.lock.json. Its last step
    # makes this link: without it, it was cut short
    if ! compgen -G "$spike/dotnet/packs/NativeAOT.Libnx.Sdk/*/devkitpro" > /dev/null; then
        rm -rf -- "$spike/dotnet"
        NET=1 "$spike/scripts/box.sh" bash "$spike/kit/libnx/install-workload-linux.sh" "$spike/dotnet" "$spike/downloads/devkitpro"
    fi
    if [[ ! -f "$spike/kit/sdl3-switch/lib/libSDL3.a" ]]; then
        fetch "switch/SDL-$sdl.tar.gz" 6047e4787f105ab4a0c6293ee3090ce5d1ebad112fcbe2a3e5a8874b0cc6f709 "https://codeload.github.com/devkitPro/SDL/tar.gz/$sdl"
        rm -rf -- "$spike/kit/sdl3-switch-src"
        unpack "switch/SDL-$sdl.tar.gz" kit/sdl3-switch-src --strip-components=1
        patch -s -d "$spike/kit/sdl3-switch-src" -p1 < "$spike/tools/sdl3-switch.patch"
        "$spike/scripts/build-sdl3-switch.sh"
    fi
}

setup_vita() {
    art; mbedtls
    if [[ ! -d "$spike/kit/vitasdk" ]]; then
        fetch vita/vitasdk-x86_64-linux-gnu-2026-12-26_13-29-54.tar.bz2 e6fcf05efed3d9c1680f30fa47b367ec37d68dde6b6141a6e50213c1408fdf18 \
            https://github.com/vitasdk/autobuilds/releases/download/sdk-snapshot-20261226.1046.1/vitasdk-x86_64-linux-gnu-2026-12-26_13-29-54.tar.bz2
        unpack vita/vitasdk-x86_64-linux-gnu-2026-12-26_13-29-54.tar.bz2 kit/vitasdk
    fi
    if [[ ! -d "$spike/kit/vita-port" ]]; then
        fetch vita/NativeAOT_vita-11.0.1-dev.3-win-x64.zip 88a13e7ade2170cfab6b048b5ac3a45859f11db056f6bdc350626eabf3b384f5 \
            https://github.com/YingFengTingYu/NativeAOT_vita/releases/download/vita-v11.0.1-dev.3/NativeAOT_vita-11.0.1-dev.3-win-x64.zip
        unpack vita/NativeAOT_vita-11.0.1-dev.3-win-x64.zip kit/vita-port
    fi
    if [[ ! -d "$spike/kit/dotnet-win" ]]; then
        fetch vita/dotnet-runtime-11.0.1-win-x64.zip bfe4e37c36ec692183fa8e7a3d5fa623b644f46182a823fc6744c1f8bbe6f91b \
            https://builds.dotnet.microsoft.com/dotnet/Runtime/11.0.1/dotnet-runtime-11.0.1-win-x64.zip
        unpack vita/dotnet-runtime-11.0.1-win-x64.zip kit/dotnet-win
    fi
    if [[ ! -f "$spike/kit/sdl3-vita-gxm/lib/libSDL3.a" ]]; then
        fetch vita/SDL3-3.4.12.tar.gz f07b958a9ac5020fb7a44cadb957f658b2149c3c8abb4f63145fac9303249db7 \
            https://github.com/libsdl-org/SDL/releases/download/release-3.4.12/SDL3-3.4.12.tar.gz
        "$spike/scripts/build-sdl3-vita.sh"
    fi
}

setup_3ds() {
    local file sum image=docker.io/devkitpro/devkitarm
    art; mbedtls
    if [[ ! -d "$spike/kit/ilc-llvm" ]]; then
        fetch llvm/runtime.linux-x64.Microsoft.DotNet.ILCompiler.LLVM.11.0.1-llvm.5.nupkg 1e9899db0121003c4320377581f7a4408626d73c21a0ad2c62b70eaafee15fac \
            "$llvm/runtime.linux-x64.Microsoft.DotNet.ILCompiler.LLVM.11.0.1-llvm.5.nupkg"
        unpack llvm/runtime.linux-x64.Microsoft.DotNet.ILCompiler.LLVM.11.0.1-llvm.5.nupkg kit/ilc-llvm
        chmod +x "$spike/kit/ilc-llvm/tools/ilc"
    fi
    if [[ ! -d "$spike/kit/sdk-3ds" ]]; then
        fetch llvm/nativeaot-llvm-sdk-horizon-11.0.1-llvm.5.tar.gz 99cf7182ecb47853eaf80ea209b925e88db97fc53972b7af1937eab78854604a \
            "$llvm/nativeaot-llvm-sdk-horizon-11.0.1-llvm.5.tar.gz"
        unpack llvm/nativeaot-llvm-sdk-horizon-11.0.1-llvm.5.tar.gz kit/sdk-3ds
    fi
    while read -r sum file; do
        [[ -f "$spike/kit/naot-llvm/$file" ]] && continue
        fetch "llvm/$(basename "$file")" "$sum" "$llvm_source/$file"
        mkdir -p "$spike/kit/naot-llvm/$(dirname "$file")"
        cp -- "$spike/downloads/llvm/$(basename "$file")" "$spike/kit/naot-llvm/$file"
    done <<'EOF'
55026c64474eee90420b20d7fabf2012d11a9fe6bcf493ad5ae41e823f804290  eng/embedded/validate-instructions.py
60680335b1091e00f91c81059fc3ba4b5250f1f1b4e915e1004a709a902746bd  eng/embedded/package-smoke/specialize-arm-unwind.py
8adb331a905f02ccb102f99e881c19edf49ceef6e571edadf1ac0265d6c32717  eng/embedded/package-smoke/compile.sh
EOF
    # By its digest, under the name consoles/3ds/publish.sh and consoles/Wire/build.sh ask for
    if ! podman image exists "$image:20260610"; then
        podman pull -q "$image@$devkitarm"
        podman tag "$image@$devkitarm" "$image:20260610"
    fi
}

setup_web() {  # to build it. What its tests compare it with is the page of the site in JavaScript, which is not online any more
    [[ -e "$spike/web/tool/tps" ]] || NET=1 BOX_CWD="$spike" "$spike/scripts/box.sh" \
        dotnet tool install Transpose.Compiler --version 26.12.9163 --tool-path "$spike/web/tool"
}

(($#)) || set -- switch vita 3ds web
for name in "$@"; do
    case "$name" in switch|vita|3ds|web) ;; *) echo "switch, vita, 3ds or web, not $name" >&2; exit 1;; esac
done
for name in "$@"; do
    echo "== $name =="
    "setup_$name"
done
