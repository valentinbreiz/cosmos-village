# The village on a console

The same game as the web (`../game`, C#), compiled by NativeAOT. `Platform/` stands for the browser, `Artist/` draws with SDL3 what
a canvas would, `Program/` is the program (window, gamepad, fingers, sky, meter), `switch/`, `vita/` and `3ds/` what only that one
has. In each: `Village/` is the game, `Check/` plays the reel without a picture, `Drawings/` the drawings of `ArtistCheck/`.
`Wire/` is the network, in C. `Desk/` is the game on this PC, for the tests. `runtime/` checks .NET itself.

    ../scripts/setup.sh switch vita 3ds             # once, in a new clone: the toolchains, SDL for each, the pictures and the maps
    tests/reel.sh ../web/out.js                     # 2427 steps, the same line by line as the site
    make-literals.py                                # after a change of an [ObjectLiteral] class: writes Platform/Literals.g.cs
    switch/publish.sh                               # ../out/switch/Village.nro
    switch/publish.sh Check                         # ../out/switch-check: the reel and the bench, on the Switch, without a picture
    START="1 26 14 21 0 1" ../scripts/run-eden.sh ../out/switch/Village.nro 60 wait:5 shot:door hold:Up:4 shot:inside
    ../scripts/setup.sh switch                      # once: SDL 3.4.0 with ../tools/sdl3-switch.patch, in ../kit/sdl3-switch
    ../scripts/build-sdl3-vita.sh                   # once: SDL 3.4.12 with ../tools/sdl3-vita.patch, in ../kit/sdl3-vita-gxm
    vita/publish.sh                                 # ../out/vita/Village.vpk
    vita/publish.sh Check                           # ../out/vita-check: the reel on the Vita
    vita/publish.sh Drawings                        # ../out/vita-drawings: the drawings of ArtistCheck on the Vita, through SDL's renderer there
    START="1 26 14 21 0 1" ../scripts/run-vita3k.sh ../out/vita/Village.vpk 60 wait:5 shot:door hold:Up:4 shot:inside
    3ds/publish.sh                                  # ../out/3ds/Village.3dsx
    3ds/publish.sh Drawings                         # ../out/3ds-drawings: the drawings of ArtistCheck on the 3DS, through 3ds/sdl.c
    LINEAR_MIB=4 3ds/publish.sh Check               # ../out/3ds-check: the reel on the 3DS (it needs the memory of the pictures)
    START="1 26 14 21 0 0.5" ../scripts/run-azahar.sh ../out/3ds/Village.3dsx 60 wait:5 shot:door hold:Up:4 shot:inside
    Wire/build.sh linux switch vita 3ds             # ../out/wire/*/libwire.a; publish.sh does it when it is needed
    tests/net.sh OPENSSL                            # the network on this PC, against invented servers (OpenSSL 3.4 or later)
    Cost/scenes.sh 20                               # instructions a frame, by method, in five scenes (6 minutes)
    ArtistCheck/check.sh drawings|tapes|text|png|jpeg|habits # the artist against Chromium; MOST=512: as the 3DS keeps pictures

In Azahar the steps are the keys of its own map: `s` is B (sprint), `z` X (bag, build, chat), `x` Y (what is beside one), `q` and `w` L and R, `t` and `g` the cross, `n` Select (account), `m` Start.

START is MAP X Y HOUR WEATHER ZOOM (0 fair, 1 rain, 2 storm). With it the game keeps its log, a METER line every 300 frames.

The .nro, the .vpk and the .3dsx hold the pictures of LimeZu: they go out in a release, with the credit (`../scripts/release.sh`). Not one made with `LAB`.

## The network

One signs in with the account of the chat: X on a Switch and a 3DS, Triangle on a Vita, then the keyboard of the panel
(`Program/AccountPanel.cs`). A member opens it with - or Select, to sign out. One writes with the stick or a finger. Then the others are there, with their names and pictures, and the village is as
members made it: furniture, houses, paint, things on the ground. Without an account one is a guest, and without a network alone.

- The way in is the page's (`../game/Net`): the site names the homeserver, the homeserver takes the password and gives a token, and the
  site's live server gets an OpenID token alone, that opens nothing. The password is not kept, nor written in a log.
- **The token is kept in the clear on the card**, as a browser keeps it: `/switch/village-account.json`, `ux0:/data/village-account.json`,
  `/village-account.json`. Whoever has the card has the account until one signs out, which ends the token on the homeserver too.
- `Wire/wire.c` has the connections, on a thread of its own: mbedTLS 3.6.8 over the sockets of the console, because .NET's own do not
  link on a 3DS. TLS 1.2. Certificates are always checked, against `Wire/roots.pem` alone (Let's Encrypt): **another authority behind
  the site wants a new package**. A console whose date is wrong is told so.
- `Platform/Net` stands for `fetch` and `WebSocket` over it. No redirection is followed.
- `Program/Together.cs` is the account of this console: in, out, again. The rest is the page's too: `../game/Play/Company.cs` has the
  player and the connection, `../game/Net/Neighbours.cs` puts what the server says in the game.
- One account is in the village once: signing in here moves it away from the page, and the other way round.

A lab of the village on this PC, in the emulators, which have no network: `tests/lab.sh OPENSSL SITE_PORT HOME_PORT` stays running, then

    LAB=$PWD/../out/lab switch/publish.sh           # a package for that lab: publish again without LAB afterwards
    LAB=../out/lab START="1 26 26 14 0 1" ../scripts/run-eden.sh ../out/switch/Village.nro 150 wait:4 $(tests/keys.py eden NAME PASSWORD) wait:7 shot:in

Checked so on 2026-12-31, on the three, against a Synapse and the live server of the site: signing in with the pad, seeing a second
member and being seen, a door, a cut of the network and the way back, the account kept from one evening to the next, signing out.
The real site was asked only what it tells anybody, and whether it takes the origin the consoles send: it does. **Nobody signed in to it
from a console yet.**

## The bag

A member has it: X on a Switch and a 3DS, Triangle on a Vita. A (Circle) picks up what is at hand, or uses what is in it. In the bag the
stick goes from part to part, A chooses, and again does what the thing is for. The panel is the game's own (`../game/Play/BagPanel.cs`);
here are only `Program/PanelScreen.cs`, which gives it a sheet and the buttons, and `Program/HandBar.cs`.

At the foot of the screen a bar has five things at hand, as on the page. L and R take the one before or the next in the hand, while one
walks: pressed faster than the server answers, the last one is asked for and not those between. Beside them is what X opens: the panel one
had last, the bag, build mode or the chat. On a Switch and a Vita a finger on the bar does the same, and on what is in the hand, uses it.
A guest has no bar: L and R change the hour, - or Select the weather.

Over the bar are the hearts and the food, as on the page. On an empty stomach one no longer sprints, and without a heart one is a ghost
until one eats: before 2027-01-02 the consoles showed nothing of it and did not do it either. What to do about it, and the skills, are on a
fourth panel, You (`../game/Play/YouPanel.cs`), which a finger on the hearts opens too. What is said for a moment at the top is put on as
many rows as it takes.

Played so on 2027-01-02 on the three, in emulators, against the live server of the site with an invented homeserver: things changed and used,
five times in all, in one walk without a stop, and on the Switch and the Vita a place of the bar touched on the way. The 3DS stays at 60 frames a second.

Played so on 2026-12-31 on the three, in emulators, against the live server of the site in a lab: picking up, holding, eating, laying down, and
the server had it all. 110 times open and closed on the 3DS: no picture memory lost, 0.8 MB of 16 less for the runtime.

## What is beside one

There is no pointer to choose a thing with, so one button does something with the nearest: Y on a Switch and a 3DS, Square on a Vita. The line
over the bar says what: `Sit (Y)`, `Toss a coin (Y)`, `Cat (Y)`, `Parcel 7 (Y)`. What one went to last counts as nearer, so that one turns to
what one means (`../game/Play/Around.cs`). One may press it while one walks: on a panel that opens then, the stick counts once it was let go of.

- **Furniture**: it is used at once, without a panel. On a Switch and a Vita a finger on it opens one, with Move and Delete too. What one carries
  goes with the stick, as in build mode.
- **An animal**: what one may do with it, to feed it first. What it likes is taken from the bag.
- **The sign of a parcel, or of the house on it**: to claim it, to go in, to take the house down, to give it back. These two are asked twice, and
  one is on Cancel then: pressing twice does nothing.

Those three panels are in `../game/Play/Boxes.cs`. A guest may sit, and read the signs.

Played so on 2027-01-02 on the three, in emulators, against the live server of the site with an invented homeserver: sat down on the way and
stood up, a parcel claimed and kept, a cat fed, and on the Switch and the Vita a bench chosen with a finger and put elsewhere.

## Build mode

L and R go from the bag to it and back. A piece, a tool, a ground or a wall is chosen on the panel, which then leaves the screen to the map:
the stick points there from tile to tile (`../game/Play/Aim.cs`), A puts, takes or removes, and paints while it is held; Y goes by quarters
of a tile, or paints a rectangle; L and R are the zoom; B goes back to the panel, X closes all of it. The rules and the panel are the game's
own (`Builder`, `BuildPanel`): here are only the buttons (`Program/Play.cs`) and the line of what one does next (`Program/Caption.cs`).

Played so on 2026-12-31 on the three, in emulators, against the live server of the site in a lab: a house on one's parcel (Switch), a piece put then
moved, walls, a ground, and the server had it all. On the 3DS 57 to 59 frames a second meanwhile, 0.2 s when the ground is composed
anew, no memory less after 200 times open and closed. It found two things that were not of build mode:

- The engine left the picture of the ground to the garbage collector when it made another. It is as large as the map: on the Vita, somebody
  painting was enough for the game to stop, out of memory. It goes at once now, and a texture that finds no room has those of the pictures
  nobody has any more go first (`SdlArtist.MakeRoom`).
- A dashed line around the whole map cost a 3DS 13 ms a frame, all of it out of sight: such dashes are passed over (`Nib.Dash`).

## The chat and the voices

The third panel, after the bag and build mode with L and R: what is said in the room of the map one is on, the same room as on the page and in the
chat. A on the line at its foot opens a keyboard (`Program/WritePanel.cs`), Start or its last key sends. The stick goes up from line to
line. With the panel closed, what others say is written over the map for twelve seconds, and above their heads as on the page.

- The rules are the page's (`../game/Play/ChatKeeper.cs`, `../game/Net/Rooms.cs`), the panel is the game's own (`../game/Play/ChatPanel.cs`).
- What is said is read aloud, each in their voice: the live server makes it and sends a wav (`../game/People/Speech.cs`). "Read aloud" on the
  panel turns it off, for good. Unlike a browser, a console waits for no press before the first one.
- `Platform/Loudspeaker.cs` stands for the browser's mixer, `Program/SdlSounds.cs` plays: SDL on the Switch and the Vita, the DSP through
  `3ds/sdl.c` on the 3DS.
- **A 3DS wants `/3ds/dspfirm.cdc` on its card**, the program of its DSP, which is Nintendo's and not to be given with the game: DSP1 or the menu
  of Luma3DS writes it. Without it the button says "No sound", and the chat is there all the same.
- Pictures are shown small, eight kept at a time. A film is its words alone. An address is not to be opened.

`SOUND=1` before `scripts/run-*.sh` writes what the emulator plays in `sound.raw` of the run, and never on the speakers;
`tools/heard.py --like VOICE.wav sound.raw` says when there is a sound in it, and where that voice is.

Played so on 2026-12-31 on the three, in emulators, against the servers of the site in a lab: lines both ways, pictures, and both voices found in
what the emulator played, by the shape of their loudness (0.99 on the Switch and the Vita, 0.88 and 0.96 on the 3DS, where Azahar was some 3%
slow). Nobody listened to them. On the 3DS 44 voices in a row while the panel opened and closed: 55 to 60 frames a second
after the first seconds (53), and no memory less from there on.
A voice that comes costs it one long frame: 50 ms, and up to 300 when memory is collected in it.

## Not there yet

- The music and the films. And the arcade: one is seen playing it, and there is no game on the screen.
- Moving and deleting a piece want a finger, or build mode: on a 3DS, build mode.
- Looking for a piece by its name: with a stick, by its kind alone.
- No real Switch or Vita ran it. A New 3DS XL did (v1.0.0), of which there are photographs and no measures. The fingers were tried one at a time, with a mouse, in the emulators of the Switch and the Vita.
- 7 to 125 KB are allocated a frame by the common code.

## The 3DS

SDL3 draws with the processor alone there: `3ds/sdl.c` answers the SDL functions the artist calls with citro3d. An old 3DS gives a
program 64 MB, and its GPU draws on 6 MB of its own. So `Textures.KeepsLittle`: the artwork stays folded by squares of 8 pixels
(`Artist/Stock.cs`), large surfaces stay as what they were painted with (`Recipe.cs`), and only the parts in use are pixels
(`Store.cs`). A target that finds no room among the 6 MB sends the oldest one out to the common memory.

**The GPU counts the places it draws at from 0 to 1023.** What ends at 1024 ends at 0 for it, and is not drawn at all. The page of the grounds
was 1024 wide: on a real 3DS, v1.0.0 left the last tile of some parts of a floor unpainted, and showed what the memory held before, in strips
124 pixels high that changed with the zoom. `3ds/sdl.c` refuses a target over 512 now, and the grounds have two pages of 512. Azahar draws such a
strip right, but for its own renderer since 2128.0-alpha: `RENDERER=0 FAST=1 ../scripts/run-azahar.sh` showed it, in every interior.

Checked in Azahar on 2026-12-31, as an old 3DS with 64 MB:

- The reel: 2427 steps, 0 that differ. The drawings: 128 (two were added since), 0 wrong, with Azahar's Vulkan. Its OpenGL gets three wrong (lighten): where
  the driver has no `blend_minmax_factor` it imitates GPU_BLEND_MAX, and a square of light is around the player at night.
- Played for 40 seconds, walking, sprinting, zooming, through rain, storm and the hours: 54 to 60 frames a second. 16 MB of the system's memory free.
- What still shows: a collection of all the memory, 0.17 s, about once in that time (`CollectsAtDoors` does one where a place opens
  anyway); 45 to 90 ms when a building or its lit windows come for the first time; 0.2 to 0.35 s at a door.
- Azahar counts the cycles of the processor and leaves out the misses of its cache and the time of the GPU: 7 to 14 ms a frame for the
  game are the least a real one takes. **An old 3DS may well be under 60.** No New 3DS was measured either (`NEW=1`).
- GCgen0size: 4 MB. 8 gave fewer collections and no fewer long ones. `GCLatencyMode.LowLatency` makes them 80 in 300 frames for 5.
- The hour of the real sky is wrong: a 3DS keeps the local time without a zone. `Sky.SetClock` wants the server's.
- The atlas is folded when the program is built (`ArtistCheck fold`): to unpack that PNG took the 3DS four seconds.
- `../tools/profile-3ds.py` and `report-3ds.py` say which methods the time goes to (`PROFILE` of run-azahar.sh).

## The Vita

- SDL's renderer there took no blend of one's own (the lights of the night need some), read no target back, forgot the clip when it
  changed target and had room for 2 MB of vertices a picture (the first one of the game takes about 5). The patch adds those, and
  one memory for the depth of all targets in the place of one for each: some 50 MB less.
- Memory, as Vita3K counts it: 105 to 138 MB free of the processor's while one plays, 70 MB of textures of the 112 of the GPU.
- Speed: an emulator has the speed of the PC. `Cost/` counts what the game does before SDL has the frame, in x64 instructions:
  square at night 1.4 million, storm 1.9, seen from afar 2.8, castle 1.7, club 0.4. A guess, not a measure: a Cortex-A9 at 444 MHz
  spends some 2.6 cycles for each, so 60 frames a second up to about 2.8 million. A tool after the zoom (`"1 26 22 13 0 1 Erase"`) begins
  in build mode.
- Vita3K gives the pixels of a surface only from the second time they are asked for. `vita/Drawings` asks twice.

## SDL3 on each

- Switch: devkitPro's branch `switch-sdl-3.4`, version 3.4.0, at the commit `../scripts/build-sdl3-switch.sh` names. It has no release. It never told of a finger:
  `../tools/sdl3-switch.patch` is for that.
  Eden writes `Invalid insn` for Mesa's shaders and draws them right.
- Vita: SDL 3.4.12 with the patch above. 3DS: none, `3ds/sdl.c`.
