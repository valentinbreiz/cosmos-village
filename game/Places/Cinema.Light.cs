using System;

namespace Village;

/// <summary>The light of the film: the pictures worked out once, and what is laid on them twenty times a second.</summary>
public static partial class Cinema
{
    private const double MoodMs = 3800;
    private static readonly Rows<Rows<double>> s_moods = Rows.Of(
        Rows.Of(168.0, 190.0, 255.0), Rows.Of(255.0, 214.0, 178.0), Rows.Of(176.0, 226.0, 240.0),
        Rows.Of(226.0, 196.0, 255.0), Rows.Of(255.0, 236.0, 200.0), Rows.Of(150.0, 178.0, 250.0));

    private const double Down = Above * Grid, MiddlePx = Middle * Grid, Side = ScreenWidth / 2 * Grid;
    private const double Over = (ScreenY * Grid) + Down, Under = ((ScreenY + ScreenHeight) * Grid) + Down;

    /// <summary>A canvas kept under a name, and what it shows by now.</summary>
    private sealed class Sheet
    {
        public readonly Surface Canvas;
        public readonly Canvas Ctx;
        /// <summary>Of the curtain: how wide each half of it is. Of the light: the moment it is of.</summary>
        public double? Half, At;
        /// <summary>Of the canopy: what it says, and where that begins.</summary>
        public string? Said;
        public Sheet(Surface canvas) { Canvas = canvas; Ctx = canvas.Pen(); }
    }

    private static readonly Table<string, Sheet> s_sheets = new Table<string, Sheet>();

    /// <summary>A canvas of that name and size, drawn on by `paint` when it is made.</summary>
    private static Sheet SheetOf(string name, double width, double height, Action<Canvas>? paint)
    {
        Sheet? kept = s_sheets.Get(name);
        if (kept == null || kept.Canvas.Width != width || kept.Canvas.Height != height)
        {
            kept = new Sheet(PlacesPage.Offscreen(width, height));
            s_sheets.Set(name, kept);
            if (paint != null)
            {
                paint(kept.Ctx);
            }
        }

        return kept;
    }

    /// <summary>Paints a sheet by the pixel: at(x, y) gives how much light falls there, from 0 to 1.</summary>
    private static Surface Mask(string name, double width, double height, Func<double, double, double> at)
    {
        return SheetOf(name, width, height, ctx =>
        {
            Pixels image = ctx.CreateImageData(width, height);
            Bytes data = image.Data;
            int i = 0;
            for (double y = 0; y < height; y++)
            {
                for (double x = 0; x < width; x++)
                {
                    data[i] = 255;
                    data[i + 1] = 255;
                    data[i + 2] = 255;
                    data[i + 3] = Js.Round(255 * Part(at(x, y)));
                    i += 4;
                }
            }

            ctx.PutImageData(image, 0, 0);
        }).Canvas;
    }

    /// <summary>How much of the film's light falls on a pixel of the hall. None on the screen, which has its own, nor through the walls.</summary>
    private static double Falls(double x, double y, double wide)
    {
        if (x < 11 || x >= wide - 11)
        {
            return 0;
        }

        double dx = Math.Abs(x + 0.5 - MiddlePx);
        if (dx < Side && y >= Over && y < Under)
        {
            return 0;
        }

        double v = y >= Under ? OnFloor(dx, y - Under) : Math.Max(OnFloor(dx, 0) * Math.Exp((y - Under) / 14),
            Math.Max(0, 1 - (Js.Hypot(Math.Max(0, dx - Side), Math.Max(0, Over - y)) / (3.6 * Grid))) * 0.62);
        return Steps(Math.Min(1, v), x, y, 9);
    }

    private static double OnFloor(double dx, double deep)
    {
        return Math.Pow(Math.Max(0, 1 - Js.Hypot(dx / (12.5 * Grid), deep / (10.5 * Grid))), 1.15) * 1.05;
    }

    /// <summary>The beam, from the lens to the foot of the screen.</summary>
    private static double Beam(double x, double y)
    {
        const double From = (LensY * Grid) + Down;
        if (y >= From || y < Under - 2)
        {
            return 0;
        }

        double far = (From - y) / (From - Under), half = 1.5 + (far * (Side - 1.5)), dx = Math.Abs(x + 0.5 - MiddlePx);
        return dx < half ? Steps((0.55 - (0.3 * far)) * (1 - (0.55 * dx / half)), x, y, 5) * 0.27 : 0;
    }

    /// <summary>The small lights of the hall: along the aisle, the lens, the lamp of the stand.</summary>
    private static void Lamps(Canvas ctx)
    {
        ctx.GlobalCompositeOperation = "lighter";
        for (double row = AisleTop; row < AisleBottom; row++)
        {
            Pool(ctx, (AisleLeft * Grid) + 2, (row * Grid) + 8 + Down, 6, 5, "255,214,120", 0.75);
            Pool(ctx, (AisleRight * Grid) - 2, (row * Grid) + 8 + Down, 6, 5, "255,214,120", 0.75);
        }

        Pool(ctx, LensX * Grid, (LensY * Grid) + Down - 2, 9, 8, "225,235,255", 0.9);
        Pool(ctx, StandX * Grid, (StandY * Grid) + Down, 26, 24, "255,196,112", 0.8);
    }

    private static void Pool(Canvas ctx, double x, double y, double rx, double ry, string colour, double much)
    {
        for (double j = -ry; j <= ry; j++)
        {
            for (double k = -rx; k <= rx; k++)
            {
                double v = 1 - Js.Hypot(k / rx, j / ry), px = Js.Round(x) + k, py = Js.Round(y) + j;
                if (v <= 0)
                {
                    continue;
                }

                ctx.FillStyle = "rgba(" + colour + ", " + Js.Text(Steps(Math.Min(1, v * 1.3), px, py, 5) * much) + ")";
                ctx.FillRect(px, py, 1, 1);
            }
        }
    }

    /// <summary>That mask in that colour.</summary>
    private static Surface Tinted(string name, Surface shape, Rows<double> colour)
    {
        Sheet kept = SheetOf(name, shape.Width, shape.Height, null);
        Canvas ctx = kept.Ctx;
        ctx.GlobalCompositeOperation = "copy";
        ctx.DrawAt(shape, 0, 0);
        ctx.GlobalCompositeOperation = "source-in";
        ctx.FillStyle = Rgb(colour);
        ctx.FillRect(0, 0, shape.Width, shape.Height);
        return kept.Canvas;
    }

    /// <summary>The light of the film: it goes slowly from one colour to the next.</summary>
    private static Rows<double> Mood(double now)
    {
        double at = now / MoodMs, n = Math.Floor(at);
        return Mix(s_moods[Js.Int(n % s_moods.Count)], s_moods[Js.Int((n + 1) % s_moods.Count)], Smooth(at % 1));
    }

    private static void Lay(Canvas paint, string way, double alpha)
    {
        paint.GlobalCompositeOperation = way;
        paint.GlobalAlpha = alpha;
    }

    /// <summary>What the light shows of the hall on one sheet, what it adds to it on the other.</summary>
    private static void PaintLight(Canvas paint, Canvas adds, Map map, double wide, double high, double much, double open, Rows<double> dark, Rows<Person> people, double now)
    {
        Rows<double> film = Mood(s_still ? 0 : now);
        double lit = much * Smooth(open) * (s_still ? 0.95 : 0.93 + (0.05 * Math.Sin(now / 900)) + (0.02 * Math.Sin(now / 370)));
        Surface small = SheetOf("lamps", wide, high, Lamps).Canvas, light = Mask("falls", wide, high, (x, y) => Falls(x, y, wide));

        Lay(paint, "source-over", 1);
        paint.FillStyle = Rgb(dark);
        paint.FillRect(0, 0, wide, high);
        Surface shown = Tinted("shown", light, film);
        Lay(paint, "source-over", lit);
        paint.DrawAt(shown, 0, 0);
        Lay(paint, "lighter", much);
        paint.DrawAt(small, 0, 0);
        Lay(paint, "source-over", 1);
        paint.FillStyle = "#ffffff";
        paint.FillRect(ScreenX * Grid, Over, ScreenWidth * Grid, ScreenHeight * Grid);
        // Whoever is there is seen, on their seat or on their way to it
        Lay(paint, "lighten", much);
        for (int i = 0; i < people.Count; i++)
        {
            Person person = people[i];
            Spot at = Seats.SeatedAt(person.UserId, map.Id, person.RenderX, person.RenderY);
            double left = Js.Round((at.X + 0.5) * Grid), top = Js.Round(at.Y * Grid) + Down;
            Halo(paint, left, top + 8, 12, 9, "rgb(104, 96, 150)");
            Halo(paint, left, top + 6, 7, 7, "rgb(214, 212, 240)");
        }

        // And what it adds to it: a dark carpet would stay dark, however lit
        adds.GlobalCompositeOperation = "source-over";
        adds.GlobalAlpha = 1;
        adds.FillStyle = "#000000";
        adds.FillRect(0, 0, wide, high);
        adds.GlobalAlpha = lit;
        Surface added = Mask("added", wide, high, (x, y) => (y < Under ? 0 : Math.Pow(Falls(x, y, wide), 2) * 0.26) + Beam(x, y));
        adds.DrawAt(Tinted("adds", added, film), 0, 0);
        adds.GlobalCompositeOperation = "lighter";
        adds.GlobalAlpha = much * 0.2;
        adds.DrawAt(small, 0, 0);
        // The dust that drifts in the beam
        const double From = (LensY * Grid) + Down;
        adds.FillStyle = "rgb(255, 250, 235)";
        for (int n = 0; n < 46 && lit != 0 && !s_still; n++)
        {
            double far = ((n * 0.618) + (now / (26000 + (n * 310.0)))) % 1, across = Math.Sin((n * 2.4) + (now / (5200 + (n * 90.0)))) * far * Side * 0.92;
            adds.GlobalAlpha = lit * (0.28 + (0.24 * Math.Sin(n + (now / 1300))));
            adds.FillRect(Js.Round((LensX * Grid) + across), Js.Round(From - (far * (From - Under))), 1, 1);
        }
    }

    private static void Halo(Canvas paint, double left, double middle, double rx, int ry, string ink)
    {
        paint.FillStyle = ink;
        for (int row = -ry; row <= ry; row++)
        {
            double half = Js.Round(rx * Math.Sqrt(1 - Math.Pow(row / (ry + 0.5), 2)));
            paint.FillRect(left - half, middle + row, half * 2, 1);
        }
    }
}
