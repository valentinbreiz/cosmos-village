#!/usr/bin/env bash
# Runs a command in a sandbox: the system is read-only, the home directory
# and the session's sockets are hidden, and only the spike directory is
# writable. NET=1 keeps the network. HOSTS=FILE stands for /etc/hosts.
set -euo pipefail

spike="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
real_home="$(getent passwd "$(id -u)" | cut -d: -f6)"
mkdir -p "$spike/home" "$spike/empty"

net=(--unshare-net)
if [[ "${NET:-0}" == 1 ]]; then
    net=()
fi

exec bwrap \
    --ro-bind / / \
    --dev /dev \
    --proc /proc \
    --tmpfs /tmp \
    --tmpfs /home \
    --tmpfs "/run/user/$(id -u)" \
    --ro-bind "$real_home/.dotnet" "$real_home/.dotnet" \
    --ro-bind-try "$real_home/miniforge3" "$real_home/miniforge3" \
    --bind "$spike" "$spike" \
    ${HOSTS:+--ro-bind "$HOSTS" /etc/hosts} \
    --unshare-pid --unshare-ipc --die-with-parent "${net[@]}" \
    --clearenv \
    --setenv HOME "$spike/home" \
    --setenv LANG C.UTF-8 \
    --setenv PATH "${BOX_PATH:-$real_home/.dotnet}:$spike/tools/bin:/usr/bin:/bin:/usr/local/bin" \
    --setenv DOTNET_CLI_TELEMETRY_OPTOUT 1 \
    --setenv DOTNET_NOLOGO 1 \
    --chdir "${BOX_CWD:-$spike/empty}" \
    "$@"
