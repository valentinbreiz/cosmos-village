using System;

namespace Village;

/// <summary>Where something of the cabinet goes in the window, in its pixels.</summary>
public sealed class ArcadeBox
{
    public readonly double Left, Top, Width, Height;
    public ArcadeBox(double left, double top, double width, double height) { Left = left; Top = top; Width = width; Height = height; }
}

/// <summary>Where all of the cabinet goes in a window (Arcade.Fit).</summary>
public sealed class ArcadePlan
{
    /// <summary>How many pixels of the window one of the drawing takes.</summary>
    public readonly double Art;
    public readonly bool Touch;
    /// <summary>What the frame is made smaller by, on a phone its pad is too large for.</summary>
    public readonly double Shrink;
    public readonly ArcadeBox Cabinet, Sign, Screen;
    /// <summary>The panel with the stick, or null without one.</summary>
    public readonly ArcadeBox? Panel;
    public ArcadePlan(double art, bool touch, double shrink, ArcadeBox cabinet, ArcadeBox sign, ArcadeBox screen, ArcadeBox? panel)
    {
        Art = art;
        Touch = touch;
        Shrink = shrink;
        Cabinet = cabinet;
        Sign = sign;
        Screen = screen;
        Panel = panel;
    }
}

/// <summary>The colours of a cabinet: its stripes, its ball and its button, light, plain and dark.</summary>
public sealed class ArcadeLook
{
    public readonly Rows<string> Stripes, Ball, Button;
    public ArcadeLook(Rows<string> stripes, Rows<string> ball, Rows<string> button) { Stripes = stripes; Ball = ball; Button = button; }
}

/// <summary>The cabinet itself: how it is laid out in a window, and drawn.</summary>
public sealed partial class Arcade
{
    /// <summary>A game is a square of so many pixels.</summary>
    private const double GameSize = 160;
    // Three times its size is a game one sees well. A size over the first that is
    // as large leaves this much of the window: a third over the cabinet, the rest
    // for the slot of the coins
    private const double Large = 3, Spare = 48;
    // The room wasm4.org's pad takes: across, and under a game that stands above
    // it. It goes under when the frame is this much higher than wide
    private const double Pad = 300, PadUnder = 220, Upright = 2.0 / 3;

    /// <summary>
    /// What stands around the screen, in pixels of the drawing: the sides, the top, the lit sign with the
    /// name of the game, the edge of the screen, and the panel with the stick.
    /// </summary>
    private sealed class Parts
    {
        public readonly double Side, Top, Sign, Edge, Panel, Foot;
        public Parts(double side, double top, double sign, double edge, double panel, double foot) { Side = side; Top = top; Sign = sign; Edge = edge; Panel = panel; Foot = foot; }
    }

    private static readonly Parts s_desk = new Parts(12, 3, 26, 5, 30, 0);
    /// <summary>On a touch screen there is no panel.</summary>
    private static readonly Parts s_finger = new Parts(3, 2, 20, 2, 0, 2);

    // The two of LimeZu's pack: the stripes of each, its ball and its button
    private static readonly ArcadeLook s_red = new ArcadeLook(
        Rows.Of("#ed931e", "#4995e3", "#f8d239", "#e63f38", "#50a7e8"), Rows.Of("#ff8575", "#e63f38", "#a8323c"), Rows.Of("#fff59a", "#f8d239", "#ed931e"));
    private static readonly ArcadeLook s_green = new ArcadeLook(
        Rows.Of("#568d61", "#f2b22b", "#b8d040", "#50a7e8", "#9bc246"), Rows.Of("#95e3e3", "#50a7e8", "#3d56d2"), Rows.Of("#b8d040", "#9bc246", "#568d61"));

    /// <summary>The colours of a piece, which its key ends with: red when it says none of them.</summary>
    private static ArcadeLook LookOf(string definitionKey) => Js.Split(definitionKey, ".").Last() == "green" ? s_green : s_red;

    /// <summary>
    /// Where all of it goes in a window, in its pixels: the cabinet, the sign, the screen and the panel. A
    /// pixel of the game is a whole number of those of the screen, of which there are `ratio` to one: of the
    /// page's too when that is a whole number, which a browser may make up.
    /// </summary>
    public static ArcadePlan Fit(double width, double height, bool touch, double ratio = 1)
    {
        Parts parts = touch ? s_finger : s_desk;
        double across = 2 * (parts.Side + parts.Edge), down = parts.Top + parts.Sign + (2 * parts.Edge) + parts.Panel + parts.Foot;
        double art = 2, shrink = 1, wide, high;
        if (touch)
        {
            double roomWide = width - (across * art), roomHigh = height - (down * art);
            double small = Math.Min(Math.Min(1, roomWide / Pad), roomHigh / (Pad + PadUnder));
            double upright = Math.Floor(Math.Min(Math.Min(roomWide, roomHigh - (PadUnder * small)), roomHigh * Upright)), lying = Math.Min(roomHigh, roomWide - Pad);
            // Whichever makes the game larger
            wide = upright >= lying ? upright : roomWide;
            high = roomHigh;
            shrink = upright >= lying ? small : 1;
        }
        else
        {
            double dense = Js.IsInteger(ratio) ? 1 : ratio;
            double step = Math.Max(1, Math.Floor(Math.Min(width, height) / GameSize * dense));
            while (true)
            {
                double scale = step / dense;
                wide = high = Js.Round(GameSize * scale);
                art = Math.Max(2, Math.Floor(scale * 2 / 3));
                double spare = (step - 1) / dense >= Large ? Spare : 0;
                if (step <= 1 || (wide + (across * art) <= width && high + ((down + spare) * art) <= height))
                {
                    break;
                }

                step--;
            }
        }

        // Whole pixels of the drawing around it: the screen may hide one of its edge
        double all = Math.Ceiling(wide / art) + across;
        double left = Math.Max(0, Math.Floor((width - (all * art)) / 2)), top = Math.Max(0, Math.Floor((height - high - (down * art)) / 3));
        double under = parts.Top + parts.Sign + (2 * parts.Edge) + Math.Ceiling(high / art);
        double screenX = parts.Side + parts.Edge, screenY = parts.Top + parts.Sign + parts.Edge, inside = all - (2 * parts.Side);
        return new ArcadePlan(
            art, touch, shrink,
            // It stands on the ground, which is under the window
            cabinet: new ArcadeBox(left, top, all * art, Math.Ceiling((height - top) / art) * art),
            sign: new ArcadeBox(left + (parts.Side * art), top + (parts.Top * art), inside * art, parts.Sign * art),
            screen: new ArcadeBox(left + (screenX * art), top + (screenY * art), wide, high),
            panel: parts.Panel != 0 ? new ArcadeBox(left + (parts.Side * art), top + (under * art), inside * art, parts.Panel * art) : null);
    }

    private static void Fill(Canvas ctx, string colour, double x, double y, double width, double height)
    {
        ctx.FillStyle = colour;
        ctx.FillRect(x, y, width, height);
    }

    /// <summary>Two rows of blocks of colour, as long as they are wide.</summary>
    private static void Stripes(Canvas ctx, Rows<string> colours, double x, double y, double width, double size)
    {
        for (int row = 0; row < 2; row++)
        {
            double from = 0;
            for (int n = 0; from < width; n++)
            {
                double wide = Math.Min(width - from, size * (7 + (((n * 7) + (row * 5)) % 11)));
                Fill(ctx, colours[(n + (row * 2)) % colours.Count], x + from, y + (row * size), wide, size);
                from += wide;
            }
        }
    }

    /// <summary>A round thing seen from above, lit from the left. Its colours: light, plain, dark.</summary>
    private static void Round(Canvas ctx, Rows<string> colours, double x, double y, double width, double height)
    {
        string light = colours[0], plain = colours[1], dark = colours[2];
        Fill(ctx, plain, x + 2, y, width - 4, height);
        Fill(ctx, plain, x + 1, y + 1, width - 2, height - 2);
        Fill(ctx, plain, x, y + 2, width, height - 4);
        Fill(ctx, dark, x + 2, y + height - 1, width - 4, 1);
        Fill(ctx, dark, x + width - 2, y + height - 3, 1, 2);
        Fill(ctx, light, x + 2, y + 1, Math.Max(2, Js.Int(width) >> 2), 2);
    }

    /// <summary>Draws a cabinet as Fit laid it out, a pixel of the canvas for one of the drawing.</summary>
    public static void Draw(Surface canvas, ArcadePlan plan, ArcadeLook look)
    {
        Canvas ctx = canvas.Pen();
        double art = plan.Art, wide = plan.Cabinet.Width / art, high = plan.Cabinet.Height / art;
        canvas.Width = wide;
        canvas.Height = high;
        // In pixels of the drawing, from the corner of the cabinet
        Box sign = Drawn(plan.Sign, plan), screen = Drawn(plan.Screen, plan);
        double left = sign.X, over = sign.Y, inside = sign.Width, lit = sign.Height;
        double edge = screen.Y - over - lit, under = screen.Y + screen.Height + edge;

        Fill(ctx, "#3a3a50", 0, 0, wide, high);
        // The two sides, each lit on its left, from the top to the ground
        double side = left - 2, quarter = Math.Max(1, Js.Int(side) >> 2);
        for (int i = 0; i < 2; i++)
        {
            double x = i == 0 ? 1 : wide - 1 - side;
            Fill(ctx, "#6c6e85", x, 1, side, high);
            Fill(ctx, "#b1bac8", x, 1, quarter, high);
            Fill(ctx, "#8b8bab", x + quarter, 1, quarter, high);
            Fill(ctx, "#565972", x + side - 1, 1, 1, high);
        }

        // The sign: lit from behind
        Fill(ctx, "#ebe4f2", left, over, inside, lit);
        Fill(ctx, "#f8f8f8", left, over, inside, Math.Ceiling(lit / 3));
        Fill(ctx, "#d8d0e0", left, over, 1, lit);
        Fill(ctx, "#d8d0e0", left, over + lit - 1, inside, 1);
        if (plan.Panel != null)
        {
            Stripes(ctx, look.Stripes, left, over + lit - 5, inside, 2);
        }

        // Around the screen, darker towards it
        Fill(ctx, "#46465e", left, over + lit, inside, under - over - lit);
        Fill(ctx, "#3a3a50", left, over + lit, inside, 1);
        Fill(ctx, "#26263a", left + edge - 1, screen.Y - 1, screen.Width + 2, screen.Height + 2);
        Fill(ctx, "#202020", left + edge, screen.Y, screen.Width, screen.Height);
        if (plan.Panel != null)
        {
            DrawPanel(ctx, Drawn(plan.Panel, plan), left, inside, high, look);
        }
    }

    private static Box Drawn(ArcadeBox box, ArcadePlan plan)
    {
        return Box.Of((box.Left - plan.Cabinet.Left) / plan.Art, (box.Top - plan.Cabinet.Top) / plan.Art, Math.Ceiling(box.Width / plan.Art), Math.Ceiling(box.Height / plan.Art));
    }

    /// <summary>The panel, with the stick and two buttons on it, and what is under it, with the slot for the coins, as far as one sees.</summary>
    private static void DrawPanel(Canvas ctx, Box panel, double left, double inside, double high, ArcadeLook look)
    {
        double top = panel.Y, deep = panel.Height;
        Fill(ctx, "#3a3a50", left, top - 1, inside, 1);
        Fill(ctx, "#9da3b7", left, top, inside, deep);
        Fill(ctx, "#d4e0e8", left, top, inside, 1);
        Fill(ctx, "#8b8bab", left, top + deep - 9, inside, 3);
        Stripes(ctx, look.Stripes, left, top + deep - 6, inside, 2);
        Fill(ctx, "#3a3a50", left, top + deep - 2, inside, 2);
        Fill(ctx, "#565972", left + 8, top + 16, 14, 4);
        Fill(ctx, "#3a3a50", left + 9, top + 15, 12, 4);
        Fill(ctx, "#ebe4f2", left + 14, top + 9, 2, 8);
        Round(ctx, look.Ball, left + 10, top + 2, 10, 9);
        for (int n = 0; n < 2; n++)
        {
            double x = left + 27 + (n * 14);
            Round(ctx, Rows.Of("#46465e", "#3a3a50", "#3a3a50"), x - 1, top + 9, 12, 10);
            Round(ctx, n == 0 ? Rows.Of("#ffffff", "#ebe4f2", "#b1b7c9") : look.Button, x, top + 8, 10, 8);
        }

        double rest = top + deep;
        Fill(ctx, "#62647b", left, rest, inside, high - rest);
        Fill(ctx, "#50536c", left, rest, inside, 3);
        Fill(ctx, "#6c6e85", left + 6, rest + 8, inside - 12, high - rest);
        double door = left + (Js.Int(inside) >> 1) - 15;
        Fill(ctx, "#3a3a50", door, rest + 14, 30, 34);
        Fill(ctx, "#565972", door + 1, rest + 15, 28, 32);
        for (int i = 0; i < 2; i++)
        {
            double x = door + (i == 0 ? 5 : 17);
            Fill(ctx, "#3a3a50", x, rest + 19, 8, 11);
            Fill(ctx, look.Stripes[3], x + 1, rest + 20, 6, 9);
            Fill(ctx, "#26263a", x + 3, rest + 21, 2, 7);
        }

        Fill(ctx, "#3a3a50", door + 5, rest + 35, 20, 8);
        Fill(ctx, "#26263a", door + 7, rest + 37, 16, 6);
    }
}
