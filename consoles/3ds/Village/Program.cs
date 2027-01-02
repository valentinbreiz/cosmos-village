using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>host.c calls <see cref="Run"/>.</summary>
internal static unsafe class Program
{
    private const string StartPath = "/village-start.txt", LogPath = "/village-log.txt";

    [DllImport("SDL3")] private static extern void village_show_panel(byte* pixels);
    [DllImport("SDL3")] private static extern void village_numbers(int* numbers);

    // A trial keeps its log on the SD card. A game does not write while one plays
    private static bool s_isTrial;

    [UnmanagedCallersOnly(EntryPoint = "village_run")]
    private static int Run()
    {
        try
        {
            s_isTrial = File.Exists(StartPath);
            // As small as its textures and its memory ask for
            (Textures.Most, Textures.OnlyPowersOfTwo, Textures.KeepsLittle) = (512, true, true);
            Stage.IsFolded = true;
            Play.Run(new Machine
            {
                Root = "/romfs:", TrialPath = StartPath, Width = 400, Height = 240, Zoom = 0.5, CollectsAtDoors = true, Log = Log, ShowPanel = Show, PanelWidth = 320, PanelHeight = 240,
                Hints = "Circle pad: walk\nB: sprint\nA: pick up, use\nY: what is beside you\nX: bag, build, chat\nCross up, down: zoom\nL R: next thing\nSelect: account\nStart: quit",
                GuestHints = "Circle pad: walk\nB: sprint\nY: what is beside you\nX: sign in\nCross up, down: zoom\nL R: hour\nSelect: weather\nStart: quit",
                PanelHints = "A: choose   B: back   Y: erase   X: space   L: capitals   R: signs   Start: next", KeepPath = "/village-account.json",
            });
            Log("DONE the player left");
            return 0;
        }
        catch (Exception error)
        {
            s_isTrial = true;
            Log($"FAIL {error}");
            return 1;
        }
    }

    private static void Show(byte[] pixels)
    {
        fixed (byte* from = pixels)
        {
            village_show_panel(from);
        }
    }

    private static void Log(string line)
    {
        if (!s_isTrial)
        {
            return;
        }

        if (line.StartsWith("READY", StringComparison.Ordinal) || line.StartsWith("METER", StringComparison.Ordinal) || line.StartsWith("SLOW", StringComparison.Ordinal))
        {
            int* numbers = stackalloc int[7];
            village_numbers(numbers);
            line += $", GPU {numbers[0] / 100.0:F1} ms, KB free: {numbers[1]} linear, {numbers[2]} VRAM, {numbers[3]} system; C heap {numbers[6]} KB, GC {GC.GetTotalMemory(false) / 1024} KB; {numbers[4]} sent out, {numbers[5]} waits";
        }

        File.AppendAllText(LogPath, line + "\n");
    }
}
