# The Cosmos village

One game in C#, for the browser, the Switch, the PS Vita and the 3DS. The page is online at
<https://chat.gocosmos.org/village/v2/>. The consoles run it in emulators: nothing here ran on a real one yet.

| Directory | What it holds |
| --- | --- |
| `game/` | The game, the same files for every version: engine, maps, collisions, sky, weather, people, animals, things, houses, the account and the other players, and in `Play` the rules of all one does |
| `web/` | What the web page alone has: the browser (`src/Platform`, `src/Browser`), how the panels look (`src/Page`), the chat, the sound. Its tests too |
| `consoles/` | What the consoles share: SDL3 in place of the browser's canvas (`Artist`, `Platform`), the program with its window and gamepad (`Program`), the encrypted connections (`Wire`) |
| `consoles/switch/`, `vita/`, `3ds/` | What only that console has |
| `consoles/runtime/` | Checks of .NET itself on each console, without the game |
| `scripts/`, `tools/` | The sandbox, the emulators, how SDL3 is built |

Transpose translates `game/` and `web/src/` to JavaScript (no WebAssembly). NativeAOT compiles `game/` and `consoles/` to machine code.

**A rule of the game is in `game/`, how it looks is not.** `game/` knows nothing of a browser nor of a console: it sees `Canvas`,
`Rows`, `Js`..., which `web/src/Platform` and `consoles/Platform` each write their own way, under the same names.

## How the game is put together

`game/Play/Game.cs` is the game as it is played. The engine and the live server tell it what happens, and it hands that to the part
it is for. A part has its rules in a class, and an interface for whatever shows it:

| Part | Rules, in `game/Play` | Interface | On the page, in `web/src/Page` |
| --- | --- | --- | --- |
| A piece of furniture one chose | `Handling` | `IPieceView` | `PieceBox` |
| Build mode | `Builder` | `IBuildView` | `BuildPanel` |
| The bag | `BagKeeper` | `IBagView` | `BagPanel` |
| Hearts, food, skills | `BodyKeeper` | `IBodyView` | `BodyPanel` |
| An animal | `Meeting` | `IMeetingView` | `MeetingBox` |
| A building, a parcel | `PlaceCard` | `IPlaceView` | `PlacePanel` |

`Company` has the player and the connection to the others, `Rights` what one may change and where, `Walker` the way to something,
`Refusals` the words for each no of the server, `../Net/Questions.cs` what is asked of it, `../Net/Neighbours.cs` the village as its
members make it. `Host` (the page) and `Play` (the consoles) make a `Game`, give it their views (`GameViews`), and hear its events
for the rest of what they draw.

**To add something to the game**: its rules in a class of `game/Play` with an interface for its view, made in `Game.Start` when
there is a view for it. Then the view, on the page. The consoles compile it at once, and have it the day somebody writes theirs.
**To give a console what the page has already**: write that view in `consoles/Program`, and put it in the `GameViews` of `Play`.

What is still the page's alone, rules and all: the chat of a room, the voices, the music and the film (YouTube), the arcade.

## Build

```bash
web/build.sh web/src web/out.js && web/pack.sh web/out.js web/dist
consoles/switch/publish.sh        # out/switch/Village.nro
consoles/vita/publish.sh          # out/vita/Village.vpk
consoles/3ds/publish.sh           # out/3ds/Village.3dsx

START="1 26 14 21 0 1" scripts/run-eden.sh out/switch/Village.nro 60 wait:5 shot:door hold:Up:4 shot:inside
```

More in `web/README.md` and `consoles/README.md`. `scripts/box.sh` runs the compilers and the emulators in a sandbox: the system is
read-only, the home directory is hidden, the network is off except for NuGet.

## Not in the repository

The toolchains (`kit/`, `dotnet/`), the emulators, what is built (`out/`), and `web/reference/dist`: the page of the site this is a
port of, with the pictures of LimeZu (<https://limezu.itch.io/>). A clone alone does not build a game. A game may carry those pictures
with a credit, but they must not be handed on by themselves: the `.nro`, `.vpk`, `.3dsx` and `web/dist` hold them.

A first demo, the commons alone, was in `src/Village`: last seen at commit `e9282c2`.
