using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>
/// The artwork, in a twentieth of its room and with every colour as it was: by
/// squares of 8 pixels, each kept once, that have sixteen colours at most but for
/// a few. A part of it is unfolded when something on it is drawn.
/// </summary>
internal sealed class Stock : Store
{
    private const int Square = 8, Pixels = Square * Square, MostColours = 16, Plain = 31;

    /// <summary>For each square where it is in _kept, times 32, and how many colours it has; 0 for an empty one, Plain for one kept as it is.</summary>
    private readonly int[] _squares;
    private uint[] _kept = new uint[1 << 16];
    private int _used;
    private readonly int _across;
    /// <summary>Null where it is only made to be written down.</summary>
    private readonly SdlArtist? _artist;

    private Stock(SdlArtist? artist, int width, int height) : base(width, height)
    {
        _artist = artist;
        _across = (width + Square - 1) / Square;
        _squares = new int[_across * ((height + Square - 1) / Square)];
    }

    public override void Make(int part, Patches.Page page, int x, int y, bool isUnseen)
    {
        int left = LeftOf(part), top = TopOf(part);
        Span<uint> room = MemoryMarshal.Cast<byte, uint>(_artist!.Room(Whole * Whole * 4)).Slice(0, Whole * Whole);
        room.Clear();
        int x0 = Math.Max(0, left), y0 = Math.Max(0, top), x1 = Math.Min(Width, left + Whole), y1 = Math.Min(Height, top + Whole);
        for (int row = y0 / Square; row * Square < y1; row++)
        {
            for (int column = x0 / Square; column * Square < x1; column++)
            {
                int square = _squares[(row * _across) + column];
                if (square != 0)
                {
                    Unfold(square, room, (column * Square) - left, (row * Square) - top);
                }
            }
        }

        Extend(room, x0 - left, y0 - top, x1 - left, y1 - top);
        page.Shared.Plate.Upload(x, y, Whole, Whole, MemoryMarshal.AsBytes(room), isUnseen);
    }

    /// <summary>What is past the picture is as its last pixel: a browser smooths with that one there.</summary>
    private static void Extend(Span<uint> room, int left, int top, int right, int bottom)
    {
        for (int row = top; row < bottom && (left > 0 || right < Whole); row++)
        {
            Span<uint> pixels = room.Slice(row * Whole, Whole);
            pixels.Slice(0, left).Fill(pixels[left]);
            pixels.Slice(right).Fill(pixels[right - 1]);
        }

        for (int row = 0; row < Whole; row++)
        {
            if (row < top || row >= bottom)
            {
                room.Slice((row < top ? top : bottom - 1) * Whole, Whole).CopyTo(room.Slice(row * Whole));
            }
        }
    }

    /// <summary>A square at (x, y) of the part, that it may stick out of.</summary>
    private void Unfold(int square, Span<uint> room, int x, int y)
    {
        int colours = square & 31;
        ReadOnlySpan<uint> kept = _kept.AsSpan(square >> 5);
        int from = Math.Max(0, -x), to = Math.Min(Square, Whole - x);
        for (int row = Math.Max(0, -y); row < Math.Min(Square, Whole - y); row++)
        {
            Span<uint> into = room.Slice(((y + row) * Whole) + x + from, to - from);
            if (colours == Plain)
            {
                kept.Slice((row * Square) + from, to - from).CopyTo(into);
                continue;
            }

            uint bits = kept[colours + row] >> (4 * from);
            for (int i = 0; i < into.Length; i++)
            {
                into[i] = kept[(int)(bits & 15)];
                bits >>= 4;
            }
        }
    }

    // --- written down, and read again: a 3DS takes four seconds to unpack that PNG ---

    private static ReadOnlySpan<byte> Magic => "STOCK001"u8;

    /// <summary>What Read takes: of a PNG.</summary>
    public static byte[] Write(ReadOnlySpan<byte> png)
    {
        Folder folder = new Folder(null);
        Png.Read(png, folder);
        Stock stock = folder.Stock;
        int[] head = { stock.Width, stock.Height, folder.IsOpaque ? 1 : 0, stock._used };
        byte[] made = new byte[Magic.Length + ((head.Length + stock._squares.Length + stock._used) * 4)];
        Magic.CopyTo(made);
        Span<byte> to = made.AsSpan(Magic.Length);
        MemoryMarshal.AsBytes<int>(head).CopyTo(to);
        MemoryMarshal.AsBytes<int>(stock._squares).CopyTo(to.Slice(head.Length * 4));
        MemoryMarshal.AsBytes(stock._kept.AsSpan(0, stock._used)).CopyTo(to.Slice((head.Length + stock._squares.Length) * 4));
        return made;
    }

    public static bool Is(ReadOnlySpan<byte> file) => file.StartsWith(Magic);

    /// <summary>For a file that came with the program: it is as Write made it.</summary>
    public static Stock Read(SdlArtist artist, ReadOnlySpan<byte> file, out bool isOpaque)
    {
        ReadOnlySpan<int> all = MemoryMarshal.Cast<byte, int>(file.Slice(Magic.Length));
        Stock stock = new Stock(artist, all[0], all[1]) { _used = all[3] };
        isOpaque = all[2] != 0;
        all.Slice(4, stock._squares.Length).CopyTo(stock._squares);
        stock._kept = MemoryMarshal.Cast<int, uint>(all.Slice(4 + stock._squares.Length, stock._used)).ToArray();
        return stock;
    }

    // --- made from a PNG, as its rows come ---

    /// <summary>Folds the rows of a picture, eight at a time.</summary>
    internal sealed class Folder : Png.Rows
    {
        private readonly SdlArtist? _artist;
        private Stock _stock = null!;
        private uint[] _rows = Array.Empty<uint>();
        private int _wide;
        private bool _isOpaque = true;
        /// <summary>The squares there are, by what is on them: the place of each in _found, plus one.</summary>
        private readonly int[] _known = new int[1 << 16];
        private int[] _found = new int[1 << 12];
        private int _count;
        private readonly uint[] _colours = new uint[MostColours], _folded = new uint[MostColours + Square], _whole = new uint[Pixels];

        public Folder(SdlArtist? artist) { _artist = artist; }

        public Stock Stock => _stock;
        public bool IsOpaque => _isOpaque;

        public override void Begin(int width, int height)
        {
            _stock = new Stock(_artist, width, height);
            _wide = _stock._across * Square;
            _rows = new uint[_wide * Square];
        }

        public override void Row(int y, Span<byte> pixels)
        {
            _isOpaque &= Alphas.Multiply(pixels);
            MemoryMarshal.Cast<byte, uint>(pixels).CopyTo(_rows.AsSpan(y % Square * _wide));
            if (y % Square != Square - 1 && y != _stock.Height - 1)
            {
                return;
            }

            for (int column = 0; column < _stock._across; column++)
            {
                _stock._squares[(y / Square * _stock._across) + column] = Fold(column * Square);
            }

            Array.Clear(_rows);
        }

        private int Fold(int at)
        {
            uint any = 0;
            for (int row = 0; row < Square; row++)
            {
                ReadOnlySpan<uint> pixels = _rows.AsSpan(at + (row * _wide), Square);
                pixels.CopyTo(_whole.AsSpan(row * Square));
                any |= pixels[0] | pixels[1] | pixels[2] | pixels[3] | pixels[4] | pixels[5] | pixels[6] | pixels[7];
            }

            if (any == 0)
            {
                return 0;
            }

            int count = 0;
            uint last = 0, code = 0;
            for (int row = 0; row < Square; row++)
            {
                uint bits = 0;
                for (int x = 0; x < Square; x++)
                {
                    uint colour = _whole[(row * Square) + x];
                    if (count == 0 || colour != last)
                    {
                        last = colour;
                        code = 0;
                        while (code < count && _colours[code] != colour)
                        {
                            code++;
                        }

                        if (code == count)
                        {
                            if (count == MostColours)
                            {
                                return Keep(_whole, Plain);
                            }

                            _colours[count++] = colour;
                        }
                    }

                    bits |= code << (4 * x);
                }

                _folded[MostColours + row] = bits;
            }

            // The colours, then the rows, with nothing between
            _colours.AsSpan(0, count).CopyTo(_folded);
            _folded.AsSpan(MostColours, Square).CopyTo(_folded.AsSpan(count));
            return Keep(_folded.AsSpan(0, count + Square), count);
        }

        private int Keep(ReadOnlySpan<uint> square, int colours)
        {
            uint sum = (uint)colours;
            foreach (uint one in square)
            {
                sum = (BitOperations.RotateLeft(sum, 5) ^ one) * 0x9e3779b1;
            }

            int place = (int)(sum >> 16);
            for (; _known[place] != 0; place = (place + 1) & 0xffff)
            {
                int known = _found[_known[place] - 1];
                if ((known & 31) == colours && _stock._kept.AsSpan(known >> 5, square.Length).SequenceEqual(square))
                {
                    return known;
                }
            }

            if (_stock._used + square.Length > _stock._kept.Length)
            {
                Array.Resize(ref _stock._kept, _stock._kept.Length * 2);
            }

            square.CopyTo(_stock._kept.AsSpan(_stock._used));
            int made = (_stock._used << 5) | colours;
            _stock._used += square.Length;
            // Half full at most, so that one always ends: past that a square is kept again
            if (_count < _known.Length / 2)
            {
                if (_count == _found.Length)
                {
                    Array.Resize(ref _found, _count * 2);
                }

                _found[_count++] = made;
                _known[place] = _count;
            }

            return made;
        }
    }
}
