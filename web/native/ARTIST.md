# The artist: what draws the game on a console

The web village (`web/src`, C#) draws with `Canvas`, the words of the browser's CanvasRenderingContext2D. On the web that is
the browser's own. Here it is `Platform/Canvas.cs`: `Picture`, `Photo`, `Surface`, `Pixels`, and an abstract `Canvas` that
keeps the settings (save and restore, the transform) and leaves the drawing to who inherits it. `Platform/Stage.cs` has
`IArtist`: `PenFor(Surface)` and `Develop(Photo, png)`. **You write that artist, over SDL3's renderer.**

## What to write, all under `web/native/Artist/`

- `Sdl.cs`: the P/Invoke of what you use, and no more (`DllImport("SDL3")`, blittable types only, no delegate handed to
  native code: the Switch runtime refuses that). See `../../src/Village/Sdl.cs` of the first demo, which runs on a
  Switch and a Vita; do not change it.
- `SdlArtist.cs` (`public sealed class SdlArtist : IArtist`): made from an SDL_Renderer that the program of each console
  opens (`new SdlArtist(nint renderer, ...)`), with `Begin()` before a frame and `Show()` after it, and counters of the last
  frame: draw calls, triangles, target changes, textures made, bytes uploaded.
- `SdlCanvas.cs`: the `Canvas` of a surface. `Stage.Screen` is the screen itself or a target shown whole at `Show()`,
  as you find best. A surface becomes an SDL target texture when it is first drawn on.
- `Png.cs`: PNG to RGBA in C#, inflate included, no System.IO.Compression (the 3DS has none), 8 bits, all colour types,
  no interlacing. Safe on damaged files: an exception, never a read outside, a limit on the size.
- `Ttf.cs` and `Letters.cs`: text. A TrueType reader (cmap 4 and 12, glyf simple and compound, hmtx, kern or GPOS only if
  cheap) that fills outlines with good antialiasing, and an atlas of the glyphs in use by font, size and weight. Fonts are
  files given by the program: `sans-serif`, `system-ui` at any weight under 600 -> Liberation Sans Regular, from 600 -> Bold;
  "Fusion Pixel" -> that one, without antialiasing at its own sizes. Put the three TTF in `web/native/fonts/` with their
  licences (Liberation is under /usr/share/fonts, Fusion Pixel is `web/dist/fusion-pixel.woff2`: convert it, fontTools if
  python has it, else read the WOFF2 yourself in a script under `web/native/tools/`).
  A font that is not understood changes nothing, as in a browser: `"600 11px var(--font-family, sans-serif)"` is one of
  those (`Takes` in Canvas.cs is there for that). Letters no font has: a box, never an exception.
- `ArtistCheck/`: a project (net11.0, like `Desk/Desk.csproj`, importing `../common.props`) with your tests.

Do not change anything else: `Platform/`, `Desk/` and `web/src` are somebody else's, right now. If the contract is wrong for
you, do what works on your side and say it in the report.

## What the game asks of it, a frame (bench/calls.mjs, eight scenes)

200 to 1200 calls: `fillRect` up to 850 (rain, sparks: one pixel of the artwork each, many colours with alpha),
`drawImage` up to 180 (from one atlas of 1536 pixels, from surfaces of all sizes, some onto surfaces), `strokeRect` with a dash
17, paths 2 to 160 (arc, ellipse, arcTo, lineTo, fill, stroke, clip), text up to 110 lines, stroked under filled.

- Blends seen in frames: source-over, multiply (the light of the night, over everything), lighter, lighten, destination-in.
  Those are blend modes of the GPU (SDL_ComposeCustomBlendMode; lighten is a maximum: say what a renderer without it does).
  When pictures are prepared: copy, source-in, destination-out, screen, color, soft-light. The last two may go through the
  processor (read back, work out, upload): rare, and never in a frame.
- `imageSmoothingEnabled` false is nearest, true is linear. A large picture made much smaller with smoothing on must not
  shimmer: average it, as browsers do.
- Alpha: what is on a target texture is premultiplied, what comes from a file or from `putImageData` is not. Get this right
  everywhere, `getImageData` included.
- `putImageData` and `getImageData` take no transform, no clip, no alpha, no blend.
- Clip: rectangles by SDL's clip rectangle, any other path by whatever is right and cheap (the ghosts clip to a stack of
  rectangles, the avatars to a circle, the cinema to a shape).
- Paths: fill by nonzero or evenodd, antialiased edges (a rim of one pixel that fades is fine), curves cut finely enough
  for their size on the screen. `strokeRect` and lines with a dash, joins (miter, round), caps (butt, round).
- Colours: `#rgb`, `#rrggbb`, `#rrggbbaa`, `rgb()`, `rgba()`, `hsl()`, `hsla()`, `transparent`, the names in use
  (grep `FillStyle`, `StrokeStyle` in `web/src`). Parsed once each: keep them in a table, with a limit.

## What it runs on

A Switch (Tegra X1, SDL's opengles2 renderer), then a Vita (GXM) and a 3DS (citro3d behind the same functions: textures of
at most 1024, powers of two). 60 frames a second on a processor some ten times slower than this one. So:

- **Nothing is allocated in a frame once it runs**: no garbage, no closure, no string. Vertices, indices, path points in
  buffers kept from one frame to the next. Prove it: `GC.GetAllocatedBytesForCurrentThread()` before and after replaying frames.
- **Few draw calls**: gather whatever shares a texture, a blend, a clip and a target, coloured rectangles included: a white
  pixel in each atlas, or one texture for small surfaces, lets rectangles and pictures go in one call. Order is
  sacred: what overlaps is drawn in the order it was asked.
- Changing the target costs a lot on these machines: do not go back and forth when the order allows it.
- `Textures.Most` (2048 by default, 1024 on a 3DS): a picture larger than that is cut into parts, without a seam.

## How to know it is right

Compare with a browser, not by eye. `web/bench/browser.mjs` drives a Chromium without a window, `web/bench/calls.mjs` shows how
to stand between the page and its canvases. Two kinds of tests:

1. **Small drawings**, a page each: every function, every blend, clip, smoothing, transform, text; the same calls played in
   Chromium (`gpu: false`) and by the artist, both read back, compared pixel by pixel. For what no two
   rasterisers do alike (the rim of a curve, letters) say how far apart they may be, per test, and why. Whole rectangles and pictures
   drawn at whole pixels must be **exact** (one level of rounding allowed under alpha).
2. **Tapes of the real game**: a page that writes down every call to every canvas (surfaces, settings and pictures included) for
   some frames of the eight scenes of `web/bench/scenes.mjs`, played by the artist through the public `Canvas` contract;
   the main canvas of the last frame is compared with the browser's. Leave text out of the strict part. Report the share of
   pixels further apart than 2, 8 and 32 levels, and look at the pictures with your own eyes.

SDL for this PC: build `kit/sdl3-switch-src` (3.4.0) as a shared library into `kit/sdl3-linux` (shared on, tests and
examples off), with `scripts/box.sh` as `scripts/build-sdl3-switch.sh` does. Run without a window: `SDL_VIDEO_DRIVER=offscreen` with
the `opengles2` renderer (Mesa: `__EGL_VENDOR_LIBRARY_FILENAMES=/usr/share/glvnd/egl_vendor.d/50_mesa.json LIBGL_ALWAYS_SOFTWARE=1`),
and also with SDL's `software` renderer if that one works. **Never open a window: unset DISPLAY and WAYLAND_DISPLAY.**

## Style

C#, latest version, `namespace Village;`, nullable on, explicit types, braces always, private fields `_x`, statics `s_x`,
constants PascalCase, no `var`, no LINQ. Comments in plain English that say why, short. No third-party code: write it. Files of
500 lines at most. Commands: short ones, one or two at a time; scripts go in files. If a command is blocked, stop
there, do not go around it, and say it in the report. Do not use git: somebody else commits. The disk has 18 GB left: build
directories stay small, and what is temporary goes away at the end.

## Report, short

Files and their lines; the public API (exact signatures) and how a program uses it, in ten lines; the tests with their numbers,
the worst cases named; draw calls, triangles, target changes and time per frame of the eight tapes; bytes allocated per frame;
what is not done or not like the browser; how to run it all again.
