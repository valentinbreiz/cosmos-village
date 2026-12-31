using System;

namespace Village;

/// <summary>
/// One sheet of white shapes, that take the colour they are drawn in: letters,
/// the fading sides of small rectangles, and a white corner for all that has a
/// colour only. New ones go to the texture together, before a drawing needs them.
/// </summary>
internal sealed class Ink
{
    private const int Side = 1024, White = 4;

    private readonly SdlArtist _artist;
    private readonly byte[] _sheet;
    private byte[] _sent = new byte[4096];
    /// <summary>The shelves: how high each is, and how far it is full.</summary>
    private readonly int[] _tops = new int[256], _highs = new int[256], _fulls = new int[256];
    private int _shelves, _used;
    private int _newLeft, _newTop, _newRight, _newBottom;
    /// <summary>The new shapes one by one, up to so many: they lie far apart, on shelves of their height.</summary>
    private const int MostApart = 48;
    private readonly Sdl.Rect[] _new = new Sdl.Rect[MostApart];
    private int _newCount, _newArea;
    /// <summary>It was emptied since: what waits at the GPU may still read what was there.</summary>
    private bool _isEmptied;

    public readonly Plate Plate;
    /// <summary>Another number once the sheet was emptied: whoever knew a place on it has to ask again.</summary>
    public int Turn { get; private set; }

    public Ink(SdlArtist artist)
    {
        _artist = artist;
        int side = Math.Min(Side, Textures.Most);
        _sheet = new byte[side * side];
        Plate = new Plate(artist, side, side, false) { HasWhite = true, WhiteU = White / 2f / side, WhiteV = White / 2f / side };
        Clear();
    }

    private void Clear()
    {
        Array.Clear(_sheet);
        (_shelves, _used) = (0, 0);
        Turn++;
        Take(White, White, out int x, out int y);
        for (int row = 0; row < White; row++)
        {
            _sheet.AsSpan(((y + row) * Plate.Width) + x, White).Fill(255);
        }

        // All of it: a texture is made with whatever was in the memory
        (_newLeft, _newTop, _newRight, _newBottom) = (0, 0, Plate.Width, Plate.Height);
        _isEmptied = true;
    }

    /// <summary>A place for a shape. The sheet is emptied when it is full: what waits is drawn out first.</summary>
    public void Place(int width, int height, out int x, out int y)
    {
        if (Take(width, height, out x, out y))
        {
            Remember(x, y, width, height);
            return;
        }

        _artist.DrawOutAll();
        Clear();
        if (!Take(width, height, out x, out y))
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }
    }

    private void Remember(int x, int y, int width, int height)
    {
        if (_newCount < MostApart)
        {
            _new[_newCount] = new Sdl.Rect { X = x, Y = y, Width = width, Height = height };
        }

        _newCount++;
        _newArea += width * height;
    }

    public bool Fits(int width, int height) => width + 1 < Plate.Width / 2 && height + 4 < Plate.Height / 2;

    private bool Take(int width, int height, out int x, out int y)
    {
        // A pixel of nothing between two shapes; shelves of a few heights only
        int wide = width + 1, high = (height + 4) / 4 * 4;
        for (int i = 0; i < _shelves; i++)
        {
            if (_highs[i] == high && _fulls[i] + wide <= Plate.Width)
            {
                (x, y) = (_fulls[i], _tops[i]);
                _fulls[i] += wide;
                return true;
            }
        }

        (x, y) = (0, _used);
        if (_used + high > Plate.Height || wide > Plate.Width || _shelves == _tops.Length)
        {
            return false;
        }

        (_tops[_shelves], _highs[_shelves], _fulls[_shelves]) = (_used, high, wide);
        _shelves++;
        _used += high;
        return true;
    }

    /// <summary>A row of a shape at its place, to be written.</summary>
    public Span<byte> Row(int x, int y, int width)
    {
        _newLeft = Math.Min(_newLeft, x);
        _newTop = Math.Min(_newTop, y);
        _newRight = Math.Max(_newRight, x + width);
        _newBottom = Math.Max(_newBottom, y + 1);
        return _sheet.AsSpan((y * Plate.Width) + x, width);
    }

    /// <summary>What is new goes to the texture.</summary>
    public void Send()
    {
        int wide = _newRight - _newLeft, high = _newBottom - _newTop;
        if (wide <= 0 || high <= 0)
        {
            return;
        }

        if (!_isEmptied && _newCount <= MostApart && _newArea * 2 < wide * high)
        {
            for (int i = 0; i < _newCount; i++)
            {
                Send(_new[i].X, _new[i].Y, _new[i].Width, _new[i].Height);
            }
        }
        else
        {
            Send(_newLeft, _newTop, wide, high);
        }

        (_newLeft, _newTop, _newRight, _newBottom) = (int.MaxValue, int.MaxValue, 0, 0);
        (_newCount, _newArea, _isEmptied) = (0, 0, false);
    }

    private void Send(int left, int top, int wide, int high)
    {
        if (_sent.Length < wide * high * 4)
        {
            _sent = new byte[wide * high * 4];
        }

        int to = 0;
        for (int y = top; y < top + high; y++)
        {
            ReadOnlySpan<byte> row = _sheet.AsSpan((y * Plate.Width) + left, wide);
            for (int x = 0; x < wide; x++)
            {
                byte much = row[x];
                _sent[to] = much;
                _sent[to + 1] = much;
                _sent[to + 2] = much;
                _sent[to + 3] = much;
                to += 4;
            }
        }

        // Else what others read in that rectangle is sent as it was
        Plate.Upload(left, top, wide, high, _sent, !_isEmptied);
    }
}

/// <summary>
/// Small rectangles that are not on whole pixels: the rain is hundreds of them, of
/// a few sizes. Their fading sides, drawn once for a size on the ink sheet with
/// several dots to a pixel, are smoothed by the GPU to wherever the rectangle is,
/// and come out exact: one quad each rather than nine.
/// </summary>
internal sealed class Ramps
{
    /// <summary>A size has its place once it was asked for that many times: a zoom goes through many of them.</summary>
    private const int Often = 24;
    private const int Places = 256, MostDots = 80, Finest = 10;

    public struct Ramp
    {
        public float U0, V0, U1, V1;
        internal long Size;
        internal int Turn, Asked;
        internal bool IsNone;
    }

    private readonly Ink _ink;
    private readonly Ramp[] _all = new Ramp[Places];
    /// <summary>What was found last: a rain asks for one size hundreds of times.</summary>
    private double _lastWide, _lastHigh;
    private Ramp _last;

    public Ramps(Ink ink) { _ink = ink; }

    public bool Find(double width, double height, out Ramp ramp)
    {
        if (width == _lastWide && height == _lastHigh && _last.Turn == _ink.Turn)
        {
            ramp = _last;
            return true;
        }

        ramp = default;
        if (width < 1 || height < 1 || width > 64 || height > 64)
        {
            return false;
        }

        // By 4096ths of a pixel: the sums of the game never give the same number twice
        int wide = (int)((width * 4096) + 0.5), high = (int)((height * 4096) + 0.5);
        long size = ((long)wide << 32) | (uint)high;
        uint sum = ((uint)wide * 2654435761u) ^ ((uint)high * 2246822519u);
        ref Ramp place = ref _all[(sum ^ (sum >> 15)) & (Places - 1)];
        if (place.Size != size)
        {
            place = new Ramp { Size = size };
        }

        if (place.IsNone)
        {
            return false;
        }

        if (place.Turn != _ink.Turn)
        {
            if (++place.Asked < Often)
            {
                return false;
            }

            Make(ref place, width, height);
        }

        ramp = place;
        if (!place.IsNone)
        {
            (_lastWide, _lastHigh, _last) = (width, height, place);
        }

        return !place.IsNone;
    }

    private void Make(ref Ramp ramp, double width, double height)
    {
        int across = Dots(width), down = Dots(height), wide = (int)Math.Round((width + 1) * across) + 1, high = (int)Math.Round((height + 1) * down) + 1;
        if (across == 0 || down == 0 || wide > MostDots || high > MostDots)
        {
            ramp.IsNone = true;
            return;
        }

        _ink.Place(wide, high, out int x, out int y);
        for (int j = 0; j < high; j++)
        {
            double much = Slope(j, high, down);
            Span<byte> row = _ink.Row(x, y + j, wide);
            for (int i = 0; i < wide; i++)
            {
                row[i] = (byte)Math.Round(255 * much * Slope(i, wide, across));
            }
        }

        // From the middle of the first dot to that of the last
        float side = _ink.Plate.Width, tall = _ink.Plate.Height;
        (ramp.U0, ramp.V0, ramp.U1, ramp.V1) = ((x + 0.5f) / side, (y + 0.5f) / tall, (x + wide - 0.5f) / side, (y + high - 0.5f) / tall);
        ramp.Turn = _ink.Turn;
    }

    /// <summary>How many dots to a pixel put one on each bend of the slope, or 0.</summary>
    private static int Dots(double size)
    {
        for (int dots = 1; dots <= Finest; dots++)
        {
            if (Math.Abs((size * dots) - Math.Round(size * dots)) < 0.004 * dots)
            {
                return dots;
            }
        }

        return 0;
    }

    private static double Slope(int at, int count, int dots) => Math.Min(1, (double)Math.Min(at, count - 1 - at) / dots);
}
