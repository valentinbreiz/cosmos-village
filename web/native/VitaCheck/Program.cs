using System;

namespace Village;

internal static class Program
{
    private const string Root = "/app0:";

    private static int Main()
    {
        try
        {
            Reel.Check(Root, Root, Console.WriteLine);
            Console.WriteLine("DONE the check");
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine($"FAIL {error}");
            return 1;
        }
    }
}
