using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Village;

internal static class Program
{
    private static SdlArtist s_artist = null!;

    private static int Main(string[] args)
    {
        string what = args.Length > 0 ? args[0] : "drawings", renderer = args.Length > 1 ? args[1] : "opengles2", which = args.Length > 2 ? args[2] : "";
        if (what == "fold")
        {
            // For 3ds/publish.sh: the artwork out of its package, folded
            Atlas.Octets package = new Atlas.Octets(File.ReadAllBytes(args[1]));
            File.WriteAllBytes(args[2], Stock.Write(Atlas.DecodeVillageAtlas(package).Data));
            return 0;
        }

        if (Environment.GetEnvironmentVariable("MOST") is string most)
        {
            Textures.Most = int.Parse(most);
            Textures.OnlyPowersOfTwo = Textures.Most <= 1024;
            Textures.KeepsLittle = Textures.Most <= 512;
        }

        s_artist = new SdlArtist(Window.Open(renderer, 1280, 720), Path.Combine(Window.Root, "fonts"));
        Stage.Artist = s_artist;
        Stage.Box = new Bounds(0, 0, 1280, 720);
        Stage.Open();
        return what switch
        {
            "drawings" => Drawings(which),
            "tapes" => Tapes(which),
            "png" => PngCheck.Run(),
            "jpeg" => JpegCheck.Run(),
            "text" => TextCheck.Run(s_artist),
            "habits" => HabitsCheck.Run(s_artist, Frame),
            _ => throw new ArgumentException(what),
        };
    }

    private static JsonElement Read(string file) => JsonDocument.Parse(File.ReadAllBytes(file)).RootElement;

    private static void Frame()
    {
        s_artist.Show();
        Window.Present();
        s_artist.Begin();
    }

    private static string OutFolder(string name)
    {
        string folder = Path.Combine(Window.Root, "ArtistCheck/out/seen", name);
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static byte[] ReadBack(Tape tape) => tape.Surfaces[tape.Compared].Pen().GetImageData(0, 0, tape.Width, tape.Height).Data.Data;

    // --- small drawings ---

    private static int Drawings(string which)
    {
        string folder = OutFolder("drawings");
        int bad = 0, all = 0, exact = 0;
        foreach (JsonElement one in Read(Path.Combine(Window.Root, "ArtistCheck/tapes/drawings.json")).EnumerateArray())
        {
            string name = one.GetProperty("name").GetString()!;
            if (which != "" && !name.Contains(which))
            {
                continue;
            }

            Tape tape = Tape.Load(one, name, s_artist);
            Player.Play(tape, true, Frame);
            byte[] ours = ReadBack(tape);
            Look look = Look.At(ours, tape.Seen, tape.Width);
            double over8 = (double)look.Over8 / look.Pixels;
            bool isRight = look.Most <= tape.MostAllowed && over8 <= tape.Over8Allowed;
            all++;
            bad += isRight ? 0 : 1;
            exact += look.Most <= 1 ? 1 : 0;
            Console.WriteLine((isRight ? "ok   " : "WRONG ") + name.PadRight(44) + " " + look + (tape.Why == "" ? "" : "   (up to " + tape.MostAllowed + ", >8 " + (tape.Over8Allowed * 100).ToString("0.##") + "%: " + tape.Why + ")"));
            Look.Save(Path.Combine(folder, name.Replace(' ', '-').Replace('/', '-') + ".png"), ours, tape.Seen, tape.Width, tape.Height);
            // Each drawing leaves its canvases behind: they are given back as in the game
            tape = null!;
            GC.Collect();
            Frame();
        }

        Console.WriteLine($"{all} drawings, {exact} within one level everywhere, {bad} wrong");
        return bad == 0 ? 0 : 1;
    }

    // --- the game ---

    private static int Tapes(string which)
    {
        string folder = OutFolder("tapes");
        List<string> files = new List<string>(Directory.GetFiles(Path.Combine(Window.Root, "ArtistCheck/tapes/scenes"), "*.json"));
        files.Sort(string.CompareOrdinal);
        long allocated = 0;
        foreach (string file in files)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (which != "" && !name.Contains(which))
            {
                continue;
            }

            Tape tape = Tape.Load(Read(file), name, s_artist);
            Player.Play(tape, true, Frame);
            byte[] ours = ReadBack(tape);
            Console.WriteLine(name.PadRight(32) + " " + Look.At(ours, tape.Seen, tape.Width));
            Look.Save(Path.Combine(folder, name + ".png"), ours, tape.Seen, tape.Width, tape.Height);
            if (tape.Frames > 0)
            {
                allocated += Measure(tape);
            }

            tape = null!;
            GC.Collect();
            Frame();
        }

        Console.WriteLine("bytes allocated in all the frames measured: " + allocated);
        return allocated == 0 ? 0 : 1;
    }

    /// <summary>The same frames again and again, once all they need was made: what they cost.</summary>
    private static long Measure(Tape tape)
    {
        const int Warm = 3, Rounds = 5;
        double calls = 0, triangles = 0, targets = 0, worst = 0, total = 0;
        int frames = 0, mostCalls = 0, sent = 0;
        long began = 0, bytes = 0, before = 0;
        bool isCounted = false;
        double told = 0;
        Action frame = () =>
        {
            double asked = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            s_artist.Show();
            double ms = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            if (isCounted)
            {
                // What the first play of a tape had to say of its end is not a frame
                frames++;
                calls += s_artist.LastDrawCalls;
                triangles += s_artist.LastTriangles;
                targets += s_artist.LastTargetChanges;
                sent += s_artist.LastBytesUploaded;
                mostCalls = Math.Max(mostCalls, s_artist.LastDrawCalls);
                total += ms;
                told += asked;
                worst = Math.Max(worst, ms);
            }

            Window.Present();
            s_artist.Begin();
            began = Stopwatch.GetTimestamp();
        };
        for (int round = 0; round < Warm + Rounds; round++)
        {
            isCounted = round >= Warm;
            before = GC.GetAllocatedBytesForCurrentThread();
            Player.Play(tape, false, frame);
            bytes += isCounted ? GC.GetAllocatedBytesForCurrentThread() - before : 0;
        }

        Console.WriteLine($"    a frame: {calls / frames:F1} calls (most {mostCalls}), {triangles / frames:F0} triangles, {targets / frames:F1} targets, {sent / 1024.0 / frames:F1} KB sent, {total / frames:F2} ms (worst {worst:F2}), {told / frames:F2} of them before Show(), {(double)bytes / frames:F1} bytes allocated");
        return bytes;
    }
}
