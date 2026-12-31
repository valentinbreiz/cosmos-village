# The village on a console

The same game as the web (`../src`, C#), compiled by NativeAOT. `common.txt` lists what is shared: the engine, the world, the
people, the things. `Platform/` stands for the browser, `Artist/` draws with SDL3 what a canvas would, `Game/` is the program
(window, gamepad, fingers, sky, meter), `Switch/`, `Vita/` and `Ctr/` (the 3DS) what only that one has.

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
    publish-3ds.sh Ctr                              # ../../out/Ctr/Village.3dsx
    publish-3ds.sh CtrArtist                        # the drawings of ArtistCheck on the 3DS, through Ctr/sdl.c
    LINEAR_MIB=4 publish-3ds.sh CtrCheck            # the reel on the 3DS (it needs the memory of the pictures)
    START="1 26 14 21 0 0.5" ../../scripts/run-azahar.sh ../../out/Ctr/Village.3dsx 60 wait:5 shot:door hold:Up:4 shot:inside
    Cost/scenes.sh 20                               # instructions a frame, by method, in five scenes (6 minutes)
    ArtistCheck/check.sh drawings|tapes|text|png|habits      # the artist against Chromium; MOST=512: as the 3DS keeps pictures

In Azahar the steps are the keys of its own map: `s` is B (sprint), `z` X (weather), `x` Y, `q` and `w` L and R, `t` and `g` the cross, `n` Select, `m` Start.

START is MAP X Y HOUR WEATHER ZOOM (0 fair, 1 rain, 2 storm). With it the game keeps its log, a METER line every 300 frames.

The .nro, the .vpk and the .3dsx hold the pictures of LimeZu: not to be published.

## Not there yet

- Sound, the network (chat, other players), the panels of the page (bag, palette, places).
- Nothing ran on a real console. The fingers are written, not tried.
- 7 to 125 KB are allocated a frame by the common code.

## The 3DS

SDL3 draws with the processor alone there: `Ctr/sdl.c` answers the SDL functions the artist calls with citro3d. An old 3DS gives a
program 64 MB, and its GPU draws on 6 MB of its own. So `Textures.KeepsLittle`: the artwork stays folded by squares of 8 pixels
(`Artist/Stock.cs`), large surfaces stay as what they were painted with (`Recipe.cs`), and only the parts in use are pixels
(`Store.cs`). A target that finds no room among the 6 MB sends the oldest one out to the common memory.

Checked in Azahar on 2026-12-31, as an old 3DS with 64 MB:

- The reel: 2427 steps, 0 that differ. The drawings: 128, 0 wrong, with Azahar's Vulkan. Its OpenGL gets three wrong (lighten): where
  the driver has no `blend_minmax_factor` it imitates GPU_BLEND_MAX, and a square of light is around the player at night.
- Played for 40 seconds, walking, sprinting, zooming, through rain, storm and the hours: 54 to 60 frames a second. 16 MB of the system's memory free.
- What still shows: a collection of all the memory, 0.17 s, about once in that time (`CollectsAtDoors` does one where a place opens
  anyway); 45 to 90 ms when a building or its lit windows come for the first time; 0.2 to 0.35 s at a door.
- Azahar counts the cycles of the processor and leaves out the misses of its cache and the time of the GPU: 7 to 14 ms a frame for the
  game are the least a real one takes. **An old 3DS may well be under 60.** No New 3DS was tried either (`NEW=1`).
- GCgen0size: 4 MB. 8 gave fewer collections and no fewer long ones. `GCLatencyMode.LowLatency` makes them 80 in 300 frames for 5.
- The hour of the real sky is wrong: a 3DS keeps the local time without a zone. `Sky.SetClock` wants the server's.
- The atlas is folded when the program is built (`ArtistCheck fold`): to unpack that PNG took the 3DS four seconds.
- `../../tools/profile-3ds.py` and `report-3ds.py` say which methods the time goes to (`PROFILE` of run-azahar.sh).

## The Vita

- SDL's renderer there took no blend of one's own (the lights of the night need some), read no target back, forgot the clip when it
  changed target and had room for 2 MB of vertices a picture (the first one of the game takes about 5). The patch adds those, and
  one memory for the depth of all targets in the place of one for each: some 50 MB less.
- Memory, as Vita3K counts it: 105 to 138 MB free of the processor's while one plays, 88 MB of textures of the 112 of the GPU.
- Speed: an emulator has the speed of the PC. `Cost/` counts what the game does before SDL has the frame, in x64 instructions:
  square at night 1.4 million, storm 1.9, seen from afar 2.8, castle 1.7, club 0.4. A guess, not a measure: a Cortex-A9 at 444 MHz
  spends some 2.6 cycles for each, so 60 frames a second up to about 2.8 million.
- Vita3K gives the pixels of a surface only from the second time they are asked for. VitaArtist asks twice.
