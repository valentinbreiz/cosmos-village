using System.Text;
using Libnx;
using static Libnx.Nx;

internal static unsafe class Program
{
    /// <summary>Frames the result stays on screen before the program exits by itself.</summary>
    private const int FramesOnScreen = 60 * 20;

    private static void Main()
    {
        consoleInit(null);
        uint network = socketInitializeDefault();
        Report($"C# on Switch, .NET {Environment.Version}");
        Report($"socketInitializeDefault: 0x{network:x}");

        int passed = 0;
        foreach ((string name, Func<string> run) in Checks.All)
        {
            Report($"START {name}");
            try
            {
                string detail = run();
                passed++;
                Report($"OK    {name}: {detail}");
            }
            catch (Exception error)
            {
                Report($"FAIL  {name}: {error.GetType().Name}: {error.Message}");
                Log(error.StackTrace ?? "no stack trace");
            }
        }

        Report($"DONE {passed}/{Checks.All.Length}");

        padConfigureInput(1, HidNpadStyleSet_NpadStandard);
        PadState pad = default;
        padInitializeDefault(&pad);
        for (int frame = 0; frame < FramesOnScreen && appletMainLoop() != 0; frame++)
        {
            padUpdate(&pad);
            if ((padGetButtonsDown(&pad) & HidNpadButton_Plus) != 0)
            {
                break;
            }

            consoleUpdate(null);
        }

        consoleExit(null);
    }

    /// <summary>Writes a line on the screen and in the emulator's log.</summary>
    private static void Report(string line)
    {
        Log(line);
        byte[] text = Encoding.UTF8.GetBytes(line + "\0");
        fixed (byte* pointer = text)
        {
            puts(pointer);
        }

        consoleUpdate(null);
    }

    private static void Log(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text + "\n");
        fixed (byte* pointer = bytes)
        {
            svcOutputDebugString(pointer, (ulong)bytes.Length);
        }
    }
}
