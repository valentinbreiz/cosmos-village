#!/usr/bin/env bash
# tps.sh DIR ARGS...: Transpose on the project of DIR, in the sandbox.
set -euo pipefail
P=/home/valentinbreiz/Documents/Github/console-spike; R=/home/valentinbreiz/.dotnet; D=$(realpath "$1"); shift
BOX_CWD="$D" exec "$P/scripts/box.sh" env PATH="$P/web/tool:$R:/usr/bin:/bin" DOTNET_ROOT="$R" DOTNET_ROLL_FORWARD=Major "$@"
