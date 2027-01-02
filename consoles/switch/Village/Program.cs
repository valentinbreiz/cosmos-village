using System;
using System.IO;
using System.Text;
using Libnx;

namespace Village;

internal static unsafe class Program
{
    private const string TrialPath = "/switch/village-start.txt";
    private const string LogPath = "/switch/village-log.txt";

    // A trial also keeps its log on the SD card. A game does not write while one plays
    private static readonly bool s_isTrial = File.Exists(TrialPath);

    private static void Main()
    {
        try
        {
            uint mounted = Nx.romfsInit();
            if (mounted != 0)
            {
                throw new IOException($"The files of the game: 0x{mounted:x}");
            }

            Play.Run(new Machine
            {
                Root = "/romfs", TrialPath = TrialPath, Width = 1280, Height = 720, WindowFlags = SdlWindow.OpenGl, Log = Log,
                Hints = "Stick: walk    B: sprint    A: pick up, use    Y: what is beside you    X: bag, build, chat    ZL ZR: zoom    L R: next thing    -: account    +: quit",
                GuestHints = "Stick: walk    B: sprint    Y: what is beside you    X: sign in    ZL ZR: zoom    L R: hour    -: weather    +: quit",
                PanelHints = "A: choose   B: back   Y: erase   X: space   L: capitals   R: signs   +: next", KeepPath = "/switch/village-account.json",
            });
            Log("DONE the player left");
        }
        catch (Exception error)
        {
            Log($"FAIL {error}");
        }
    }

    /// <summary>Writes a line where the emulator, or a debugger, reads it.</summary>
    private static void Log(string line)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
        fixed (byte* pointer = bytes)
        {
            Nx.svcOutputDebugString(pointer, (ulong)bytes.Length);
        }

        if (s_isTrial)
        {
            File.AppendAllText(LogPath, line + "\n");
        }
    }
}
