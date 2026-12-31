# The village on a console

The same game as the web (`../src`, C#), compiled by NativeAOT. `common.txt` lists what is shared: the engine, the world, the
people, the things. `Platform/` stands for the browser, `Artist/` draws with SDL3 what a canvas would, `Game/` is the program
(window, gamepad, fingers, sky, meter), `Switch/` what only a Switch has.

    tests/reel.sh ../out.js                         # 2427 steps, the same line by line as the site
    make-literals.py                                # after a change of an [ObjectLiteral] class: writes Platform/Literals.g.cs
    publish-switch.sh Switch                        # ../../out/Switch/Village.nro
    publish-switch.sh SwitchCheck                   # the reel and the bench, on the Switch, without a picture
    START="1 26 14 21 0 1" ../../scripts/run-eden.sh ../../out/Switch/Village.nro 60 wait:5 shot:door hold:Up:4 shot:inside
    ArtistCheck/check.sh drawings|tapes|text|png|habits      # the artist against Chromium

START is MAP X Y HOUR WEATHER ZOOM (0 fair, 1 rain, 2 storm). With it the game keeps its log, a METER line every 300 frames.

The .nro holds the pictures of LimeZu: not to be published.

## Not there yet

- Sound, the network (chat, other players), the panels of the page (bag, palette, places).
- Vita and 3DS still run the first demo (`../../src/Village`). `ARTIST.md` and the report of the artist say what they need: SDL's
  Vita renderer refuses custom blends, the 3DS wants textures of 1024 at most.
- Nothing ran on a real console. The fingers are written, not tried.
- 30 to 200 KB are allocated a frame by the common code.
