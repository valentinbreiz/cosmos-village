#!/usr/bin/env bash
# pack.sh BUNDLE.js OUT_DIR: the page of the site with the C# in place of its scripts.
# Everything that is not a script (scene.json, media, tilesets, css, html) is the site's own.
set -euo pipefail
W=$(cd "$(dirname "$0")" && pwd); B=$(realpath "$1"); O=$(realpath -m "$2")
case "$O" in "$W"/*) ;; *) echo "write under $W" >&2; exit 1;; esac
case "$O" in "$W"/reference*|"$W"/src*|"$W"/transpose-src*|"$W"/tool*) echo "not there" >&2; exit 1;; esac
mkdir -p "$O"
rsync -a --delete --delete-excluded --exclude='*.js' --exclude='engine/' "$W/reference/dist/" "$O/"
cp "$B" "$O/village.js"
sed -i 's#<script type="module" src="host.js"></script>#<script defer src="village.js"></script>#' "$O/index.html"
sed -i 's#<script type="module" src="login.js"></script>#<script defer src="village.js"></script>#' "$O/login.html"
for page in index login; do grep -q 'src="village.js"' "$O/$page.html" || { echo "$page.html has no script of ours" >&2; exit 1; }; done
echo "OK $O"
