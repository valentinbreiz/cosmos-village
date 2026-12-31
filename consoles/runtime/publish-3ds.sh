#!/usr/bin/env bash
# Builds CtrCheck into out/NAME/app.3dsx. Usage: publish-3ds.sh NAME [FEATURE]
# FEATURE is a symbol of Checks.cs: FILES or SOCKETS.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)"
name="$1"
feature="${2:-}"
out="$spike/out/$name"
smoke="$spike/kit/naot-llvm/eng/embedded/package-smoke"
rm -rf -- "${out:?}"
mkdir -p "$out"
chmod +x "$spike/kit/ilc-llvm/tools/ilc"

echo "== C# =="
NET=1 "$spike/scripts/box.sh" dotnet build "$spike/consoles/runtime/CtrCheck" -c Release \
    -p:CheckFeature="$feature" --artifacts-path "$out/artifacts" -v:q
dll="$(find "$out/artifacts/bin" -name CtrCheck.dll | head -1)"

echo "== ILC, ARM11 =="
"$spike/scripts/box.sh" env ILC="$spike/kit/ilc-llvm/tools/ilc" SDK="$spike/kit/sdk-3ds" OUT="$out" \
    bash "$smoke/compile.sh" horizon "$dll"

echo "== devkitARM =="
podman run --rm --network none -v "$spike/kit:$spike/kit:ro" -v "$out:$out" \
    -e SDK="$spike/kit/sdk-3ds" -e OUT="$out" -e DEVKITPRO=/opt/devkitpro -e PYTHONDONTWRITEBYTECODE=1 \
    docker.io/devkitpro/devkitarm:20260610 bash "$smoke/link.sh" horizon
ls -l "$out"/app.3dsx
