using System;
using System.IO;
using System.Text;
using Libnx;

namespace Village;

internal static unsafe class Program
{
    private const string LogPath = "/switch/village-log.txt";

    private static void Main()
    {
        try
        {
            uint mounted = Nx.romfsInit();
            if (mounted != 0)
            {
                throw new IOException($"The files of the game: 0x{mounted:x}");
            }

            // Each opens the stage anew: which one is told by the START of run-eden.sh
            if (File.ReadAllText("/switch/village-start.txt").Contains("bench", StringComparison.Ordinal))
            {
                Bench.Run("/romfs", Log);
            }
            else
            {
                Reel.Check("/romfs", "/romfs", Log);
            }

            Log("DONE");
        }
        catch (Exception error)
        {
            Log($"FAIL {error}");
        }
    }

    private static void Log(string line)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
        fixed (byte* pointer = bytes)
        {
            Nx.svcOutputDebugString(pointer, (ulong)bytes.Length);
        }

        File.AppendAllText(LogPath, line + "\n");
    }
}
