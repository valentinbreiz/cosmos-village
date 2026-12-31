using System;
using System.IO;

namespace Village;

/// <summary>JPEG files as Pillow writes them, which is what Synapse makes its thumbnails with, against the pixels Pillow reads in them; then damaged.</summary>
internal static class JpegCheck
{
    public static int Run()
    {
        int bad = 0, read = 0, refused = 0;
        string[] files = Directory.GetFiles(Path.Combine(Window.Root, "ArtistCheck/out/jpegs"), "*.jpg");
        Array.Sort(files);
        foreach (string file in files)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            byte[] jpeg = File.ReadAllBytes(file);
            bool isRefused = name.StartsWith("no-", StringComparison.Ordinal);
            try
            {
                Png.Picture picture = Jpeg.Read(jpeg);
                byte[] right = isRefused ? Array.Empty<byte>() : File.ReadAllBytes(Path.ChangeExtension(file, ".rgba"));
                double sum = 0;
                for (int i = 0; i < right.Length; i++)
                {
                    sum += Math.Abs(right[i] - picture.Rgba[i]);
                }

                // Pillow smooths between the colours it has one of for four pixels: here each has its own four
                double apart = sum / Math.Max(1, right.Length), most = name.Contains("444") || name.Contains("grey") ? 0.6 : 2.5;
                bool isSame = !isRefused && right.Length == picture.Rgba.Length && apart <= most;
                bad += isSame ? 0 : 1;
                read++;
                Console.WriteLine($"{(isSame ? "ok    " : "WRONG ")}{name} {picture.Width}x{picture.Height}, {apart:F2} apart");
            }
            catch (InvalidDataException error)
            {
                bad += isRefused ? 0 : 1;
                refused++;
                Console.WriteLine((isRefused ? "ok    " : "WRONG ") + name + ": " + error.Message);
            }

            Random random = new Random(7);
            for (int i = 0; i < 1500; i++)
            {
                byte[] damaged = (byte[])jpeg.Clone();
                for (int n = random.Next(1, 5); n > 0; n--)
                {
                    damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
                }

                if (i % 5 == 0)
                {
                    Array.Resize(ref damaged, random.Next(damaged.Length));
                }

                try
                {
                    Jpeg.Read(damaged);
                }
                catch (InvalidDataException)
                {
                }
                catch (Exception error)
                {
                    bad++;
                    Console.WriteLine("WRONG " + name + ", damaged: " + error);
                }
            }
        }

        Console.WriteLine($"{read} read, {refused} refused, {bad} wrong");
        return bad == 0 && read > 0 ? 0 : 1;
    }
}
