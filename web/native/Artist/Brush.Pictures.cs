using System;

namespace Village;

/// <summary>Pictures. An upright one has no fading side: as in a browser, a pixel is of the picture when its middle is.</summary>
internal sealed partial class Brush
{
    /// <summary>Pixels that take their place in the picture by the same sum.</summary>
    private struct Slice
    {
        public int From, To;
        public double Slope, Place;
    }

    /// <summary>In pixels of the picture.</summary>
    private const double Less = 1.0 / 512;

    private readonly Slice[] _across = new Slice[3], _down = new Slice[3];
    private readonly double[] _cornerX = new double[4], _cornerY = new double[4];

    /// <summary>
    /// The piece (sx, sy, sw, sh) of a picture, whose places (a, b, c, d, e, f)
    /// turn into pixels. `isFine`: made much smaller, its pixels are averaged.
    /// </summary>
    public void Picture(Print from, double sx, double sy, double sw, double sh, double a, double b, double c, double d, double e, double f, bool isSmooth, bool isFine, double alpha)
    {
        double whole = (a * d) - (b * c);
        if (Math.Abs(whole) < 1e-12)
        {
            return;
        }

        if (from.Store != null)
        {
            Kept(from.Store, sx, sy, sw, sh, a, b, c, d, e, f, isSmooth, isFine, alpha);
            return;
        }

        if (isSmooth && isFine)
        {
            int level = LevelOf(a, b, c, d);
            if (level > 0)
            {
                Smaller(from, sx, sy, sw, sh, a, b, c, d, e, f, level, alpha);
                return;
            }
        }

        Blend way = _way;
        Fade(alpha);
        bool isAcross = Math.Abs(b) < 1e-9 && Math.Abs(c) < 1e-9, isUpright = isAcross || (Math.Abs(a) < 1e-9 && Math.Abs(d) < 1e-9);
        if (isAcross)
        {
            Upright(from, sx, sy, sw, sh, a, d, e, f, isSmooth);
        }
        else
        {
            Turned(from, sx, sy, sw, sh, a, b, c, d, e, f, isSmooth, isUpright);
        }

        _way = way;
        _from = null;
        _source = null;
    }

    /// <summary>How many times such a picture is halved first.</summary>
    private static int LevelOf(double a, double b, double c, double d) => (int)Math.Floor(-Math.Log2(Math.Max(Math.Sqrt((a * a) + (b * b)), Math.Sqrt((c * c) + (d * d)))) + 1e-6);

    /// <summary>From a picture that is not there as such: from the page each of its parts is on, made if it must.</summary>
    private void Kept(Store store, double sx, double sy, double sw, double sh, double a, double b, double c, double d, double e, double f, bool isSmooth, bool isFine, double alpha)
    {
        // Making a part takes this very brush: what it was for is kept aside
        (Print to, Blend way, ClipShape? clip) = (_to, _way, _clip);
        int first = Math.Max(0, (int)(sx / Store.Step)), last = Math.Min(store.Columns - 1, (int)Math.Ceiling((sx + sw) / Store.Step) - 1);
        int low = Math.Max(0, (int)(sy / Store.Step)), high = Math.Min(store.Rows - 1, (int)Math.Ceiling((sy + sh) / Store.Step) - 1);
        if ((Blends.IsWhole(way) && (first < last || low < high)) || (isSmooth && isFine && LevelOf(a, b, c, d) > 0))
        {
            // The first empty all that is around what is drawn, the last are made of a smaller one: it has to be one picture first
            Print one = new Print(Math.Max(1, (int)Math.Ceiling(sw)), Math.Max(1, (int)Math.Ceiling(sh)));
            one.Cut(_artist, true);
            _artist.Wipe(one);
            On(one, Blend.Over, null);
            Kept(store, sx, sy, sw, sh, 1, 0, 0, 1, -sx, -sy, false, false, 1);
            On(to, way, clip);
            Picture(one, 0, 0, sw, sh, a, b, c, d, e + (a * sx) + (c * sy), f + (b * sx) + (d * sy), isSmooth, isFine, alpha);
            _artist.Empty(one);
            return;
        }

        for (int row = low; row <= high; row++)
        {
            for (int column = first; column <= last; column++)
            {
                double left = Math.Max(sx, column * Store.Step), top = Math.Max(sy, row * Store.Step), right = Math.Min(sx + sw, (column + 1) * Store.Step), bottom = Math.Min(sy + sh, (row + 1) * Store.Step);
                if (left >= right || top >= bottom)
                {
                    continue;
                }

                Print page = _artist.Need(store, (row * store.Columns) + column, out int x, out int y);
                double onX = x + Store.Border - (column * Store.Step), onY = y + Store.Border - (row * Store.Step);
                On(to, way, clip);
                Picture(page, left + onX, top + onY, right - left, bottom - top, a, b, c, d, e - (a * onX) - (c * onY), f - (b * onX) - (d * onY), isSmooth, false, alpha);
            }
        }
    }

    /// <summary>From the picture at a half, a quarter... of its size, the last one still larger than what is asked: Skia's choice.</summary>
    private void Smaller(Print from, double sx, double sy, double sw, double sh, double a, double b, double c, double d, double e, double f, int level, double alpha)
    {
        // Making it takes this very brush: what it was for is kept aside
        (Print to, Blend way, ClipShape? clip) = (_to, _way, _clip);
        Print one = _artist.Smaller(from, level);
        double across = (double)from.Width / one.Width, down = (double)from.Height / one.Height;
        On(to, way, clip);
        Picture(one, sx / across, sy / down, sw / across, sh / down, a * across, b * across, c * down, d * down, e, f, true, false, alpha);
    }

    private void Upright(Print from, double sx, double sy, double sw, double sh, double a, double d, double e, double f, bool isSmooth)
    {
        double left = (a * (a > 0 ? sx : sx + sw)) + e, right = (a * (a > 0 ? sx + sw : sx)) + e, top = (d * (d > 0 ? sy : sy + sh)) + f, bottom = (d * (d > 0 ? sy + sh : sy)) + f;
        // In floats, as Skia has them: what is a hair under a half is a half there, and goes to the next pixel
        (left, top, right, bottom) = ((float)left, (float)top, (float)right, (float)bottom);
        // Thinner than a pixel, it might fall between two middles: only then its sides fade
        bool isThin = right - left < 1 || bottom - top < 1;
        double x0 = isThin ? Math.Floor(left) : Math.Floor(left + 0.5), y0 = isThin ? Math.Floor(top) : Math.Floor(top + 0.5);
        double x1 = isThin ? Math.Ceiling(right) : Math.Floor(right + 0.5), y1 = isThin ? Math.Ceiling(bottom) : Math.Floor(bottom + 0.5);
        if (!(x0 < _right && y0 < _bottom && x1 > _left && y1 > _top))
        {
            Around(_left, _top, _left, _top);
            return;
        }

        int l = (int)Math.Max(x0, _left - 1), t = (int)Math.Max(y0, _top - 1), r = (int)Math.Min(x1, _right + 1), b = (int)Math.Min(y1, _bottom + 1);
        bool isExact = Math.Abs(a) == 1 && Math.Abs(d) == 1 && Math.Abs(e - Math.Round(e)) < 1e-6 && Math.Abs(f - Math.Round(f)) < 1e-6;
        bool isClamped = isSmooth && !isExact;
        // A middle that falls right between two pixels of the picture is of the one before, as Skia has it
        double less = isExact || isSmooth ? 0 : Less;
        byte scale = isExact ? Plate.Either : isSmooth ? Plate.Smooth : Plate.Nearest;
        do
        {
            for (int n = 0; n < from.Parts.Length; n++)
            {
                ref Print.Part part = ref from.Parts[n];
                int columns = Slices(_across, l, r, 1 / a, (-e / a) - less, part.Left, part.Right, from.Width, sx, sx + sw, isClamped, isThin);
                int rows = Slices(_down, t, b, 1 / d, (-f / d) - less, part.Top, part.Bottom, from.Height, sy, sy + sh, isClamped, isThin);
                if (columns == 0 || rows == 0)
                {
                    continue;
                }

                Take(from, part, scale, 1 / a, 0, 0, 1 / d, -e / a, -f / d);
                for (int i = 0; i < _to.Parts.Length; i++)
                {
                    if (Aim(i, _across[0].From, _down[0].From, _across[columns - 1].To, _down[rows - 1].To))
                    {
                        Lay(part, columns, rows, isThin, left, top, right, bottom);
                    }
                }
            }
        }
        while (Again());
        Around(x0, y0, x1, y1);
    }

    private void Lay(in Print.Part part, int columns, int rows, bool isThin, double left, double top, double right, double bottom)
    {
        double wide = 1.0 / part.Plate.Width, high = 1.0 / part.Plate.Height;
        for (int y = 0; y < rows; y++)
        {
            ref Slice row = ref _down[y];
            (_vb, _vc) = (row.Slope * high, (row.Place + part.OnY) * high);
            for (int x = 0; x < columns; x++)
            {
                ref Slice column = ref _across[x];
                (_ua, _uc) = (column.Slope * wide, (column.Place + part.OnX) * wide);
                if (!isThin)
                {
                    Cell(column.From, row.From, column.To, row.To, 1);
                    continue;
                }

                for (int py = Math.Max(row.From, _partTop); py < Math.Min(row.To, _partBottom); py++)
                {
                    for (int px = Math.Max(column.From, _partLeft); px < Math.Min(column.To, _partRight); px++)
                    {
                        Cell(px, py, px + 1, py + 1, Much(px, left, right) * Much(py, top, bottom));
                    }
                }
            }
        }
    }

    /// <summary>
    /// The pixels from `from` to `to` that take from one part of the picture. With
    /// smoothing, those at an end of the picture take the middle of its last pixel:
    /// what is beside it on the plate must not show. What is beside the piece in the
    /// picture does show, a little, as in Chromium.
    /// </summary>
    private static int Slices(Slice[] into, int from, int to, double slope, double place, int least, int most, int size, double first, double last, bool isClamped, bool isThin)
    {
        // The first part of the picture has all that is before it too, the last all that is after
        bool isForth = slope > 0, isFirst = isForth ? least <= 0 : most >= size, isLast = isForth ? most >= size : least <= 0;
        int a = isFirst ? from : Cut(isForth ? least : most, slope, place, from, to), b = isLast ? to : Cut(isForth ? most : least, slope, place, from, to), count = 0;
        if (a >= b)
        {
            return 0;
        }

        if (!isClamped && !isThin)
        {
            into[0] = new Slice { From = a, To = b, Slope = slope, Place = place };
            return 1;
        }

        (first, last) = isClamped ? (0, size) : (first, last);
        double inside = isClamped ? 0.5 : 0.001, low = Math.Min(first + inside, (first + last) / 2), high = Math.Max(last - inside, (first + last) / 2);
        (double begin, double end) = isForth ? (low, high) : (high, low);
        int c = Math.Clamp(Cut(begin, slope, place, from, to), a, b), d = Math.Clamp(Cut(end, slope, place, from, to), c, b);
        if (a < c)
        {
            into[count++] = new Slice { From = a, To = c, Place = begin };
        }

        if (c < d)
        {
            into[count++] = new Slice { From = c, To = d, Slope = slope, Place = place };
        }

        if (d < b)
        {
            into[count++] = new Slice { From = d, To = b, Place = end };
        }

        return count;
    }

    /// <summary>The first pixel whose middle is at that place of the picture or past it.</summary>
    private static int Cut(double at, double slope, double place, int from, int to) => (int)Math.Clamp(Math.Ceiling(((at - place) / slope) - 0.5 - 1e-9), from, to);

    // --- turned ---

    private void Turned(Print from, double sx, double sy, double sw, double sh, double a, double b, double c, double d, double e, double f, bool isSmooth, bool isUpright)
    {
        double whole = (a * d) - (b * c), inside = isSmooth ? 0.5 : 0.01;
        double ia = d / whole, ib = -b / whole, ic = -c / whole, id = a / whole, ie = ((c * f) - (d * e)) / whole, @if = ((b * e) - (a * f)) / whole;
        for (int n = 0; n < from.Parts.Length; n++)
        {
            ref Print.Part part = ref from.Parts[n];
            double left = Math.Max(sx, part.Left), top = Math.Max(sy, part.Top), right = Math.Min(sx + sw, part.Right), bottom = Math.Min(sy + sh, part.Bottom);
            if (left >= right || top >= bottom)
            {
                continue;
            }

            Take(from, part, isSmooth ? Plate.Smooth : Plate.Nearest, ia, ib, ic, id, ie, @if);
            double wide = 1.0 / part.Plate.Width, high = 1.0 / part.Plate.Height;
            (_leastU, _mostU) = ((Math.Min(left + inside, right) + part.OnX) * wide, (Math.Max(right - inside, left) + part.OnX) * wide);
            (_leastV, _mostV) = ((Math.Min(top + inside, bottom) + part.OnY) * high, (Math.Max(bottom - inside, top) + part.OnY) * high);
            for (int i = 0; i < 4; i++)
            {
                double x = i is 1 or 2 ? right : left, y = i >= 2 ? bottom : top;
                (_cornerX[i], _cornerY[i]) = ((a * x) + (c * y) + e, (b * x) + (d * y) + f);
            }

            if (isUpright)
            {
                Quarter();
                continue;
            }

            Soften();
            if (_form == ClipShape.Form.Mask || Blends.IsWhole(_way) || !Polygon(_cornerX, _cornerY))
            {
                ReadyRows();
                _coverage.Add(_cornerX, _cornerY, false);
                Rows(false);
            }
        }
    }

    /// <summary>Turned by a quarter: upright still, with whole pixels.</summary>
    private void Quarter()
    {
        double x0 = Math.Floor(Math.Min(_cornerX[0], _cornerX[2]) + 0.5), y0 = Math.Floor(Math.Min(_cornerY[0], _cornerY[2]) + 0.5);
        double x1 = Math.Floor(Math.Max(_cornerX[0], _cornerX[2]) + 0.5), y1 = Math.Floor(Math.Max(_cornerY[0], _cornerY[2]) + 0.5);
        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (Aim(i, x0, y0, x1, y1))
                {
                    Cell((int)Math.Max(x0, _partLeft), (int)Math.Max(y0, _partTop), (int)Math.Min(x1, _partRight), (int)Math.Min(y1, _partBottom), 1);
                }
            }
        }
        while (Again());
        Around(x0, y0, x1, y1);
    }

    // --- letters ---

    /// <summary>A piece of the ink sheet, whole pixels upon whole pixels, in the colour one dipped in.</summary>
    public void Letter(int left, int top, int width, int height, int inkX, int inkY)
    {
        Plate ink = _artist.Ink.Plate;
        _source = ink;
        _scale = Plate.Either;
        (_ua, _ub, _uc) = (1.0 / ink.Width, 0, (double)(inkX - left) / ink.Width);
        (_va, _vb, _vc) = (0, 1.0 / ink.Height, (double)(inkY - top) / ink.Height);
        _isTurned = false;
        (_leastU, _leastV, _mostU, _mostV) = (-Far, -Far, Far, Far);
        Soften();
        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (Aim(i, left, top, left + width, top + height))
                {
                    Cell(left, top, left + width, top + height, 1);
                }
            }
        }
        while (Again());
        _source = null;
    }
}
