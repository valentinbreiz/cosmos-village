using System.Runtime.InteropServices;
using Village;

/// <summary>host.c calls <see cref="Run"/>.</summary>
internal static class Program
{
    private const string StartPath = "/village-start.txt";
    private const string LogPath = "/village-log.txt";

    // A trial keeps its log on the SD card. A game does not write while one plays
    private static bool s_isTrial;

    [DllImport("SDL3")] private static extern nint village_open_panel();
    [DllImport("SDL3")] private static extern int village_gpu_time();

    [UnmanagedCallersOnly(EntryPoint = "village_run")]
    private static int Run()
    {
        try
        {
            s_isTrial = File.Exists(StartPath);
            Game.Run(new Machine("/romfs:/village.bin", StartPath, 400, 240, 1, 0,
                "Circle pad: walk   B: sprint\nY: lantern   X: weather\nL R: hour   Select: real sky\nStart: quit", Log)
            {
                GroundPixels = Sdl.PixelsRgbx, OpenPanel = village_open_panel, GpuTime = village_gpu_time,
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

    private static void Log(string line)
    {
        if (s_isTrial)
        {
            File.AppendAllText(LogPath, line + "\n");
        }
    }
}
