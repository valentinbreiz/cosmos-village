using System;
using System.IO;

namespace Village;

/// <summary>What one does with the game on this machine: `reel SITE FOLDER` is the test of the common code (tests/reel.sh).</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        switch (args.Length > 0 ? args[0] : "")
        {
            case "reel": return Reel.Run(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
            default:
                Console.WriteLine("reel SITE FOLDER");
                return 2;
        }
    }
}
