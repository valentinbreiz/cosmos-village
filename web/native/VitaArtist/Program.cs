using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Village;

internal static unsafe class Program
{
    private const string Root = "/app0:", Out = "/ux0:/data/artist";
    private static SdlArtist s_artist = null!;
    private static nint s_renderer;

    private static int Main()
    {
        try
        {
            Run();
            Console.WriteLine("DONE the check");
            return 0;
        }
        catch (Exception error)
        {
            Console.WriteLine($"FAIL {error}");
            return 1;
        }
    }

    private static void Run()
    {
        SdlWindow.SDL_SetMainReady();
        SdlWindow.Check(SdlWindow.SDL_Init(SdlWindow.InitVideo) != 0, "SDL");
        fixed (byte* title = "check"u8)
        {
            s_renderer = SdlWindow.SDL_CreateRenderer(SdlWindow.SDL_CreateWindow(title, 960, 544, 0), null);
        }

        SdlWindow.Check(s_renderer != 0, "the renderer");
        s_artist = new SdlArtist(s_renderer, Root + "/fonts");
        Stage.Artist = s_artist;
        // The scenes were recorded as large
        Stage.Box = new Bounds(0, 0, 1280, 720);
        Stage.Open();
        Directory.CreateDirectory(Out);
        Environment.SetEnvironmentVariable("TMPDIR", Out);
        int all = 0, bad = 0, exact = 0;
        foreach (JsonElement one in Read("drawings.json").EnumerateArray())
        {
            string name = one.GetProperty("name").GetString()!;
            Tape tape = Tape.Load(one, name, s_artist);
            Look look = See(tape, out byte[] ours);
            bool isRight = IsRight(look, tape);
            if (!isRight && !Array.Exists(ours, value => value != 0))
            {
                // Vita3K gives the pixels of a surface only from the second time they are asked for: a Vita has them in its memory
                look = See(tape, out ours);
                isRight = IsRight(look, tape);
                Console.WriteLine($"OK empty at first: {name}");
            }

            all++;
            exact += look.Most <= 1 ? 1 : 0;
            if (!isRight)
            {
                bad++;
                Console.WriteLine($"OK no: {name}: {look}, up to {tape.MostAllowed}");
                Look.Save($"{Out}/{name.Replace(' ', '-').Replace('/', '-')}.png", ours, tape.Seen, tape.Width, tape.Height);
            }

            Forget();
        }

        Console.WriteLine($"OK {all} drawings, {exact} within one level everywhere, {bad} wrong");
    }

    private static bool IsRight(Look look, Tape tape) => look.Most <= tape.MostAllowed && (double)look.Over8 / look.Pixels <= tape.Over8Allowed;

    private static JsonElement Read(string file) => JsonDocument.Parse(File.ReadAllBytes(Root + "/" + file)).RootElement;

    private static Look See(Tape tape, out byte[] ours)
    {
        Player.Play(tape, true, Frame);
        ours = tape.Surfaces[tape.Compared].Pen().GetImageData(0, 0, tape.Width, tape.Height).Data.Data;
        return Look.At(ours, tape.Seen, tape.Width);
    }

    /// <summary>Each leaves its canvases behind: they are given back as in the game.</summary>
    private static void Forget()
    {
        GC.Collect();
        Frame();
    }

    private static void Frame()
    {
        s_artist.Show();
        SdlWindow.SDL_RenderPresent(s_renderer);
        s_artist.Begin();
    }
}
