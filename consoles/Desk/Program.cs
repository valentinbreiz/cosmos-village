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
            case "rules": return Rules.Run(Path.GetFullPath(args[1]));
            case "online": return Online.Run(args[1], Path.GetFullPath(args[2]), Path.GetFullPath(args[3]), Path.GetFullPath(args[4]));
            default:
                Console.WriteLine("reel SITE FOLDER | bench SITE | rules FILE | online SITE WORLD ROOTS KEPT");
                return 2;
        }
    }
}
