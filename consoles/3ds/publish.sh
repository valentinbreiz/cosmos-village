#!/usr/bin/env bash
# publish.sh [Village|Check|Drawings]: builds the game for the 3DS into out/3ds/Village.3dsx.
# The two others go into out/3ds-check and out/3ds-drawings. For Check, ../tests/reel.sh has to have run: the reel and its
# numbers go in it. For Drawings, ../ArtistCheck/check.sh record.
# LAB=DIR: with roots.pem and site.txt of that directory, for a village on one's own machine (../tests/lab.sh).
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
consoles="$(cd -- "$here/.." && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
site="$spike/web/reference/dist"
name="${1:-Village}"
case "$name" in Village) out="$spike/out/3ds";; Check) out="$spike/out/3ds-check";; Drawings) out="$spike/out/3ds-drawings";;
    *) echo "Village, Check or Drawings, not $name" >&2; exit 1;; esac
sdk="$spike/kit/sdk-3ds"
rm -rf -- "${out:?}"
mkdir -p "$out/romfs/media" "$out/romfs/tilesets" "$out/romfs/fonts" "$out/romfs/gui"
cp "$site/scene.json" "$out/romfs/"
cp "$site/tilesets/exterior-tileset-0.json" "$out/romfs/tilesets/"
if [[ "$name" == Check ]]; then
    cp "$consoles/out/reel.json" "$consoles/out/reel.sums" "$out/romfs/"
else
    cp "$consoles"/fonts/*.ttf "$out/romfs/fonts/"
    cp "$site"/gui/*.png "$out/romfs/gui/"
    cp "${LAB:-$consoles/Wire}/roots.pem" "$out/romfs/"
    if [[ -n "${LAB:-}" ]]; then cp "$LAB/site.txt" "$out/romfs/"; fi
    if [[ "$name" == Drawings ]]; then
        cp "$consoles/ArtistCheck/tapes/drawings.json" "$out/romfs/"
    fi
fi

echo "== C# =="
# The artwork as the 3DS keeps it: unpacking that PNG takes it four seconds
dotnet build "$consoles/ArtistCheck/ArtistCheck.csproj" -c Release -v q --nologo -clp:ErrorsOnly
if [[ "$name" == Check ]]; then
    # The reel says where each picture came from: as on the site
    cp "$site/media/library-atlas.vtex.bin" "$out/romfs/media/"
else
    dotnet "$consoles/ArtistCheck/bin/Release/net11.0/ArtistCheck.dll" fold "$site/media/library-atlas.vtex.bin" "$out/romfs/media/library-atlas.vtex.bin"
fi
NET=1 "$spike/scripts/box.sh" dotnet build "$here/$name" -c Release --artifacts-path "$out/artifacts" -v:q -clp:ErrorsOnly
dll="$(find "$out/artifacts/bin" -name "$name.dll" | head -1)"

# As fast as it can be rather than as small: theirs is for smaller consoles. And no look at the stack at each call of a
# method, a tenth of all the time: nothing here calls itself deeper than the JSON it reads
compile="$out/compile.sh"
sed 's/ --Os / --Ot /' "$spike/kit/naot-llvm/eng/embedded/package-smoke/compile.sh" > "$compile"
grep -q -- ' --Ot ' "$compile"

echo "== ILC, ARM11 =="
"$spike/scripts/box.sh" env ILC="$spike/kit/ilc-llvm/tools/ilc" SDK="$sdk" OUT="$out" \
    bash "$compile" horizon "$dll" "-r:$sdk/llvm/*.dll" "-r:$sdk/framework/*.dll" --directpinvoke:SDL3 --directpinvoke:wire \
    --codegenopt:JitStackOverflowChecks=0 ${JIT:-} \
    "--runtimeopt:GCgen0size=$(printf %x $((${GC_GEN0_MIB:-4} * 1048576)))"

echo "== devkitARM =="
podman run --rm --network none -v "$spike/kit:$spike/kit:ro" -v "$consoles:$consoles:ro" -v "$out:$out" -v "$(dirname "$("$consoles/Wire/ready.sh" 3ds)"):$spike/out/wire/3ds:ro" \
    -e SPIKE="$spike" -e OUT="$out" -e LINEAR_MIB="${LINEAR_MIB:-20}" -e DEVKITPRO=/opt/devkitpro -e PYTHONDONTWRITEBYTECODE=1 \
    docker.io/devkitpro/devkitarm:20260610 bash "$here/link.sh"
rm -rf -- "$out/artifacts" "$out"/app.*.o "$out/app.o" "$out/romfs"
ls -l "$out/Village.3dsx"
