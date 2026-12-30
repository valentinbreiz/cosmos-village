using System.Text;
using Vita;

internal static unsafe class Program
{
    private static readonly StringBuilder s_screen = new();

    private static int Main()
    {
        Report($"C# on PS Vita, .NET {Environment.Version}, {sizeof(nint) * 8} bits");
        int passed = 0;
        foreach ((string name, Func<string> run) in Checks.All)
        {
            try
            {
                string detail = run();
                passed++;
                Report($"OK {name}: {detail}");
            }
            catch (Exception error)
            {
                Report($"FAIL {name}: {error.GetType().Name}: {error.Message}");
                Console.WriteLine(error.StackTrace);
            }
        }

        Report($"DONE {passed}/{Checks.All.Length}");
        return Controller.WaitForPress(Controller.Start);
    }

    /// <summary>Writes a line on the screen and on the standard output, which the emulator logs.</summary>
    private static void Report(string line)
    {
        Console.WriteLine(line);
        s_screen.Append(line).Append('\n');
        Display.Show(s_screen.ToString());
    }
}
