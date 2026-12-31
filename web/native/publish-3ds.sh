#!/usr/bin/env bash
# publish-3ds.sh NAME: builds web/native/NAME (Ctr, CtrCheck, CtrArtist) for the 3DS into out/NAME/Village.3dsx.
# For CtrCheck, tests/reel.sh has to have run: the reel and its numbers go in it. For CtrArtist, ArtistCheck/check.sh record.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
spike="$(cd -- "$here/../.." && pwd)"
site="$here/../reference/dist"
name="$1"
out="$spike/out/$name"
sdk="$spike/kit/sdk-3ds"
rm -rf -- "${out:?}"
mkdir -p "$out/romfs/media" "$out/romfs/tilesets" "$out/romfs/fonts"
cp "$site/scene.json" "$out/romfs/"
cp "$site/tilesets/exterior-tileset-0.json" "$out/romfs/tilesets/"
if [[ "$name" == CtrCheck ]]; then
    cp "$here/out/reel.json" "$here/out/reel.sums" "$out/romfs/"
else
    cp "$here"/fonts/*.ttf "$out/romfs/fonts/"
    if [[ "$name" == CtrArtist ]]; then
        cp "$here/ArtistCheck/tapes/drawings.json" "$out/romfs/"
    fi
fi

echo "== C# =="
# The artwork as the 3DS keeps it: unpacking that PNG takes it four seconds
dotnet build "$here/ArtistCheck/ArtistCheck.csproj" -c Release -v q --nologo -clp:ErrorsOnly
if [[ "$name" == CtrCheck ]]; then
    # The reel says where each picture came from: as on the site
    cp "$site/media/library-atlas.vtex.bin" "$out/romfs/media/"
else
    dotnet "$here/ArtistCheck/bin/Release/net11.0/ArtistCheck.dll" fold "$site/media/library-atlas.vtex.bin" "$out/romfs/media/library-atlas.vtex.bin"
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
    bash "$compile" horizon "$dll" "-r:$sdk/llvm/*.dll" "-r:$sdk/framework/*.dll" --directpinvoke:SDL3 \
    --codegenopt:JitStackOverflowChecks=0 ${JIT:-} \
    "--runtimeopt:GCgen0size=$(printf %x $((${GC_GEN0_MIB:-4} * 1048576)))"

echo "== devkitARM =="
podman run --rm --network none -v "$spike/kit:$spike/kit:ro" -v "$here/Ctr:$here/Ctr:ro" -v "$here/Vita:$here/Vita:ro" -v "$out:$out" \
    -e SPIKE="$spike" -e OUT="$out" -e LINEAR_MIB="${LINEAR_MIB:-20}" -e DEVKITPRO=/opt/devkitpro -e PYTHONDONTWRITEBYTECODE=1 \
    docker.io/devkitpro/devkitarm:20260610 bash "$here/Ctr/link.sh"
rm -rf -- "$out/artifacts" "$out"/app.*.o "$out/app.o" "$out/romfs"
ls -l "$out/Village.3dsx"
