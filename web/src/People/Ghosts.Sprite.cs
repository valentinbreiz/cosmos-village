using System;
using Transpose;

namespace Village;

/// <summary>
/// How a ghost is drawn: pixel by pixel, on the grid of the artwork (16 to a
/// tile) and in its colours, in the box a member's token takes. The packs' own
/// ghosts are twice as high and have no place for a face.
/// </summary>
public static partial class Ghosts
{
    /// <summary>Of the sprite: its size, and where the middle of a token would be in it.</summary>
    public const int Wide = 11, High = 12;
    public const double HeadX = 5.5, HeadY = 6;
    /// <summary>How many frames its hem has.</summary>
    public const int HemFrames = 4;
    /// <summary>The first row of the round window of a face.</summary>
    private const int WindowTop = 2;
    /// <summary>The pixels a picture is shown in, each way.</summary>
    private const double Face = 14;

    /// <summary>`o` is the outline, `w` to `d` the sheet from its lit side to its shade. The hem under these rows is made by RowsOf.</summary>
    private static readonly Rows<string> s_head = Rows.Of(
        "...ooooo...",
        "..owwwwwo..",
        ".owwwwwwlo.",
        "owwwwwwwllo",
        "owwwwwwwllo",
        "owwwwwwlllo",
        "owwwwwllllo",
        "owwwwllllmo",
        "owwlllllmmo");
    private static readonly Table<string, string> s_colors = Colors();
    /// <summary>The columns of each row of the window: from, to.</summary>
    private static readonly Rows<Rows<int>> s_window = Rows.Of(
        Rows.Of(4, 7), Rows.Of(3, 8), Rows.Of(2, 9), Rows.Of(2, 9), Rows.Of(2, 9), Rows.Of(3, 8), Rows.Of(4, 7));
    /// <summary>The columns the window takes in all.</summary>
    private const int WindowLeft = 2, WindowRight = 9;
    /// <summary>How far down each column of the hem reaches, a fold every four: it runs along the hem.</summary>
    private static readonly Rows<int> s_folds = Rows.Of(2, 2, 1, 0);
    /// <summary>The rows of a ghost for each frame of its hem, letter by letter.</summary>
    private static readonly Rows<Rows<Rows<string>>> s_sprites = Rows.Of(RowsOf(0), RowsOf(1), RowsOf(2), RowsOf(3));
    /// <summary>Picture -> itself in as many pixels as Face says.</summary>
    private static readonly Notes<Picture, Surface> s_smaller = new Notes<Picture, Surface>();

    private static Table<string, string> Colors()
    {
        Table<string, string> colors = new Table<string, string>();
        colors.Set("o", "#46465e");
        colors.Set("w", "#f7f4fb");
        colors.Set("l", "#ddd6ea");
        colors.Set("m", "#c0b8d6");
        colors.Set("d", "#a29fc4");
        colors.Set("e", "#2f2f45");
        colors.Set("g", "#ffffff");
        colors.Set("c", "#eea5b8");
        return colors;
    }

    /// <summary>A canvas off the page, made where a browser has them.</summary>
    private static class Offscreen
    {
        [Template("(typeof OffscreenCanvas !== \"undefined\")")] public static extern bool Is();
        [Template("new OffscreenCanvas({width}, {height})")] public static extern Surface Make(double width, double height);
    }

    /// <summary>Where the pixels of one ghost are on the canvas: whole pixels of the screen, with no gap between two whatever the zoom.</summary>
    private sealed class Pixel
    {
        private readonly double _originX, _originY, _unit, _ratio;

        public Pixel(double originX, double originY, double unit, double ratio)
        {
            _originX = originX;
            _originY = originY;
            _unit = unit;
            _ratio = ratio;
        }

        public double Across(double column) => (_originX + Js.Round(column * _unit * _ratio)) / _ratio;

        public double Down(double row) => (_originY + Js.Round(row * _unit * _ratio)) / _ratio;
    }

    /// <summary>The rows of a ghost, with the hem of frame `frame`.</summary>
    private static Rows<Rows<string>> RowsOf(int frame)
    {
        Rows<Rows<string>> rows = s_head.Map(line => Js.Letters(line));
        for (int row = s_head.Count; row < High; row++)
        {
            Rows<string> line = new Rows<string>();
            for (int column = 0; column < Wide; column++)
            {
                int low = Reach(column, frame);
                bool edge = row == low || row > Reach(column - 1, frame) || row > Reach(column + 1, frame);
                line.Add(row > low ? "." : edge ? "o" : column > 7 ? "d" : "m");
            }

            rows.Add(line);
        }

        return rows;
    }

    /// <summary>The last row a column of the hem has.</summary>
    private static int Reach(int column, int frame)
    {
        return column < 0 || column >= Wide ? -1 : s_head.Count + s_folds[(column + frame) % HemFrames];
    }

    /// <summary>
    /// Draws one ghost with the middle of its head at (x, y); `unit` is a pixel
    /// of the artwork on the screen, `ratio` the screen's own pixels in one of the
    /// canvas's. `picture` is that of whoever it is of, once loaded. `trail`: how
    /// many pixels of the artwork its hem is left behind, it floats after the head.
    ///
    /// Nothing of it is drawn over anything else of it: the canvas draws a ghost
    /// see-through, and where two layers meet it would not be any more. So a face
    /// goes in the place of the sheet, not on it.
    /// </summary>
    public static void DrawGhost(Canvas ctx, double x, double y, double unit, double ratio, Picture? picture = null, int way = Down, double trail = 0, bool talking = false, double beat = 0, double now = 0)
    {
        // From a whole pixel of the screen, so that its pixels do not swell and
        // shrink as it flies
        Pixel at = new Pixel(Js.Round((x - (HeadX * unit)) * ratio), Js.Round((y - (HeadY * unit)) * ratio), unit, ratio);
        Rows<Rows<string>> sprite = s_sprites[Js.Int(Math.Floor((now / 170) + beat) % HemFrames)];
        Rows<Rows<string>> rows = new Rows<Rows<string>>();
        for (int row = 0; row < High; row++)
        {
            rows.Add(sprite[row].Copy());
        }

        if (picture != null)
        {
            OpenWindow(rows);
        }
        else if (way != Up)
        {
            PutEyes(rows, way, talking, now, beat);
        }

        int head = s_head.Count;
        for (int row = 0; row < High; row++)
        {
            Rows<string> line = rows[row];
            double shift = row < head ? 0 : -Js.Round(trail);
            double top = at.Down(row), high = at.Down(row + 1) - top;
            int column = 0;
            while (column < Wide)
            {
                string letter = line[column];
                int end = column + 1;
                while (end < Wide && line[end] == letter)
                {
                    end++;
                }

                if (letter != ".")
                {
                    double left = at.Across(column + shift);
                    ctx.FillStyle = s_colors.Get(letter) ?? "";
                    ctx.FillRect(left, top, at.Across(end + shift) - left, high);
                }

                column = end;
            }
        }

        if (picture != null)
        {
            DrawFace(ctx, picture, at);
        }
    }

    /// <summary>Takes the sheet away where the face goes.</summary>
    private static void OpenWindow(Rows<Rows<string>> rows)
    {
        for (int n = 0; n < s_window.Count; n++)
        {
            Rows<string> line = rows[WindowTop + n];
            int to = s_window[n][1];
            for (int column = s_window[n][0]; column < to; column++)
            {
                line[column] = ".";
            }
        }
    }

    /// <summary>Puts eyes, cheeks and a mouth in the rows of a ghost, in the place of its sheet.</summary>
    private static void PutEyes(Rows<Rows<string>> rows, int way, bool talking, double now, double beat)
    {
        int turned = way == Right ? 1 : way == Left ? -1 : 0;
        bool shut = (now + (beat * 97)) % 3900 < 130;
        PutEye(rows, 3 + turned, shut);
        PutEye(rows, 7 + turned, shut);
        rows[6][8 + turned] = "c";
        rows[6][2 + turned] = "c";
        rows[7][5 + turned] = "e";
        if (talking && Math.Floor(now / 140) % 2 != 0)
        {
            rows[8][5 + turned] = "e";
        }
    }

    private static void PutEye(Rows<Rows<string>> rows, int column, bool shut)
    {
        rows[5][column] = "e";
        if (!shut)
        {
            rows[3][column] = "g";
            rows[4][column] = "e";
        }
    }

    private static void DrawFace(Canvas ctx, Picture picture, Pixel at)
    {
        ctx.Save();
        ctx.BeginPath();
        for (int n = 0; n < s_window.Count; n++)
        {
            double from = at.Across(s_window[n][0]), above = at.Down(WindowTop + n);
            ctx.Rect(from, above, at.Across(s_window[n][1]) - from, at.Down(WindowTop + n + 1) - above);
        }

        ctx.Clip();
        ctx.ImageSmoothingEnabled = false;
        double left = at.Across(WindowLeft), top = at.Down(WindowTop);
        double width = at.Across(WindowRight) - left, height = at.Down(WindowTop + s_window.Count) - top;
        if (Offscreen.Is())
        {
            ctx.DrawImage(InPixels(picture), 0, 0, Face, Face, left, top, width, height);
        }
        else
        {
            // The picture itself where there is no canvas to make it on
            DrawSquare(ctx, picture, left, top, width, height);
        }

        ctx.Restore();
    }

    /// <summary>
    /// A picture in few enough pixels to belong there, two for each of the
    /// artwork's: with one, nobody is recognised. Made once for each picture.
    /// </summary>
    private static Surface InPixels(Picture picture)
    {
        Surface? made = s_smaller.Get(picture);
        if (made == null)
        {
            made = Offscreen.Make(Face, Face);
            Canvas ctx = made.Pen();
            ctx.ImageSmoothingEnabled = true;
            ctx.ImageSmoothingQuality = "high";
            DrawSquare(ctx, picture, 0, 0, Face, Face);
            s_smaller.Set(picture, made);
        }

        return made;
    }

    /// <summary>A picture cut to a square, not squeezed into one, as on a token.</summary>
    private static void DrawSquare(Canvas ctx, Picture picture, double x, double y, double width, double height)
    {
        double side = Math.Min(picture.Width, picture.Height);
        ctx.DrawImage(picture, (picture.Width - side) / 2, (picture.Height - side) / 2, side, side, x, y, width, height);
    }

    private static void DrawName(Canvas ctx, string name, double centerX, double y, double px)
    {
        if (name == "")
        {
            return;
        }

        // As the engine writes a name under a member, down to the font it asks
        // for: a browser that does not take it (none reads `var()` there) writes
        // both names alike all the same
        double size = Math.Max(9, Js.Round(px * 0.26));
        y += size * 0.35;
        ctx.Font = "600 " + Js.Text(size) + "px var(--font-family, sans-serif)";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "top";
        ctx.LineWidth = Math.Max(2, size * 0.3);
        ctx.StrokeStyle = "rgba(0, 0, 0, 0.72)";
        ctx.LineJoin = "round";
        ctx.StrokeText(name, centerX, y);
        ctx.FillStyle = "#ffffff";
        ctx.FillText(name, centerX, y);
        ctx.TextAlign = "start";
        ctx.TextBaseline = "alphabetic";
    }
}
