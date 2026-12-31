# The village on a console

The same game as the web (`../src`, C#), compiled by NativeAOT. `common.txt` lists what is shared: the engine, the world, the
people, the things. `Platform/` stands for the browser, `Artist/` draws with SDL3 what a canvas would, `Game/` is the program
(window, gamepad, fingers, sky, meter), `Switch/` and `Vita/` what only that one has.

    tests/reel.sh ../out.js                         # 2427 steps, the same line by line as the site
    make-literals.py                                # after a change of an [ObjectLiteral] class: writes Platform/Literals.g.cs
    publish-switch.sh Switch                        # ../../out/Switch/Village.nro
    publish-switch.sh SwitchCheck                   # the reel and the bench, on the Switch, without a picture
    START="1 26 14 21 0 1" ../../scripts/run-eden.sh ../../out/Switch/Village.nro 60 wait:5 shot:door hold:Up:4 shot:inside
    ../../scripts/build-sdl3-vita.sh                # once: SDL 3.4.12 with ../../tools/sdl3-vita.patch, in ../../kit/sdl3-vita-gxm
    publish-vita.sh Vita                            # ../../out/Vita/Village.vpk
    publish-vita.sh VitaCheck                       # the reel on the Vita
    publish-vita.sh VitaArtist                      # the drawings of ArtistCheck on the Vita, through SDL's renderer there
    START="1 26 14 21 0 1" ../../scripts/run-vita3k.sh ../../out/Vita/Village.vpk 60 wait:5 shot:door hold:Up:4 shot:inside
    Cost/scenes.sh 20                               # instructions a frame, by method, in five scenes (6 minutes)
    ArtistCheck/check.sh drawings|tapes|text|png|habits      # the artist against Chromium

START is MAP X Y HOUR WEATHER ZOOM (0 fair, 1 rain, 2 storm). With it the game keeps its log, a METER line every 300 frames.

The .nro and the .vpk hold the pictures of LimeZu: not to be published.

## Not there yet

- Sound, the network (chat, other players), the panels of the page (bag, palette, places).
- The 3DS still runs the first demo (`../../src/Village`): it wants textures of 1024 at most, and has no SDL renderer that draws with its GPU.
- Nothing ran on a real console. The fingers are written, not tried.
- 7 to 125 KB are allocated a frame by the common code.

## The Vita

- SDL's renderer there took no blend of one's own (the lights of the night need some), read no target back, forgot the clip when it
  changed target and had room for 2 MB of vertices a picture (the first one of the game takes about 5). The patch adds those, and
  one memory for the depth of all targets in the place of one for each: some 50 MB less.
- Memory, as Vita3K counts it: 105 to 138 MB free of the processor's while one plays, 88 MB of textures of the 112 of the GPU.
- Speed: an emulator has the speed of the PC. `Cost/` counts what the game does before SDL has the frame, in x64 instructions:
  square at night 1.4 million, storm 1.9, seen from afar 2.8, castle 1.7, club 0.4. A guess, not a measure: a Cortex-A9 at 444 MHz
  spends some 2.6 cycles for each, so 60 frames a second up to about 2.8 million.
- Vita3K gives the pixels of a surface only from the second time they are asked for. VitaArtist asks twice.
