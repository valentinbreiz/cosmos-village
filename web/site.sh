#!/usr/bin/env bash
# site.sh BUNDLE.js OUT_DIR: the page of https://chat.gocosmos.org/village/, for caddy/village of the site's repository.
#
# The bundle, the two pages, their styles, the name of the build, and the source of all this, which the licence of Valour
# (AGPL) wants offered to whoever the page is served to. Nothing of LimeZu's: the pictures, the scene and the games come
# from village/ of that repository, through the site's Caddy, and so does the live server.
set -euo pipefail
W=$(cd "$(dirname "$0")" && pwd); B=$(realpath "$1"); O=$(realpath -m "$2"); R="$W/reference/dist"
[ -z "$(git -C "$W" status --porcelain -- src ../game)" ] || { echo "src or game has changes that are not committed: the source offered would name no commit" >&2; exit 1; }
[ ! -e "$O" ] || [ -f "$O/build.txt" ] || { echo "$O is something else" >&2; exit 1; }
mkdir -p "$O/engine"
cp "$B" "$O/village.js"
cp "$R/village.css" "$R/login.css" "$O/"

one() { [ "$(grep -cF -- "$2" "$1")" = 1 ] || { echo "$1: not once: $2" >&2; exit 1; }; }
one "$R/index.html" '<script type="module" src="host.js"></script>'
one "$R/login.html" '<script type="module" src="login.js"></script>'
one "$R/index.html" 'data-build="'
sed 's#<script type="module" src="host.js"></script>#<script defer src="village.js"></script>#; s#data-build="[0-9a-f]*"#data-build=""#' "$R/index.html" > "$O/index.html"
sed 's#<script type="module" src="login.js"></script>#<script defer src="village.js"></script>#' "$R/login.html" > "$O/login.html"

# The same app as the page in JavaScript: whoever installed that one has this one now
[ "$(grep -cF '"/village/"' "$R/manifest.webmanifest")" = 3 ]
cp "$R/manifest.webmanifest" "$O/"

commit=$(git -C "$W" log -1 --format=%H -- src ../game); of=$(cat "$W/reference/COMMIT")
T=$(mktemp -d); trap 'rm -r "$T"' EXIT; mkdir "$T/village"
git -C "$W/.." archive "$commit" game web/src | tar -x -C "$T/village"
cp "$R/engine/LICENSE" "$T/village/LICENSE"
cat > "$T/village/README" <<EOF
The page of https://chat.gocosmos.org/village/, in C#.

A port of the page of village/ in https://github.com/CosmosOS/chat.gocosmos.org at commit
$of, which holds the village runtime of Valour
(https://github.com/Valour-Software/Valour). GNU Affero General Public License version 3 or later: LICENSE.

village.js is made of game/ (the game) and web/src/ (the page) by Transpose (https://github.com/curiosity-ai/transpose, Apache License 2.0), which
puts its own library in it:

    cd web/src && dotnet restore && tps Village.csproj -c Release --with-runtime --no-incremental -o village.js

The pages and their styles are those of the village at that commit, with village.js in place of their scripts.
The pictures are LimeZu's (https://limezu.itch.io/) and are not part of this.
EOF
tar --sort=name --mtime="$(git -C "$W" log -1 --format=%cI "$commit")" --owner=0 --group=0 --numeric-owner -C "$T" -cf - village | gzip -9n > "$O/engine/village-source.tar.gz"
cat > "$O/engine/SOURCE" <<EOF
village.js is the village runtime of Valour (https://github.com/Valour-Software/Valour) and the village of
https://github.com/CosmosOS/chat.gocosmos.org, written in C# and made JavaScript by Transpose
(https://github.com/curiosity-ai/transpose), under the GNU Affero General Public License version 3 (LICENSE).
Its source: https://chat.gocosmos.org/village/engine/village-source.tar.gz
EOF

# As build.py of the site does: named by what is in it, for the pages left open (Net/Update.cs)
build=$(cd "$O" && cat village.js index.html login.html village.css login.css manifest.webmanifest | sha256sum | cut -c1-12)
sed -i "s#data-build=\"\"#data-build=\"$build\"#" "$O/index.html"; one "$O/index.html" "data-build=\"$build\""
echo "$build" > "$O/build.txt"
echo "OK $O, build $build, source $commit"
