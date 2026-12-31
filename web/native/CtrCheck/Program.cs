using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Village;

internal static class Program
{
    private const string Root = "/romfs:", LogPath = "/village-log.txt";

    [UnmanagedCallersOnly(EntryPoint = "village_run")]
    private static int Run()
    {
        try
        {
            Reel.Check(Root, Root, Say, "");
            Say("DONE the check");
            return 0;
        }
        catch (Exception error)
        {
            Say($"FAIL {error}");
            return 1;
        }
    }

    private static void Say(string line) => File.AppendAllText(LogPath, line + "\n");
}
