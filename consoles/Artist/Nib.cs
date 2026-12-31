using System;

namespace Village;

/// <summary>
/// Makes a shape of a line. A smooth line, or one with corners it has the room
/// for, becomes a strip: a mesh of a few triangles whose rims fade. Any other is
/// laid down piece by piece in a Coverage, where pieces over one another count once.
/// </summary>
internal sealed class Nib
{
    /// <summary>A line longer than that at a corner is cut there: the canvas's own limit, which nobody changes.</summary>
    private const double MiterLimit = 10;
    /// <summary>Below this turn (about 25 degrees), a corner is a point of a curve.</summary>
    private const double Smooth = 0.9;
    private const int MostDashes = 20000;

    private double[] _x = new double[64], _y = new double[64];
    private int _count;

    /// <summary>
    /// Across the strip at each station: the rim, the two sides of the core, the
    /// other rim. `Ends`: how much of the core is there, none past the ends.
    /// </summary>
    public double[] StripX = new double[256], StripY = new double[256];
    public float[] Ends = new float[64];
    public int Stations;
    /// <summary>A line thinner than a pixel is a pale one.</summary>
    public float Strength;
    public bool IsThin;

    private readonly double[] _pieceX = new double[80], _pieceY = new double[80];
    /// <summary>Of a disc of that many sides, the last one asked for.</summary>
    private readonly double[] _sines = new double[64], _cosines = new double[64];
    private int _turnSides;

    /// <summary>The points of a contour, each away from the last. False when there is no line in it.</summary>
    private bool Load(Outline path, int contour, out bool isClosed)
    {
        int from = path.Starts[contour], end = path.EndOf(contour);
        isClosed = path.Closed[contour];
        if (_x.Length < end - from)
        {
            Array.Resize(ref _x, (end - from) * 2);
            Array.Resize(ref _y, (end - from) * 2);
        }

        _count = 0;
        for (int i = from; i < end; i++)
        {
            if (_count == 0 || Far(path.X[i] - _x[_count - 1], path.Y[i] - _y[_count - 1]) > 1e-4)
            {
                _x[_count] = path.X[i];
                _y[_count++] = path.Y[i];
            }
        }

        // A whole turn left open: its ends touch and go on the same way. Two ends that fade there would show as a thin line
        isClosed |= IsWholeTurn();
        if (isClosed && _count > 1 && Far(_x[0] - _x[_count - 1], _y[0] - _y[_count - 1]) < 1e-4)
        {
            _count--;
        }

        isClosed &= _count > 2;
        return _count > 1;
    }

    private bool IsWholeTurn()
    {
        int last = _count - 1;
        if (last < 3 || Far(_x[0] - _x[last], _y[0] - _y[last]) >= 1e-4)
        {
            return false;
        }

        double inX = _x[last] - _x[last - 1], inY = _y[last] - _y[last - 1], outX = _x[1] - _x[0], outY = _y[1] - _y[0];
        return (inX * outX) + (inY * outY) > Smooth * Far(inX, inY) * Far(outX, outY);
    }

    private static double Far(double x, double y) => Math.Sqrt((x * x) + (y * y));

    // --- a strip ---

    /// <summary>The strip of a contour, `half` as wide as the line in pixels, or false when it has no room for its corners.</summary>
    public bool Strip(Outline path, int contour, double half, string join, string cap, out bool isClosed)
    {
        Stations = 0;
        if (!Load(path, contour, out isClosed))
        {
            return true;
        }

        if (!isClosed && cap == "round")
        {
            return false;
        }

        double rim = half + 0.5, core = Math.Abs(half - 0.5);
        Strength = (float)Math.Min(1, 2 * half);
        IsThin = core < 0.01;
        int last = _count - 1;
        for (int i = 0; i < _count; i++)
        {
            int before = i > 0 ? i - 1 : last, after = i < last ? i + 1 : 0;
            double x = _x[i], y = _y[i];
            double inX = x - _x[before], inY = y - _y[before], outX = _x[after] - x, outY = _y[after] - y, inLong = Far(inX, inY), outLong = Far(outX, outY);
            (inX, inY, outX, outY) = (inX / inLong, inY / inLong, outX / outLong, outY / outLong);
            if (!isClosed && (i == 0 || i == last))
            {
                bool isFirst = i == 0;
                double way = isFirst ? -1 : 1, dx = isFirst ? outX : inX, dy = isFirst ? outY : inY, further = cap == "square" ? half : 0;
                if ((isFirst ? outLong : inLong) < 1.5)
                {
                    return false;
                }

                double outside = way * (further + 0.5), inside = way * (further - 0.5);
                Station(x + (dx * (isFirst ? outside : inside)), y + (dy * (isFirst ? outside : inside)), -dy, dx, -dy, dx, rim, core, isFirst ? 0 : 1);
                Station(x + (dx * (isFirst ? inside : outside)), y + (dy * (isFirst ? inside : outside)), -dy, dx, -dy, dx, rim, core, isFirst ? 1 : 0);
                continue;
            }

            double dot = (inX * outX) + (inY * outY), cross = (inX * outY) - (inY * outX);
            if (dot < -0.99 || Math.Abs(cross) / (1 + dot) * rim > Math.Min(inLong, outLong))
            {
                return false;
            }

            double miterX = (-inY - outY) / (1 + dot), miterY = (inX + outX) / (1 + dot);
            if (dot > Smooth || (join == "miter" && Far(miterX, miterY) <= MiterLimit))
            {
                Station(x, y, miterX, miterY, miterX, miterY, rim, core, 1);
                continue;
            }

            // The side outside the corner goes around it, the one inside stays where the two sides meet
            int steps = join == "round" ? Math.Max(1, (int)Math.Ceiling(Math.Acos(Math.Clamp(dot, -1, 1)) / 0.45)) : 1;
            for (int n = 0; n <= steps; n++)
            {
                double part = (double)n / steps, nx = (-inY * (1 - part)) - (outY * part), ny = (inX * (1 - part)) + (outX * part), length = Far(nx, ny);
                (nx, ny) = (nx / length, ny / length);
                if (cross > 0)
                {
                    Station(x, y, miterX, miterY, nx, ny, rim, core, 1);
                }
                else
                {
                    Station(x, y, nx, ny, miterX, miterY, rim, core, 1);
                }
            }
        }

        return true;
    }

    private void Station(double x, double y, double aX, double aY, double bX, double bY, double rim, double core, float end)
    {
        if (Stations == Ends.Length)
        {
            Array.Resize(ref Ends, Stations * 2);
            Array.Resize(ref StripX, Stations * 8);
            Array.Resize(ref StripY, Stations * 8);
        }

        int at = Stations * 4;
        (StripX[at], StripY[at]) = (x + (aX * rim), y + (aY * rim));
        (StripX[at + 1], StripY[at + 1]) = (x + (aX * core), y + (aY * core));
        (StripX[at + 2], StripY[at + 2]) = (x - (bX * core), y - (bY * core));
        (StripX[at + 3], StripY[at + 3]) = (x - (bX * rim), y - (bY * rim));
        Ends[Stations++] = end;
    }

    // --- piece by piece ---

    /// <summary>
    /// Lays a contour down: `half` as wide as the line in the units of the canvas,
    /// which (a, b, c, d) turn into pixels: a line drawn under a transform that
    /// squeezes is wider one way than the other.
    /// </summary>
    public void Lay(Coverage into, Outline path, int contour, double half, double a, double b, double c, double d, string join, string cap)
    {
        double whole = (a * d) - (b * c);
        if (Math.Abs(whole) < 1e-9 || !Load(path, contour, out bool isClosed))
        {
            return;
        }

        for (int i = 0; i < _count; i++)
        {
            (_x[i], _y[i]) = (((d * _x[i]) - (c * _y[i])) / whole, ((a * _y[i]) - (b * _x[i])) / whole);
        }

        int last = _count - 1, sides = Math.Clamp((int)(8 * Math.Sqrt(half * Math.Sqrt(Math.Abs(whole)))), 8, 64);
        for (int i = 0; i < (isClosed ? _count : last); i++)
        {
            int next = i < last ? i + 1 : 0;
            double x0 = _x[i], y0 = _y[i], x1 = _x[next], y1 = _y[next], length = Far(x1 - x0, y1 - y0), dx = (x1 - x0) / length * half, dy = (y1 - y0) / length * half;
            if (!isClosed && cap == "square")
            {
                (x0, y0) = i == 0 ? (x0 - dx, y0 - dy) : (x0, y0);
                (x1, y1) = next == last ? (x1 + dx, y1 + dy) : (x1, y1);
            }

            Corner(0, x0 - dy, y0 + dx, a, b, c, d);
            Corner(1, x1 - dy, y1 + dx, a, b, c, d);
            Corner(2, x1 + dy, y1 - dx, a, b, c, d);
            Corner(3, x0 + dy, y0 - dx, a, b, c, d);
            into.Add(_pieceX.AsSpan(0, 4), _pieceY.AsSpan(0, 4), true);
            if (isClosed || next != last)
            {
                int after = next < last ? next + 1 : 0;
                double ox = _x[after] - _x[next], oy = _y[after] - _y[next], outLong = Far(ox, oy);
                Join(into, _x[next], _y[next], dx, dy, ox / outLong * half, oy / outLong * half, half, join, sides, a, b, c, d);
            }
        }

        if (!isClosed && cap == "round")
        {
            Disc(into, _x[0], _y[0], half, sides, a, b, c, d);
            Disc(into, _x[last], _y[last], half, sides, a, b, c, d);
        }
    }

    private void Join(Coverage into, double x, double y, double inX, double inY, double outX, double outY, double half, string join, int sides, double a, double b, double c, double d)
    {
        double cross = ((inX * outY) - (inY * outX)) / (half * half), dot = ((inX * outX) + (inY * outY)) / (half * half);
        if (Math.Abs(cross) < 1e-9 && dot > 0)
        {
            return;
        }

        if (join == "round" && dot < Smooth)
        {
            Disc(into, x, y, half, sides, a, b, c, d);
            return;
        }

        // What is missing is outside the corner
        double side = cross > 0 ? 1 : -1;
        Corner(0, x, y, a, b, c, d);
        Corner(1, x + (inY * side), y - (inX * side), a, b, c, d);
        double miter = dot > -0.999 ? Math.Sqrt(2 / (1 + dot)) : double.PositiveInfinity;
        int count = 2;
        if (miter <= MiterLimit)
        {
            Corner(count++, x + ((inY + outY) * side / (1 + dot)), y - ((inX + outX) * side / (1 + dot)), a, b, c, d);
        }

        Corner(count++, x + (outY * side), y - (outX * side), a, b, c, d);
        into.Add(_pieceX.AsSpan(0, count), _pieceY.AsSpan(0, count), true);
    }

    private void Disc(Coverage into, double x, double y, double half, int sides, double a, double b, double c, double d)
    {
        double wider = half * (1 + (Math.Pow(2 * Math.PI / sides, 2) / 12));
        if (_turnSides != sides)
        {
            // The same for each corner of a letter: a 3DS takes a millisecond for two hundred of them
            _turnSides = sides;
            for (int i = 0; i < sides; i++)
            {
                (_sines[i], _cosines[i]) = Math.SinCos(2 * Math.PI * i / sides);
            }
        }

        for (int i = 0; i < sides; i++)
        {
            Corner(i, x + (_cosines[i] * wider), y + (_sines[i] * wider), a, b, c, d);
        }

        into.Add(_pieceX.AsSpan(0, sides), _pieceY.AsSpan(0, sides), true);
    }

    private void Corner(int at, double x, double y, double a, double b, double c, double d)
    {
        _pieceX[at] = (a * x) + (c * y);
        _pieceY[at] = (b * x) + (d * y);
    }

    // --- dashes ---

    /// <summary>
    /// A path cut into its dashes, each a contour of its own. Their lengths are in the units of the canvas. Those out of sight
    /// are passed over, all at once: build mode has a line around a whole map, 800 dashes at each picture for the ten one sees.
    /// </summary>
    public void Dash(Outline from, Outline to, Rows<double> dash, double a, double b, double c, double d, Brush brush, double reach)
    {
        to.Clear();
        double total = 0, whole = Math.Abs((a * d) - (b * c));
        for (int i = 0; i < dash.Count; i++)
        {
            if (!(dash[i] >= 0) || !double.IsFinite(dash[i]))
            {
                return;
            }

            total += dash[i];
        }

        if (total <= 0 || whole < 1e-9)
        {
            return;
        }

        // After that much, all is as it was: a dash begins
        double round = dash.Count % 2 == 0 ? total : 2 * total;
        for (int contour = 0; contour < from.Contours; contour++)
        {
            int start = from.Starts[contour], count = from.EndOf(contour) - start, lines = from.Closed[contour] ? count : count - 1, turn = 0;
            double left = dash[0];
            bool isOn = true;
            to.MoveTo(from.X[start], from.Y[start]);
            for (int i = 0; i < lines; i++)
            {
                int next = i + 1 == count ? start : start + i + 1;
                double x = from.X[start + i], y = from.Y[start + i], dx = from.X[next] - x, dy = from.Y[next] - y;
                double length = Far(((d * dx) - (c * dy)) / whole, ((a * dy) - (b * dx)) / whole), gone = 0;
                bool isSeen = brush.Sees(x, y, dx, dy, reach, out double enters, out double leaves);
                while (length - gone > left && to.Contours < MostDashes)
                {
                    gone += left;
                    if (!isOn && turn % dash.Count == dash.Count - 1)
                    {
                        double until = !isSeen || gone > leaves * length ? length : enters * length;
                        gone += Math.Max(0, Math.Floor((until - gone) / round)) * round;
                    }

                    double part = gone / length;
                    if (isOn)
                    {
                        to.LineTo(x + (dx * part), y + (dy * part));
                    }
                    else
                    {
                        to.MoveTo(x + (dx * part), y + (dy * part));
                    }

                    isOn = !isOn;
                    turn++;
                    left = dash[turn % dash.Count];
                }

                left -= length - gone;
                if (isOn)
                {
                    to.LineTo(from.X[next], from.Y[next]);
                }
            }
        }
    }
}
