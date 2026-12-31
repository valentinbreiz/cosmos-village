using System;
using System.IO;

namespace Village;

/// <summary>Unpacks a zlib stream (RFC 1950 and 1951), and hands it over as it comes: it keeps no more than what may still be repeated.</summary>
internal ref struct Inflate
{
    public abstract class Taker
    {
        public abstract void Take(ReadOnlySpan<byte> bytes);
    }

    /// <summary>How far back a stream may repeat itself, and the room in use.</summary>
    private const int Farthest = 32768, Room = 4 * Farthest;

    /// <summary>Codes up to that long are found in one look, the rare longer ones bit after bit.</summary>
    private const int Quick = 10, Longest = 15;

    private static ReadOnlySpan<ushort> Lengths => new ushort[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 };
    private static ReadOnlySpan<byte> LengthBits => new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
    private static ReadOnlySpan<ushort> Distances => new ushort[] { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 };
    private static ReadOnlySpan<byte> DistanceBits => new byte[] { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
    private static ReadOnlySpan<byte> Order => new byte[] { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };

    /// <summary>The codes of one alphabet: by their first bits, and in order for those that are longer.</summary>
    private sealed class Codes
    {
        /// <summary>The symbol, times 16, and the length of its code; 0 when it is longer or none.</summary>
        public readonly ushort[] First = new ushort[1 << Quick];
        public readonly ushort[] Symbols = new ushort[320];
        public readonly int[] Count = new int[Longest + 1];

        public void Make(ReadOnlySpan<byte> lengths)
        {
            Array.Clear(First);
            Array.Clear(Count);
            foreach (byte length in lengths)
            {
                Count[length]++;
            }

            Count[0] = 0;
            Span<int> starts = stackalloc int[Longest + 2], next = stackalloc int[Longest + 2];
            starts.Clear();
            next.Clear();
            int left = 1;
            for (int length = 1; length <= Longest; length++)
            {
                left = (left << 1) - Count[length];
                if (left < 0)
                {
                    throw Wrong();
                }

                starts[length + 1] = starts[length] + Count[length];
                next[length + 1] = (next[length] + Count[length]) << 1;
            }

            for (int symbol = 0; symbol < lengths.Length; symbol++)
            {
                int length = lengths[symbol];
                if (length == 0)
                {
                    continue;
                }

                Symbols[starts[length]++] = (ushort)symbol;
                int code = next[length]++;
                if (length > Quick)
                {
                    continue;
                }

                // The bits of a code come the first one first: turned around, all that begin so are its own
                int turned = 0;
                for (int i = 0; i < length; i++)
                {
                    turned |= ((code >> i) & 1) << (length - 1 - i);
                }

                for (int at = turned; at < First.Length; at += 1 << length)
                {
                    First[at] = (ushort)((symbol << 4) | length);
                }
            }
        }
    }

    private readonly ReadOnlySpan<byte> _from;
    private readonly Span<byte> _to;
    private readonly Taker _taker;
    private int _at, _made, _taken, _bitCount;
    private ulong _bits;

    private Inflate(ReadOnlySpan<byte> from, Taker taker)
    {
        _from = from;
        _to = new byte[Room];
        _taker = taker;
    }

    /// <summary>Hands over what is new, and makes room behind what may still be repeated.</summary>
    private void Hand()
    {
        _taker.Take(_to.Slice(_taken, _made - _taken));
        int kept = Math.Min(Farthest, _made);
        _to.Slice(_made - kept, kept).CopyTo(_to);
        _made = _taken = kept;
    }

    private static InvalidDataException Wrong() => new InvalidDataException("PNG: its pixels cannot be unpacked");

    public static void Read(ReadOnlySpan<byte> from, Taker taker)
    {
        if (from.Length < 2 || (from[0] & 15) != 8 || (from[1] & 32) != 0 || ((from[0] << 8) | from[1]) % 31 != 0)
        {
            throw Wrong();
        }

        Inflate one = new Inflate(from.Slice(2), taker);
        one.All();
    }

    private void All()
    {
        Codes letters = new Codes(), distances = new Codes();
        bool isLast;
        do
        {
            isLast = Bits(1) == 1;
            switch (Bits(2))
            {
                case 0:
                    Stored();
                    break;
                case 1:
                    Fixed(letters, distances);
                    Block(letters, distances);
                    break;
                case 2:
                    Told(letters, distances);
                    Block(letters, distances);
                    break;
                default:
                    throw Wrong();
            }
        }
        while (!isLast);
        Hand();
    }

    private void Fill()
    {
        while (_bitCount <= 56 && _at < _from.Length)
        {
            _bits |= (ulong)_from[_at++] << _bitCount;
            _bitCount += 8;
        }
    }

    private int Bits(int count)
    {
        if (_bitCount < count)
        {
            Fill();
            if (_bitCount < count)
            {
                throw Wrong();
            }
        }

        int value = (int)(_bits & ((1UL << count) - 1));
        _bits >>= count;
        _bitCount -= count;
        return value;
    }

    private int Symbol(Codes codes)
    {
        if (_bitCount < Longest)
        {
            Fill();
        }

        int quick = codes.First[(int)_bits & ((1 << Quick) - 1)], length = quick & 15;
        if (length != 0)
        {
            if (length > _bitCount)
            {
                throw Wrong();
            }

            _bits >>= length;
            _bitCount -= length;
            return quick >> 4;
        }

        int code = 0, first = 0, before = 0;
        for (length = 1; length <= Longest; length++)
        {
            code |= Bits(1);
            int count = codes.Count[length];
            if (code - first < count)
            {
                return codes.Symbols[before + code - first];
            }

            before += count;
            first = (first + count) << 1;
            code <<= 1;
        }

        throw Wrong();
    }

    private void Stored()
    {
        Bits(_bitCount & 7);
        int length = Bits(16), check = Bits(16);
        if (length != (~check & 0xffff))
        {
            throw Wrong();
        }

        // Past what is kept there is always room for the longest of these
        if (length > _to.Length - _made)
        {
            Hand();
        }

        while (length > 0 && _bitCount > 0)
        {
            _to[_made++] = (byte)Bits(8);
            length--;
        }

        if (length > _from.Length - _at)
        {
            throw Wrong();
        }

        _from.Slice(_at, length).CopyTo(_to.Slice(_made));
        _at += length;
        _made += length;
    }

    private static void Fixed(Codes letters, Codes distances)
    {
        Span<byte> lengths = stackalloc byte[288];
        lengths.Slice(0, 144).Fill(8);
        lengths.Slice(144, 112).Fill(9);
        lengths.Slice(256, 24).Fill(7);
        lengths.Slice(280, 8).Fill(8);
        letters.Make(lengths);
        Span<byte> five = stackalloc byte[30];
        five.Fill(5);
        distances.Make(five);
    }

    private void Told(Codes letters, Codes distances)
    {
        int letterCount = Bits(5) + 257, distanceCount = Bits(5) + 1, count = Bits(4) + 4;
        if (letterCount > 286 || distanceCount > 30)
        {
            throw Wrong();
        }

        Span<byte> lengths = stackalloc byte[320];
        lengths.Clear();
        for (int i = 0; i < count; i++)
        {
            lengths[Order[i]] = (byte)Bits(3);
        }

        letters.Make(lengths.Slice(0, 19));
        lengths.Clear();
        int at = 0, all = letterCount + distanceCount;
        while (at < all)
        {
            int symbol = Symbol(letters);
            if (symbol < 16)
            {
                lengths[at++] = (byte)symbol;
                continue;
            }

            if (symbol == 16 && at == 0)
            {
                throw Wrong();
            }

            byte again = symbol == 16 ? lengths[at - 1] : (byte)0;
            int times = symbol == 16 ? 3 + Bits(2) : symbol == 17 ? 3 + Bits(3) : 11 + Bits(7);
            if (at + times > all)
            {
                throw Wrong();
            }

            lengths.Slice(at, times).Fill(again);
            at += times;
        }

        if (lengths[256] == 0)
        {
            throw Wrong();
        }

        letters.Make(lengths.Slice(0, letterCount));
        distances.Make(lengths.Slice(letterCount, distanceCount));
    }

    private void Block(Codes letters, Codes distances)
    {
        while (true)
        {
            int symbol = Symbol(letters);
            if (symbol < 256)
            {
                if (_made == _to.Length)
                {
                    Hand();
                }

                _to[_made++] = (byte)symbol;
                continue;
            }

            if (symbol == 256)
            {
                return;
            }

            symbol -= 257;
            if (symbol >= Lengths.Length)
            {
                throw Wrong();
            }

            int length = Lengths[symbol] + Bits(LengthBits[symbol]), far = Symbol(distances);
            if (far >= Distances.Length)
            {
                throw Wrong();
            }

            int distance = Distances[far] + Bits(DistanceBits[far]);
            if (distance > _made)
            {
                throw Wrong();
            }

            if (length > _to.Length - _made)
            {
                Hand();
            }

            // What is copied may go over what it is copied from: then it repeats itself
            if (distance >= length)
            {
                _to.Slice(_made - distance, length).CopyTo(_to.Slice(_made));
            }
            else
            {
                for (int i = 0; i < length; i++)
                {
                    _to[_made + i] = _to[_made + i - distance];
                }
            }

            _made += length;
        }
    }
}
