#!/usr/bin/env bash
# Builds the village for the 3DS into out/VillageCtr/VillageCtr.3dsx.
# assets/village.bin comes from tools/pack-village.py. MEASURE=1 makes a build that
# writes what each picture costs the GPU, and the memory left, on the SD card.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
out="$spike/out/VillageCtr"
sdk="$spike/kit/sdk-3ds"
rm -rf -- "${out:?}"
mkdir -p "$out"

echo "== C# =="
NET=1 "$spike/scripts/box.sh" dotnet build "$spike/src/VillageCtr" -c Release --artifacts-path "$out/artifacts" -v:q
dll="$(find "$out/artifacts/bin" -name VillageCtr.dll | head -1)"

echo "== ILC, ARM11 =="
"$spike/scripts/box.sh" env ILC="$spike/kit/ilc-llvm/tools/ilc" SDK="$sdk" OUT="$out" \
    bash "$spike/kit/naot-llvm/eng/embedded/package-smoke/compile.sh" horizon "$dll" \
    "-r:$sdk/llvm/*.dll" "-r:$sdk/framework/*.dll" --directpinvoke:SDL3

echo "== devkitARM =="
podman run --rm --network none -v "$spike/kit:$spike/kit:ro" -v "$spike/src:$spike/src:ro" -v "$spike/assets:$spike/assets:ro" \
    -v "$spike/tools:$spike/tools:ro" -v "$out:$out" -e SPIKE="$spike" -e OUT="$out" -e MEASURE="${MEASURE:-}" -e DEVKITPRO=/opt/devkitpro -e PYTHONDONTWRITEBYTECODE=1 \
    docker.io/devkitpro/devkitarm:20260610 bash "$spike/tools/link-village-3ds.sh"
rm -rf -- "$out/artifacts" "$out"/app.*.o "$out/app.o" "$out/app.map"
ls -l "$out/VillageCtr.3dsx"
