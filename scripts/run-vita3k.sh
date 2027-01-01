#!/usr/bin/env bash
# Runs a .vpk in Vita3K on a virtual screen and prints the lines the program
# wrote. Usage: run-vita3k.sh FILE.vpk [SECONDS] [STEP...]
# START in the environment is written to ux0:/data/village-start.txt.
# The steps are those of tools/drive.py, which plays once the program says READY.
# No Sony firmware is installed: Vita3K uses its own modules.
# LAB=DIR: with the village of consoles/tests/lab.sh within reach, which is running. KEPT=FILE: the account kept there, before and after.
# SOUND=1: what it plays is written in sound.raw of the run, as the emulator gives it (tools/heard.py says what is in it). Without, nobody
# hears it: it never reaches the speakers of this PC.
set -euo pipefail

spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
vpk="$(realpath -- "$1")"
seconds="${2:-60}"
shift; shift || true
run="$spike/runs/vita3k-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$run/config" "$run/data" "$run/cache"
# Without it the memory never has what the GPU drew: a Vita has, and the game reads some of it back
mkdir -p "$run/config/Vita3K"
echo "disable-surface-sync: false" > "$run/config/Vita3K/config.yml"
if [[ -n "${START:-}" ]]; then
    mkdir -p "$run/data/Vita3K/Vita3K/ux0/data"
    printf '%s' "$START" > "$run/data/Vita3K/Vita3K/ux0/data/village-start.txt"
fi

# A .vpk is a zip. The title ID follows its key's data in param.sfo.
title="$(unzip -p "$vpk" sce_sys/param.sfo | strings | grep -E '^[A-Z]{4}[0-9]{5}$' | head -1)"

account="$run/data/Vita3K/Vita3K/ux0/data/village-account.json"
if [[ -n "${SOUND:-}" ]]; then touch "$run/sound"; fi

cat > "$run/inside.sh" <<'INSIDE'
#!/usr/bin/env bash
set -u
spike="$1" run="$2" vpk="$3" title="$4" seconds="$5"
shift 5
mkdir -p /tmp/.X11-unix
if [[ -e "$run/lab" ]]; then
    /usr/bin/python3 -I "$spike/consoles/tests/front.py" tls "$(cat "$run/lab")" >"$run/front.log" 2>&1 &
fi
"$spike/tools/xvfb/usr/bin/Xvfb" :9 -screen 0 1280x720x24 -nolisten tcp -extension GLX >"$run/xvfb.log" 2>&1 &
sleep 2
export DISPLAY=:9 SDL_VIDEODRIVER=x11 SDL_VIDEO_DRIVER=x11 SDL_AUDIODRIVER=dummy SDL_AUDIO_DRIVER=dummy
if [[ -e "$run/sound" ]]; then
    export SDL_AUDIODRIVER=disk SDL_AUDIO_DRIVER=disk SDL_DISKAUDIOFILE="$run/sound.raw" SDL_AUDIO_DISK_OUTPUT_FILE="$run/sound.raw"
fi
export QT_QPA_PLATFORM=xcb XDG_RUNTIME_DIR="/run/user/$(id -u)"
export XDG_CONFIG_HOME="$run/config" XDG_DATA_HOME="$run/data" XDG_CACHE_HOME="$run/cache"
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json
export VK_ICD_FILENAMES="$VK_DRIVER_FILES"
app="$run/data/Vita3K/Vita3K/ux0/app/$title"
mkdir -p "$app"
unzip -q "$vpk" -d "$app"
stdbuf -oL "$spike/emulators/vita3k/AppDir/AppRun" --frontend sdl -B Vulkan -l 0 -r "$title" \
    >"$run/out.log" 2>"$run/err.log" &
emulator=$!
for ((i = 0; i < seconds; i++)); do
    if ! kill -0 "$emulator" 2>/dev/null; then
        wait "$emulator"
        echo "vita3k exited by itself, code $?"
        break
    fi
    if (($#)) && grep -aq 'READY ' "$run/out.log"; then
        /usr/bin/python3 "$spike/tools/drive.py" "$run" "$@" 2>>"$run/err.log"
        break
    fi
    if grep -aqE '(DONE|FAIL) ' "$run/out.log"; then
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
BOX_CWD="$run" "$spike/scripts/box.sh" bash "$run/inside.sh" "$spike" "$run" "$vpk" "$title" "$seconds" "$@" || true
if [[ -n "${KEPT:-}" && -e "$account" ]]; then cp "$account" "$KEPT"; fi
echo "run: $run ($title)"
grep -aoE '(C# on|OK |FAIL |DONE |READY |METER |SLOW |screen [0-9]|PackageSmoke ).*' "$run/out.log" | awk '!seen[$0]++' || true
