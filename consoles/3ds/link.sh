#!/usr/bin/env bash
# The part of publish.sh that runs in the container of devkitARM. The flags
# and the order of the libraries are those of link.sh of NativeAOT-LLVM.
set -euo pipefail
export PATH="$DEVKITPRO/devkitARM/bin:$DEVKITPRO/tools/bin:$PATH"
sdk="$SPIKE/kit/sdk-3ds"
smoke="$SPIKE/kit/naot-llvm/eng/embedded"
here="$SPIKE/consoles/3ds"
objects=()
while IFS= read -r object; do objects+=("$OUT/${object##*/}"); done < "$OUT/app.results.txt"
cd "$OUT"

picasso -o village.shbin "$here/village.v.pica"
bin2s -H village_shbin.h village.shbin > shader.s
flags=(-specs=3dsx.specs -march=armv6k -mtune=mpcore -mfloat-abi=hard -mtp=soft)
arm-none-eabi-gcc "${flags[@]}" -c shader.s -o shader.o
for name in host sdl; do
    arm-none-eabi-gcc "${flags[@]}" -O2 -Wall -D__3DS__ -DLINEAR_MIB="$LINEAR_MIB" -I. -I"$DEVKITPRO/libctru/include" -c "$here/$name.c" -o "$name.o"
done

arm-none-eabi-gcc "${flags[@]}" -O2 -Wall -c "$here/../vita/fmod.c" -o fmod.o
arm-none-eabi-gcc "${flags[@]}" -O2 -Wall -c "$here/round.c" -o round.o

arm-none-eabi-g++ "${flags[@]}" -Wl,--no-enum-size-warning,--wrap=fmod,--wrap=floor,--wrap=ceil,--wrap=roundeven -o app.elf host.o sdl.o shader.o fmod.o round.o "${objects[@]}" "$sdk/libbootstrapperdll.Llvm.o" \
    -L"$sdk" -Wl,--gc-sections,-Map,app.map -Wl,--start-group -lRuntime.Llvm -lEmulatedExceptionHandling \
    "$SPIKE/out/wire/3ds/libwire.a" -lstandalonegc-disabled.Llvm -lSystem.Native -laotminipal -L"$DEVKITPRO/libctru/lib" -lcitro3d -lctru -lm -Wl,--end-group
arm-none-eabi-size app.elf
python3 "$smoke/package-smoke/specialize-arm-unwind.py" horizon app.elf
python3 "$smoke/validate-instructions.py" --json app.isa.json horizon "${objects[@]}" app.elf
smdhtool --create "Cosmos Village" "The commons of the Cosmos village" "CosmosOS" "$DEVKITPRO/libctru/default_icon.png" village.smdh
3dsxtool app.elf Village.3dsx --smdh=village.smdh --romfs="$OUT/romfs"
