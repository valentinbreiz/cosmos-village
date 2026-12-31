using System;
using System.IO;

namespace Village;

/// <summary>What must never go wrong: damaged files, letters nobody knows, a sheet that is full, surfaces nobody has any more.</summary>
internal static class HabitsCheck
{
    private static int s_bad;

    private static void Expect(bool isRight, string what)
    {
        s_bad += isRight ? 0 : 1;
        Console.WriteLine((isRight ? "ok    " : "WRONG ") + what);
    }

    public static int Run(SdlArtist artist, Action frame)
    {
        Letters(artist);
        Fonts();
        Photographs(artist);
        FullSheet(frame);
        Forgotten(artist, frame);
        Settings();
        Console.WriteLine(artist.ToString());
        Console.WriteLine(s_bad + " wrong");
        return s_bad == 0 ? 0 : 1;
    }

    private static int Seen(Canvas pen, int width, int height)
    {
        int seen = 0;
        byte[] pixels = pen.GetImageData(0, 0, width, height).Data.Data;
        for (int i = 3; i < pixels.Length; i += 4)
        {
            seen += pixels[i] != 0 ? 1 : 0;
        }

        return seen;
    }

    private static void Letters(SdlArtist artist)
    {
        Canvas pen = new Surface(200, 40).Pen();
        pen.Font = "20px sans-serif";
        pen.FillText("\U0001F600", 5, 30);
        Expect(Seen(pen, 200, 40) > 20 && pen.MeasureText("\U0001F600").Width > 0, "a letter no font has is a box");
        pen.FillText("\ud83d", 60, 30);
        pen.FillText("a\ud83db\ude00\0\uffff", 60, 30);
        pen.StrokeText("\ude00", 60, 30);
        Expect(pen.MeasureText("\ud83d").Width > 0, "half a letter does no harm");
        pen.FillText("far", 1e30, -1e30);
        pen.FillText("far", double.NaN, 5);
        pen.Font = "900px sans-serif";
        pen.FillText("Large", -100, 30);
        pen.Font = "0px sans-serif";
        pen.FillText("none", 10, 30);
        Expect(pen.MeasureText("none").Width == 0, "letters of no size, of 900 pixels, and far away");
        artist.ToString();
    }

    private static void Fonts()
    {
        Random random = new Random(11);
        foreach (string file in Directory.GetFiles(Path.Combine(Window.Root, "fonts"), "*.ttf"))
        {
            byte[] font = File.ReadAllBytes(file);
            Outline outline = new Outline();
            int refused = 0;
            string wrong = "";
            for (int i = 0; i < 300; i++)
            {
                byte[] damaged = (byte[])font.Clone();
                for (int n = 0; n < 1 + (i % 40); n++)
                {
                    // Half of it among the tables' heads, where it hurts
                    damaged[random.Next(n % 2 == 0 ? 400 : damaged.Length)] = (byte)random.Next(256);
                }

                if (i % 5 == 0)
                {
                    Array.Resize(ref damaged, random.Next(damaged.Length));
                }

                try
                {
                    Ttf read = new Ttf(damaged);
                    Fit fit = new Fit(read);
                    for (int letter = 0; letter < 400; letter++)
                    {
                        int glyph = read.GlyphOf(letter);
                        read.AdvanceOf(glyph);
                        read.PairOf(glyph, letter);
                        read.Load(glyph);
                        fit.Set(read, 12.0 / read.UnitsPerEm);
                        outline.Clear();
                        read.Draw(outline, fit, 12.0 / read.UnitsPerEm, 0, 0, 1, 0, 0, 1);
                    }
                }
                catch (InvalidDataException)
                {
                    refused++;
                }
                catch (Exception error)
                {
                    wrong = error.ToString();
                }
            }

            Expect(wrong == "", Path.GetFileName(file) + ": 300 times damaged, " + refused + " refused, the others read as far as they go " + wrong);
        }
    }

    private static void Photographs(SdlArtist artist)
    {
        bool isLost = false, hasCome = false;
        Photo photo = new Photo();
        photo.WhenLost(() => isLost = true);
        photo.WhenLoaded(() => hasCome = true);
        artist.Develop(photo, new byte[] { 1, 2, 3 });
        Expect(isLost && !hasCome, "a damaged picture is lost, and says so");
        string file = Path.Combine(Window.Root, "ArtistCheck/out/pngs/rgb.png");
        artist.Develop(photo, File.ReadAllBytes(file));
        artist.Develop(photo, File.ReadAllBytes(file));
        Expect(hasCome && photo.Width == 37 && photo.Height == 29, "one that is whole comes, and may come again");
        Canvas pen = new Surface(50, 50).Pen();
        pen.DrawAt(new Photo(), 0, 0);
        pen.DrawAt(new Surface(0, 0), 0, 0);
        new Surface(0, 0).Pen().FillRect(0, 0, 5, 5);
        Expect(Seen(pen, 50, 50) == 0, "a picture that never came, and a surface of no size, draw nothing");
    }

    private static void FullSheet(Action frame)
    {
        // Far more glyphs than the sheet has room for, in one frame, then again: the last ones have to be right
        Surface one = new Surface(300, 60), other = new Surface(300, 60);
        for (int round = 0; round < 2; round++)
        {
            for (int size = 8; size < 150; size++)
            {
                Canvas pen = one.Pen();
                pen.ClearRect(0, 0, 300, 60);
                pen.Font = size + "px sans-serif";
                pen.FillText("ABCDEFGHIJKLMNOPQRSTUVWXYZ", 0, 50);
            }
        }

        one.Pen().ClearRect(0, 0, 300, 60);
        one.Pen().Font = "17px sans-serif";
        one.Pen().FillText("After the sheet was full", 4, 30);
        byte[] seen = one.Pen().GetImageData(0, 0, 300, 60).Data.Data;
        frame();
        other.Pen().Font = "17px sans-serif";
        other.Pen().FillText("After the sheet was full", 4, 30);
        Expect(Look.At(seen, other.Pen().GetImageData(0, 0, 300, 60).Data.Data, 300).Most == 0, "letters are right after the sheet was full, and full again");
    }

    private static void Forgotten(SdlArtist artist, Action frame)
    {
        long before = Bytes(artist);
        long most = 0;
        for (int i = 0; i < 40; i++)
        {
            Make();
            most = Math.Max(most, Bytes(artist));
            GC.Collect();
            GC.WaitForPendingFinalizers();
            for (int n = 0; n < 8; n++)
            {
                frame();
            }
        }

        Expect(Bytes(artist) - before < 6000000 && most - before is > 4000000 and < 30000000, $"textures of forgotten surfaces are given back: {before / 1024} KB before, at most {most / 1024}, {Bytes(artist) / 1024} after 40 times 5 MB");

        static void Make()
        {
            Surface large = new Surface(1000, 1000), small = new Surface(60, 60);
            large.Pen().FillRect(0, 0, 5, 5);
            small.Pen().FillRect(0, 0, 5, 5);
            for (int i = 0; i < 80; i++)
            {
                new Surface(100, 90).Pen().DrawAt(small, 0, 0);
            }
        }
    }

    private static long Bytes(SdlArtist artist) => artist.TextureBytes;

    private static void Settings()
    {
        Canvas pen = new Surface(20, 20).Pen();
        pen.FillStyle = "#112233";
        pen.FillStyle = "nonsense(1, 2)";
        pen.GlobalAlpha = 7;
        pen.LineWidth = -1;
        pen.LineJoin = "sharp";
        pen.GlobalCompositeOperation = "hue-ish";
        pen.FillRect(0, 0, 20, 20);
        byte[] pixels = pen.GetImageData(0, 0, 1, 1).Data.Data;
        Expect(pen.FillStyle == "#112233" && pen.GlobalAlpha == 1 && pen.LineWidth == 1 && pen.LineJoin == "miter" && pen.GlobalCompositeOperation == "source-over" && pixels[0] == 0x11 && pixels[3] == 255, "what is not understood changes nothing");
        for (int i = 0; i < 5; i++)
        {
            pen.Restore();
        }

        pen.Save();
        pen.BeginPath();
        pen.Clip();
        pen.FillStyle = "#ffffff";
        pen.FillRect(0, 0, 20, 20);
        pen.Restore();
        Expect(pen.GetImageData(5, 5, 1, 1).Data.Data[0] == 0x11, "a clip to nothing lets nothing through, until it is left");
    }
}
