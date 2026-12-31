using System;

namespace Village;

/// <summary>Paths: put in pixels as they are told, with the transform of that moment, then filled, drawn along or clipped to.</summary>
internal sealed partial class SdlCanvas
{
    /// <summary>The path one is telling, and another for what is drawn without one.</summary>
    private readonly Outline _path = new Outline(), _shape = new Outline();

    public override void BeginPath() => _path.Clear();
    public override void ClosePath() => _path.Close();
    public override void MoveTo(double x, double y) => _path.MoveTo(AtX(x, y), AtY(x, y));
    public override void LineTo(double x, double y) => _path.LineTo(AtX(x, y), AtY(x, y));
    public override void QuadraticCurveTo(double cx, double cy, double x, double y) => _path.Curve(AtX(cx, cy), AtY(cx, cy), AtX(x, y), AtY(x, y));
    public override void Rect(double x, double y, double width, double height)
    {
        if (IsNumber(x, y, width, height))
        {
            Trace(_path, x, y, width, height);
        }
    }

    public override void Arc(double x, double y, double radius, double from, double to) => Ellipse(x, y, radius, radius, 0, from, to);
    public override void ArcBack(double x, double y, double radius, double from, double to, bool back) => Turn(x, y, radius, radius, 0, from, to, back);
    public override void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double from, double to) => Turn(x, y, radiusX, radiusY, rotation, from, to, false);

    private void Turn(double x, double y, double radiusX, double radiusY, double rotation, double from, double to, bool isBack)
    {
        if (!(radiusX >= 0) || !(radiusY >= 0) || !double.IsFinite(from + to + rotation))
        {
            return;
        }

        // Once around at most; the other way when it is asked, and never the short way for the long one
        const double Around = 2 * Math.PI;
        double sweep = to - from;
        if (!isBack)
        {
            sweep = sweep >= Around ? Around : sweep < 0 ? sweep - (Math.Floor(sweep / Around) * Around) : sweep;
        }
        else
        {
            sweep = sweep <= -Around ? -Around : sweep > 0 ? sweep - (Math.Ceiling(sweep / Around) * Around) : sweep;
        }

        Arc(_path, x, y, radiusX, radiusY, rotation, from, sweep);
    }

    private void Arc(Outline to, double x, double y, double radiusX, double radiusY, double rotation, double from, double sweep)
    {
        double cos = 1, sin = 0;
        if (rotation != 0)
        {
            (sin, cos) = Math.SinCos(rotation);
        }

        double ax = radiusX * cos, ay = radiusX * sin, bx = -radiusY * sin, by = radiusY * cos;
        to.Arc(AtX(x, y), AtY(x, y), (Set.A * ax) + (Set.C * ay), (Set.B * ax) + (Set.D * ay), (Set.A * bx) + (Set.C * by), (Set.B * bx) + (Set.D * by), from, sweep);
    }

    public override void ArcTo(double x1, double y1, double x2, double y2, double radius)
    {
        double whole = (Set.A * Set.D) - (Set.B * Set.C);
        if (!IsNumber(x1, y1, x2, y2) || !(radius >= 0) || whole == 0)
        {
            return;
        }

        if (!_path.Last(out double px, out double py))
        {
            MoveTo(x1, y1);
            return;
        }

        // Where the pen is, in the units of the canvas
        (px, py) = (px - Set.E, py - Set.F);
        double x0 = ((Set.D * px) - (Set.C * py)) / whole, y0 = ((Set.A * py) - (Set.B * px)) / whole;
        double ax = x0 - x1, ay = y0 - y1, bx = x2 - x1, by = y2 - y1, a = Math.Sqrt((ax * ax) + (ay * ay)), b = Math.Sqrt((bx * bx) + (by * by));
        double cross = (ax * by) - (ay * bx);
        if (radius == 0 || a < 1e-9 || b < 1e-9 || Math.Abs(cross) < 1e-9 * a * b)
        {
            LineTo(x1, y1);
            return;
        }

        (ax, ay, bx, by) = (ax / a, ay / a, bx / b, by / b);
        double cos = (ax * bx) + (ay * by), far = radius * Math.Sqrt((1 + cos) / (1 - cos)), side = cross > 0 ? -1 : 1;
        double fromX = x1 + (ax * far), fromY = y1 + (ay * far), toX = x1 + (bx * far), toY = y1 + (by * far);
        // The middle is beside the line one comes by, on the side of the other
        double middleX = fromX + (ay * radius * side), middleY = fromY - (ax * radius * side);
        double from = Math.Atan2(fromY - middleY, fromX - middleX), sweep = Math.Atan2(toY - middleY, toX - middleX) - from;
        sweep = sweep > Math.PI ? sweep - (2 * Math.PI) : sweep < -Math.PI ? sweep + (2 * Math.PI) : sweep;
        LineTo(fromX, fromY);
        Arc(_path, middleX, middleY, radius, radius, 0, from, sweep);
    }

    public override void RoundRect(double x, double y, double width, double height, double radius)
    {
        if (!IsNumber(x, y, width, height) || !(radius >= 0))
        {
            return;
        }

        (x, width) = width < 0 ? (x + width, -width) : (x, width);
        (y, height) = height < 0 ? (y + height, -height) : (y, height);
        radius = Math.Min(radius, Math.Min(width, height) / 2);
        if (radius == 0)
        {
            Trace(_path, x, y, width, height);
            return;
        }

        const double Quarter = Math.PI / 2;
        _path.MoveTo(AtX(x + radius, y), AtY(x + radius, y));
        Arc(_path, x + width - radius, y + radius, radius, radius, 0, -Quarter, Quarter);
        Arc(_path, x + width - radius, y + height - radius, radius, radius, 0, 0, Quarter);
        Arc(_path, x + radius, y + height - radius, radius, radius, 0, Quarter, Quarter);
        Arc(_path, x + radius, y + radius, radius, radius, 0, Math.PI, Quarter);
        _path.Close();
    }

    // --- drawn ---

    public override void Fill() => Fill(false);
    public override void FillBy(string rule) => Fill(rule == "evenodd");

    private void Fill(bool isEvenOdd)
    {
        if (_path.Contours == 0 || !Dip(_fill))
        {
            return;
        }

        if (_path.Contours == 1 && _path.IsBox(0, out double left, out double top, out double right, out double bottom))
        {
            _brush.Rect(left, top, right, bottom);
            return;
        }

        _brush.Fill(_path, isEvenOdd);
    }

    public override void Stroke()
    {
        if (_path.Contours > 0 && Dip(_stroke))
        {
            Line(_path);
        }
    }

    /// <summary>The line along a path, as wide, as dashed and with the corners one has set.</summary>
    private void Line(Outline path)
    {
        double half = Set.LineWidth / 2, reach = (half * Math.Max(Math.Abs(Set.A) + Math.Abs(Set.C), Math.Abs(Set.B) + Math.Abs(Set.D)) * (Set.LineJoin == "miter" ? 10 : 1.5)) + 1;
        if (!_brush.Sees(path.Left - reach, path.Top - reach, path.Right + reach, path.Bottom + reach))
        {
            return;
        }

        bool isDashed = false;
        if (Set.Dash != null)
        {
            _artist.Nib.Dash(path, _artist.Dashed, Set.Dash, Set.A, Set.B, Set.C, Set.D, _brush, reach);
            isDashed = _artist.Dashed.Contours > 0;
        }

        _brush.Stroke(isDashed ? _artist.Dashed : path, _artist.Nib, half, Set.A, Set.B, Set.C, Set.D, Set.LineJoin, Set.LineCap, isDashed);
    }

    // --- clipped to ---

    public override void Clip() => Clip(false);
    public override void ClipBy(string rule) => Clip(rule == "evenodd");

    private void Clip(bool isEvenOdd)
    {
        ClipShape? before = Set.Clip as ClipShape;
        int turn = before == null ? 0 : before.Turn + 1;
        if (turn == _clips.Count)
        {
            _clips.Add(new ClipShape { Turn = turn });
        }

        ClipShape made = _clips[turn];
        made.Make(_path, isEvenOdd, before, WideOf(Surface), HighOf(Surface), _artist.Coverage);
        Set.Clip = made;
    }
}
