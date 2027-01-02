using System;
using System.Runtime.InteropServices;

namespace Village;

internal static class Program
{
    [DllImport("ScePower")] private static extern int scePowerSetArmClockFrequency(int megahertz);
    [DllImport("ScePower")] private static extern int scePowerSetBusClockFrequency(int megahertz);
    [DllImport("ScePower")] private static extern int scePowerSetGpuClockFrequency(int megahertz);
    [DllImport("ScePower")] private static extern int scePowerSetGpuXbarClockFrequency(int megahertz);

    [DllImport("SceSysmem")] private static extern unsafe int sceKernelGetFreeMemorySize(int* sizes);

    /// <summary>What it says of its frames, with the memory that is left: of the processor, then of the GPU.</summary>
    private static unsafe void Log(string line)
    {
        int* sizes = stackalloc int[4];
        sizes[0] = 16;
        bool isKnown = (line.StartsWith("READY", StringComparison.Ordinal) || line.StartsWith("METER", StringComparison.Ordinal)) && sceKernelGetFreeMemorySize(sizes) == 0;
        Console.WriteLine(isKnown ? $"{line}, {sizes[1] >> 20} + {sizes[2] >> 20} MB free" : line);
    }

    private static int Main()
    {
        try
        {
            // As fast as Sony's own games may: a homebrew starts slower
            _ = scePowerSetArmClockFrequency(444);
            _ = scePowerSetBusClockFrequency(222);
            _ = scePowerSetGpuClockFrequency(222);
            _ = scePowerSetGpuXbarClockFrequency(166);
            Play.Run(new Machine
            {
                Root = "/app0:", TrialPath = "/ux0:/data/village-start.txt", Width = 960, Height = 544, Log = Log,
                Hints = "Stick: walk    Cross: sprint    Circle: pick up, use    Square: what is beside you    Triangle: bag, build, chat    Right stick: zoom    L R: next thing    Select: account    Start: quit",
                GuestHints = "Stick: walk    Cross: sprint    Square: what is beside you    Triangle: sign in    Right stick: zoom    L R: hour    Select: weather    Start: quit",
                PanelHints = "Cross: choose   Circle: back   Square: erase   Triangle: space   L: capitals   R: signs   Start: next", KeepPath = "/ux0:/data/village-account.json", SaysYesAtRight = false, UseButton = "Circle",
                Stick = new Stick { Yes = "Cross", No = "Circle", Area = "Square", Panels = "Triangle" },
            });
            Console.WriteLine("DONE the player left");
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine($"FAIL {error}");
            return 1;
        }
    }
}
