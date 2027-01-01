#!/usr/bin/env bash
# Runs an .nro in Eden on a virtual screen and prints the lines the program
# wrote. Usage: run-eden.sh FILE.nro [SECONDS] [STEP...]
# START in the environment is written to /switch/village-start.txt of the SD card.
# The game then keeps its log there too: Eden holds back the last lines of its own.
# The steps are those of tools/drive.py, which plays once the program says READY.
# The emulator has no network beyond the sandbox's own loopback.
# LAB=DIR: with the village of consoles/tests/lab.sh within reach, which is running. KEPT=FILE: the account kept there, before and after.
# SOUND=1: what it plays is written in sound.raw of the run, as the emulator gives it (tools/heard.py says what is in it). Without, nobody
# hears it: it never reaches the speakers of this PC.
set -euo pipefail

spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
nro="$(realpath -- "$1")"
seconds="${2:-120}"
shift; shift || true
run="$spike/runs/eden-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$run/config/eden" "$run/data" "$run/cache"
mkdir -p "$run/data/eden/sdmc/switch"
printf '%s' "${START:-}" > "$run/data/eden/sdmc/switch/village-start.txt"

cat > "$run/config/eden/sdl2-config.ini" <<'INI'
[Core]
use_multi_core\default=false
use_multi_core=true
[Cpu]
cpu_accuracy\default=false
cpu_accuracy=1
[Renderer]
backend\default=false
backend=1
[Debugging]
log_filter\default=false
log_filter="*:Info Service:Debug"
[Audio]
output_engine\default=false
output_engine=2
[Miscellaneous]
flush_line\default=false
flush_line=true
INI

account="$run/data/eden/sdmc/switch/village-account.json"
if [[ -n "${SOUND:-}" ]]; then touch "$run/sound"; fi

cat > "$run/inside.sh" <<'INSIDE'
#!/usr/bin/env bash
set -u
spike="$1" run="$2" nro="$3" seconds="$4"
shift 4
mkdir -p /tmp/.X11-unix
if [[ -e "$run/lab" ]]; then
    /usr/bin/python3 -I "$spike/consoles/tests/front.py" tls "$(cat "$run/lab")" >"$run/front.log" 2>&1 &
fi
# GLX crashes in the NVIDIA EGL library inside the sandbox. Eden draws with Vulkan.
"$spike/tools/xvfb/usr/bin/Xvfb" :7 -screen 0 1280x720x24 -nolisten tcp -extension GLX >"$run/xvfb.log" 2>&1 &
sleep 2
export DISPLAY=:7 SDL_VIDEODRIVER=x11 SDL_AUDIODRIVER=dummy
if [[ -e "$run/sound" ]]; then
    # Eden has two streams, of which one may be silent
    export SDL_AUDIODRIVER=disk SDL_DISKAUDIOFILE="$run/sound.pipe"
    /usr/bin/python3 -I "$spike/tools/mixed.py" "$SDL_DISKAUDIOFILE" "$run/sound.raw" >/dev/null 2>"$run/mixed.log" &
fi
export XDG_CONFIG_HOME="$run/config" XDG_DATA_HOME="$run/data" XDG_CACHE_HOME="$run/cache"
export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.json
export VK_ICD_FILENAMES="$VK_DRIVER_FILES"
stdbuf -oL "$spike/emulators/eden/AppDir/bin/eden-cli" -g "$nro" >"$run/out.log" 2>"$run/err.log" &
eden=$!
log="$run/data/eden/log/eden_log.txt"
kept="$run/data/eden/sdmc/switch/village-log.txt"
for ((i = 0; i < seconds; i++)); do
    if ! kill -0 "$eden" 2>/dev/null; then
        wait "$eden"
        echo "eden exited by itself, code $?"
        exit 0
    fi
    if (($#)) && grep -aq 'READY ' "$kept" 2>/dev/null; then
        /usr/bin/python3 "$spike/tools/drive.py" "$run" "$@" 2>>"$run/err.log"
        break
    fi
    if (($#)) && grep -aq 'FAIL ' "$kept" 2>/dev/null; then
        break
    fi
    if grep -aq 'DONE ' "$log" "$run/out.log" "$run/err.log" 2>/dev/null && [[ ! -e "$run/screen.png" ]]; then
        sleep 3
        import -window root "$run/screen.png" 2>/dev/null || true
    fi
    sleep 1
done
import -window root "$run/screen-timeout.png" 2>/dev/null || true
echo "stopped"
kill "$eden" 2>/dev/null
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
BOX_CWD="$run" "$spike/scripts/box.sh" bash "$run/inside.sh" "$spike" "$run" "$nro" "$seconds" "$@" || true
if [[ -n "${KEPT:-}" && -e "$account" ]]; then cp "$account" "$KEPT"; fi
echo "run: $run"
find "$run" -name 'eden_log.txt' -o -name '*.png' | sort
# The program's own lines, without the prefix that Eden adds.
tr '\0' '\n' < "$run/out.log" | sed -nE '/Debug\.Emulated/,$p' |
    sed -E 's/^\[ *[0-9.]+\] Debug\.Emulated <[A-Za-z]+> [^ ]+ operator\(\): //' |
    grep -avE '^\[ *[0-9.]+\] |^START |^$|^Xlib:|^ALSA' || true
if [[ -e "$run/data/eden/sdmc/switch/village-log.txt" ]]; then
    echo "== the game's log =="
    cat "$run/data/eden/sdmc/switch/village-log.txt"
fi
