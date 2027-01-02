# The Cosmos village

One game in C#, for the browser, the Switch, the PS Vita and the 3DS. The page is online at
<https://chat.gocosmos.org/village/>. The consoles run it in emulators, and the 3DS game ran on a New 3DS XL: no real Switch or Vita yet.

**In a browser**: what is at hand in a bar with a mouse, and under the thumb on a phone

<p>
<img src="screenshots/web-bar.png" width="76%" alt="Browser: three people by the fountain, and the bar with five things, the bag and build mode">
<img src="screenshots/web-phone.png" width="22%" alt="Phone: walking with the stick at the left, with the large button, the bag and build mode at the right">
</p>

**Nintendo Switch**: an evening on the square with others, and a parcel to claim

<p>
<img src="screenshots/switch-evening.png" width="49%" alt="Switch: three people by the fountain in the evening, with what they say above them and at the side, the bar of what is at hand, the hearts and the food">
<img src="screenshots/switch-parcel.png" width="49%" alt="Switch: at the sign of a free parcel, with the panel to claim it">
</p>

**PS Vita**: build mode, and the chat

<p>
<img src="screenshots/vita-build.png" width="49%" alt="PS Vita: build mode, choosing a house">
<img src="screenshots/vita-chat.png" width="49%" alt="PS Vita: the chat of the room, and its line to write">
</p>

**Nintendo 3DS**, both screens: the square, and the bag

<p>
<img src="screenshots/3ds-evening.png" width="49%" alt="3DS: three people talking on the square, the bar of what is at hand, the hearts and the food, and the buttons on the lower screen">
<img src="screenshots/3ds-bag.png" width="49%" alt="3DS: the bag, and the buttons on the lower screen">
</p>

Taken in Chromium (the phone is simulated), Eden, Vita3K and Azahar, signed in on a server of our own: Alice, Bob and Carol are invented. The artwork is by [LimeZu](https://limezu.itch.io/).

| Directory | What it holds |
| --- | --- |
| `game/` | The game, the same files for every version: engine, maps, collisions, sky, weather, people, animals, things, houses, the account and the other players, in `Play` the rules of all one does, and in `Ui` the panels the game draws itself |
| `web/` | What the web page alone has: the browser (`src/Platform`, `src/Browser`), how the panels look (`src/Page`), the music and the films. Its tests too |
| `consoles/` | What the consoles share: SDL3 in place of the browser's canvas (`Artist`, `Platform`), the program with its window and gamepad (`Program`), the encrypted connections (`Wire`) |
| `consoles/switch/`, `vita/`, `3ds/` | What only that console has |
| `consoles/runtime/` | Checks of .NET itself on each console, without the game |
| `scripts/`, `tools/` | What sets a clone up, the sandbox, the emulators, how SDL3 is built, the release |
| `.github/workflows/` | What GitHub builds: see [Releases](#releases) |

Transpose translates `game/` and `web/src/` to JavaScript (no WebAssembly). NativeAOT compiles `game/` and `consoles/` to machine code.

**A rule of the game is in `game/`, and so is a panel it draws itself** (the bag, build mode and, away from the page, all the others). `game/` knows nothing of a browser nor of a console: it sees `Canvas`,
`Rows`, `Js`..., which `web/src/Platform` and `consoles/Platform` each write their own way, under the same names.

## How the game is put together

`game/Play/Game.cs` is the game as it is played. The engine and the live server tell it what happens, and it hands that to the part
it is for. A part has its rules in a class, and an interface for whatever shows it:

| Part | Rules, in `game/Play` | Interface | What shows it |
| --- | --- | --- | --- |
| A piece of furniture one chose | `Handling`, and `Aim` for one carried with a stick | `IPieceView` | the page: `PieceBox`; with a stick: `game/Play/Boxes.cs` |
| Build mode | `Builder`, and `Aim` for a stick on the map | `IBuildView` | **every version: `game/Play/BuildPanel`**; beside the map, the page has `BuildBar` |
| The bag, and the five things at hand | `BagKeeper`, `Pockets` | `IBagView` | **every version: `game/Play/BagPanel`** |
| What the hand can do, beside the map | `BagKeeper` | `IHandView` | the page: `HandBar` (a bar with a mouse, a corner with a finger), the consoles: `HandBar`, a bar too |
| The chat of the map, and who speaks aloud there | `ChatKeeper`, `../People/Speech`, `../Net/Rooms` | `IChatView` | the page: `Chat`; with a stick: `game/Play/ChatPanel` |
| Hearts, food, skills | `BodyKeeper` | `IBodyView` | the page: `BodyPanel`, the consoles: `HandBar`; with a stick: `game/Play/YouPanel` |
| An animal | `Meeting` | `IMeetingView` | the page: `MeetingBox`; with a stick: `Boxes.cs` |
| A building, a parcel | `PlaceCard` | `IPlaceView` | the page: `PlacePanel`; with a stick: `Boxes.cs` |
| What is beside the player, for one button | `Around` | none: a name and what it does | with a stick: the line over the `HandBar` of the consoles. A page has a pointer |

`Company` has the player and the connection to the others, `Rights` what one may change and where, `Walker` the way to something,
`Refusals` the words for each no of the server, `../Net/Questions.cs` what is asked of it, `../Net/Neighbours.cs` the village as its
members make it. `Host` (the page) and `Play` (the consoles) make a `Game`, give it their views (`GameViews`), and hear its events
for the rest of what they draw.

**To add something to the game**: its rules in a class of `game/Play` with an interface for its view, made in `Game.Start` when
there is a view for it. Then the view, as a `Panel`: every version has it at once.

A `Panel` (`game/Ui`) says what is on it, and nothing of how it is drawn or met:

```csharp
protected override void Describe(Sheet sheet)
{
    Head(sheet, "Bag", "Close");        // with a stick, the panels one goes to in place of the title (Tabs)
    sheet.Add(new GridBlock(slots));     // SlotPart: a picture, how many, what pressing it does
}
```

`Panel` lays it out for the room there is (one column, two, or smaller on a 3DS), draws it with the pictures of `Skin`, and turns a mouse,
a finger, a stick or keys into presses. A version only says where panels go and what is pressed: `IPanelStage`, which is `PagePanels` on the
page and `PanelScreen` on the consoles. Its `Stick` has the names of the buttons, or is null where there is a pointer: with one, a panel that
wants the map gives it the whole screen, and comes back after. The others of the page are HTML, and the
consoles have a `Panel` of `game/` for each. **A view left null in `GameViews` takes that part out of the game, rules and all**, unless there is a stick:
`Game` then makes its own.

A panel can keep parts at its foot (`Sheet.Foot`) and be looked at from its end (`Sheet.IsFromEnd`), as the chat does. Where there is no
keyboard, a version writes a line its own way: `IWriting`, which is `WritePanel` on the consoles.

What is still the page's alone, rules and all: the music and the film (YouTube), the arcade.

## Build

```bash
scripts/setup.sh switch vita 3ds web   # once, in a new clone: the toolchains and the pictures (what it wants is written in it)
web/build.sh web/src web/out.js
consoles/switch/publish.sh        # out/switch/Village.nro
consoles/vita/publish.sh          # out/vita/Village.vpk
consoles/3ds/publish.sh           # out/3ds/Village.3dsx

START="1 26 14 21 0 1" scripts/run-eden.sh out/switch/Village.nro 60 wait:5 shot:door hold:Up:4 shot:inside
```

More in `web/README.md` and `consoles/README.md`. `scripts/box.sh` runs the compilers and the emulators in a sandbox: the system is
read-only, the home directory is hidden, the network is off except for NuGet.

## Releases

The tag is the version, as for Cosmos:

```bash
git tag v1.2.3 && git push origin v1.2.3
```

`.github/workflows/release.yml` then builds the three games and puts them in a release, with what was merged since the last one.
`v1.2.3-rc.1` makes a pre-release. When one game does not build, there is no release. The page is not in it: it goes online from the
site's repository (`web/README.md`). `build.yml` builds the same games, and the page, for every pull request and every push to `main`.

`scripts/setup.sh` has the version and the SHA-256 of each download, and `consoles/art.sha256` those of the pictures and the maps, which are
taken from the site. **When the site gets other maps, the builds stop there**, rather than make a game nobody tried: play it with the new ones,
then write their sums.

## Not in the repository

The toolchains (`kit/`, `dotnet/`) and the emulators, what is built (`out/`), and `web/reference/dist`: the page of the site this is a
port of, with the pictures of LimeZu (<https://limezu.itch.io/>). `scripts/setup.sh` gets the toolchains and the pictures the consoles take; the page
in JavaScript, which the tests compare with, is not online any more. A game may carry those pictures with a credit, which each release gives
(`scripts/release.sh`), but they must not be handed on by themselves.

A first demo, the commons alone, was in `src/Village`: last seen at commit `e9282c2`.
