using System;
using System.Buffers.Binary;
using System.IO;

namespace Village;

/// <summary>Two pictures one beside the other: how far apart their pixels are.</summary>
internal sealed class Look
{
    public int Pixels, Over1, Over2, Over8, Over32, Alone, Most, MostX, MostY;

    public static Look At(byte[] ours, byte[] theirs, int width)
    {
        Look look = new Look { Pixels = theirs.Length / 4 };
        byte[] a = (byte[])ours.Clone(), b = (byte[])theirs.Clone();
        // As they are seen: a colour nobody sees may be any
        Alphas.Multiply(a);
        Alphas.Multiply(b);
        for (int i = 0; i < b.Length; i += 4)
        {
            int far = 0;
            for (int n = i; n < i + 4; n++)
            {
                far = Math.Max(far, Math.Abs(a[n] - b[n]));
            }

            look.Over1 += far > 1 ? 1 : 0;
            look.Over2 += far > 2 ? 1 : 0;
            look.Over8 += far > 8 ? 1 : 0;
            look.Over32 += far > 32 ? 1 : 0;
            look.Alone += far > 8 && !IsBeside(a, b, i, width) ? 1 : 0;
            if (far > look.Most)
            {
                (look.Most, look.MostX, look.MostY) = (far, i / 4 % width, i / 4 / width);
            }
        }

        return look;
    }

    /// <summary>
    /// Whether one of the four pixels beside ours is the right one: artwork drawn 2.6
    /// times larger has columns that fall right between two of its pixels, and which
    /// one a renderer takes there is a matter of its last bit.
    /// </summary>
    private static bool IsBeside(byte[] ours, byte[] theirs, int at, int width)
    {
        Span<int> steps = stackalloc int[4] { -4, 4, -width * 4, width * 4 };
        foreach (int step in steps)
        {
            int beside = at + step, far = 0;
            for (int n = 0; n < 4 && beside >= 0 && beside < ours.Length; n++)
            {
                far = Math.Max(far, Math.Abs(ours[beside + n] - theirs[at + n]));
            }

            if (beside >= 0 && beside < ours.Length && far <= 2)
            {
                return true;
            }
        }

        return false;
    }

    private string Share(int count) => (100.0 * count / Pixels).ToString("0.000") + "%";

    public override string ToString() => ">2 " + Share(Over2) + "  >8 " + Share(Over8) + "  >32 " + Share(Over32) + "  >8 and beside too " + Share(Alone) + "  most " + Most + (Most > 0 ? " at " + MostX + "," + MostY : "");

    /// <summary>Ours, theirs, and what differs, eight times over, side by side.</summary>
    public static void Save(string file, byte[] ours, byte[] theirs, int width, int height)
    {
        byte[] all = new byte[width * 3 * height * 4];
        for (int i = 0; i < width * height; i++)
        {
            int x = i % width, y = i / width;
            for (int n = 0; n < 4; n++)
            {
                int a = ours[(i * 4) + n], b = theirs[(i * 4) + n], row = ((y * width * 3) + x) * 4;
                all[row + n] = (byte)a;
                all[row + (width * 4) + n] = (byte)b;
                all[row + (width * 8) + n] = n == 3 ? (byte)255 : (byte)Math.Min(255, Math.Abs(a - b) * 8);
            }
        }

        SavePng(file, all, width * 3, height);
    }

    public static void SavePng(string file, byte[] rgba, int width, int height) => File.WriteAllBytes(file, Png(rgba, width, height));

    public static byte[] Png(byte[] rgba, int width, int height)
    {
        // Each row after how it is written: as it is
        byte[] rows = new byte[((width * 4) + 1) * height];
        for (int y = 0; y < height; y++)
        {
            rgba.AsSpan(y * width * 4, width * 4).CopyTo(rows.AsSpan((y * ((width * 4) + 1)) + 1));
        }

        MemoryStream to = new MemoryStream();
        to.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        byte[] head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, width);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height);
        (head[8], head[9]) = (8, 6);
        Chunk(to, "IHDR"u8, head);
        Chunk(to, "IDAT"u8, Zip.Pack(rows));
        Chunk(to, "IEND"u8, Array.Empty<byte>());
        return to.ToArray();
    }

    private static void Chunk(Stream to, ReadOnlySpan<byte> name, byte[] body)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
        to.Write(number);
        byte[] all = new byte[body.Length + 4];
        name.CopyTo(all);
        body.CopyTo(all, 4);
        to.Write(all);
        uint sum = uint.MaxValue;
        foreach (byte one in all)
        {
            sum ^= one;
            for (int bit = 0; bit < 8; bit++)
            {
                sum = (sum & 1) != 0 ? 0xedb88320 ^ (sum >> 1) : sum >> 1;
            }
        }

        BinaryPrimitives.WriteUInt32BigEndian(number, ~sum);
        to.Write(number);
    }
}
