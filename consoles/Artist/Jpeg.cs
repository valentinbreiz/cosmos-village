using System;
using System.Buffers.Binary;
using System.IO;

namespace Village;

/// <summary>
/// Reads a JPEG as a homeserver makes one of a member's picture: 8 bits a sample, sequential, grey or of three colours. One that
/// is progressive is refused, as a damaged one: InvalidDataException, and nothing else.
/// </summary>
public static class Jpeg
{
    /// <summary>A picture of a person is of 96 by 96.</summary>
    private const int MostPixels = 4_000_000;

    private static readonly byte[] s_zigzag =
    {
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63,
    };
    private static readonly float[] s_waves = MakeWaves();

    /// <summary>For each place of a row of eight, how much each of the eight waves is there.</summary>
    private static float[] MakeWaves()
    {
        float[] waves = new float[64];
        for (int x = 0; x < 8; x++)
        {
            for (int u = 0; u < 8; u++)
            {
                waves[(x * 8) + u] = (float)((u == 0 ? Math.Sqrt(0.125) : 0.5) * Math.Cos(((2 * x) + 1) * u * Math.PI / 16));
            }
        }

        return waves;
    }

    private static InvalidDataException Wrong(string why) => new InvalidDataException("JPEG: " + why);

    public static bool Is(ReadOnlySpan<byte> file) => file.Length > 3 && file[0] == 0xff && file[1] == 0xd8 && file[2] == 0xff;

    public static Png.Picture Read(ReadOnlySpan<byte> file)
    {
        try
        {
            return new Reader(file).All();
        }
        catch (Exception error) when (error is IndexOutOfRangeException or ArgumentException)
        {
            throw Wrong("cut short, or it says what cannot be");
        }
    }

    /// <summary>How many codes there are of each length, and what each stands for.</summary>
    private sealed class Codes
    {
        public readonly int[] Last = new int[18], First = new int[17], At = new int[17];
        public byte[] Values = Array.Empty<byte>();
    }

    private sealed class Part
    {
        public int Id, Across, Down, Table, Before, Wide;
        public Codes? Even, Uneven;
        public byte[] Samples = Array.Empty<byte>();
    }

    private ref struct Reader
    {
        private readonly ReadOnlySpan<byte> _file;
        private int _at, _bits, _many;
        private readonly int[][] _tables;
        private readonly Codes?[] _codes;
        private Part[] _parts;
        private int _width, _height, _restart, _most, _mostDown;

        public Reader(ReadOnlySpan<byte> file)
        {
            _file = file;
            _at = 2;
            _bits = _many = _width = _height = _restart = _most = _mostDown = 0;
            _tables = new int[4][];
            _codes = new Codes?[8];
            _parts = Array.Empty<Part>();
        }

        public Png.Picture All()
        {
            if (!Is(_file))
            {
                throw Wrong("not one");
            }

            while (true)
            {
                if (_file[_at++] != 0xff)
                {
                    throw Wrong("no part where one begins");
                }

                int kind = _file[_at++];
                while (kind == 0xff)
                {
                    kind = _file[_at++];
                }

                int length = BinaryPrimitives.ReadUInt16BigEndian(_file.Slice(_at));
                ReadOnlySpan<byte> body = _file.Slice(_at + 2, length - 2);
                _at += length;
                switch (kind)
                {
                    case 0xdb: ReadTables(body); break;
                    case 0xc4: ReadCodes(body); break;
                    case 0xdd: _restart = BinaryPrimitives.ReadUInt16BigEndian(body); break;
                    case 0xc0 or 0xc1: ReadFrame(body); break;
                    case 0xda:
                        ReadScan(body);
                        return Coloured();
                    case (>= 0xc2 and <= 0xcf) and not 0xc8 and not 0xcc: throw Wrong("of a kind that is not read");
                    case 0xd9: throw Wrong("nothing in it");
                }
            }
        }

        private readonly void ReadTables(ReadOnlySpan<byte> body)
        {
            while (body.Length > 0)
            {
                bool isWide = body[0] >> 4 != 0;
                int[] table = _tables[body[0] & 15] = new int[64];
                body = body.Slice(1);
                for (int i = 0; i < 64; i++)
                {
                    table[s_zigzag[i]] = isWide ? BinaryPrimitives.ReadUInt16BigEndian(body.Slice(i * 2)) : body[i];
                }

                body = body.Slice(isWide ? 128 : 64);
            }
        }

        private readonly void ReadCodes(ReadOnlySpan<byte> body)
        {
            while (body.Length > 0)
            {
                Codes codes = new Codes();
                int code = 0, all = 0;
                for (int length = 1; length <= 16; length++)
                {
                    int many = body[length];
                    codes.First[length] = code;
                    codes.At[length] = all;
                    code += many;
                    all += many;
                    codes.Last[length] = many == 0 ? -1 : code - 1;
                    code <<= 1;
                }

                codes.Values = body.Slice(17, all).ToArray();
                _codes[((body[0] >> 4) & 1) * 4 + (body[0] & 3)] = codes;
                body = body.Slice(17 + all);
            }
        }

        private void ReadFrame(ReadOnlySpan<byte> body)
        {
            if (body[0] != 8 || _parts.Length > 0)
            {
                throw Wrong("of a kind that is not read");
            }

            _height = BinaryPrimitives.ReadUInt16BigEndian(body.Slice(1));
            _width = BinaryPrimitives.ReadUInt16BigEndian(body.Slice(3));
            if (_width == 0 || _height == 0 || (long)_width * _height > MostPixels || body[5] is not (1 or 3))
            {
                throw Wrong("too large, or empty, or of other colours");
            }

            _parts = new Part[body[5]];
            for (int i = 0; i < _parts.Length; i++)
            {
                Part part = _parts[i] = new Part { Id = body[6 + (i * 3)], Across = body[7 + (i * 3)] >> 4, Down = body[7 + (i * 3)] & 15, Table = body[8 + (i * 3)] };
                if (part.Across is not (1 or 2 or 4) || part.Down is not (1 or 2 or 4))
                {
                    throw Wrong("of a kind that is not read");
                }

                // One alone is not shared with any other
                if (_parts.Length == 1)
                {
                    part.Across = part.Down = 1;
                }

                _most = Math.Max(_most, part.Across);
                _mostDown = Math.Max(_mostDown, part.Down);
            }
        }

        private void ReadScan(ReadOnlySpan<byte> body)
        {
            if (_parts.Length == 0 || body[0] != _parts.Length)
            {
                throw Wrong("of a kind that is not read");
            }

            for (int i = 0; i < _parts.Length; i++)
            {
                if (body[1 + (i * 2)] != _parts[i].Id)
                {
                    throw Wrong("its colours are not in their order");
                }

                int codes = body[2 + (i * 2)];
                _parts[i].Even = _codes[(codes >> 4) & 3];
                _parts[i].Uneven = _codes[4 + (codes & 3)];
            }

            int across = (_width + (8 * _most) - 1) / (8 * _most), down = (_height + (8 * _mostDown) - 1) / (8 * _mostDown);
            foreach (Part part in _parts)
            {
                part.Wide = across * part.Across * 8;
                part.Samples = new byte[part.Wide * down * part.Down * 8];
            }

            Span<float> block = stackalloc float[64];
            int left = _restart;
            for (int y = 0; y < down; y++)
            {
                for (int x = 0; x < across; x++)
                {
                    if (_restart > 0 && left-- == 0)
                    {
                        Restart();
                        left = _restart - 1;
                    }

                    foreach (Part part in _parts)
                    {
                        for (int n = 0; n < part.Across * part.Down; n++)
                        {
                            ReadBlock(part, block);
                            int row = (y * part.Down) + (n / part.Across), column = (x * part.Across) + (n % part.Across);
                            Draw(block, part.Samples.AsSpan((row * 8 * part.Wide) + (column * 8)), part.Wide);
                        }
                    }
                }
            }
        }

        private void Restart()
        {
            _bits = _many = 0;
            if (_file[_at] != 0xff || _file[_at + 1] is < 0xd0 or > 0xd7)
            {
                throw Wrong("no mark where one is due");
            }

            _at += 2;
            foreach (Part part in _parts)
            {
                part.Before = 0;
            }
        }

        private int Bit()
        {
            if (_many == 0)
            {
                _bits = _file[_at];
                if (_bits == 0xff)
                {
                    // A mark ends the scan: what is missing of it is nought, as every reader has it
                    if (_file[_at + 1] != 0)
                    {
                        _bits = 0;
                        _at -= 2;
                    }

                    _at++;
                }

                _at++;
                _many = 8;
            }

            return (_bits >> --_many) & 1;
        }

        private int Next(Codes? codes)
        {
            if (codes == null)
            {
                throw Wrong("a table is missing");
            }

            int code = 0;
            for (int length = 1; length <= 16; length++)
            {
                code = (code << 1) | Bit();
                if (code <= codes.Last[length])
                {
                    return codes.Values[codes.At[length] + code - codes.First[length]];
                }
            }

            throw Wrong("no such code");
        }

        /// <summary>A number of so many bits, of which the lower half stands for those under nought.</summary>
        private int Number(int bits)
        {
            int number = 0;
            for (int i = 0; i < bits; i++)
            {
                number = (number << 1) | Bit();
            }

            return bits == 0 || number >= 1 << (bits - 1) ? number : number - (1 << bits) + 1;
        }

        private void ReadBlock(Part part, scoped Span<float> block)
        {
            int[] table = _tables[part.Table] ?? throw Wrong("a table is missing");
            block.Clear();
            part.Before += Number(Next(part.Even) & 15);
            block[0] = part.Before * table[0];
            for (int i = 1; i < 64; i++)
            {
                int said = Next(part.Uneven), none = said >> 4, bits = said & 15;
                if (bits == 0)
                {
                    if (none < 15)
                    {
                        return;
                    }

                    i += 15;
                    continue;
                }

                i += none;
                int place = s_zigzag[i];
                block[place] = Number(bits) * table[place];
            }
        }

        /// <summary>From waves to samples: the rows, then the columns.</summary>
        private static void Draw(ReadOnlySpan<float> block, Span<byte> to, int wide)
        {
            Span<float> rows = stackalloc float[64];
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float sum = 0;
                    for (int u = 0; u < 8; u++)
                    {
                        sum += s_waves[(x * 8) + u] * block[(y * 8) + u];
                    }

                    rows[(y * 8) + x] = sum;
                }
            }

            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float sum = 128.5f;
                    for (int v = 0; v < 8; v++)
                    {
                        sum += s_waves[(y * 8) + v] * rows[(v * 8) + x];
                    }

                    to[(y * wide) + x] = (byte)Math.Clamp(sum, 0, 255);
                }
            }
        }

        private readonly Png.Picture Coloured()
        {
            byte[] rgba = new byte[_width * _height * 4];
            Part light = _parts[0];
            for (int y = 0, to = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++, to += 4)
                {
                    float bright = Sample(light, x, y), blue = 0, red = 0;
                    if (_parts.Length == 3)
                    {
                        blue = Sample(_parts[1], x, y) - 128;
                        red = Sample(_parts[2], x, y) - 128;
                    }

                    rgba[to] = Byte(bright + (1.402f * red));
                    rgba[to + 1] = Byte(bright - (0.344136f * blue) - (0.714136f * red));
                    rgba[to + 2] = Byte(bright + (1.772f * blue));
                    rgba[to + 3] = 255;
                }
            }

            return new Png.Picture { Width = _width, Height = _height, Rgba = rgba };
        }

        private static byte Byte(float x) => (byte)Math.Clamp(x + 0.5f, 0, 255);

        private readonly byte Sample(Part part, int x, int y) => part.Samples[(y * part.Down / _mostDown * part.Wide) + (x * part.Across / _most)];
    }
}
