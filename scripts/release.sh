#!/usr/bin/env bash
# release.sh TAG DIR [OPTION...]: the release of TAG on GitHub, with the Village.nro, .vpk and .3dsx of DIR.
# .github/workflows/release.yml runs it when a tag is pushed. The options go to gh release create: with --draft, nobody else sees it.
set -euo pipefail
tag="$1" games="$(realpath "$2")"
shift 2
version="${tag#v}" repository="$(gh repo view --json url --jq .url)"
options=("$@")
if [[ "$version" == *-* ]]; then options+=(--prerelease); fi

files="$(mktemp -d)"
trap 'rm -r -- "$files"' EXIT
for kind in nro vpk 3dsx; do
    [[ -s "$games/Village.$kind" ]] || { echo "no Village.$kind in $games" >&2; exit 1; }
    cp -- "$games/Village.$kind" "$files/CosmosVillage-$version.$kind"
done

# What is new is told since the last release that was not a pre-release. The first has nothing before it
previous="$(gh release list --exclude-drafts --exclude-pre-releases --limit 1 --json tagName --jq '.[0].tagName // ""')"
if [[ -n "$previous" ]]; then options+=(--notes-start-tag "$previous"); fi

gh release create "$tag" "$files"/* --title "Cosmos Village $version" --generate-notes "${options[@]}" --notes-file - <<EOF
The village of [chat.gocosmos.org](https://chat.gocosmos.org/village/) on three consoles, as homebrew. Look around as a guest, or sign in with the account of the chat to meet the others.

### Downloads

| Console | File | Where it goes |
|---------|------|---------------|
| Nintendo Switch | \`CosmosVillage-$version.nro\` | In \`/switch/\` on the SD card, started from the Homebrew Menu |
| PS Vita | \`CosmosVillage-$version.vpk\` | Installed with VitaShell |
| Nintendo 3DS | \`CosmosVillage-$version.3dsx\` | In \`/3ds/\` on the SD card, started from the Homebrew Launcher |

A console that runs homebrew is needed. These games were played in emulators (Eden, Vita3K, Azahar). The 3DS one also ran on a New 3DS XL, **the two others not yet on a real console**. On a 3DS, the voices want \`/3ds/dspfirm.cdc\`, which DSP1 or the menu of Luma3DS writes. Once signed in, the account stays on the card until you sign out: do not lend the card before.

### Credits

- The pictures are [LimeZu](https://limezu.itch.io/)'s, from [Modern Interiors](https://limezu.itch.io/moderninteriors), [Modern Exteriors](https://limezu.itch.io/modernexteriors), [Modern Farm](https://limezu.itch.io/modernfarm) and [Modern User Interface](https://limezu.itch.io/modernuserinterface). They are in the games to play with, not to be taken out and handed on.
- The village comes from [Valour](https://github.com/Valour-Software/Valour), under the [GNU AGPL, version 3 or later](https://www.gnu.org/licenses/agpl-3.0.html), and so does this one. [Its source]($repository/tree/$tag).

EOF
