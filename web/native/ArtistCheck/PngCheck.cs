using System;
using System.IO;

namespace Village;

/// <summary>PNG files written by another program, of every kind, against the pixels it says are in them; then the same files, damaged.</summary>
internal static class PngCheck
{
    public static int Run()
    {
        int bad = 0, read = 0, refused = 0;
        foreach (string file in Directory.GetFiles(Path.Combine(Window.Root, "ArtistCheck/out/pngs"), "*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            byte[] png = File.ReadAllBytes(file);
            bool isRefused = name.StartsWith("no-", StringComparison.Ordinal);
            try
            {
                Png.Picture picture = Png.Read(png);
                byte[] right = isRefused ? Array.Empty<byte>() : File.ReadAllBytes(Path.ChangeExtension(file, ".rgba"));
                bool isSame = picture.Rgba.AsSpan(0, picture.Width * picture.Height * 4).SequenceEqual(right);
                bad += isSame ? 0 : 1;
                read++;
                Console.WriteLine((isSame ? "ok    " : "WRONG ") + name + " " + picture.Width + "x" + picture.Height);
            }
            catch (InvalidDataException error)
            {
                bad += isRefused ? 0 : 1;
                refused++;
                Console.WriteLine((isRefused ? "ok    " : "WRONG ") + name + ": " + error.Message);
            }

            if (png.Length < 20000)
            {
                bad += Damage(png, name);
            }
        }

        Console.WriteLine($"{read} read, {refused} refused, {bad} wrong");
        return bad == 0 ? 0 : 1;
    }

    /// <summary>Thousands of files with a few bytes changed, their sums made right again so that the damage goes deep, and cut short.</summary>
    private static int Damage(byte[] png, string name)
    {
        Random random = new Random(7);
        int other = 0, kept = 0;
        for (int i = 0; i < 4000; i++)
        {
            byte[] damaged = (byte[])png.Clone();
            for (int n = random.Next(1, 4); n > 0; n--)
            {
                damaged[random.Next(8, damaged.Length)] = (byte)random.Next(256);
            }

            if (i % 4 != 0)
            {
                Mend(damaged);
            }

            if (i % 7 == 0)
            {
                Array.Resize(ref damaged, random.Next(damaged.Length));
            }

            try
            {
                Png.Read(damaged);
                kept++;
            }
            catch (InvalidDataException)
            {
            }
            catch (Exception error)
            {
                other++;
                Console.WriteLine("WRONG " + name + ", damaged: " + error);
            }
        }

        Console.WriteLine($"      4000 damaged: {kept} read all the same, {other} ended in another error");
        return other;
    }

    private static void Mend(byte[] png)
    {
        int at = 8;
        while (at + 12 <= png.Length)
        {
            uint length = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(at));
            if (length > png.Length - at - 12)
            {
                return;
            }

            uint sum = uint.MaxValue;
            foreach (byte one in png.AsSpan(at + 4, (int)length + 4))
            {
                sum ^= one;
                for (int bit = 0; bit < 8; bit++)
                {
                    sum = (sum & 1) != 0 ? 0xedb88320 ^ (sum >> 1) : sum >> 1;
                }
            }

            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(at + 8 + (int)length), ~sum);
            at += 12 + (int)length;
        }
    }
}
