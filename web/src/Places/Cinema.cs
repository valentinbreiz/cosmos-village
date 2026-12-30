using System;

namespace Village;

/// <summary>Where the screen of the hall is on the canvas, in pixels, and whether its curtain is open.</summary>
public sealed class HallScreen
{
    public readonly double Left, Top, Width, Height;
    public readonly bool Open;
    public HallScreen(double left, double top, double width, double height, bool open) { Left = left; Top = top; Width = width; Height = height; Open = open; }
}

/// <summary>What is kept free for the page, in pixels: over the hall, beside its screen, under their seat, and over that screen alone.</summary>
public sealed class HallTaken
{
    public readonly double Top, Right, Bottom, Clear;
    public HallTaken(double top, double right, double bottom, double clear) { Top = top; Right = right; Bottom = bottom; Clear = clear; }
}

/// <summary>How dark the hall is and how far open its curtain, from 0 to 1.</summary>
public sealed class HallLook
{
    public readonly double Dark, Open;
    public HallLook(double dark, double open) { Dark = dark; Open = open; }
}

/// <summary>
/// How the cinema looks (cinema.js): the curtain, the dark while a film plays, the light its screen
/// throws on the seats and on the floor, the beam of the projector, what the canopy outside says, and
/// the view of whoever sits.
///
/// Film.cs says when a film plays and since when; the engine calls what draws. The film itself is
/// YouTube's player, which the page puts over the canvas where the screen is: it is told where at each
/// picture (`place`). A page cannot see what a player shows: the light is one of its own, and goes from
/// a colour to the next in seconds, never as a flash.
///
/// What it draws is worked out once, on the grid of the artwork, sixteen pixels a tile, tinted twenty
/// times a second, and only laid over the hall at each picture.
/// </summary>
public static partial class Cinema
{
    private const double Grid = 16;
    /// <summary>How many tiles above the map the back wall goes, and the light with it.</summary>
    private const double Above = 2;
    // Where the film shows in the hall, in tiles: sixteen by nine (cinema_pictures.py, SCREEN)
    public const double ScreenX = 4.5, ScreenY = 0.875, ScreenWidth = 14, ScreenHeight = 7.875;
    /// <summary>The picture the curtain hangs before, and the building whose canopy says what plays.</summary>
    public const string Stage = "cinema.screen", Front = "buildings.cinema";
    private const double Middle = 11.5, LensX = 11.5, LensY = 15.4, StandX = 2, StandY = 15.3;
    private const double AisleLeft = 10, AisleRight = 13, AisleTop = 11, AisleBottom = 19;
    // The curtain, in pixels of the hall from its left and from the row above it
    private const double CurtainX = 38, CurtainY = 8, CurtainWidth = 292, CurtainHeight = 150;
    /// <summary>The lights go down, then the curtain opens (ms). Both at once at the end, the other way round.</summary>
    public const double DarkMs = 1200, OpensMs = 500, CurtainMs = 1800;
    /// <summary>The same light for that long (ms).</summary>
    private const double PictureMs = 50;

    /// <summary>How dark the hall is, and what is around it.</summary>
    private static readonly Rows<double> s_darkness = Rows.Of(54.0, 45.0, 88.0), s_around = Rows.Of(16.0, 26.0, 32.0);
    private static readonly Rows<double> s_lamp = Rows.Of(214.0, 222.0, 240.0), s_off = Rows.Of(35.0, 32.0, 46.0), s_white = Rows.Of(255.0, 255.0, 255.0);
    private static readonly Rows<string> s_velvet = Rows.Of("#d56868", "#c25660", "#a94559", "#8c3650", "#6f2a45", "#55213b");
    private static readonly Rows<int> s_fold = Rows.Of(1, 0, 1, 2, 3, 4, 5, 4, 2);
    private static readonly Rows<double> s_bayer = Rows.Of(0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0).Map(n => (n + 0.5) / 16);

    /// <summary>The map of the hall.</summary>
    private static string? s_map;
    /// <summary>When the lights went down, on performance.now(), or null, and when the film was over.</summary>
    private static double? s_since, s_ended;
    // What the page is told: where the screen is, whether the player sits
    private static Action<HallScreen>? s_place;
    private static Action<double?>? s_sits;
    /// <summary>Of the window (px), what the boxes of the page take: the screen keeps out of it.</summary>
    private static HallTaken s_free = new HallTaken(0, 0, 0, 0);
    /// <summary>Nothing goes about in the light for who asked their system for less movement.</summary>
    private static readonly bool s_still = Js.LessMovement();

    private static Rows<double> Mix(Rows<double> a, Rows<double> b, double k)
    {
        return Rows.Of(a[0] + ((b[0] - a[0]) * k), a[1] + ((b[1] - a[1]) * k), a[2] + ((b[2] - a[2]) * k));
    }

    private static string Rgb(Rows<double> colour)
    {
        return "rgb(" + Js.Text(Js.Round(colour[0])) + ", " + Js.Text(Js.Round(colour[1])) + ", " + Js.Text(Js.Round(colour[2])) + ")";
    }

    private static double Part(double v) => Math.Min(1, Math.Max(0, v));

    private static double Smooth(double k) => k * k * (3 - (2 * k));

    /// <summary>By steps, dotted where two meet, as pixel art has its shades.</summary>
    private static double Steps(double v, double x, double y, double n)
    {
        return Math.Min(1, Math.Floor((v * n) + s_bayer[((Js.Int(y) & 3) * 4) + (Js.Int(x) & 3)]) / n);
    }

    /// <summary>Which map is the cinema, and who is told where its screen is and that the player sat down there or got up.</summary>
    public static void OpenHall(string mapId, Action<HallScreen>? place, Action<double?>? sits)
    {
        s_map = mapId;
        s_place = place;
        s_sits = sits;
    }

    /// <summary>
    /// A film plays there, which began at `began`: whoever comes in the middle of it finds the hall dark
    /// and the curtain open. One after the other, the hall stays as it is.
    /// </summary>
    public static void Dim(double began, double? now = null)
    {
        double at = now ?? Js.Now();
        if (s_since != null && s_ended == null)
        {
            return;
        }

        // The lights were coming up again after the one before: from there
        HallLook look = HallAt(at);
        s_since = s_ended == null ? began : at - (look.Open != 0 ? OpensMs + (look.Open * CurtainMs) : look.Dark * DarkMs);
        s_ended = null;
    }

    /// <summary>Nothing plays any more.</summary>
    public static void Lighten(double? now = null)
    {
        if (s_since != null && s_ended == null)
        {
            s_ended = now ?? Js.Now();
        }
    }

    /// <summary>How dark the hall is and how far open its curtain.</summary>
    public static HallLook HallAt(double now)
    {
        if (s_since == null)
        {
            return new HallLook(0, 0);
        }

        double since = Js.As<double>(s_since);
        double dark = Part((now - since) / DarkMs), open = Part((now - since - OpensMs) / CurtainMs);
        if (s_ended == null)
        {
            return new HallLook(dark, open);
        }

        double ended = Js.As<double>(s_ended);
        HallLook left = new HallLook(Math.Min(dark, 1 - Part((now - ended - CurtainMs + DarkMs) / DarkMs)), Math.Min(open, 1 - Part((now - ended) / CurtainMs)));
        if (left.Dark == 0 && left.Open == 0)
        {
            s_since = null;
            s_ended = null;
        }

        return left;
    }

    // --- what the engine calls ---

    /// <summary>Once it drew the screen, at x and y on the canvas: the lamp on it, and the curtain before it.</summary>
    public static void DrawCurtain(Canvas ctx, string key, double x, double y, double px, double now)
    {
        if (key != Stage)
        {
            return;
        }

        HallLook look = HallAt(now);
        double unit = px / Grid;
        if (look.Dark != 0)
        {
            ctx.FillStyle = Rgb(Mix(s_off, s_lamp, Smooth(Part(look.Open * 1.6))));
            ctx.FillRect(Js.Round(x + (ScreenX * Grid * unit)), Js.Round(y + ((ScreenY + 1) * Grid * unit)), Js.Round(ScreenWidth * Grid * unit), Js.Round(ScreenHeight * Grid * unit));
        }

        if (look.Open >= 1)
        {
            return;
        }

        double half = Js.Round(CurtainWidth / 2 * (1 - Smooth(look.Open)));
        Sheet curtain = SheetOf("curtain", CurtainWidth, CurtainHeight, null);
        if (curtain.Half != half)
        {
            curtain.Half = half;
            PaintCurtain(curtain.Ctx, half);
        }

        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.DrawTo(curtain.Canvas, Js.Round(x + (CurtainX * unit)), Js.Round(y + (CurtainY * unit)), Js.Round(CurtainWidth * unit), Js.Round(CurtainHeight * unit));
        ctx.Restore();
    }

    private static void PaintCurtain(Canvas paint, double half)
    {
        paint.ClearRect(0, 0, CurtainWidth, CurtainHeight);
        // Its folds are tighter as it opens
        double tight = 0.35 + (0.65 * (half / (CurtainWidth / 2)));
        for (int i = 0; i < half; i++)
        {
            int shade = s_fold[Js.Int(((i / tight) + 2) % 12 / 12 * 9)];
            bool hem = i == half - 1;
            PaintFold(paint, i, i, shade, hem);
            PaintFold(paint, i, CurtainWidth - 1 - i, shade, hem);
        }
    }

    /// <summary>One column of the curtain, the `i`th from its side.</summary>
    private static void PaintFold(Canvas paint, int i, double column, int shade, bool hem)
    {
        PutInk(paint, hem ? "#3a3a50" : s_velvet[shade], column, 0, CurtainHeight);
        if (hem)
        {
            return;
        }

        // The footlights on its foot, and a gold fringe
        string lit = s_velvet[Js.Int(Math.Max(0, shade - 1))];
        PutInk(paint, lit, column, CurtainHeight - 30, 18);
        for (double row = CurtainHeight - 58; row < CurtainHeight - 30; row++)
        {
            if ((row - CurtainHeight + 58) / 28 > s_bayer[((Js.Int(row) & 3) * 4) + (Js.Int(column) & 3)])
            {
                PutInk(paint, lit, column, row, 1);
            }
        }

        bool odd = i % 2 != 0;
        PutInk(paint, odd ? "#e7d78c" : "#dbae6c", column, CurtainHeight - 12, 3);
        PutInk(paint, "#8f6d42", column, CurtainHeight - 9, 1);
        PutInk(paint, odd ? "#dbae6c" : "#c69b50", column, CurtainHeight - 8, 5 + (i % 2));
    }

    private static void PutInk(Canvas paint, string ink, double column, double top, double high)
    {
        paint.FillStyle = ink;
        paint.FillRect(column, top, 1, high);
    }

    /// <summary>
    /// Over whatever stands: the dark, and the light of the film. `people`: who is on the map, as the
    /// engine moves them. Tells the page where the screen is.
    /// </summary>
    public static void DrawHall(Canvas ctx, Map map, double px, double cameraX, double cameraY, double width, double height, Rows<Person> people, double now)
    {
        if (map.Id != s_map)
        {
            return;
        }

        HallLook told = HallAt(now);
        if (s_place != null)
        {
            s_place(new HallScreen(Js.Round((ScreenX * px) - cameraX), Js.Round((ScreenY * px) - cameraY), Js.Round(ScreenWidth * px), Js.Round(ScreenHeight * px), told.Open >= 1));
        }

        double at = Math.Floor(now / PictureMs) * PictureMs;
        HallLook look = HallAt(at);
        double much = look.Dark;
        if (much == 0)
        {
            return;
        }

        double wide = map.Width * Grid, high = (map.Height * Grid) + Down;
        Rows<double> dark = Mix(s_white, s_darkness, much);
        Sheet seen = SheetOf("seen", wide, high, null), glow = SheetOf("glow", wide, high, null);
        if (seen.At != at)
        {
            seen.At = at;
            PaintLight(seen.Ctx, glow.Ctx, map, wide, high, much, look.Open, dark, people, at);
        }

        double x0 = Js.Round(-cameraX), y0 = Js.Round((-Above * px) - cameraY), x1 = Js.Round((map.Width * px) - cameraX), y1 = Js.Round((map.Height * px) - cameraY);
        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.GlobalCompositeOperation = "multiply";
        ctx.DrawTo(seen.Canvas, x0, y0, x1 - x0, y1 - y0);
        // The page around the hall goes dark with it
        ctx.GlobalCompositeOperation = "source-over";
        ctx.FillStyle = Rgb(Rows.Of(s_around[0] * dark[0] / 255, s_around[1] * dark[1] / 255, s_around[2] * dark[2] / 255));
        ctx.GlobalAlpha = much;
        ctx.FillRect(0, 0, width, y0);
        ctx.FillRect(0, y1, width, height - y1);
        ctx.FillRect(0, y0, x0, y1 - y0);
        ctx.FillRect(x1, y0, width - x1, y1 - y0);
        ctx.GlobalAlpha = 1;
        ctx.GlobalCompositeOperation = "screen";
        ctx.DrawTo(glow.Canvas, x0, y0, x1 - x0, y1 - y0);
        ctx.Restore();
    }

    // --- the view of whoever sits ---

    // Of the screen's width and of its frame, how many tiles are to be seen, and how many rows from the pelmet down
    private const double Across = ScreenWidth + 0.1, Tall = 14.5, First = -0.45;
    /// <summary>How high YouTube wants its player at least (px).</summary>
    private const double Least = 200;

    /// <summary>
    /// How large to draw a tile (px) for who sits at that row, so that they see the screen whole and
    /// themselves under it. `taken`: what is kept free for the page, where the pelmet may go behind a box.
    /// In a window too low for all that, the screen goes first.
    /// </summary>
    public static double SizeFor(double width, double height, double row, HallTaken taken)
    {
        s_free = taken;
        double high = height - taken.Top;
        double fits = Math.Min(Math.Min(high / Tall, (high - taken.Bottom) / (row + 1 - First)), (high - taken.Bottom - taken.Clear) / (row + 1 - ScreenY));
        return Math.Min(Math.Max(fits, Least / ScreenHeight), (width - taken.Right) / Across);
    }

    /// <summary>
    /// The view of the player who sits in the cinema is set on its screen, and no more on them. `at`: where
    /// they are drawn (Seats.cs), `player` where they stand. Changes `camera`, and tells the page the row
    /// they sit at, or null.
    /// </summary>
    public static void FrameHall(Map map, double px, Spot camera, double width, double height, Spot at, Person player)
    {
        if (map.Id != s_map)
        {
            return;
        }

        bool seated = at.X != player.RenderX || at.Y != player.RenderY;
        if (s_sits != null)
        {
            s_sits(seated ? at.Y : null);
        }

        if (!seated)
        {
            return;
        }

        camera.X = (Middle * px) - Math.Min(width / 2, width - s_free.Right - (Across / 2 * px));
        double whole = (map.Height + 1) * px, high = height - s_free.Top;
        // The hall in the middle of a window it fits in, or its top at the top
        camera.Y = (high >= whole ? -px - ((high - whole) / 2) : Math.Min(First * px, (ScreenY * px) - s_free.Clear)) - s_free.Top;
        // And never the foot of the screen under that of the window
        camera.Y = Math.Max(camera.Y, ((ScreenY + ScreenHeight) * px) - height);
    }
}
