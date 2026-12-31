using System;

namespace Village;

/// <summary>What is no rectangle: convex shapes and lines as meshes whose rims fade over a pixel, all others row by row.</summary>
internal sealed partial class Brush
{
    /// <summary>The area of a shape by the length of its side: below that, it is too thin for a mesh.</summary>
    private const double Thinnest = 0.75;

    private double[] _cutX = Array.Empty<double>(), _cutY = Array.Empty<double>();

    /// <summary>A clip that all of the drawing is well inside of is none.</summary>
    private void Loosen(double left, double top, double right, double bottom)
    {
        if (_form == ClipShape.Form.Convex && _clip!.Holds(left, top, right, bottom))
        {
            _form = ClipShape.Form.Box;
        }
    }

    private void Soften()
    {
        if (_way == Blend.Lighten)
        {
            // The largest of two is not for what is covered in part
            _way = Blend.LightenPart;
        }
    }

    // --- a path ---

    public void Fill(Outline path, bool isEvenOdd)
    {
        Soften();
        Loosen(path.Left - 1, path.Top - 1, path.Right + 1, path.Bottom + 1);
        if (!Blends.IsWhole(_way) && _form != ClipShape.Form.Mask && path.IsConvex())
        {
            for (int i = 0; i < path.Contours; i++)
            {
                int from = path.Starts[i], count = Outline.Open(path.X, path.Y, from, path.EndOf(i) - from);
                if (count >= 3 && Polygon(path.X.AsSpan(from, count), path.Y.AsSpan(from, count)))
                {
                    return;
                }
            }
        }

        ReadyRows();
        _coverage.Add(path);
        Rows(isEvenOdd);
    }

    /// <summary>A convex shape. False when it is too thin.</summary>
    private bool Polygon(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys)
    {
        if (_form == ClipShape.Form.Convex)
        {
            int count = ClipShape.Cut(xs, ys, _clip!, ref _cutX, ref _cutY);
            if (count < 3)
            {
                return true;
            }

            xs = _cutX.AsSpan(0, count);
            ys = _cutY.AsSpan(0, count);
        }

        bool areFolded = false;
        double area = 0, around = 0, left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
        for (int i = 0, last = xs.Length - 1; i < xs.Length; last = i++)
        {
            area += (xs[last] * ys[i]) - (xs[i] * ys[last]);
            double side = Math.Sqrt(((xs[i] - xs[last]) * (xs[i] - xs[last])) + ((ys[i] - ys[last]) * (ys[i] - ys[last])));
            around += side;
            areFolded |= side < Pull(xs, ys, last) + Pull(xs, ys, i);
            left = Math.Min(left, xs[i]);
            top = Math.Min(top, ys[i]);
            right = Math.Max(right, xs[i]);
            bottom = Math.Max(bottom, ys[i]);
        }

        // Where a side is shorter than what its two corners take of it, the rim would lie over itself
        if (areFolded || Math.Abs(area) / 2 < around * Thinnest)
        {
            return false;
        }

        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (!Aim(i, left - 0.5, top - 0.5, right + 0.5, bottom + 0.5))
                {
                    continue;
                }

                if (_form != ClipShape.Form.Boxes)
                {
                    Fan(xs, ys, _partLeft, _partTop, _partRight, _partBottom, 1);
                    continue;
                }

                for (int n = 0; n < _clip!.Count; n++)
                {
                    Sdl.Rect box = _clip.Boxes[n];
                    Fan(xs, ys, Math.Max(box.X, _partLeft), Math.Max(box.Y, _partTop), Math.Min(box.X + box.Width, _partRight), Math.Min(box.Y + box.Height, _partBottom), 1);
                }
            }
        }
        while (Again());
        return true;
    }

    /// <summary>How much a corner takes of its sides, half a pixel inside of them.</summary>
    private static double Pull(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, int at)
    {
        int before = at > 0 ? at - 1 : xs.Length - 1, after = at + 1 < xs.Length ? at + 1 : 0;
        double ax = xs[at] - xs[before], ay = ys[at] - ys[before], bx = xs[after] - xs[at], by = ys[after] - ys[at];
        double far = Math.Sqrt(((ax * ax) + (ay * ay)) * ((bx * bx) + (by * by))), under = far + (ax * bx) + (ay * by);
        return under > 1e-12 ? 0.5 * Math.Abs((ax * by) - (ay * bx)) / under : double.PositiveInfinity;
    }

    /// <summary>The call for a mesh within (from, to), cut to (left, top, right, bottom) by SDL when it goes further. -1 when none of it is seen.</summary>
    private int JoinMesh(double fromX, double fromY, double toX, double toY, int left, int top, int right, int bottom)
    {
        if (fromX >= right || fromY >= bottom || toX <= left || toY <= top || left >= right || top >= bottom)
        {
            return -1;
        }

        bool isCut = fromX < left || fromY < top || toX > right || toY > bottom;
        int x0 = (int)Math.Floor(Math.Max(fromX, left)), y0 = (int)Math.Floor(Math.Max(fromY, top)), x1 = (int)Math.Ceiling(Math.Min(toX, right)), y1 = (int)Math.Ceiling(Math.Min(toY, bottom));
        Sdl.Rect clip = new Sdl.Rect { X = left + _onX, Y = top + _onY, Width = right - left, Height = bottom - top };
        int batch = _plate.Join(_source, _scale, _way, isCut, clip, x0 + _onX, y0 + _onY, x1 + _onX, y1 + _onY);
        Plate source = _plate.SourceOf(batch);
        (_whiteU, _whiteV) = (source.WhiteU, source.WhiteV);
        return batch;
    }

    /// <summary>A convex shape: whole half a pixel inside its side, nothing half a pixel outside.</summary>
    private void Fan(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, int left, int top, int right, int bottom, float much)
    {
        int count = xs.Length;
        double fromX = double.MaxValue, fromY = double.MaxValue, toX = double.MinValue, toY = double.MinValue, area = 0;
        for (int i = 0, last = count - 1; i < count; last = i++)
        {
            fromX = Math.Min(fromX, xs[i]);
            fromY = Math.Min(fromY, ys[i]);
            toX = Math.Max(toX, xs[i]);
            toY = Math.Max(toY, ys[i]);
            area += (xs[last] * ys[i]) - (xs[i] * ys[last]);
        }

        int batch = JoinMesh(fromX - 0.5, fromY - 0.5, toX + 0.5, toY + 0.5, left, top, right, bottom);
        if (batch < 0)
        {
            return;
        }

        int first = _plate.Room(batch, count * 2, ((count - 2) * 3) + (count * 6), out int at);
        Span<Sdl.Vertex> points = _plate.Vertices.AsSpan(first, count * 2);
        double half = area < 0 ? -0.5 : 0.5, inX = 0, inY = 0;
        // The way in at the first point is that of the last side, which may be a point on another
        for (int last = count - 1; last > 0 && inX == 0 && inY == 0; last--)
        {
            Side(xs[last], ys[last], xs[0], ys[0], ref inX, ref inY);
        }

        for (int i = 0; i < count; i++)
        {
            int next = i + 1 == count ? 0 : i + 1;
            double outX = inX, outY = inY;
            Side(xs[i], ys[i], xs[next], ys[next], ref outX, ref outY);
            double wide = half / Math.Max(0.3, 1 + (inX * outX) + (inY * outY)), dx = (inY + outY) * wide, dy = -(inX + outX) * wide;
            Point(ref points[i * 2], xs[i] - dx, ys[i] - dy, much);
            Point(ref points[(i * 2) + 1], xs[i] + dx, ys[i] + dy, 0);
            (inX, inY) = (outX, outY);
        }

        Span<int> indices = _plate.Indices.AsSpan(at, ((count - 2) * 3) + (count * 6));
        int to = 0;
        for (int i = 1; i + 1 < count; i++)
        {
            indices[to++] = first;
            indices[to++] = first + (i * 2);
            indices[to++] = first + (i * 2) + 2;
        }

        for (int i = 0; i < count; i++)
        {
            int one = first + (i * 2), next = i + 1 == count ? first : one + 2;
            indices[to++] = one;
            indices[to++] = one + 1;
            indices[to++] = next + 1;
            indices[to++] = one;
            indices[to++] = next + 1;
            indices[to++] = next;
        }
    }

    private static void Side(double x0, double y0, double x1, double y1, ref double x, ref double y)
    {
        double length = Math.Sqrt(((x1 - x0) * (x1 - x0)) + ((y1 - y0) * (y1 - y0)));
        if (length > 1e-6)
        {
            (x, y) = ((x1 - x0) / length, (y1 - y0) / length);
        }
    }

    private void Point(ref Sdl.Vertex point, double x, double y, float much)
    {
        point = new Sdl.Vertex { X = (float)(x + _onX), Y = (float)(y + _onY), Red = _red * much, Green = _green * much, Blue = _blue * much, Alpha = _alpha * much, U = _whiteU, V = _whiteV };
        if (_source != null)
        {
            point.U = (float)Math.Clamp((_ua * x) + (_ub * y) + _uc, _leastU, _mostU);
            point.V = (float)Math.Clamp((_va * x) + (_vb * y) + _vc, _leastV, _mostV);
        }
    }

    // --- a line ---

    /// <summary>Each contour as a strip when it can be one, the others together, row by row. `half` and the four after it: see Nib.Lay.</summary>
    public void Stroke(Outline path, Nib nib, double half, double a, double b, double c, double d, string join, string cap, bool arePieces)
    {
        double scale = Math.Sqrt(Math.Abs((a * d) - (b * c))), wide = half * Math.Max(Math.Sqrt((a * a) + (b * b)), Math.Sqrt((c * c) + (d * d))), out0 = (wide * (join == "miter" ? 10 : 1.5)) + 1;
        double left = path.Left - out0, top = path.Top - out0, right = path.Right + out0, bottom = path.Bottom + out0;
        Soften();
        Loosen(left, top, right, bottom);
        // One width all around, whatever the transform turns
        bool isEven = Math.Abs((a * c) + (b * d)) < 1e-6 * scale * scale && Math.Abs((a * a) + (b * b) - (c * c) - (d * d)) < 1e-6 * scale * scale;
        bool canStrip = isEven && !Blends.IsWhole(_way) && _form is ClipShape.Form.Box or ClipShape.Form.Boxes && (path.Contours == 1 || arePieces || (_alpha >= 1 && _way == Blend.Over));
        bool isLeft = false;
        if (canStrip)
        {
            Blend way = _way;
            for (int i = 0; i < path.Contours; i++)
            {
                if (!Sees(path, i, out0))
                {
                    continue;
                }

                _way = way;
                if (cap == "butt" && IsUpright(path, i, half * scale, out double l, out double t, out double r, out double bt))
                {
                    Rect(l, Coverage.Quarter(t), r, Coverage.Quarter(bt));
                    continue;
                }

                if (nib.Strip(path, i, half * scale, join, cap, out bool isClosed))
                {
                    Lay(nib, isClosed);
                    continue;
                }

                if (!isLeft)
                {
                    ReadyRows();
                }

                isLeft = true;
                nib.Lay(_coverage, path, i, half, a, b, c, d, join, cap);
            }

            _way = way;
        }
        else
        {
            ReadyRows();
            isLeft = true;
            for (int i = 0; i < path.Contours; i++)
            {
                nib.Lay(_coverage, path, i, half, a, b, c, d, join, cap);
            }
        }

        if (isLeft)
        {
            Rows(false);
        }
    }

    /// <summary>
    /// Whether one of several contours could be seen. Of the dashes around a map, those of its corners are no strips: put
    /// together, they had the whole screen looked at row by row for nothing.
    /// </summary>
    private bool Sees(Outline path, int contour, double reach)
    {
        if (path.Contours == 1)
        {
            return true;
        }

        double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
        for (int i = path.Starts[contour]; i < path.EndOf(contour); i++)
        {
            left = Math.Min(left, path.X[i]);
            top = Math.Min(top, path.Y[i]);
            right = Math.Max(right, path.X[i]);
            bottom = Math.Max(bottom, path.Y[i]);
        }

        return Sees(left - reach, top - reach, right + reach, bottom + reach);
    }

    /// <summary>One straight line across or down, as dashes are: a rectangle.</summary>
    private static bool IsUpright(Outline path, int contour, double half, out double left, out double top, out double right, out double bottom)
    {
        int from = path.Starts[contour];
        left = top = right = bottom = 0;
        if (path.EndOf(contour) - from != 2)
        {
            return false;
        }

        double x0 = path.X[from], y0 = path.Y[from], x1 = path.X[from + 1], y1 = path.Y[from + 1];
        bool isAcross = Math.Abs(y1 - y0) < 1e-6, isDown = Math.Abs(x1 - x0) < 1e-6;
        (left, right) = (Math.Min(x0, x1) - (isAcross ? 0 : half), Math.Max(x0, x1) + (isAcross ? 0 : half));
        (top, bottom) = (Math.Min(y0, y1) - (isAcross ? half : 0), Math.Max(y0, y1) + (isAcross ? half : 0));
        return isAcross != isDown;
    }

    private void Lay(Nib nib, bool isClosed)
    {
        int count = nib.Stations, bands = isClosed ? count : count - 1;
        if (count < 2)
        {
            return;
        }

        double fromX = double.MaxValue, fromY = double.MaxValue, toX = double.MinValue, toY = double.MinValue;
        for (int i = 0; i < count * 4; i++)
        {
            fromX = Math.Min(fromX, nib.StripX[i]);
            fromY = Math.Min(fromY, nib.StripY[i]);
            toX = Math.Max(toX, nib.StripX[i]);
            toY = Math.Max(toY, nib.StripY[i]);
        }

        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (!Aim(i, fromX, fromY, toX, toY))
                {
                    continue;
                }

                for (int n = 0; n < (_form == ClipShape.Form.Boxes ? _clip!.Count : 1); n++)
                {
                    int left = _partLeft, top = _partTop, right = _partRight, bottom = _partBottom;
                    if (_form == ClipShape.Form.Boxes)
                    {
                        Sdl.Rect box = _clip!.Boxes[n];
                        (left, top, right, bottom) = (Math.Max(left, box.X), Math.Max(top, box.Y), Math.Min(right, box.X + box.Width), Math.Min(bottom, box.Y + box.Height));
                    }

                    int batch = JoinMesh(fromX, fromY, toX, toY, left, top, right, bottom);
                    if (batch >= 0)
                    {
                        Bands(nib, batch, count, bands);
                    }
                }
            }
        }
        while (Again());
    }

    private void Bands(Nib nib, int batch, int count, int bands)
    {
        // The two sides of the core of a line one pixel wide are one
        int across = nib.IsThin ? 2 : 3;
        int first = _plate.Room(batch, count * 4, bands * across * 6, out int at);
        Span<Sdl.Vertex> points = _plate.Vertices.AsSpan(first, count * 4);
        for (int i = 0; i < points.Length; i++)
        {
            Point(ref points[i], nib.StripX[i], nib.StripY[i], (i & 3) is 1 or 2 ? nib.Strength * nib.Ends[i >> 2] : 0);
        }

        Span<int> indices = _plate.Indices.AsSpan(at, bands * across * 6);
        int to = 0;
        for (int i = 0; i < bands; i++)
        {
            int one = first + (i * 4), next = i + 1 == count ? first : one + 4;
            for (int n = 0; n < 3; n += 4 - across)
            {
                indices[to++] = one + n;
                indices[to++] = one + n + 1;
                indices[to++] = next + n + 1;
                indices[to++] = one + n;
                indices[to++] = next + n + 1;
                indices[to++] = next + n;
            }
        }
    }

    // --- row by row ---

    /// <summary>To be called before a shape is put in the coverage: the clip may need it first.</summary>
    private void ReadyRows()
    {
        if (_form == ClipShape.Form.Convex)
        {
            _clip!.BecomeMask(_coverage);
            _form = ClipShape.Form.Mask;
        }

        _coverage.Clear();
    }

    private byte[] _row = new byte[256];

    private void Rows(bool isEvenOdd)
    {
        double left = _coverage.FromX, top = _coverage.FromY, right = _coverage.ToX, bottom = _coverage.ToY;
        _isEmptyDrawn = Blends.IsWhole(_way);
        do
        {
            for (int i = 0; i < _to.Parts.Length; i++)
            {
                if (!Aim(i, left, top, right, bottom) || !_coverage.Open(_opLeft, _opTop, _opRight, _opBottom, isEvenOdd))
                {
                    continue;
                }

                for (int y = _opTop; y < _opBottom; y++)
                {
                    Row(_coverage.Row(), y);
                }
            }
        }
        while (Again());
        _isEmptyDrawn = false;
        Around(left, top, right, bottom);
    }

    private void Row(ReadOnlySpan<byte> row, int y)
    {
        if (_form == ClipShape.Form.Box)
        {
            Runs(row, _opLeft, y, 1);
            return;
        }

        if (_form == ClipShape.Form.Boxes)
        {
            for (int i = 0; i < _clip!.Count; i++)
            {
                Sdl.Rect box = _clip.Boxes[i];
                int from = Math.Max(_opLeft, box.X), to = Math.Min(_opRight, box.X + box.Width);
                if (y >= box.Y && y < box.Y + box.Height && from < to)
                {
                    Runs(row.Slice(from - _opLeft, to - from), from, y, 1);
                }
            }

            return;
        }

        if (_row.Length < row.Length)
        {
            _row = new byte[row.Length * 2];
        }

        ReadOnlySpan<byte> mask = _clip!.MaskRow(y, _opLeft, _opRight);
        for (int x = 0; x < row.Length; x++)
        {
            _row[x] = (byte)(((row[x] * mask[x]) + 127) / 255);
        }

        Runs(_row.AsSpan(0, row.Length), _opLeft, y, 1);
    }
}
