#!/usr/bin/env bash
# Builds CtrCheck for the Vita with NativeAOT-LLVM into out/NAME/app.vpk.
# Usage: publish-vita-llvm.sh NAME [FEATURE]
# FEATURE is a symbol of Checks.cs: FILES or SOCKETS.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)"
name="$1"
features="VITA"
if [[ -n "${2:-}" ]]; then
    features="VITA%3B$2"
fi
out="$spike/out/$name"
smoke="$spike/kit/naot-llvm/eng/embedded/package-smoke"
vitasdk="$spike/kit/vitasdk/vitasdk"
rm -rf -- "${out:?}"
mkdir -p "$out"
chmod +x "$spike/kit/ilc-llvm/tools/ilc"

echo "== C# =="
NET=1 "$spike/scripts/box.sh" dotnet build "$spike/consoles/runtime/CtrCheck" -c Release \
    -p:CheckFeature="$features" --artifacts-path "$out/artifacts" -v:q
dll="$(find "$out/artifacts/bin" -name CtrCheck.dll | head -1)"

echo "== ILC, Cortex-A9 =="
"$spike/scripts/box.sh" env ILC="$spike/kit/ilc-llvm/tools/ilc" SDK="$spike/kit/sdk-vita" OUT="$out" \
    bash "$smoke/compile.sh" vita "$dll"

echo "== VitaSDK =="
vita() {
    BOX_PATH="$vitasdk/bin" "$spike/scripts/box.sh" env VITASDK="$vitasdk" SDK="$spike/kit/sdk-vita" OUT="$out" \
        PYTHONDONTWRITEBYTECODE=1 "$@"
}
vita python3 "$spike/consoles/runtime/fix-vita-stack-guard.py" arm-vita-eabi-objcopy "$out"/app.*.o
vita arm-vita-eabi-gcc -mthumb -mcpu=cortex-a9 -mfpu=neon -mfloat-abi=hard -O2 \
    -c "$spike/consoles/runtime/CtrCheck/vita-stack-guard.c" -o "$out/stack-guard.o"
# link.sh links the objects of this list.
echo "$out/stack-guard.o" >> "$out/app.results.txt"
vita bash "$smoke/link.sh" vita
ls -l "$out/app.vpk"
