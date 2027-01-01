#!/usr/bin/env bash
# Runs a .3dsx in Azahar on a virtual screen and prints the lines the program
# wrote on its SD card. Usage: run-azahar.sh FILE.3dsx [SECONDS] [STEP...]
# START in the environment is written to /village-start.txt of that card, and the
# village then keeps its log there. PROFILE="SAMPLES [WORD]" asks where the processor
# is that many times, once WORD is in that log: tools/report-3ds.py names samples.txt. The steps are those of tools/drive.py, which
# plays once the program says READY. The console is an old 3DS, with 64 MiB for a
# program; NEW=1 makes it a New 3DS. FAST=1 lets it run faster than a console. It draws with Vulkan (RENDERER=2): its OpenGL
# (1) imitates GPU_BLEND_MAX where the driver has no blend_minmax_factor, and then keeps the source instead of the largest:
# a square of light around the player at night. RENDERER=0 is its own, by the processor: no smoothing as on the chip,
# but since 2128.0-alpha the only one that leaves out what the chip does, where a drawing ends at 1024 (consoles/README.md, "The 3DS").
# LAB=DIR: with the village of consoles/tests/lab.sh within reach, which is running. KEPT=FILE: the account kept there, before and after.
# SOUND=1: what it plays is written in sound.raw of the run, as the emulator gives it (tools/heard.py says what is in it). Without, nobody
# hears it: it never reaches the speakers of this PC.
set -euo pipefail

spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
program="$(realpath -- "$1")"
seconds="${2:-90}"
shift; shift || true
run="$spike/runs/azahar-$(date +%Y%m%d-%H%M%S)"
card="$run/data/azahar-emu/sdmc"
mkdir -p "$run/config" "$card" "$run/cache"
printf '%s' "${START:-}" > "$card/village-start.txt"
mkdir -p "$run/config/azahar-emu"
new=false
if [[ "${NEW:-0}" == 1 ]]; then
    new=true
fi
printf '[System]\nis_new_3ds=%s\nis_new_3ds\\default=false\n' "$new" > "$run/config/azahar-emu/qt-config.ini"
printf '[Renderer]\ngraphics_api=%s\ngraphics_api\\default=false\n' "${RENDERER:-2}" >> "$run/config/azahar-emu/qt-config.ini"
if [[ -n "${SOUND:-}" ]]; then
    # Azahar imitates the DSP and does not look at its program, which the game asks for all the same
    touch "$run/sound"
    mkdir -p "$card/3ds"
    head -c 49152 /dev/zero > "$card/3ds/dspfirm.cdc"
    printf '[Audio]\noutput_type=4\noutput_type\\default=false\n' >> "$run/config/azahar-emu/qt-config.ini"
fi
if [[ -n "${FAST:-}" ]]; then
    printf 'frame_limit=0\nframe_limit\\default=false\n' >> "$run/config/azahar-emu/qt-config.ini"
fi
if [[ -n "${PROFILE:-}" ]]; then
    printf '[Debugging]\nuse_gdbstub=true\nuse_gdbstub\\default=false\ngdbstub_port=24689\ngdbstub_port\\default=false\n' >> "$run/config/azahar-emu/qt-config.ini"
fi
printf '%s' "${PROFILE:-}" > "$run/profile"

account="$run/data/azahar-emu/sdmc/village-account.json"

cat > "$run/inside.sh" <<'INSIDE'
#!/usr/bin/env bash
set -u
spike="$1" run="$2" program="$3" seconds="$4"
shift 4
kept="$run/data/azahar-emu/sdmc/village-log.txt"
mkdir -p /tmp/.X11-unix
if [[ -e "$run/lab" ]]; then
    /usr/bin/python3 -I "$spike/consoles/tests/front.py" tls "$(cat "$run/lab")" >"$run/front.log" 2>&1 &
fi
# GLX crashes in the NVIDIA EGL library inside the sandbox, so Mesa serves GL.
export __GLX_VENDOR_LIBRARY_NAME=mesa LIBGL_ALWAYS_SOFTWARE=1
export __EGL_VENDOR_LIBRARY_FILENAMES=/usr/share/glvnd/egl_vendor.d/50_mesa.json
"$spike/tools/xvfb/usr/bin/Xvfb" :8 -screen 0 1280x720x24 -nolisten tcp >"$run/xvfb.log" 2>&1 &
sleep 2
export DISPLAY=:8 QT_QPA_PLATFORM=xcb SDL_AUDIODRIVER=dummy
if [[ -e "$run/sound" ]]; then
    export SDL_AUDIODRIVER=disk SDL_AUDIO_DRIVER=disk SDL_DISKAUDIOFILE="$run/sound.raw" SDL_AUDIO_DISK_OUTPUT_FILE="$run/sound.raw"
fi
export XDG_CONFIG_HOME="$run/config" XDG_DATA_HOME="$run/data" XDG_CACHE_HOME="$run/cache"
dbus-run-session --config-file="$spike/tools/dbus-session.conf" -- "$spike/emulators/azahar/AppDir/AppRun" "$program" >"$run/out.log" 2>"$run/err.log" &
emulator=$!
if [[ -s "$run/profile" ]]; then
    # Once the frames of a scene are all alike, or from the start with FROM=start
    read -r samples from < "$run/profile" || true
    /usr/bin/python3 "$spike/tools/profile-3ds.py" "$samples" "$run/samples.txt" ${from:+"$kept:$from"} 2>>"$run/err.log" &
fi
for ((i = 0; i < seconds; i++)); do
    if ! kill -0 "$emulator" 2>/dev/null; then
        wait "$emulator"
        echo "azahar exited by itself, code $?"
        break
    fi
    if (($#)) && grep -aq '^READY ' "$kept" 2>/dev/null; then
        /usr/bin/python3 "$spike/tools/drive.py" "$run" "$@" 2>>"$run/err.log"
        break
    fi
    if grep -aqE '^(FAIL|DONE) ' "$kept" 2>/dev/null; then
        sleep 2
        break
    fi
    log="$(find "$run/data" -name smoke.log 2>/dev/null | head -1)"
    if [[ -n "$log" ]] && grep -q '^DONE ' "$log"; then
        sleep 3
        break
    fi
    sleep 1
done
import -window root "$run/screen.png" 2>/dev/null || true
kill "$emulator" 2>/dev/null
exit 0
INSIDE

if [[ -n "${LAB:-}" ]]; then
    realpath -- "$LAB" > "$run/lab"
    HOSTS="$(realpath -- "$LAB")/hosts"
    export HOSTS
fi
if [[ -n "${KEPT:-}" && -s "$KEPT" ]]; then
    mkdir -p "$(dirname "$account")"
    cp "$KEPT" "$account"
fi
BOX_CWD="$run" "$spike/scripts/box.sh" bash "$run/inside.sh" "$spike" "$run" "$program" "$seconds" "$@" || true
if [[ -n "${KEPT:-}" && -e "$account" ]]; then cp "$account" "$KEPT"; fi
echo "run: $run"
find "$run/data" -name smoke.log -exec cat {} \;
if [[ -e "$card/village-log.txt" ]]; then
    cat "$card/village-log.txt"
fi
if [[ -e "$card/village-measure.txt" ]]; then
    cat "$card/village-measure.txt"
fi
