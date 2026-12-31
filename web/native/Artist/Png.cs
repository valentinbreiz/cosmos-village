using System;
using System.Buffers.Binary;
using System.IO;

namespace Village;

/// <summary>
/// Reads a PNG of 8 bits a sample, any colour type, not interlaced. All of it is
/// checked, sums included: a damaged file is an InvalidDataException, and nothing else.
/// </summary>
public static class Png
{
    /// <summary>A larger picture is refused before anything is made for it: the atlas of the game has 6.4 million pixels.</summary>
    public const int MostPixels = 40_000_000;
    private const int LongestSide = 32768;

    public struct Picture
    {
        public int Width, Height;
        /// <summary>Red, green, blue and alpha, not multiplied, a byte each. It may be longer than the picture.</summary>
        public byte[] Rgba;
    }

    private const uint Header = 0x49484452, Palette = 0x504c5445, Holes = 0x74524e53, Data = 0x49444154, End = 0x49454e44;
    private static readonly uint[] s_sums = MakeSums();

    private static uint[] MakeSums()
    {
        uint[] sums = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint sum = i;
            for (int bit = 0; bit < 8; bit++)
            {
                sum = (sum & 1) != 0 ? 0xedb88320 ^ (sum >> 1) : sum >> 1;
            }

            sums[i] = sum;
        }

        return sums;
    }

    private static uint SumOf(ReadOnlySpan<byte> bytes)
    {
        uint sum = uint.MaxValue;
        foreach (byte one in bytes)
        {
            sum = s_sums[(sum ^ one) & 255] ^ (sum >> 8);
        }

        return ~sum;
    }

    private static InvalidDataException Wrong(string why) => new InvalidDataException("PNG: " + why);

    public static Picture Read(ReadOnlySpan<byte> file)
    {
        if (file.Length < 8 || BinaryPrimitives.ReadUInt64BigEndian(file) != 0x89504e470d0a1a0a)
        {
            throw Wrong("not one");
        }

        ReadOnlySpan<byte> palette = default, holes = default;
        int width = 0, height = 0, kind = -1, packedLength = 0;
        byte[] packed = Array.Empty<byte>();
        ReadOnlySpan<byte> rest = file.Slice(8);
        while (true)
        {
            if (rest.Length < 12)
            {
                throw Wrong("cut short");
            }

            uint length = BinaryPrimitives.ReadUInt32BigEndian(rest), name = BinaryPrimitives.ReadUInt32BigEndian(rest.Slice(4));
            if (length > rest.Length - 12)
            {
                throw Wrong("cut short");
            }

            ReadOnlySpan<byte> body = rest.Slice(8, (int)length);
            if (SumOf(rest.Slice(4, (int)length + 4)) != BinaryPrimitives.ReadUInt32BigEndian(rest.Slice(8 + (int)length)))
            {
                throw Wrong("a sum is wrong");
            }

            rest = rest.Slice(12 + (int)length);
            if (name == Header)
            {
                kind = ReadHeader(body, kind, out width, out height);
            }
            else if (kind < 0)
            {
                throw Wrong("no header");
            }
            else if (name == Palette)
            {
                palette = body;
            }
            else if (name == Holes)
            {
                holes = body;
            }
            else if (name == Data)
            {
                // In as many pieces as whoever wrote it liked: put together, in room for all that is left
                if (packed.Length == 0)
                {
                    packed = new byte[body.Length + rest.Length];
                }

                body.CopyTo(packed.AsSpan(packedLength));
                packedLength += body.Length;
            }
            else if (name == End)
            {
                break;
            }
            else if ((name & 0x20000000) == 0)
            {
                throw Wrong("a part one must know, and that is not known");
            }
        }

        return Unpack(packed.AsSpan(0, packedLength), width, height, kind, palette, holes);
    }

    private static int ReadHeader(ReadOnlySpan<byte> body, int kind, out int width, out int height)
    {
        if (kind >= 0 || body.Length != 13)
        {
            throw Wrong("a wrong header");
        }

        uint wide = BinaryPrimitives.ReadUInt32BigEndian(body), high = BinaryPrimitives.ReadUInt32BigEndian(body.Slice(4));
        if (wide == 0 || high == 0 || wide > LongestSide || high > LongestSide || (long)wide * high > MostPixels)
        {
            throw Wrong("too large, or empty");
        }

        if (body[8] != 8 || body[9] is not (0 or 2 or 3 or 4 or 6) || body[10] != 0 || body[11] != 0 || body[12] != 0)
        {
            throw Wrong("of a kind that is not read: 8 bits a sample, not interlaced");
        }

        (width, height) = ((int)wide, (int)high);
        return body[9];
    }

    private static Picture Unpack(ReadOnlySpan<byte> packed, int width, int height, int kind, ReadOnlySpan<byte> palette, ReadOnlySpan<byte> holes)
    {
        int samples = kind switch { 0 or 3 => 1, 4 => 2, 2 => 3, _ => 4 }, wide = width * samples;
        if (kind == 3 && (palette.Length == 0 || palette.Length % 3 != 0 || palette.Length > 768))
        {
            throw Wrong("no palette");
        }

        byte[] rows = new byte[(wide + 1) * height];
        Inflate.Read(packed, rows);
        byte[] pixels = kind == 6 ? rows : new byte[width * height * 4];
        ReadOnlySpan<byte> above = new byte[wide];
        for (int y = 0; y < height; y++)
        {
            Span<byte> row = rows.AsSpan((y * (wide + 1)) + 1, wide);
            Restore(rows[y * (wide + 1)], row, above, samples);
            above = row;
        }

        // Red, green, blue and alpha already: each row only moves up over what told how it was written
        for (int y = 0; y < height; y++)
        {
            ReadOnlySpan<byte> row = rows.AsSpan((y * (wide + 1)) + 1, wide);
            Span<byte> to = pixels.AsSpan(y * width * 4, width * 4);
            if (kind == 6)
            {
                row.CopyTo(to);
            }
            else
            {
                Widen(kind, row, to, palette, holes);
            }
        }

        return new Picture { Width = width, Height = height, Rgba = pixels };
    }

    private static void Widen(int kind, ReadOnlySpan<byte> row, Span<byte> to, ReadOnlySpan<byte> palette, ReadOnlySpan<byte> holes)
    {
        // Of a grey or a colour with one that is not seen, that one is on two bytes, the first 0
        int hole = kind == 0 && holes.Length == 2 && holes[0] == 0 ? holes[1] : -1;
        bool hasHole = kind == 2 && holes.Length == 6 && (holes[0] | holes[2] | holes[4]) == 0;
        for (int i = 0, x = 0; i < to.Length; i += 4)
        {
            byte alpha = 255;
            if (kind == 3)
            {
                int at = row[x++];
                if (at * 3 >= palette.Length)
                {
                    throw Wrong("a colour that is not in its palette");
                }

                palette.Slice(at * 3, 3).CopyTo(to.Slice(i));
                alpha = at < holes.Length ? holes[at] : (byte)255;
            }
            else if (kind == 2)
            {
                row.Slice(x, 3).CopyTo(to.Slice(i));
                x += 3;
                if (hasHole && to[i] == holes[1] && to[i + 1] == holes[3] && to[i + 2] == holes[5])
                {
                    alpha = 0;
                }
            }
            else
            {
                byte grey = row[x++];
                to[i] = to[i + 1] = to[i + 2] = grey;
                alpha = kind == 4 ? row[x++] : grey == hole ? (byte)0 : (byte)255;
            }

            to[i + 3] = alpha;
        }
    }

    /// <summary>A row is written as what differs from the pixel before it, from the row above, or from both.</summary>
    private static void Restore(byte how, Span<byte> row, ReadOnlySpan<byte> above, int step)
    {
        above = above.Slice(0, row.Length);
        switch (how)
        {
            case 0:
                return;
            case 1:
                for (int i = step; i < row.Length; i++)
                {
                    row[i] += row[i - step];
                }

                return;
            case 2:
                for (int i = 0; i < row.Length; i++)
                {
                    row[i] += above[i];
                }

                return;
            case 3:
                for (int i = 0; i < row.Length; i++)
                {
                    row[i] += (byte)(((i < step ? 0 : row[i - step]) + above[i]) >> 1);
                }

                return;
            case 4:
                for (int i = 0; i < Math.Min(step, row.Length); i++)
                {
                    row[i] += above[i];
                }

                for (int i = step; i < row.Length; i++)
                {
                    int left = row[i - step], up = above[i], corner = above[i - step], toLeft = Math.Abs(up - corner), toUp = Math.Abs(left - corner), toCorner = Math.Abs(left + up - (2 * corner));
                    row[i] += (byte)(toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner);
                }

                return;
            default:
                throw Wrong("a row written in no known way");
        }
    }
}

/// <summary>Colours multiplied by their alpha, as they are on a texture, and back.</summary>
internal static class Alphas
{
    /// <summary>In place. True when all of it is opaque.</summary>
    public static bool Multiply(Span<byte> pixels)
    {
        bool isOpaque = true;
        for (int i = 0; i + 3 < pixels.Length; i += 4)
        {
            int alpha = pixels[i + 3];
            if (alpha == 255)
            {
                continue;
            }

            isOpaque = false;
            pixels[i] = Part(pixels[i] * alpha);
            pixels[i + 1] = Part(pixels[i + 1] * alpha);
            pixels[i + 2] = Part(pixels[i + 2] * alpha);
        }

        return isOpaque;
    }

    /// <summary>Divided by 255, to the nearest.</summary>
    private static byte Part(int product)
    {
        product += 128;
        return (byte)((product + (product >> 8)) >> 8);
    }

    public static void Divide(Span<byte> pixels)
    {
        for (int i = 0; i + 3 < pixels.Length; i += 4)
        {
            int alpha = pixels[i + 3];
            if (alpha == 255)
            {
                continue;
            }

            for (int n = i; n < i + 3; n++)
            {
                pixels[n] = alpha == 0 ? (byte)0 : (byte)Math.Min(255, ((pixels[n] * 255) + (alpha / 2)) / alpha);
            }
        }
    }
}
