using System;

namespace Village;

/// <summary>
/// Draws in pixels of the artwork, each on whole pixels of the screen (acts.js,
/// penOf). (left, top): where 0, 0 is on the canvas, `pixel`: how large one is
/// there. A thing is drawn as Items does.
///
/// All of it runs at each picture of the screen: what is counted there is a
/// double, since an int costs a call at each product.
/// </summary>
internal sealed class ActPen
{
    private const double Tile = 16;

    public static readonly Rows<string> Water = Rows.Of("#e8fbff", "#a8e2ff", "#4aa8e8");
    public static readonly Rows<string> Sparks = Rows.Of("#fff6c8", "#ffd84a", "#ffffff");

    private readonly Canvas _ctx;
    private readonly double _left, _top, _pixel;

    public ActPen(Canvas ctx, double left, double top, double pixel)
    {
        _ctx = ctx;
        _left = left;
        _top = top;
        _pixel = pixel;
    }

    /// <summary>A number from 0 to 1 that is always the same for the same one: what looks thrown at random is not.</summary>
    public static double Chance(double n) => Math.Abs(Math.Sin((n * 12.9898) + 4.1) * 43758.5453) % 1;

    /// <summary>How far between two moments it is, from 0 to 1.</summary>
    public static double Part(double t, double from, double to) => Math.Max(0, Math.Min(1, (t - from) / (to - from)));

    public static double Slow(double p) => 1 - ((1 - p) * (1 - p));

    public static double Mix(double a, double b, double p) => a + ((b - a) * p);

    public void Dot(double x, double y, double w, double h, string colour, double alpha = 1)
    {
        if (alpha <= 0)
        {
            return;
        }

        double x0 = Js.Round(_left + (x * _pixel)), y0 = Js.Round(_top + (y * _pixel));
        _ctx.GlobalAlpha = Math.Min(1, alpha);
        _ctx.FillStyle = colour;
        _ctx.FillRect(x0, y0, Math.Max(1, Js.Round(_left + ((x + w) * _pixel)) - x0), Math.Max(1, Js.Round(_top + ((y + h) * _pixel)) - y0));
        _ctx.GlobalAlpha = 1;
    }

    /// <summary>The places a line goes through, a pixel each: where, and the how manieth.</summary>
    public void Along(double x0, double y0, double x1, double y1, Action<double, double, double> then)
    {
        double many = Math.Max(1, Js.Round(Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))));
        for (double n = 0; n <= many; n++)
        {
            then(Js.Round(Mix(x0, x1, n / many)), Js.Round(Mix(y0, y1, n / many)), n);
        }
    }

    /// <summary>
    /// A thing whose middle is there. `turn`: by how much, in degrees, about its
    /// middle or `about`, from its left bottom corner, which is then what is
    /// there. `tall`: how high, of its height, on its foot. `eaten`: how much of
    /// it is no longer there, from the left. `size`: of its own.
    /// </summary>
    public void Thing(string key, double x, double y, double turn = 0, Spot? about = null, double tall = 1, double eaten = 0, double size = 1, double alpha = 1)
    {
        double side = Tile * _pixel * size, ax = Tile / 2, ay = Tile / 2;
        if (about != null)
        {
            ax = about.X;
            ay = about.Y;
        }

        _ctx.Save();
        _ctx.GlobalAlpha = alpha;
        _ctx.Translate(Js.Round(_left + (x * _pixel)), Js.Round(_top + (y * _pixel)));
        if (turn != 0)
        {
            _ctx.Rotate(turn * Math.PI / 180);
        }

        if (tall != 1)
        {
            _ctx.Scale(1, tall);
        }

        if (eaten != 0)
        {
            _ctx.BeginPath();
            _ctx.Rect((-ax * _pixel * size) + (side * eaten), -side * 2, side * 2, side * 4);
            _ctx.Clip();
        }

        Items.DrawThing(_ctx, key, -ax * _pixel * size, ay * _pixel * size, side);
        _ctx.Restore();
    }

    /// <summary>Small bits that fly up from a place and fall back: `t` since they left it (ms).</summary>
    public void Spray(double x, double y, double t, Rows<string> colours, double many = 8, double ms = 420, double wide = 9, double high = 11, double seed = 1, double size = 1.4)
    {
        if (t < 0 || t >= ms)
        {
            return;
        }

        double p = t / ms;
        for (double n = 0; n < many; n++)
        {
            double way = ((Chance(seed + n) * 2) - 1) * wide, up = (0.45 + (0.55 * Chance(seed + (n * 3) + 1))) * high;
            double w = Js.Round(1 + (Chance(seed + (n * 7)) * (size - 1) * 2));
            Dot(Js.Round(x + (way * p)), Js.Round(y - (up * 4 * p * (1 - p))), w, w, colours[Js.Int(n % colours.Count)], p > 0.8 ? 0.6 : 1);
        }
    }

    /// <summary>A few small lights that come and go around a place.</summary>
    public void Sparkle(double x, double y, double t, double ms = 700, double wide = 9, double many = 6, double seed = 3, Rows<string>? colours = null)
    {
        if (t < 0 || t >= ms)
        {
            return;
        }

        Rows<string> inks = colours ?? Sparks;
        for (double n = 0; n < many; n++)
        {
            double at = ((t / ms * 1.6) - (n / many * 0.8)) * 2;
            if (at < 0 || at > 1)
            {
                continue;
            }

            double angle = ((n / many) + (Chance(seed + n) * 0.1)) * Math.PI * 2, far = wide * (0.75 + (0.35 * at));
            double sx = Js.Round(x + (Math.Cos(angle) * far)), sy = Js.Round(y + (Math.Sin(angle) * far * 0.85));
            string colour = inks[Js.Int(n % inks.Count)];
            Dot(sx, sy, 1, 1, colour);
            if (at > 0.25 && at < 0.75)
            {
                Dot(sx + 1, sy, 1, 1, colour, 0.75);
                Dot(sx - 1, sy, 1, 1, colour, 0.75);
                Dot(sx, sy + 1, 1, 1, colour, 0.75);
                Dot(sx, sy - 1, 1, 1, colour, 0.75);
            }
        }
    }

    /// <summary>Rings on the water that widen and go.</summary>
    public void Ripple(double x, double y, double t, double ms = 900, double wide = 8)
    {
        if (t < 0 || t >= ms)
        {
            return;
        }

        double p = t / ms, r = 2 + (wide * Slow(p)), alpha = 0.85 * (1 - p);
        for (double n = 0; n < 20; n++)
        {
            // In pieces: a whole ring reads as a hoop
            if (n % 5 == 4)
            {
                continue;
            }

            double angle = n / 20 * Math.PI * 2;
            Dot(Js.Round(x + (Math.Cos(angle) * r)), Js.Round(y + (Math.Sin(angle) * r * 0.45)), 1, 1, Water[1], alpha);
        }
    }

    /// <summary>A thing that goes from a place to another in a bow.</summary>
    public void Toss(string key, double x0, double y0, double x1, double y1, double p, double high = 12, double turn = 0)
    {
        Thing(key, Mix(x0, x1, p), Mix(y0, y1, p) - (high * 4 * p * (1 - p)), turn);
    }
}
