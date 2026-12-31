using System;

namespace Village;

/// <summary>The path of a canvas, in pixels of its surface, all curves cut into lines already. Its room is kept from one path to the next.</summary>
internal sealed class Outline
{
    public double[] X = new double[64], Y = new double[64];
    public int Count;

    /// <summary>Where each contour begins, and whether it was closed.</summary>
    public int[] Starts = new int[16];
    public bool[] Closed = new bool[16];
    public int Contours;
    /// <summary>closePath(): what follows begins where that contour did.</summary>
    private bool _isAfterClose;

    public double Left, Top, Right, Bottom;

    public void Clear()
    {
        Count = 0;
        Contours = 0;
        _isAfterClose = false;
        Left = Top = double.PositiveInfinity;
        Right = Bottom = double.NegativeInfinity;
    }

    public int EndOf(int contour) => contour + 1 < Contours ? Starts[contour + 1] : Count;

    public void MoveTo(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            return;
        }

        // A contour of one point only is nothing: this one takes its place
        if (Contours > 0 && Count - Starts[Contours - 1] == 1 && !Closed[Contours - 1])
        {
            Contours--;
            Count--;
        }

        if (Contours == Starts.Length)
        {
            Array.Resize(ref Starts, Contours * 2);
            Array.Resize(ref Closed, Contours * 2);
        }

        Starts[Contours] = Count;
        Closed[Contours++] = false;
        _isAfterClose = false;
        Add(x, y);
    }

    public void LineTo(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            return;
        }

        if (Contours == 0)
        {
            MoveTo(x, y);
            return;
        }

        if (_isAfterClose)
        {
            int start = Starts[Contours - 1];
            MoveTo(X[start], Y[start]);
        }

        // A point upon the last one says nothing, and has no direction
        if (Math.Abs(X[Count - 1] - x) + Math.Abs(Y[Count - 1] - y) > 1e-6)
        {
            Add(x, y);
        }
    }

    public void Close()
    {
        if (Contours == 0 || _isAfterClose)
        {
            return;
        }

        Closed[Contours - 1] = true;
        _isAfterClose = true;
    }

    /// <summary>Where the pen is, or false when nothing was begun.</summary>
    public bool Last(out double x, out double y)
    {
        x = y = 0;
        if (Contours == 0)
        {
            return false;
        }

        int at = _isAfterClose ? Starts[Contours - 1] : Count - 1;
        (x, y) = (X[at], Y[at]);
        return true;
    }

    private void Add(double x, double y)
    {
        if (Count == X.Length)
        {
            Array.Resize(ref X, Count * 2);
            Array.Resize(ref Y, Count * 2);
        }

        X[Count] = x;
        Y[Count++] = y;
        Left = Math.Min(Left, x);
        Top = Math.Min(Top, y);
        Right = Math.Max(Right, x);
        Bottom = Math.Max(Bottom, y);
    }

    /// <summary>
    /// A part of an ellipse. (ax, ay) and (bx, by) are what its two radii are in
    /// pixels, (x, y) its middle. The first point is joined to what is there.
    /// Cut as Skia cuts it, so that the sides are the browser's: quarters, each
    /// in 1, 2, 4... curves of three points, by how far they would be from it.
    /// </summary>
    public void Arc(double x, double y, double ax, double ay, double bx, double by, double from, double sweep)
    {
        if (!double.IsFinite(x + y + ax + ay + bx + by) || !double.IsFinite(from + sweep))
        {
            return;
        }

        (double sin, double cos) = Math.SinCos(from);
        LineTo(x + (ax * cos) + (bx * sin), y + (ay * cos) + (by * sin));
        const double Quarter = Math.PI / 2;
        int whole = (int)Math.Floor((Math.Abs(sweep) / Quarter) + 1e-6);
        for (int i = 0; i <= whole; i++)
        {
            double part = i < whole ? Math.CopySign(Quarter, sweep) : sweep - Math.CopySign(whole * Quarter, sweep);
            if (Math.Abs(part) < 1e-6)
            {
                continue;
            }

            // The point where the ends' tangents meet, out by one over the cosine of half the turn
            double weight = Math.Cos(part / 2), k = (1 - weight) / (4 * (1 + weight)), pull = 2 * ((1 / weight) - weight);
            (double middleSin, double middleCos) = Math.SinCos(from + (part / 2));
            double far = k * pull * Length((ax * middleCos) + (bx * middleSin), (ay * middleCos) + (by * middleSin));
            int curves = 1;
            for (; curves < 32 && far > 0.25; curves *= 2)
            {
                far /= 4;
            }

            double step = part / curves, wide = 1 / Math.Cos(step / 2);
            for (int n = 0; n < curves; n++)
            {
                (sin, cos) = Math.SinCos(from + ((n + 0.5) * step));
                (double endSin, double endCos) = Math.SinCos(from + ((n + 1) * step));
                Curve(x + (wide * ((ax * cos) + (bx * sin))), y + (wide * ((ay * cos) + (by * sin))), x + (ax * endCos) + (bx * endSin), y + (ay * endCos) + (by * endSin));
            }

            from += part;
        }
    }

    private static double Length(double x, double y) => Math.Sqrt((x * x) + (y * y));

    /// <summary>A curve of three points, the first where the pen is. One that goes up and down is cut where it turns, as Skia does.</summary>
    public void Curve(double cx, double cy, double x, double y)
    {
        if (!Last(out double x0, out double y0))
        {
            MoveTo(cx, cy);
            (x0, y0) = (cx, cy);
        }

        double bend = y0 - (2 * cy) + y;
        if ((y0 - cy) * (cy - y) < 0 && bend != 0)
        {
            double t = (y0 - cy) / bend, leftX = x0 + (t * (cx - x0)), rightX = cx + (t * (x - cx)), topY = y0 + (t * (cy - y0));
            double middleX = leftX + (t * (rightX - leftX));
            Lines(x0, y0, leftX, topY, middleX, topY);
            Lines(middleX, topY, rightX, topY, x, y);
            return;
        }

        Lines(x0, y0, cx, cy, x, y);
    }

    private void Lines(double x0, double y0, double cx, double cy, double x, double y)
    {
        double bendX = Math.Abs(x0 - (2 * cx) + x) / 4, bendY = Math.Abs(y0 - (2 * cy) + y) / 4, far = Math.Max(bendX, bendY) + (Math.Min(bendX, bendY) / 2);
        // Two lines at least, twice as many each time the curve is four times further from its chord
        int steps = far < 1 - (1 / 16.0) ? 2 : far < 4 - (1 / 16.0) ? 4 : far < 16 ? 8 : far < 64 ? 16 : far < 256 ? 32 : 64;
        for (int i = 1; i <= steps; i++)
        {
            double t = (double)i / steps, s = 1 - t;
            LineTo((s * s * x0) + (2 * s * t * cx) + (t * t * x), (s * s * y0) + (2 * s * t * cy) + (t * t * y));
        }
    }

    /// <summary>How many points a closed shape has without the last ones, when they lie upon the first.</summary>
    public static int Open(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, int from, int count)
    {
        while (count > 1 && Math.Abs(xs[from + count - 1] - xs[from]) + Math.Abs(ys[from + count - 1] - ys[from]) < 1e-6)
        {
            count--;
        }

        return count;
    }

    // --- what is it ---

    /// <summary>One contour that turns one way only, once around.</summary>
    public bool IsConvex()
    {
        int from = -1, count = 0;
        for (int i = 0; i < Contours; i++)
        {
            int points = EndOf(i) - Starts[i];
            if (points < 3)
            {
                continue;
            }

            if (from >= 0)
            {
                return false;
            }

            (from, count) = (Starts[i], points);
        }

        return from >= 0 && IsConvex(X.AsSpan(from, count), Y.AsSpan(from, count));
    }

    public static bool IsConvex(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        int count = xs.Length, turns = 0, lastWay = 0, ways = 0;
        double beforeX = xs[0] - xs[count - 1], beforeY = ys[0] - ys[count - 1];
        for (int i = 0; i < count; i++)
        {
            int next = i + 1 == count ? 0 : i + 1;
            double x = xs[next] - xs[i], y = ys[next] - ys[i], cross = (beforeX * y) - (beforeY * x);
            if (Math.Abs(x) + Math.Abs(y) < 1e-6)
            {
                continue;
            }

            if (Math.Abs(cross) > 1e-7)
            {
                int turn = cross > 0 ? 1 : -1;
                if (turns != 0 && turn != turns)
                {
                    return false;
                }

                turns = turn;
            }

            // A star turns one way too, but goes around twice: left to right more than once
            int way = x > 1e-9 ? 1 : x < -1e-9 ? -1 : lastWay;
            if (way != lastWay)
            {
                ways++;
                lastWay = way;
            }

            (beforeX, beforeY) = (x, y);
        }

        return turns != 0 && ways <= 3;
    }

    /// <summary>Whether that contour is a rectangle with upright sides, and which.</summary>
    public bool IsBox(int contour, out double left, out double top, out double right, out double bottom)
    {
        int from = Starts[contour], count = EndOf(contour) - from;
        left = top = right = bottom = 0;
        // Closed by hand: the last point is the first
        if (count == 5 && X[from] == X[from + 4] && Y[from] == Y[from + 4])
        {
            count = 4;
        }

        if (count != 4)
        {
            return false;
        }

        bool isAcross = Y[from] == Y[from + 1] && X[from + 1] == X[from + 2] && Y[from + 2] == Y[from + 3] && X[from + 3] == X[from];
        bool isDown = X[from] == X[from + 1] && Y[from + 1] == Y[from + 2] && X[from + 2] == X[from + 3] && Y[from + 3] == Y[from];
        if (!isAcross && !isDown)
        {
            return false;
        }

        (left, right) = (Math.Min(X[from], X[from + 2]), Math.Max(X[from], X[from + 2]));
        (top, bottom) = (Math.Min(Y[from], Y[from + 2]), Math.Max(Y[from], Y[from + 2]));
        return true;
    }
}
