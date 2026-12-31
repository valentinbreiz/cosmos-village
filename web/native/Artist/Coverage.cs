using System;

namespace Village;

/// <summary>
/// How much of each pixel a shape covers, row after row: for shapes no mesh is
/// right for, for letters, and for clips. Exact along a row; down, a pixel is
/// looked at in sixteen places. Points are moved to a quarter of a row, as Skia
/// moves them: a flat side is then as sharp, or as pale, as the browser's.
/// </summary>
internal sealed class Coverage
{
    private const int Fine = 16;

    private double[] _tops = new double[128];
    private int[] _order = new int[128];
    private double[] _bottoms = new double[128], _x = new double[128], _slopes = new double[128];
    private sbyte[] _ways = new sbyte[128];
    private int _count, _next, _activeCount;
    private int[] _active = new int[32];
    private double[] _places = new double[32];
    private float[] _own = new float[256], _change = new float[256];
    private byte[] _row = new byte[256];
    private bool _isEvenOdd;
    private int _y;

    public int Left, Top, Right, Bottom;
    /// <summary>How far all that was added goes.</summary>
    public double FromX, FromY, ToX, ToY;

    public void Clear()
    {
        _count = 0;
        FromX = FromY = double.MaxValue;
        ToX = ToY = double.MinValue;
    }

    /// <summary>All the contours of a path, each closed.</summary>
    public void Add(Outline outline)
    {
        for (int i = 0; i < outline.Contours; i++)
        {
            int from = outline.Starts[i];
            Add(outline.X.AsSpan(from, outline.EndOf(i) - from), outline.Y.AsSpan(from, outline.EndOf(i) - from), false);
        }
    }

    /// <summary>One contour. `isTurned`: seen as going around the usual way, whichever it goes: shapes laid over one another then never cancel out.</summary>
    public void Add(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, bool isTurned)
    {
        int count = xs.Length;
        if (count < 3)
        {
            return;
        }

        bool isBack = false;
        if (isTurned)
        {
            double area = 0;
            for (int i = 0, last = count - 1; i < count; last = i++)
            {
                area += (xs[last] * ys[i]) - (xs[i] * ys[last]);
            }

            isBack = area < 0;
        }

        for (int i = 0, last = count - 1; i < count; last = i++)
        {
            Edge(xs[last], ys[last], xs[i], ys[i], isBack);
        }
    }

    public static double Quarter(double y) => Math.Floor((y * 4) + 0.5) / 4;

    private void Edge(double x0, double y0, double x1, double y1, bool isBack)
    {
        (y0, y1) = (Quarter(y0), Quarter(y1));
        if (y0 == y1 || !double.IsFinite(x0 + y0 + x1 + y1))
        {
            return;
        }

        if (_count == _tops.Length)
        {
            int size = _count * 2;
            Array.Resize(ref _tops, size);
            Array.Resize(ref _order, size);
            Array.Resize(ref _bottoms, size);
            Array.Resize(ref _x, size);
            Array.Resize(ref _slopes, size);
            Array.Resize(ref _ways, size);
        }

        bool isUp = y0 > y1;
        if (isUp)
        {
            (x0, y0, x1, y1) = (x1, y1, x0, y0);
        }

        FromX = Math.Min(FromX, Math.Min(x0, x1));
        FromY = Math.Min(FromY, y0);
        ToX = Math.Max(ToX, Math.Max(x0, x1));
        ToY = Math.Max(ToY, y1);
        _tops[_count] = y0;
        _bottoms[_count] = y1;
        _slopes[_count] = (x1 - x0) / (y1 - y0);
        _x[_count] = x0;
        _ways[_count] = isUp != isBack ? (sbyte)-1 : (sbyte)1;
        _order[_count] = _count;
        _count++;
    }

    /// <summary>To be read from its first row down, within these pixels. False when there is nothing.</summary>
    public bool Open(int left, int top, int right, int bottom, bool isEvenOdd)
    {
        if (_count == 0 || right <= left || bottom <= top)
        {
            return false;
        }

        (Left, Top, Right, Bottom, _isEvenOdd) = (left, top, right, bottom, isEvenOdd);
        // The tops are sorted with their numbers; the rest stays where it is
        Array.Sort(_tops, _order, 0, _count);
        int width = right - left;
        if (_row.Length < width + 2)
        {
            _row = new byte[width * 2];
            _own = new float[width * 2];
            _change = new float[width * 2];
        }

        (_next, _activeCount, _y) = (0, 0, top);
        return true;
    }

    /// <summary>The next row: a byte for each pixel from Left to Right.</summary>
    public ReadOnlySpan<byte> Row()
    {
        int width = Right - Left;
        Array.Clear(_own, 0, width + 2);
        Array.Clear(_change, 0, width + 2);
        bool isEmpty = true;
        for (int i = 0; i < Fine; i++)
        {
            isEmpty &= !Line(_y + ((i + 0.5) / Fine), width);
        }

        _y++;
        if (isEmpty)
        {
            Array.Clear(_row, 0, width);
            return _row.AsSpan(0, width);
        }

        float full = 0;
        for (int x = 0; x < width; x++)
        {
            full += _change[x];
            _row[x] = (byte)Math.Clamp((int)(((full + _own[x]) * (255f / Fine)) + 0.5f), 0, 255);
        }

        return _row.AsSpan(0, width);
    }

    private bool Line(double y, int width)
    {
        while (_next < _count && _tops[_next] <= y)
        {
            if (_activeCount == _active.Length)
            {
                Array.Resize(ref _active, _activeCount * 2);
                Array.Resize(ref _places, _activeCount * 2);
            }

            _active[_activeCount++] = _next++;
        }

        // Where each crosses the line, from left to right: they hardly ever change places
        int kept = 0;
        for (int i = 0; i < _activeCount; i++)
        {
            int at = _active[i], edge = _order[at];
            if (_bottoms[edge] <= y)
            {
                continue;
            }

            double x = _x[edge] + ((y - _tops[at]) * _slopes[edge]) - Left;
            int to = kept++;
            while (to > 0 && _places[to - 1] > x)
            {
                _places[to] = _places[to - 1];
                _active[to] = _active[to - 1];
                to--;
            }

            _places[to] = x;
            _active[to] = at;
        }

        _activeCount = kept;
        int around = 0;
        double from = 0;
        for (int i = 0; i < kept; i++)
        {
            bool was = IsInside(around);
            around += _ways[_order[_active[i]]];
            bool isNow = IsInside(around);
            if (!was && isNow)
            {
                from = _places[i];
            }
            else if (was && !isNow)
            {
                Cover(Math.Max(0, from), Math.Min(width, _places[i]));
            }
        }

        return kept > 0;
    }

    private bool IsInside(int around) => _isEvenOdd ? (around & 1) != 0 : around != 0;

    private void Cover(double from, double to)
    {
        if (to <= from)
        {
            return;
        }

        int first = (int)from, last = (int)to;
        if (first == last)
        {
            _own[first] += (float)(to - from);
            return;
        }

        _own[first] += (float)(first + 1 - from);
        _own[last] += (float)(to - last);
        _change[first + 1] += 1;
        _change[last] -= 1;
    }
}
