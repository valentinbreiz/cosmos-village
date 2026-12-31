# .NET itself on Switch, PS Vita and 3DS, tested in emulators

Nothing of the game: what the runtimes under it can do. Commands are typed at the root of the repository.

Question: does C# compiled with NativeAOT run on these consoles with the
community ports, and which features of a game work?

Run on 2026-12-30 in emulators only. Nothing here ran on a console.
Sound output and the microphone are not tested. Rendering and the controller are
tested on all three, by the village (`..`). The author of the two .NET
ports for these consoles says that neither was tried on a real one.

## Verdict: PARTIAL

The Vita passes every check. The Switch misses delegates passed to native code.
The 3DS misses sockets, and files need seven C functions (`../3ds/host.c`).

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
  LLVM emits for the stack guard. `fix-vita-stack-guard.py` rewrites them.
- LLVM, both consoles: `File.WriteAllText` needs 7 `SystemNative_*` functions
  that the SDK does not have (`PWrite`, `FTruncate`, `FSync`...). Sockets need 37.
  The logs are in `out/logs/`.
- Paths: `/` is the SD card on the Switch. The Vita takes `/ux0:/data/...`.

## Run

```bash
consoles/runtime/publish-switch.sh SwitchCheck
scripts/run-eden.sh out/SwitchCheck/SwitchCheck.nro 60

scripts/publish-vita.sh VitaCheck
scripts/run-vita3k.sh out/VitaCheck/VitaCheck.vpk 60

consoles/runtime/publish-vita-llvm.sh VitaLlvm
scripts/run-vita3k.sh out/VitaLlvm/app.vpk 60

consoles/runtime/publish-3ds.sh CtrCheck
scripts/run-azahar.sh out/CtrCheck/app.3dsx 60
```

`SwitchCheck/Checks.cs` holds the checks of the Switch and of the Vita.
`CtrCheck` holds those of the two LLVM builds.

`scripts/box.sh` runs the compilers and the emulators in a bwrap sandbox: the
system is read-only, the home directory is hidden and the network is off,
except for NuGet. The emulators draw on a virtual screen, and each run keeps
its log and a screenshot in `runs/`.
