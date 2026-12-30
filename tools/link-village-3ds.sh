#!/usr/bin/env bash
# The part of publish-village-3ds.sh that runs in the container of devkitARM. The
# flags and the order of the libraries are those of link.sh of NativeAOT-LLVM.
set -euo pipefail
export PATH="$DEVKITPRO/devkitARM/bin:$DEVKITPRO/tools/bin:$PATH"
sdk="$SPIKE/kit/sdk-3ds"
smoke="$SPIKE/kit/naot-llvm/eng/embedded"
objects=()
while IFS= read -r object; do objects+=("$OUT/${object##*/}"); done < "$OUT/app.results.txt"
cd "$OUT"

picasso -o village.shbin "$SPIKE/src/VillageCtr/village.v.pica"
bin2s -H village_shbin.h village.shbin > shader.s
flags=(-specs=3dsx.specs -march=armv6k -mtune=mpcore -mfloat-abi=hard -mtp=soft)
arm-none-eabi-gcc "${flags[@]}" -c shader.s -o shader.o
for name in host gpu; do
    arm-none-eabi-gcc "${flags[@]}" -O2 -Wall -D__3DS__ ${MEASURE:+-DMEASURE} -I. -I"$DEVKITPRO/libctru/include" -c "$SPIKE/src/VillageCtr/$name.c" -o "$name.o"
done

arm-none-eabi-g++ "${flags[@]}" -Wl,--no-enum-size-warning -o app.elf host.o gpu.o shader.o "${objects[@]}" "$sdk/libbootstrapperdll.Llvm.o" \
    -L"$sdk" -Wl,--gc-sections,-Map,app.map -Wl,--start-group -lRuntime.Llvm -lEmulatedExceptionHandling \
    -lstandalonegc-disabled.Llvm -lSystem.Native -laotminipal -L"$DEVKITPRO/libctru/lib" -lcitro3d -lctru -lm -Wl,--end-group
python3 "$smoke/package-smoke/specialize-arm-unwind.py" horizon app.elf
python3 "$smoke/validate-instructions.py" --json app.isa.json horizon "${objects[@]}" app.elf
smdhtool --create "Cosmos Village" "The commons of the Cosmos village" "CosmosOS" "$DEVKITPRO/libctru/default_icon.png" village.smdh
3dsxtool app.elf VillageCtr.3dsx --smdh=village.smdh --romfs="$SPIKE/assets"
