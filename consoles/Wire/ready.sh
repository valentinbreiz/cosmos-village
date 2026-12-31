#!/usr/bin/env bash
# ready.sh NAME: builds out/wire/NAME (build.sh) when what it is made of is newer, and says where it is.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
made="$(cd -- "$here/../.." && pwd)/out/wire/$1/libwire.a"
if [[ ! "$made" -nt "$here/wire.c" || ! "$made" -nt "$here/wire.h" || ! "$made" -nt "$here/wire_config.h" || ! "$made" -nt "$here/build.sh" ]]; then
    "$here/build.sh" "$1" >&2
fi
echo "$made"
