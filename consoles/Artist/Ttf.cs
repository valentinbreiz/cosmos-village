using System;
using System.Buffers.Binary;
using System.IO;

namespace Village;

/// <summary>
/// A TrueType font: which glyph a letter is, how wide, how near its neighbours,
/// and its outline. The file is checked where it is read: outside of it is an
/// InvalidDataException when the font is opened, and an empty glyph later.
/// </summary>
internal sealed class Ttf
{
    private const int MostPoints = 4096, MostDepth = 5;

    private readonly byte[] _file;
    private readonly int _glyf, _loca, _hmtx, _glyphCount, _metricCount;
    private readonly bool _isLongLoca;
    private int _letters, _lettersFormat, _pairs, _pairCount;

    public readonly int UnitsPerEm;
    /// <summary>The height of an em over its baseline, of 1: where `top` and `middle` put a text.</summary>
    public readonly double EmAscent;
    /// <summary>In units, as the font has them for a line.</summary>
    public readonly int Ascent, Descent;

    // The glyph read last, in units of the font
    public readonly int[] X = new int[MostPoints], Y = new int[MostPoints];
    public readonly bool[] IsOn = new bool[MostPoints];
    /// <summary>The last point of each contour.</summary>
    public readonly int[] Ends = new int[256];
    public int Contours { get; private set; }
    private int _points;

    public Ttf(byte[] file)
    {
        _file = file;
        try
        {
            int head = Table("head"), maxp = Table("maxp"), hhea = Table("hhea"), os2 = Find("OS/2");
            _glyf = Table("glyf");
            _loca = Table("loca");
            _hmtx = Table("hmtx");
            UnitsPerEm = U16(head + 18);
            _isLongLoca = U16(head + 50) != 0;
            _glyphCount = U16(maxp + 4);
            _metricCount = U16(hhea + 34);
            (Ascent, Descent) = (S16(hhea + 4), -S16(hhea + 6));
            int up = os2 < 0 ? Ascent : S16(os2 + 68), down = os2 < 0 ? Descent : -S16(os2 + 70);
            EmAscent = up + down > 0 ? (double)up / (up + down) : 0.8;
            if (UnitsPerEm == 0 || _metricCount == 0)
            {
                throw new InvalidDataException("a font with no size");
            }

            ReadLetters(Table("cmap"));
            ReadPairs(Find("kern"));
        }
        catch (Exception error) when (error is ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            throw new InvalidDataException("a font cut short");
        }
    }

    private int U16(int at) => BinaryPrimitives.ReadUInt16BigEndian(_file.AsSpan(at));
    private int S16(int at) => BinaryPrimitives.ReadInt16BigEndian(_file.AsSpan(at));
    private uint U32(int at) => BinaryPrimitives.ReadUInt32BigEndian(_file.AsSpan(at));

    /// <summary>A place told by 32 bits: one that is outside of the file stays outside of it.</summary>
    private int Place(int from, uint far) => far > int.MaxValue / 2 ? int.MaxValue / 2 : from + (int)far;

    private int Find(string name)
    {
        int count = U16(4);
        for (int i = 0; i < count; i++)
        {
            int at = 12 + (i * 16);
            if (_file[at] == name[0] && _file[at + 1] == name[1] && _file[at + 2] == name[2] && _file[at + 3] == name[3])
            {
                return Place(0, U32(at + 8));
            }
        }

        return -1;
    }

    private int Table(string name)
    {
        int at = Find(name);
        return at >= 0 ? at : throw new InvalidDataException("a font without " + name);
    }

    // --- letters ---

    private void ReadLetters(int cmap)
    {
        int count = U16(cmap + 2);
        for (int i = 0; i < count; i++)
        {
            int platform = U16(cmap + 4 + (i * 8)), at = Place(cmap, U32(cmap + 8 + (i * 8))), format = U16(at);
            // The one that knows all letters rather than the one that knows the first 65,536
            if (platform is 0 or 3 && format is 4 or 12 && format > _lettersFormat)
            {
                (_letters, _lettersFormat) = (at, format);
            }
        }

        if (_lettersFormat == 0)
        {
            throw new InvalidDataException("a font whose letters cannot be read");
        }
    }

    /// <summary>The glyph of a letter, 0 when the font has none.</summary>
    public int GlyphOf(int letter)
    {
        try
        {
            int glyph = _lettersFormat == 12 ? InGroups(letter) : InSegments(letter);
            return glyph < _glyphCount ? glyph : 0;
        }
        catch (ArgumentOutOfRangeException)
        {
            return 0;
        }
    }

    private int InGroups(int letter)
    {
        int low = 0, high = (int)Math.Min(U32(_letters + 12), 1 << 20) - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2, at = _letters + 16 + (middle * 12);
            if (letter < U32(at))
            {
                high = middle - 1;
            }
            else if (letter > U32(at + 4))
            {
                low = middle + 1;
            }
            else
            {
                return (int)Math.Min(U32(at + 8) + (uint)letter - U32(at), ushort.MaxValue);
            }
        }

        return 0;
    }

    private int InSegments(int letter)
    {
        if (letter > 0xffff)
        {
            return 0;
        }

        int twice = U16(_letters + 6), low = 0, high = (twice / 2) - 1, ends = _letters + 14;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (U16(ends + (middle * 2)) < letter)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        int starts = ends + twice + 2 + (low * 2), start = U16(starts), delta = U16(starts + twice), offsets = starts + (twice * 2), offset = U16(offsets);
        if (letter < start || letter > U16(ends + (low * 2)))
        {
            return 0;
        }

        if (offset == 0)
        {
            return (letter + delta) & 0xffff;
        }

        int glyph = U16(offsets + offset + ((letter - start) * 2));
        return glyph == 0 ? 0 : (glyph + delta) & 0xffff;
    }

    public int AdvanceOf(int glyph)
    {
        int at = _hmtx + (Math.Min(glyph, _metricCount - 1) * 4);
        return at + 2 <= _file.Length ? U16(at) : 0;
    }

    /// <summary>The first table of pairs across, in the old form: of these fonts, it has the same pairs as the new one.</summary>
    private void ReadPairs(int kern)
    {
        if (kern >= 0 && U16(kern) == 0 && U16(kern + 2) > 0 && (U16(kern + 8) & 0xff01) == 1)
        {
            (_pairs, _pairCount) = (kern + 18, U16(kern + 10));
            _pairCount = Math.Min(_pairCount, (_file.Length - _pairs) / 6);
        }
    }

    /// <summary>How much nearer, or further, that glyph is after that other one.</summary>
    public int PairOf(int left, int right)
    {
        uint pair = ((uint)left << 16) | (uint)right;
        int low = 0, high = _pairCount - 1;
        while (low <= high)
        {
            int middle = (low + high) / 2, at = _pairs + (middle * 6);
            uint its = U32(at);
            if (its == pair)
            {
                return S16(at + 4);
            }

            (low, high) = its < pair ? (middle + 1, high) : (low, middle - 1);
        }

        return 0;
    }

    // --- outlines ---

    /// <summary>Reads a glyph into the points here. One that is damaged has none.</summary>
    public void Load(int glyph)
    {
        (Contours, _points) = (0, 0);
        try
        {
            Load(glyph, 0);
        }
        catch (Exception error) when (error is ArgumentOutOfRangeException or IndexOutOfRangeException)
        {
            (Contours, _points) = (0, 0);
        }
    }

    private void Load(int glyph, int depth)
    {
        if ((uint)glyph >= (uint)_glyphCount || depth > MostDepth)
        {
            return;
        }

        int from = _isLongLoca ? Place(0, U32(_loca + (glyph * 4))) : U16(_loca + (glyph * 2)) * 2, to = _isLongLoca ? Place(0, U32(_loca + (glyph * 4) + 4)) : U16(_loca + (glyph * 2) + 2) * 2;
        if (to <= from)
        {
            return;
        }

        int at = _glyf + from, contours = S16(at);
        if (contours < 0)
        {
            LoadParts(at + 10, depth);
        }
        else
        {
            LoadPoints(at + 10, contours);
        }
    }

    private void LoadPoints(int at, int contours)
    {
        int first = _points, count = 0;
        for (int i = 0; i < contours; i++)
        {
            int end = U16(at) + 1;
            if (end <= count || first + end > MostPoints)
            {
                throw new IndexOutOfRangeException();
            }

            count = end;
            Ends[Contours + i] = first + count - 1;
            at += 2;
        }

        at += 2 + U16(at);
        // The flags are kept where the heights will be
        for (int i = first; i < first + count;)
        {
            int flag = _file[at++], times = (flag & 8) != 0 ? _file[at++] + 1 : 1;
            while (times-- > 0 && i < first + count)
            {
                Y[i] = flag;
                IsOn[i++] = (flag & 1) != 0;
            }
        }

        int place = 0;
        for (int i = first; i < first + count; i++)
        {
            place += Step(Y[i], 2, 16, ref at);
            X[i] = place;
        }

        place = 0;
        for (int i = first; i < first + count; i++)
        {
            place += Step(Y[i], 4, 32, ref at);
            Y[i] = place;
        }

        Contours += contours;
        _points += count;
    }

    private int Step(int flag, int isShort, int isSame, ref int at)
    {
        if ((flag & isShort) != 0)
        {
            int step = _file[at++];
            return (flag & isSame) != 0 ? step : -step;
        }

        if ((flag & isSame) != 0)
        {
            return 0;
        }

        at += 2;
        return S16(at - 2);
    }

    /// <summary>A glyph made of others, an accent on its letter: each moved, and turned or made larger.</summary>
    private void LoadParts(int at, int depth)
    {
        int flags;
        do
        {
            flags = U16(at);
            int glyph = U16(at + 2), first = _points;
            bool areWords = (flags & 1) != 0, arePlaces = (flags & 2) != 0;
            int dx = areWords ? S16(at + 4) : (sbyte)_file[at + 4], dy = areWords ? S16(at + 6) : (sbyte)_file[at + 5];
            at += areWords ? 8 : 6;
            double a = 1, b = 0, c = 0, d = 1;
            if ((flags & 8) != 0)
            {
                a = d = S16(at) / 16384.0;
                at += 2;
            }
            else if ((flags & 0x40) != 0)
            {
                (a, d) = (S16(at) / 16384.0, S16(at + 2) / 16384.0);
                at += 4;
            }
            else if ((flags & 0x80) != 0)
            {
                (a, b, c, d) = (S16(at) / 16384.0, S16(at + 2) / 16384.0, S16(at + 4) / 16384.0, S16(at + 6) / 16384.0);
                at += 8;
            }

            Load(glyph, depth + 1);
            for (int i = first; i < _points; i++)
            {
                double x = X[i], y = Y[i];
                X[i] = (int)Math.Round((a * x) + (c * y)) + (arePlaces ? dx : 0);
                Y[i] = (int)Math.Round((b * x) + (d * y)) + (arePlaces ? dy : 0);
            }
        }
        while ((flags & 0x20) != 0);
    }

    /// <summary>
    /// The outline of the glyph read last, on a path: `across` pixels to a unit from
    /// x, heights turned into pixels by `fit`, up from y. (a, b, c, d) turn and move
    /// what comes out, for a text that is not upright.
    /// </summary>
    public void Draw(Outline to, Fit fit, double across, double x, double y, double a, double b, double c, double d)
    {
        int from = 0;
        for (int contour = 0; contour < Contours; contour++)
        {
            int end = Ends[contour], count = end - from + 1;
            if (count >= 2)
            {
                Contour(to, fit, from, count, across, x, y, a, b, c, d);
            }

            from = end + 1;
        }
    }

    private void Contour(Outline to, Fit fit, int from, int count, double across, double x, double y, double a, double b, double c, double d)
    {
        // Between two points that are off the curve there is one on it, that nobody wrote
        int first = 0;
        while (first < count && !IsOn[from + first])
        {
            first++;
        }

        bool isNone = first == count;
        first %= count;
        Place(from + first, out double startX, out double startY);
        if (isNone)
        {
            Place(from + count - 1, out double lastX, out double lastY);
            (startX, startY) = ((startX + lastX) / 2, (startY + lastY) / 2);
        }

        MoveTo(startX, startY);
        bool hasOff = false;
        double offX = 0, offY = 0;
        for (int i = isNone ? 0 : 1; i <= count; i++)
        {
            int at = from + ((first + i) % count);
            Place(at, out double px, out double py);
            bool isOn = IsOn[at];
            if (i == count)
            {
                (px, py, isOn) = (startX, startY, true);
            }

            if (isOn)
            {
                if (hasOff)
                {
                    CurveTo(offX, offY, px, py);
                }
                else
                {
                    LineTo(px, py);
                }

                hasOff = false;
                continue;
            }

            if (hasOff)
            {
                CurveTo(offX, offY, (offX + px) / 2, (offY + py) / 2);
            }

            (hasOff, offX, offY) = (true, px, py);
        }

        to.Close();

        void Place(int point, out double px, out double py)
        {
            double ux = X[point] * across, uy = -fit.Of(Y[point]);
            (px, py) = ((a * ux) + (c * uy) + x, (b * ux) + (d * uy) + y);
        }

        void MoveTo(double px, double py) => to.MoveTo(px, py);
        void LineTo(double px, double py) => to.LineTo(px, py);
        void CurveTo(double cx, double cy, double px, double py) => to.Curve(cx, cy, px, py);
    }
}
