using System;
using Transpose;

namespace Village;

/// <summary>What falls and what flies: the rain, the leaves, the lines of the gusts.</summary>
public static partial class Weather
{
    /// <summary>What falls: how many drops on a sheet, how long, how far they lean for each pixel they fall, how fast they fall (pixels a second), how much they show.</summary>
    [ObjectLiteral]
    private sealed class Layer
    {
        public string Name = "";
        public double Many, Long, Lean, Pace, Alpha;
    }

    private static readonly Rows<Layer> s_gentle = Rows.Of(
        new Layer { Name = "near", Many = 42, Long = 7, Lean = 0.2, Pace = 330, Alpha = 0.6 },
        new Layer { Name = "far", Many = 48, Long = 4, Lean = 0.2, Pace = 240, Alpha = 0.36 });
    private static readonly Rows<Layer> s_hard = Rows.Of(
        new Layer { Name = "near", Many = 74, Long = 12, Lean = 0.62, Pace = 460, Alpha = 0.62 },
        new Layer { Name = "far", Many = 90, Long = 7, Lean = 0.62, Pace = 350, Alpha = 0.4 });

    // What the wind carries, in a square repeated over the window
    private const double FieldWidth = 640, FieldHeight = 480;
    private const int GustLines = 9;

    /// <summary>The leaves that fall, then the twigs a storm breaks.</summary>
    private static readonly Rows<Rows<double>> s_leaves = Rows.Of(
        Rows.Of(143.0, 209.0, 79.0), Rows.Of(92.0, 184.0, 60.0), Rows.Of(185.0, 222.0, 90.0), Rows.Of(116.0, 194.0, 71.0), Rows.Of(232.0, 173.0, 63.0), Rows.Of(217.0, 121.0, 58.0),
        Rows.Of(128.0, 88.0, 58.0));
    /// <summary>The place of the twig in them, and so how many leaves there are.</summary>
    private const int Twig = 6;

    /// <summary>A sheet of drops that all lean the same way, whole at its edges: it is laid beside itself.</summary>
    private static Surface Drops(string kind, Layer layer, double side)
    {
        string name = kind + layer.Name + Js.Text(side);
        WorldSheet? kept = s_sheets.Get(name);
        if (kept != null)
        {
            return kept.Canvas;
        }

        WorldSheet made = Keep(name, Side, Side);
        Canvas ctx = made.Ctx;
        ctx.FillStyle = "#cfe2f4";
        for (int n = 0; n < layer.Many; n++)
        {
            double x = Math.Floor(Sky.Chance(n, 40) * Side), y = Math.Floor(Sky.Chance(n, layer.Name == "near" ? 41 : 42) * Side);
            double size = Math.Max(2, Js.Round(layer.Long * (0.7 + (0.5 * Sky.Chance(n, 43)))));
            for (int step = 0; step < size; step++)
            {
                // Brighter at its foot
                ctx.GlobalAlpha = 0.45 + (0.55 * (step + 1) / size);
                ctx.FillRect(InTurn(x + Js.Round(step * layer.Lean * side), Side), InTurn(y + step, Side), 1, 1);
            }
        }

        return made.Canvas;
    }

    private static void DrawRain(Canvas ctx, View window, SkyState sky, double now)
    {
        double unit = window.Unit, wide = window.Wide, high = window.High;
        WorldSheet air = SheetOf("air", wide, high);
        Canvas paint = air.Ctx;
        paint.ClearRect(0, 0, air.Canvas.Width, air.Canvas.Height);
        // Drops are seen by the light there is
        double seen = 0.5 + (0.5 * (sky.Light[1] / 255));
        LayDrops(paint, window, "gentle", s_gentle, sky.Rain, sky.Fall, seen, now);
        LayDrops(paint, window, "hard", s_hard, sky.Storm, sky.Fall, seen, now);
        paint.GlobalAlpha = 1;
        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.DrawImage(air.Canvas, 0, 0, wide, high, window.X, window.Y, wide * unit, high * unit);
        ctx.Restore();
    }

    private static void LayDrops(Canvas paint, View window, string kind, Rows<Layer> layers, double much, double fall, double seen, double now)
    {
        if (much == 0)
        {
            return;
        }

        for (int i = 0; i < layers.Count; i++)
        {
            Layer layer = layers[i];
            double down = now / 1000 * layer.Pace;
            Surface falling = Drops(kind, layer, fall);
            paint.GlobalAlpha = much * layer.Alpha * seen;
            Lay(window, Math.Floor(down * layer.Lean * fall), Math.Floor(down), (column, row) => paint.DrawAt(falling, column, row));
        }
    }

    /// <summary>A box of the artwork's pixels, at a place of the view.</summary>
    private static void Dot(Canvas ctx, View window, double x, double y, double width, double height)
    {
        double unit = window.Unit;
        ctx.FillRect(window.X + (x * unit), window.Y + (y * unit), width * unit, height * unit);
    }

    /// <summary>Every place of a view something is seen at, that is at (x, y) of the field.</summary>
    private static void Everywhere(View window, double x, double y, Action<double, double> draw)
    {
        double wide = window.Wide, high = window.High, first = InTurn(x - window.Left, FieldWidth) - FieldWidth;
        for (double row = InTurn(y - window.Top, FieldHeight) - FieldHeight; row < high; row += FieldHeight)
        {
            for (double column = first; column < wide; column += FieldWidth)
            {
                if (row > -4.0 && column > -40.0)
                {
                    draw(Math.Floor(column), Math.Floor(row));
                }
            }
        }
    }

    /// <summary>What the wind carries: leaves that turn over as they go, and in a storm the lines of the gusts.</summary>
    private static void DrawCarried(Canvas ctx, View window, SkyState sky, double now)
    {
        double rain = sky.Rain, storm = sky.Storm, seconds = now / 1000;
        // Over the light, or none would be seen at night: less dark than what they fly over
        Rows<double> light = sky.Light;
        double red = 0.4 + (0.6 * light[0] / 255), green = 0.4 + (0.6 * light[1] / 255), blue = 0.4 + (0.6 * light[2] / 255);
        Rows<string> shaded = new Rows<string>();
        for (int i = 0; i < s_leaves.Count; i++)
        {
            Rows<double> colour = s_leaves[i];
            shaded.Add(Rgb(colour[0] * red, colour[1] * green, colour[2] * blue));
        }

        ctx.Save();
        // How many, how fast (pixels a second), how much of them
        Carry(ctx, window, sky, shaded, 50, 5, 34, Math.Max(0, 1 - rain - storm), seconds);
        Carry(ctx, window, sky, shaded, 60, 12, 80, rain, seconds);
        Carry(ctx, window, sky, shaded, 70, 130, 270, storm, seconds);
        if (storm != 0)
        {
            DrawGusts(ctx, window, sky, seconds);
        }

        ctx.Restore();
    }

    /// <summary>What was drawn once for a leaf: how swift it is, how it turns, where it starts, its colour.</summary>
    private sealed class Leaf
    {
        public readonly double Swift, Turn, X, Y;
        public readonly int Colour;

        public Leaf(double n, double salt)
        {
            Swift = 0.7 + (0.6 * Sky.Chance(n, salt));
            Turn = Sky.Chance(n, salt + 1) * 6.28;
            X = Sky.Chance(n, salt + 2) * FieldWidth;
            Y = Sky.Chance(n, salt + 3) * FieldHeight;
            Colour = Js.Int(Sky.Chance(n, salt + 4) * Twig);
        }
    }

    /// <summary>All leaves there may be, by the salt they were drawn with.</summary>
    private static readonly Table<double, Rows<Leaf>> s_carried = new Table<double, Rows<Leaf>>();

    private static Rows<Leaf> LeavesOf(double salt, double many)
    {
        Rows<Leaf>? kept = s_carried.Get(salt);
        if (kept == null)
        {
            kept = new Rows<Leaf>();
            for (int n = 0; n < many; n++)
            {
                kept.Add(new Leaf(n, salt));
            }

            s_carried.Set(salt, kept);
        }

        return kept;
    }

    private static void Carry(Canvas ctx, View window, SkyState sky, Rows<string> shaded, double salt, double many, double pace, double much, double seconds)
    {
        double way = sky.Side < 0 ? -1.0 : 1.0, count = Js.Round(many * much * Math.Abs(sky.Side));
        // The wind is never stronger than 1 on a side
        Rows<Leaf> leaves = LeavesOf(salt, many + 1);
        for (int n = 0; n < count && n < leaves.Count; n++)
        {
            Leaf leaf = leaves[n];
            double swift = leaf.Swift, turn = leaf.Turn;
            double x = leaf.X + (way * pace * swift * seconds);
            double y = leaf.Y + (pace * 0.16 * swift * seconds) + (Math.Sin((seconds * (1.4 + (pace / 90)) * swift) + turn) * (5 + (pace / 40)));
            int turned = Js.Int(Math.Floor((seconds * (2 + (pace / 28)) * swift) + turn)) & 3;
            bool twig = salt == 70 && n % 9 == 0;
            ctx.FillStyle = shaded[twig ? Twig : leaf.Colour];
            Everywhere(window, x, y, (cx, cy) => DrawLeaf(ctx, window, twig, turned, cx, cy));
        }
    }

    private static void DrawLeaf(Canvas ctx, View window, bool twig, int turned, double x, double y)
    {
        if (twig)
        {
            Dot(ctx, window, x, y, 5, 1);
            Dot(ctx, window, x + ((turned & 1) != 0 ? 1.0 : 3.0), y + ((turned & 2) != 0 ? 1.0 : -1.0), 1, 1);
        }
        else if (turned == 0)
        {
            Dot(ctx, window, x, y, 3, 1);
            Dot(ctx, window, x + 1, y + 1, 3, 1);
        }
        else if (turned == 1)
        {
            Dot(ctx, window, x, y, 2, 3);
        }
        else if (turned == 2)
        {
            Dot(ctx, window, x, y + 1, 2, 2);
            Dot(ctx, window, x + 2, y, 1, 2);
        }
        else
        {
            Dot(ctx, window, x, y + 1, 4, 1);
        }
    }

    private static void DrawGusts(Canvas ctx, View window, SkyState sky, double seconds)
    {
        double left = window.Left;
        ctx.FillStyle = "#eaf3fb";
        for (int n = 0; n < GustLines; n++)
        {
            double pace = 520 + (160 * Sky.Chance(n, 80)), at = (seconds * pace / FieldWidth) + Sky.Chance(n, 81), turn = Math.Floor(at);
            double x = sky.Fall * at * FieldWidth, y = Sky.Chance(n + (turn * 31), 82) * FieldHeight, length = 26 + Math.Floor(20 * Sky.Chance(n + (turn * 31), 83));
            // It comes and goes on its way
            ctx.GlobalAlpha = 0.42 * sky.Storm * Math.Sin((at - turn) * Math.PI);
            Everywhere(window, x, y, (cx, cy) =>
            {
                for (double part = 0; part < length; part += 4)
                {
                    Dot(ctx, window, cx + part, cy + Js.Round(Math.Sin(((cx + part + left) * 0.07) + n) * 2.5), 4, 1);
                }
            });
        }
    }
}
