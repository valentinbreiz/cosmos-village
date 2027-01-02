# The web page of the village

The whole client of the web village (`host.js`, `engine/`, every module, `login.js`) written in C# and translated to
JavaScript by Transpose: the game itself is in `../game`, shared with the consoles, and here is what only a page has. No WebAssembly. A port of `CosmosVps` at the commit in `reference/COMMIT`: what changed on the
site since is not here.

- `src/`: the C# of the page, and `Village.csproj`, which takes `../game` with it. `Platform/` is the browser for the game, under the names
  the consoles have too; `Browser/` what only a page asks of it (`Elements`, `Events`, `Media`, `Screen`): no other file declares one of
  those. `Page/` has the views of the game's parts that are HTML, `PagePanels` (a canvas for those the game draws itself), the chat and `Host`, which puts them together. `dist/`: the built page. `reference/dist/`: the page of the site, which everything is compared with.
- `PORTING.md`: the rules it was ported by, and what costs time in the JavaScript Transpose writes.
- `tests/<part>/`: the tests of each part, each against the JavaScript of the site. `check.sh` builds and runs all those in Node.

## Build

    ./check.sh                                 # out.js, then the reel and every test in Node: under a minute
    ./pack.sh out.js dist
    node bench/look.mjs dist look.png          # a guest, in a browser without a window

`dist/` holds the pictures of LimeZu: not to be published by itself.

## Online

https://chat.gocosmos.org/village/ since 2027-01-01, in place of the JavaScript (`/village/v2/`, where it was for a day, leads there). The site's
repository (`CosmosVps`) serves it from `caddy/village`: only what `site.sh` writes there is ours, the pictures, the scene and the live server are its own.
A new version, from a worktree of its `origin/main`, once `src` and `../game` are committed and the tests pass (a push deploys):

    ./build.sh src out.js && ./site.sh out.js WORKTREE/caddy/village

Tried in the lab of the site (real Synapse, `live.py` and Caddy), a member on each page: they meet, talk, claim, build, paint, furnish, pick up.
The bag and build mode are the game's own since: on a canvas, and compared with the site's by what they say and do (`tests/shown.mjs`), not by how they look.
So is what one has at hand, a bar with a mouse and a corner with a finger: the JavaScript never had the pockets, and `tests/things/hand.test.mjs` says what is right.
The chat of the page is still HTML, over the rules the consoles have too (`ChatKeeper`). The panel the consoles have for it is in the bundle for `tests/panels/talk.test.mjs`, and no page makes one.
So are those of a piece, an animal and a parcel, and what one button does with what is beside one: `tests/panels/beside.test.mjs`.
`tests/page/member.test.mjs` can show a few different canvases around "closed 5": so does the JavaScript against itself.

## Compare with the JavaScript

    BUNDLE=$PWD/out.js node tests/world/sky.test.mjs                                    # one part, in Node
    node tests/mutants.mjs                                                              # can they fail? 314 small changes, one at a time
    node tests/page/guest.test.mjs                                                      # the page (dist), as a guest
    node tests/page/member.test.mjs                                                     # as a member, invented servers: 6 minutes
    node tests/login.browser.mjs reference/dist dist                                    # login.html
    node bench/pixels.mjs reference/dist dist                                           # 320 pictures of 8 scenes
    node bench/bench.mjs js=reference/dist cs=dist                                      # times, Chromium (SLOW=6)
    node bench/wolf.mjs js=reference/dist cs=dist                                       # times, LibreWolf
    node bench/profile.mjs dist "fair day"                                              # where the time goes

## Not done

- Never tried with the real YouTube player, nor by a member signed in on the site itself.
- On a console: `../consoles/README.md`. The Switch, the Vita and the 3DS run `../game` (in emulators), with all of what one does but the music, the films and the arcade (`../README.md`).
- The bundle carries the library of Transpose, unminified.
