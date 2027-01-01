#!/usr/bin/env bash
# Builds a project of consoles/runtime for the Vita with NativeAOT_vita into out/NAME/NAME.vpk.
# Usage: publish-vita.sh NAME [TITLE_ID]
# In the environment, separated by spaces:
#   IMPORTS   libraries whose DllImport calls are linked in
#   LINK      files and options for the linker
#   FILES     more files for the package, as path=name
#   HEAP_MIB  the size of the C heap
#   SOURCE    the directory of the project, when it is not consoles/runtime/NAME
#   OUT       where it goes, when it is not out/NAME
#   GC_SEGMENT_MIB  4 (as the port has it), 8, 16, 32 or 64: what the garbage collector takes at once
#   GC_GEN0_MIB     how much is allocated before it looks, when it is not to choose
#   VERSION   1.2.3, of which the console takes 01.02
# The port ships Windows tools only. Its compiler runs under Wine here, and the
# Linux VitaSDK links. The options are those of eng/full-ilc.ps1, eng/link.ps1
# and eng/pack.ps1.
set -euo pipefail
spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
name="$1"
title="${2:-NAOT00100}"
out="${OUT:-$spike/out/$name}"
source="${SOURCE:-$spike/consoles/runtime/$name}"
port="$spike/kit/vita-port"
full="$port/artifacts/sdk/full"
vitasdk="$spike/kit/vitasdk/vitasdk"
IFS=.- read -r major minor _ <<< "${VERSION:-1.0}"
read -ra imports <<< "${IMPORTS:-}"
read -ra link <<< "${LINK:-}"
read -ra files <<< "${FILES:-}"
rm -rf -- "${out:?}"
mkdir -p "$out"

echo "== C# =="
NET=1 "$spike/scripts/box.sh" dotnet build "$source" -c Release --artifacts-path "$out/artifacts" -v:q
dll="$(find "$out/artifacts/bin" -name "$name.dll" | head -1)"

echo "== ILC (Wine) =="
for reference in "$full"/*.dll "$full"/bcl/*.dll; do
    printf '"-r:Z:%s"\n' "$reference"
done > "$out/$name.rsp"
"$spike/scripts/wine-dotnet.sh" "Z:$port/.tools/compiler/ilc.dll" "Z:$dll" "@Z:$out/$name.rsp" \
    "--runtimeopt:GCSegmentSize=$(printf %x $((${GC_SEGMENT_MIB:-4} * 1048576)))" \
    ${GC_GEN0_MIB:+"--runtimeopt:GCgen0size=$(printf %x $((GC_GEN0_MIB * 1048576)))"} \
    --targetos vita --targetarch arm "--jitpath:Z:$port/.tools/compiler/clrjit_universal_arm_x64.dll" \
    --codegenopt:VitaLoopGcPolls=1 --Os --scanreflection --directpinvoke System.Native \
    --directpinvoke libSystem.IO.Compression.Native --directpinvoke System.IO.Compression.Native \
    --directpinvoke libSystem.Security.Cryptography.Native.OpenSsl --directpinvoke System.Security.Cryptography.Native.OpenSsl \
    "${imports[@]/#/--directpinvoke:}" --directpinvoke __Internal --noinlinetls --generateunmanagedentrypoints:System.Private.CoreLib,HIDDEN \
    --initassembly:System.Private.CoreLib --initassembly:System.Private.TypeLoader \
    --initassembly:System.Private.Reflection.Execution --initassembly:System.Private.StackTraceMetadata \
    --runtimeopt:gcConservative=1 --runtimeopt:gcConcurrent=0 \
    --feature:System.ComponentModel.TypeDescriptor.IsComObjectDescriptorSupported=false \
    --feature:System.Diagnostics.Tracing.EventSource.IsSupported=false \
    --feature:System.Diagnostics.Debugger.IsSupported=false --feature:System.Diagnostics.StackTrace.IsSupported=true --stacktracedata:frames \
    --feature:System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported=false \
    --feature:System.StartupHookProvider.IsSupported=false --feature:System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault=false \
    --feature:System.Resources.UseSystemResourceKeys=true --feature:System.Globalization.Invariant=true \
    "-o:Z:$out/$name.o"

echo "== VitaSDK =="
vita() {
    BOX_PATH="$vitasdk/bin" BOX_CWD="$out" "$spike/scripts/box.sh" env VITASDK="$vitasdk" "$@"
}
mapfile -t libraries < <(tr -d '\r' < "$port/bindings/sdk.tsv" |
    awk -F'\t' 'NR > 1 && $3 != "" && $3 != "SceLibc" && $3 != "SceLibMonoBridge" { print "-l" $3 "_stub" }' | sort -u)
vita arm-vita-eabi-gcc -mcpu=cortex-a9 -mthumb -mfpu=neon -mfloat-abi=hard -O2 -ffunction-sections -fdata-sections \
    "$port/src/native/framebuffer.c" "$port/src/native/divide.c" "$out/$name.o" "$full/vita-full.a" \
    -Wl,--defsym=__sce_headroom=0x10000,-q,-z,nocopyreloc,--gc-sections,-z,noexecstack \
    "$port/src/native/profile.c" "-DVITA_TITLE_ID=\"$title\"" ${HEAP_MIB:+"-DVITA_NATIVE_HEAP_MIB=$HEAP_MIB"} "${link[@]}" "$full/sdk.o" "$full/sdk-imports.a" \
    "$full/libcompression.a" "$full/libz.a" \
    -Wl,--start-group "$full/libdotnetcrypto.a" "$full/libssl.a" "$full/libcrypto.a" -lpthread -Wl,--end-group \
    -Wl,--wrap=__emutls_get_address,--wrap=_exit -lstdc++ -lm "${libraries[@]}" -o "$out/$name.elf"
vita arm-vita-eabi-objdump -d "$out/$name.elf" > "$out/$name.dis"
# The Cortex-A9 has no integer divide instruction.
if grep -qP '\t[su]div' "$out/$name.dis"; then
    echo "hardware integer divide in $name.elf" >&2
    exit 1
fi
rm -- "$out/$name.dis"
vita vita-elf-create "$out/$name.elf" "$out/$name.velf"
vita vita-make-fself -s "$out/$name.velf" "$out/eboot.bin"
vita vita-mksfoex -s "TITLE_ID=$title" -s "APP_VER=$(printf %02d.%02d "$((10#$major))" "$((10#$minor))")" -d PARENTAL_LEVEL=1 "$name" "$out/param.sfo"
vita vita-pack-vpk -a "$port/assets/icon0.png=sce_sys/icon0.png" \
    -a "$port/assets/livearea/contents/bg.png=sce_sys/livearea/contents/bg.png" \
    -a "$port/assets/livearea/contents/startup.png=sce_sys/livearea/contents/startup.png" \
    -a "$port/assets/livearea/contents/template.xml=sce_sys/livearea/contents/template.xml" \
    "${files[@]/#/--add=}" -s "$out/param.sfo" -b "$out/eboot.bin" "$out/$name.vpk"
ls -l "$out/$name.vpk"
