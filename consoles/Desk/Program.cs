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
            case "bench": return Bench.Run(Path.GetFullPath(args[1]), Console.WriteLine);
            default:
                Console.WriteLine("reel SITE FOLDER | bench SITE");
                return 2;
        }
    }
}
