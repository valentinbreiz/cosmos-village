# The web village in C#

The whole client of the web village (`host.js`, `engine/`, every module, `login.js`) written in C# and translated to
JavaScript by Transpose. No WebAssembly. A port of `CosmosVps` at the commit in `reference/COMMIT`: what changed on the
site since is not here.

- `src/`: the C#. `dist/`: the built page. `reference/dist/`: the page of the site, which everything is compared with.
- `PORTING.md`: the rules, and what costs time in the JavaScript Transpose writes.
- `work/<part>/tests/`: the tests of each part. `work/*/src` are the copies the parts were written in: old, do not edit.

## Build

    ./build.sh src out.js && ./pack.sh out.js dist
    node bench/look.mjs dist look.png          # a guest, in a browser without a window

`dist/` holds the pictures of LimeZu: not to be published by itself.

## Compare with the JavaScript

    BUNDLE=$PWD/out.js node work/world/tests/sky.test.mjs                               # one part, in Node
    JS=$PWD/reference/dist CS=$PWD/dist node work/page/tests/guest.test.mjs             # the page, as a guest
    CS=$PWD/dist node work/page/tests/member.test.mjs                                   # as a member, invented servers
    node tests/login.browser.mjs reference/dist dist                                    # login.html
    node bench/pixels.mjs reference/dist dist                                           # 320 pictures of 8 scenes
    node bench/bench.mjs js=reference/dist cs=dist                                      # times, Chromium (SLOW=6)
    node bench/wolf.mjs js=reference/dist cs=dist                                       # times, LibreWolf
    node bench/profile.mjs dist "fair day"                                              # where the time goes

## Not done

- Nothing ran against the real servers (Matrix, `live.py`), nor with the real YouTube player.
- On a console: `native/README.md`. The Switch runs this source (in an emulator); the Vita and the 3DS still run `../src/Village`, the first demo.
- The bundle carries the library of Transpose, unminified.
