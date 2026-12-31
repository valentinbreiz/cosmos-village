using System;

namespace Village;

/// <summary>Rectangles, whose sides are exact: Skia's own sums, in 256ths of a pixel.</summary>
internal sealed partial class Brush
{
    /// <summary>A side of a rectangle: whole pixels, or one that is covered in part.</summary>
    private struct Strip
    {
        public int From, To;
        public float Much;
    }

    private readonly Strip[] _columns = new Strip[8], _rows = new Strip[8];

    public void Rect(double left, double top, double right, double bottom)
    {
        // Asked first: it may draw out all that waits, when the sheet is full
        bool isSloped = _form == ClipShape.Form.Box && _source == null && !(IsWhole(left) && IsWhole(top) && IsWhole(right) && IsWhole(bottom)) && _artist.Ramps.Find(right - left, bottom - top, out _ramp);
        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (Aim(i, left, top, right, bottom))
                {
                    RectHere(left, top, right, bottom, isSloped);
                }
            }
        }
        while (Again());
        Around(left, top, right, bottom);
    }

    private Ramps.Ramp _ramp;

    private static bool IsWhole(double x) => (int)Math.Floor(Math.Clamp(x, -1e6, 1e6) * 256) % 256 == 0;

    private void RectHere(double left, double top, double right, double bottom, bool isSloped)
    {
        int columns = Split(_columns, left, right, _partLeft, _partRight), rows = Split(_rows, top, bottom, _partTop, _partBottom);
        if (columns == 0 || rows == 0)
        {
            return;
        }

        if (columns * rows > 1 || _columns[0].Much * _rows[0].Much < 1)
        {
            Soften();
        }

        if (isSloped && columns * rows > 1 && left >= _partLeft && top >= _partTop && right <= _partRight && bottom <= _partBottom)
        {
            Sloped(left, top, right, bottom);
            return;
        }

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Cell(_columns[x].From, _rows[y].From, _columns[x].To, _rows[y].To, _columns[x].Much * _rows[y].Much);
            }
        }
    }

    /// <summary>One quad with its fading sides drawn already, smoothed to where it is.</summary>
    private void Sloped(double left, double top, double right, double bottom)
    {
        Plate ink = _artist.Ink.Plate;
        int batch = _plate.Join(ink, Plate.Smooth, _way, false, default, _opLeft + _onX, _opTop + _onY, _opRight + _onX, _opBottom + _onY);
        float x0 = (float)(left - 0.5 + _onX), y0 = (float)(top - 0.5 + _onY), x1 = (float)(right + 0.5 + _onX), y1 = (float)(bottom + 0.5 + _onY);
        Quad(batch, x0, y0, x1, y1, _ramp.U0, _ramp.V0, _ramp.U1, _ramp.V0, _ramp.U1, _ramp.V1, _ramp.U0, _ramp.V1, 1);
    }

    /// <summary>A side in its whole pixels and those it covers in part, one at each end.</summary>
    private static int Split(Strip[] into, double from, double to, int least, int most)
    {
        // Far outside is as good as just outside, and fits in a whole number
        int a = (int)Math.Floor(Math.Max(from, least - 1.0) * 256), b = (int)Math.Floor(Math.Min(to, most + 1.0) * 256), count = 0;
        if (a >= b)
        {
            return 0;
        }

        int first = a >> 8;
        if (first == (b - 1) >> 8)
        {
            into[0] = new Strip { From = first, To = first + 1, Much = (b - a) / 256f };
            return 1;
        }

        if ((a & 255) != 0)
        {
            into[count++] = new Strip { From = first, To = first + 1, Much = (256 - (a & 255)) / 256f };
            first++;
        }

        int last = b >> 8;
        if (last > first)
        {
            into[count++] = new Strip { From = first, To = last, Much = 1 };
        }

        if ((b & 255) != 0)
        {
            into[count++] = new Strip { From = last, To = last + 1, Much = (b & 255) / 256f };
        }

        return count;
    }

    /// <summary>The line around a rectangle: the outer one less the inner one.</summary>
    public void Frame(double left, double top, double right, double bottom, double halfX, double halfY)
    {
        double outLeft = left - halfX, outTop = top - halfY, outRight = right + halfX, outBottom = bottom + halfY;
        double inLeft = left + halfX, inTop = top + halfY, inRight = right - halfX, inBottom = bottom - halfY;
        if (inLeft >= inRight || inTop >= inBottom)
        {
            Rect(outLeft, outTop, outRight, outBottom);
            return;
        }

        Span<int> xs = stackalloc int[8], ys = stackalloc int[8];
        Soften();
        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (!Aim(i, outLeft, outTop, outRight, outBottom))
                {
                    continue;
                }

                int columns = Cuts(xs, outLeft, inLeft, inRight, outRight, _partLeft, _partRight), rows = Cuts(ys, outTop, inTop, inBottom, outBottom, _partTop, _partBottom);
                for (int y = 0; y + 1 < rows; y++)
                {
                    float outY = Much(ys[y], outTop, outBottom), inY = Much(ys[y], inTop, inBottom);
                    for (int x = 0; x + 1 < columns; x++)
                    {
                        float much = (outY * Much(xs[x], outLeft, outRight)) - (inY * Much(xs[x], inLeft, inRight));
                        if (much > 0)
                        {
                            Cell(xs[x], ys[y], xs[x + 1], ys[y + 1], much);
                        }
                    }
                }
            }
        }
        while (Again());
    }

    /// <summary>The whole numbers between which every pixel is covered as much, for four places in order.</summary>
    private static int Cuts(Span<int> into, double a, double b, double c, double d, int least, int most)
    {
        int count = 0;
        Span<double> places = stackalloc double[4] { a, b, c, d };
        for (int i = 0; i < 4; i++)
        {
            double place = Math.Clamp(places[i], least, most);
            for (int n = 0; n < 2; n++)
            {
                int cut = (int)(n == 0 ? Math.Floor(place) : Math.Ceiling(place));
                if (count == 0 || cut > into[count - 1])
                {
                    into[count++] = cut;
                }
            }
        }

        return count;
    }

    /// <summary>How much of the pixel at x is between two places.</summary>
    private static float Much(int x, double from, double to)
    {
        double a = Math.Max(Math.Floor(from * 256) / 256, x), b = Math.Min(Math.Floor(to * 256) / 256, x + 1.0);
        return b > a ? (float)(b - a) : 0;
    }
}
