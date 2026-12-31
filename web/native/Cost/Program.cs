using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>Plays the game without a window, 60 frames a second by its own clock, and tells steps.c, by a signal, where what it counts begins and ends.</summary>
internal static class Program
{
    private const int UserSignal = 10, MarksEachFrame = 3;

    [DllImport("libc")] private static extern int raise(int signal);

    /// <summary>The files of the game, where the trial starts, the first frame counted, how many are, the library of SDL.</summary>
    private static void Main(string[] arguments)
    {
        int first = int.Parse(arguments[2]), many = int.Parse(arguments[3]), marks = 0;
        NativeLibrary.SetDllImportResolver(typeof(Program).Assembly, (library, _, _) => library == "SDL3" ? NativeLibrary.Load(arguments[4]) : 0);
        string trial = Path.GetTempFileName();
        File.WriteAllText(trial, arguments[1]);
        double now = 0, date = 1798652760000;
        Play.Run(new Machine
        {
            Root = arguments[0], TrialPath = trial, Width = 960, Height = 544, WindowFlags = SdlWindow.OpenGl, Log = Console.Error.WriteLine,
            Mark = () =>
            {
                int frame = marks / MarksEachFrame, part = marks++ % MarksEachFrame;
                if (part == 0)
                {
                    if (frame == 0)
                    {
                        now = Stage.Now();
                        Stage.Now = () => now;
                        Stage.Date = () => date;
                    }

                    now += 1000.0 / 60;
                    date += 1000.0 / 60;
                }

                if (frame >= first && part < 2)
                {
                    if (frame == first + many)
                    {
                        File.Delete(trial);
                        Environment.Exit(0);
                    }

                    raise(UserSignal);
                }
            },
        });
    }
}
