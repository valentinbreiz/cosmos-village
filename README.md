# C# homebrew on Switch, PS Vita and 3DS, tested in emulators

Question: does C# compiled with NativeAOT run on these consoles with the
community ports, and which features of a game work?

Run on 2026-12-30 in emulators only. Nothing here ran on a console.
Sound output and the microphone are not tested. Rendering and the controller are
tested on all three, by the village below. The author of the two .NET
ports for these consoles says that neither was tried on a real one.

## Verdict: PARTIAL

The Vita passes every check. The Switch misses delegates passed to native code.
The 3DS misses sockets, and files need seven C functions (`src/VillageCtr/host.c`).

| Check | Switch | Vita | Vita, LLVM | 3DS, LLVM |
| --- | --- | --- | --- | --- |
| Generics, LINQ, exceptions, reflection | OK | OK | OK | OK |
| GC keeps live objects | OK | OK | OK | OK |
| GC stops a thread in a busy loop | OK | OK | not tested | not tested |
| Threads, `Task`, `async` | OK | OK | OK | OK |
| `UnmanagedCallersOnly` callback | OK | OK | OK | OK |
| Delegate passed to native code | **fails** | OK | **fails** | OK |
| `File` write, read, delete | OK | OK | **does not link** | **does not link** |
| UDP, TCP | OK | OK | **does not link** | **does not link** |
| Result | 13/14 | 13/13, 7 runs of 7 | 7/8 | 8/8 |

The Switch has one check more: UDP through the C functions of libnx.

| Column | Port | Emulator |
| --- | --- | --- |
| Switch | `YingFengTingYu/NativeAOT_libnx` v11.0.1-preview.4, libnx 4.12.0 | Eden 0.2.1 |
| Vita | `YingFengTingYu/NativeAOT_vita` v11.0.1-dev.3 | Vita3K, build of 2026-12-30 |
| Vita, LLVM | `GerardSmit/runtimelab` v11.0.1-llvm.5 | same |
| 3DS, LLVM | `GerardSmit/runtimelab` v11.0.1-llvm.5, `devkitpro/devkitarm:20260610` | Azahar 2127.1.1 |

Both Vita builds link with the VitaSDK snapshot 20261226.1046.1.

## Findings

- Switch: `Marshal.GetFunctionPointerForDelegate` throws `OutOfMemoryException`
  in `ThunkBlocks.GetNewThunksBlock`. A static `UnmanagedCallersOnly` method works.
- Switch: `Socket.ReceiveTimeout` fails in Eden on Linux. Eden passes a 4-byte
  integer where the host wants a `timeval`. `Socket.Poll` works. This is a fault
  of the emulator, not of the port.
- Vita: NativeAOT_vita ships Windows tools only. Its compiler runs under Wine
  with the Windows .NET runtime, and the Linux VitaSDK links the result.
- Vita: Vita3K runs these programs without the Sony firmware.
- Vita, LLVM: `vita-elf-create` rejects the GOT accesses (`R_ARM_GOT_PREL`) that
  LLVM emits for the stack guard. `scripts/fix-vita-stack-guard.py` rewrites them.
- LLVM, both consoles: `File.WriteAllText` needs 7 `SystemNative_*` functions
  that the SDK does not have (`PWrite`, `FTruncate`, `FSync`...). Sockets need 37.
  The logs are in `out/logs/`.
- Paths: `/` is the SD card on the Switch. The Vita takes `/ux0:/data/...`.

## Run

```bash
scripts/publish-switch.sh SwitchCheck
scripts/run-eden.sh out/SwitchCheck/SwitchCheck.nro 60

scripts/publish-vita.sh VitaCheck
scripts/run-vita3k.sh out/VitaCheck/VitaCheck.vpk 60

scripts/publish-vita-llvm.sh VitaLlvm
scripts/run-vita3k.sh out/VitaLlvm/app.vpk 60

scripts/publish-3ds.sh CtrCheck
scripts/run-azahar.sh out/CtrCheck/app.3dsx 60
```

`src/SwitchCheck/Checks.cs` holds the checks of the Switch and of the Vita.
`src/CtrCheck` holds those of the two LLVM builds.

`scripts/box.sh` runs the compilers and the emulators in a bwrap sandbox: the
system is read-only, the home directory is hidden and the network is off,
except for NuGet. The emulators draw on a virtual screen, and each run keeps
its log and a screenshot in `runs/`.

## The village on the Vita, the Switch and the 3DS

**The game itself, from the source of the web, is in `web/native` and runs on the three.** What follows is the first demo.

`src/Village` is the commons of <https://chat.gocosmos.org/village/> in C#, over
SDL3: walking and collisions, plants in the wind, puddles, rain, storms, day and
night, lamps, lit windows, embers, fireflies and a lantern. `src/VillageVita`,
`src/VillageSwitch` and `src/VillageCtr` start it on each console: they say where
the files are, the size of the screen and the names of the buttons (`Machine.cs`).
Not there: the rooms, the animals, things, furniture
of the members, chat, the other members and sound.

```bash
# DIST: village/build.py of CosmosVps, run with the art dir that holds ATLAS
tools/pack-village.py DIST ATLAS.png assets/village.bin
scripts/publish-village-vita.sh
START="25 66 22.5 0" scripts/run-vita3k.sh out/VillageVita/VillageVita.vpk 60 wait:5 shot:fire

scripts/build-sdl3-switch.sh        # once: kit/sdl3-switch
scripts/publish-switch.sh VillageSwitch
START="25 66 22.5 0" scripts/run-eden.sh out/VillageSwitch/VillageSwitch.nro 60 wait:5 shot:fire

scripts/publish-village-3ds.sh      # MEASURE=1 for the cost of each picture
START="25 66 22.5 0" scripts/run-azahar.sh out/VillageCtr/VillageCtr.3dsx 60 wait:5 shot:fire
```

`START` is the place, the hour and the weather (0 fair, 1 rain, 2 storm), and
the rest are the steps of `tools/drive.py`.

Checked in Vita3K on 2026-12-30:

- 60 pictures a second at 960 x 544 in five places, with no allocation and no
  collection while playing. The heaviest, a storm in the forest at night, takes
  1,484 rectangles in 41 calls. The CPU times on the screen are those of the PC.
  **The speed of a real Vita is not known.**
- The packed map against the web engine's: 0.06% of the pixels differ. A picture
  of the Vita at noon against it: 0.5%, the player and what moves included.
- `Sky.cs` against `sky.js`: the same on 20,000 moments.

Checked in Eden on 2026-12-30, at 1280 x 720:

- 7,200 pictures in 121 seconds of a storm in the forest at night, walking: 60 a
  second, the longest 25 ms. No allocation, no collection. **The speed of a real
  Switch is not known.**
- Every button, the stick, and leaving the game.
- Not tried: the TV mode at 1080p (the game draws 720p there too), one Joy-Con.

Checked in Azahar on 2026-12-30, as an old 3DS, at 400 x 240 with the words on the
screen of the bottom:

- 6,600 pictures of a storm in the forest at night, walking: 60 a second, none late.
  No allocation, no collection.
- Azahar counts the cycles of the ARM11 for each instruction, so its times say
  something of the console: 4.5 ms a picture at worst, and 0.6 ms for citro3d, of the
  16.7 there are. It leaves out the misses of the cache and the time of the GPU.
  **The speed of a real 3DS is not known.**
- The GPU is asked for 662,000 pixels at most, 6.9 times the screen.
- Memory: 35 MiB. The build of `MEASURE=1` takes 32 MiB away first, since Azahar gives
  96 MiB to a `.3dsx` and an old 3DS 64.
- Noon against the packed map: 0.83% of the pixels differ, the player and what moves
  included.
- Every button, the circle pad, the pad, and leaving the game.
- **The real sky is wrong there**: a 3DS keeps the local time and no time zone, so the
  hour of the village is not that of the site. It needs the time of a server.

SDL3 draws with the processor alone on a 3DS. `src/VillageCtr/gpu.c` answers the
SDL functions the game calls with citro3d instead.

SDL3 for the Switch is devkitPro's branch `switch-sdl-3.4`, version 3.4.0, at the
commit `build-sdl3-switch.sh` names. Its last commit is of February 2026 and it has no
release. Eden writes `Invalid insn` for Mesa's shaders and draws them right.

SDL's Vita renderer takes 2 MB of vertices a picture, about 10,900 rectangles,
and has no blend mode of one's own, but it has the two this needs: add and multiply.

`assets/village.bin`, the `.vpk`, the `.nro` and the `.3dsx` hold LimeZu's artwork. A game may carry it
with a credit, but it must not be handed on by itself.
