using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Village;

internal static unsafe class Program
{
    private const string Root = "/romfs:", LogPath = "/village-log.txt";
    private static SdlArtist s_artist = null!;
    private static nint s_renderer;

    [UnmanagedCallersOnly(EntryPoint = "village_run")]
    private static int Start()
    {
        try
        {
            (Textures.Most, Textures.OnlyPowersOfTwo, Textures.KeepsLittle) = (512, true, true);
            Run();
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

    private static void Run()
    {
        SdlWindow.SDL_SetMainReady();
        SdlWindow.Check(SdlWindow.SDL_Init(SdlWindow.InitVideo) != 0, "SDL");
        fixed (byte* title = "check"u8)
        {
            s_renderer = SdlWindow.SDL_CreateRenderer(SdlWindow.SDL_CreateWindow(title, 400, 240, 0), null);
        }

        SdlWindow.Check(s_renderer != 0, "the renderer");
        s_artist = new SdlArtist(s_renderer, Root + "/fonts");
        Stage.Artist = s_artist;
        // The scenes were recorded as large
        Stage.Box = new Bounds(0, 0, 1280, 720);
        Stage.Open();
        int all = 0, bad = 0, exact = 0;
        foreach (JsonElement one in Read("drawings.json").EnumerateArray())
        {
            string name = one.GetProperty("name").GetString()!;
            Tape tape = Tape.Load(one, name, s_artist);
            Look look = See(tape, out byte[] ours);
            bool isRight = IsRight(look, tape);
            all++;
            exact += look.Most <= 1 ? 1 : 0;
            if (!isRight)
            {
                bad++;
                Say($"OK no: {name}: {look}, up to {tape.MostAllowed}");
                Look.Save("/" + string.Concat(Array.ConvertAll(name.ToCharArray(), letter => char.IsAsciiLetterOrDigit(letter) ? letter.ToString() : "-")) + ".png", ours, tape.Seen, tape.Width, tape.Height);
            }

            Forget();
        }

        Say($"OK {all} drawings, {exact} within one level everywhere, {bad} wrong");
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
