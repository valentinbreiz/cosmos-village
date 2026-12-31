using System;

namespace Village;

/// <summary>
/// What clips a canvas, all its clips in one. Most are whole pixels, and only
/// change the bounds. A stack of such boxes stays a list, a convex shape stays
/// one, and drawings are cut to it. Any other becomes how much of each pixel it
/// lets through.
/// </summary>
internal sealed class ClipShape
{
    public enum Form : byte
    {
        Box, Boxes, Convex, Mask,
    }

    private const int MostBoxes = 32;

    public Form Is;
    /// <summary>Nothing outside is drawn, whatever the form.</summary>
    public int Left, Top, Right, Bottom;

    public Sdl.Rect[] Boxes = Array.Empty<Sdl.Rect>();
    public double[] X = Array.Empty<double>(), Y = Array.Empty<double>();
    /// <summary>Of the boxes or of the points.</summary>
    public int Count;

    /// <summary>A byte for each pixel of a box of its own, that of the bounds when it was made.</summary>
    public byte[] Mask = Array.Empty<byte>();
    private int _maskLeft, _maskTop, _maskWide;

    /// <summary>Its number in the pile of its canvas.</summary>
    public int Turn;

    public bool IsEmpty => Right <= Left || Bottom <= Top;

    public ReadOnlySpan<byte> MaskRow(int y, int from, int to) => Mask.AsSpan(((y - _maskTop) * _maskWide) + from - _maskLeft, to - from);

    /// <summary>That path cut to what was there, `before` or, without it, all of the surface.</summary>
    public void Make(Outline path, bool isEvenOdd, ClipShape? before, int width, int height, Coverage coverage)
    {
        (Left, Top, Right, Bottom) = before == null ? (0, 0, width, height) : (before.Left, before.Top, before.Right, before.Bottom);
        Form was = before == null ? Form.Box : before.Is;
        (Is, Count) = (Form.Box, 0);
        if (path.Contours == 0)
        {
            Right = Left;
            return;
        }

        if (AreBoxes(path) && (path.Contours == 1 || was == Form.Box))
        {
            if (path.Contours == 1)
            {
                // Read before the boxes of the clip there was take its place
                Sdl.Rect box = Boxes[0];
                Keep(before);
                Bound(box);
            }
            else
            {
                Is = Form.Boxes;
                Count = path.Contours;
                BoundByBoxes();
            }

            return;
        }

        bool isConvex = path.IsConvex();
        Bound(path.Left, path.Top, path.Right, path.Bottom);
        if (IsEmpty)
        {
            return;
        }

        if (isConvex && was is Form.Box or Form.Convex)
        {
            Is = Form.Convex;
            TakePoints(path);
            if (was != Form.Convex)
            {
                return;
            }

            Count = CutConvex(before!);
            if (Count < 3)
            {
                Right = Left;
            }

            return;
        }

        coverage.Clear();
        coverage.Add(path);
        Fill(coverage, isEvenOdd, before);
    }

    private void Keep(ClipShape? before)
    {
        if (before == null || before.Is == Form.Box)
        {
            return;
        }

        Is = before.Is;
        Count = before.Count;
        Room(ref X, before.Is == Form.Convex ? Count : 0);
        Room(ref Y, before.Is == Form.Convex ? Count : 0);
        if (Is == Form.Convex)
        {
            Array.Copy(before.X, X, Count);
            Array.Copy(before.Y, Y, Count);
        }
        else if (Is == Form.Boxes)
        {
            Room(ref Boxes, Count);
            Array.Copy(before.Boxes, Boxes, Count);
        }
        else
        {
            int size = before.Mask.Length;
            Room(ref Mask, size);
            Array.Copy(before.Mask, Mask, size);
            (_maskLeft, _maskTop, _maskWide) = (before._maskLeft, before._maskTop, before._maskWide);
        }
    }

    private static void Room<T>(ref T[] array, int size)
    {
        if (array.Length < size)
        {
            array = new T[Math.Max(size, array.Length * 2)];
        }
    }

    private void Bound(in Sdl.Rect box) => Bound(box.X, box.Y, (double)box.X + box.Width, (double)box.Y + box.Height);

    private void Bound(double left, double top, double right, double bottom)
    {
        // As whole numbers only once they are within the bounds: a path may go as far as it likes
        Left = (int)Math.Clamp(Math.Floor(left + 1e-6), Left, Math.Max(Left, Right));
        Top = (int)Math.Clamp(Math.Floor(top + 1e-6), Top, Math.Max(Top, Bottom));
        Right = (int)Math.Clamp(Math.Ceiling(right - 1e-6), Left, Math.Max(Left, Right));
        Bottom = (int)Math.Clamp(Math.Ceiling(bottom - 1e-6), Top, Math.Max(Top, Bottom));
    }

    /// <summary>Whether it is boxes of whole pixels, none over another: they are then in Boxes.</summary>
    private bool AreBoxes(Outline path)
    {
        if (path.Contours > MostBoxes)
        {
            return false;
        }

        Room(ref Boxes, path.Contours);
        for (int i = 0; i < path.Contours; i++)
        {
            if (!path.IsBox(i, out double left, out double top, out double right, out double bottom) || !IsWhole(left) || !IsWhole(top) || !IsWhole(right) || !IsWhole(bottom))
            {
                return false;
            }

            Sdl.Rect box = new Sdl.Rect { X = (int)Math.Round(left), Y = (int)Math.Round(top) };
            box.Width = (int)Math.Round(right) - box.X;
            box.Height = (int)Math.Round(bottom) - box.Y;
            for (int n = 0; n < i; n++)
            {
                ref Sdl.Rect other = ref Boxes[n];
                if (box.X < other.X + other.Width && other.X < box.X + box.Width && box.Y < other.Y + other.Height && other.Y < box.Y + box.Height)
                {
                    return false;
                }
            }

            Boxes[i] = box;
        }

        return true;
    }

    private static bool IsWhole(double x) => Math.Abs(x) < 1e6 && Math.Abs(x - Math.Round(x)) < 1e-6;

    private void BoundByBoxes()
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        for (int i = 0; i < Count; i++)
        {
            ref Sdl.Rect box = ref Boxes[i];
            left = Math.Min(left, box.X);
            top = Math.Min(top, box.Y);
            right = Math.Max(right, box.X + box.Width);
            bottom = Math.Max(bottom, box.Y + box.Height);
        }

        Bound(left, top, right, bottom);
    }

    // --- convex ---

    private void TakePoints(Outline path)
    {
        int from = 0, count = 0;
        for (int i = 0; i < path.Contours; i++)
        {
            if (path.EndOf(i) - path.Starts[i] >= 3)
            {
                (from, count) = (path.Starts[i], Outline.Open(path.X, path.Y, path.Starts[i], path.EndOf(i) - path.Starts[i]));
            }
        }

        Room(ref X, count);
        Room(ref Y, count);
        Array.Copy(path.X, from, X, 0, count);
        Array.Copy(path.Y, from, Y, 0, count);
        Count = count;
    }

    private double[] _cutX = Array.Empty<double>(), _cutY = Array.Empty<double>();

    private int CutConvex(ClipShape by)
    {
        int count = Cut(X.AsSpan(0, Count), Y.AsSpan(0, Count), by, ref _cutX, ref _cutY);
        Room(ref X, count);
        Room(ref Y, count);
        Array.Copy(_cutX, X, count);
        Array.Copy(_cutY, Y, count);
        return count;
    }

    /// <summary>A convex shape cut to another: how many points are left.</summary>
    public static int Cut(ReadOnlySpan<double> xs, ReadOnlySpan<double> ys, ClipShape by, ref double[] toX, ref double[] toY)
    {
        int most = (xs.Length + by.Count) * 2;
        Room(ref toX, most * 2);
        Room(ref toY, most * 2);
        // The two halves of the room in turn: one is read, the other written
        int count = xs.Length, from = 0, to = most;
        xs.CopyTo(toX);
        ys.CopyTo(toY);
        double area = 0;
        for (int i = 0, last = by.Count - 1; i < by.Count; last = i++)
        {
            area += (by.X[last] * by.Y[i]) - (by.X[i] * by.Y[last]);
        }

        double sign = area < 0 ? -1 : 1;
        for (int i = 0, last = by.Count - 1; i < by.Count && count >= 3; last = i++)
        {
            double x = by.X[last], y = by.Y[last], dx = (by.X[i] - x) * sign, dy = (by.Y[i] - y) * sign;
            int kept = 0;
            for (int n = 0; n < count; n++)
            {
                int next = n + 1 == count ? 0 : n + 1;
                double ax = toX[from + n], ay = toY[from + n], bx = toX[from + next], bz = toY[from + next];
                double a = (dx * (ay - y)) - (dy * (ax - x)), b = (dx * (bz - y)) - (dy * (bx - x));
                if (a >= 0)
                {
                    toX[to + kept] = ax;
                    toY[to + kept++] = ay;
                }

                if (a >= 0 != b >= 0)
                {
                    double part = a / (a - b);
                    toX[to + kept] = ax + ((bx - ax) * part);
                    toY[to + kept++] = ay + ((bz - ay) * part);
                }
            }

            count = kept;
            (from, to) = (to, from);
        }

        if (from != 0)
        {
            Array.Copy(toX, from, toX, 0, count);
            Array.Copy(toY, from, toY, 0, count);
        }

        return count;
    }

    /// <summary>Whether all of that box is inside, and the rim of the shape does not come near it.</summary>
    public bool Holds(double left, double top, double right, double bottom)
    {
        double area = 0;
        for (int i = 0, last = Count - 1; i < Count; last = i++)
        {
            area += (X[last] * Y[i]) - (X[i] * Y[last]);
        }

        double sign = area < 0 ? -1 : 1;
        for (int i = 0, last = Count - 1; i < Count; last = i++)
        {
            double dx = (X[i] - X[last]) * sign, dy = (Y[i] - Y[last]) * sign, far = Math.Sqrt((dx * dx) + (dy * dy)) * 0.75;
            // The corner of the box that is the furthest out on that side
            double x = dy > 0 ? right : left, y = dx > 0 ? top : bottom;
            if ((dx * (y - Y[last])) - (dy * (x - X[last])) < far)
            {
                return false;
            }
        }

        return true;
    }

    // --- anything else ---

    /// <summary>A convex shape as a mask, for what is drawn row by row.</summary>
    public void BecomeMask(Coverage coverage)
    {
        coverage.Clear();
        coverage.Add(X.AsSpan(0, Count), Y.AsSpan(0, Count), false);
        Fill(coverage, false, null);
    }

    private void Fill(Coverage coverage, bool isEvenOdd, ClipShape? before)
    {
        Is = Form.Mask;
        (_maskLeft, _maskTop, _maskWide) = (Left, Top, Right - Left);
        int size = _maskWide * (Bottom - Top);
        Room(ref Mask, size);
        if (!coverage.Open(Left, Top, Right, Bottom, isEvenOdd))
        {
            Array.Clear(Mask, 0, size);
            return;
        }

        for (int y = Top; y < Bottom; y++)
        {
            coverage.Row().CopyTo(Mask.AsSpan((y - Top) * _maskWide));
        }

        if (before == null || before.Is == Form.Box)
        {
            return;
        }

        if (before.Is == Form.Convex)
        {
            before.BecomeMask(coverage);
        }

        for (int y = Top; y < Bottom; y++)
        {
            Span<byte> row = Mask.AsSpan((y - Top) * _maskWide, _maskWide);
            if (before.Is == Form.Mask)
            {
                ReadOnlySpan<byte> its = before.MaskRow(y, Left, Right);
                for (int x = 0; x < row.Length; x++)
                {
                    row[x] = (byte)(((row[x] * its[x]) + 127) / 255);
                }

                continue;
            }

            for (int x = 0; x < row.Length; x++)
            {
                if (row[x] != 0 && !before.IsInBoxes(Left + x, y))
                {
                    row[x] = 0;
                }
            }
        }
    }

    private bool IsInBoxes(int x, int y)
    {
        for (int i = 0; i < Count; i++)
        {
            ref Sdl.Rect box = ref Boxes[i];
            if (x >= box.X && y >= box.Y && x < box.X + box.Width && y < box.Y + box.Height)
            {
                return true;
            }
        }

        return false;
    }
}
