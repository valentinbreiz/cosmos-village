using System;
using Transpose;

namespace Village;

/// <summary>Rows of a picture that lean together: from the first to before `To`, `Shift` pixels to the right.</summary>
public sealed class Band
{
    public readonly double From, To, Shift;
    public Band(double from, double to, double shift) { From = from; To = to; Shift = shift; }
}

/// <summary>
/// The wind in what grows (wind.js): trees and bushes lean with it, and in a
/// storm what stands outside is shaken too. A plant is one picture, and this
/// draws that picture leaning: its foot stands and the rows above it move to
/// the side, the top one the most, by whole pixels of the picture.
///
/// Which pictures, and which of their rows, is said by the tileset's manifest
/// (`sway`). Where the wind goes and how hard it pushes is the sky's, the same
/// for everyone. The gusts are of the page's clock and of the place of the
/// plant: two members do not see the same one at the same instant.
/// </summary>
public static class Wind
{
    /// <summary>The furthest a row goes, in pixels of the picture.</summary>
    public const double Furthest = 12;
    /// <summary>What is left free on each side of a leaning picture: the furthest a row goes, and the furthest the whole of it is shoved.</summary>
    private const double Beside = Furthest + 3;
    /// <summary>How many leaning pictures are kept.</summary>
    private const int Kept = 1500;

    // The pictures as they lean, each drawn once: a storm leans two hundred
    // trees at every picture of the screen, and there are only so many ways to lean
    private static readonly Table<string, Surface> s_leaning = new Table<string, Surface>();
    /// <summary>The atlas they were cut from.</summary>
    private static Picture? s_of;

    [Template("Math.sign({x})")] private static extern double Sign(double x);

    /// <summary>
    /// How hard the wind pushes on a tile at a moment of the page's clock (ms),
    /// and where to: above 0 to the right, under it to the left. 1 is as hard
    /// as on a fine day, a storm goes to 4.
    /// </summary>
    public static double Blow(double now, double x, double y, SkyState? sky = null)
    {
        SkyState over = sky ?? Sky.Now();
        double side = over.Side;
        Rows<double> gusts = over.Gusts;
        // It comes from where it blows, and a little from above: a gust takes five
        // seconds to cross the commons, so a row of trees leans one after another
        double at = (now / 1000) - (side * x * 0.09) - (y * 0.035);
        // How fast the gusts come (radians a second), from where in their turn. How strong they are is the weather's
        double blows = over.Push + (gusts[0] * Math.Sin(at * 1.5)) + (gusts[1] * Math.Sin((at * 3.3) + 1.3)) + (gusts[2] * Math.Sin((at * 6.1) + 4.1));
        // It rises and falls over twenty seconds and never quite drops
        return side * blows * (0.85 + (0.15 * Math.Sin(at * 0.31)));
    }

    /// <summary>
    /// A picture of `height` rows as bands, from its top down. `sway` says which
    /// rows lean (`Top` to `Rows`, counted from the picture's top), how far the
    /// top one goes (`Reach`, when the wind pushes by 1), from which push on
    /// (`Least`), and how far the whole of it is shoved (`Slide`). The last band
    /// is the foot. It never moves, unless the picture is shoved.
    /// </summary>
    public static Rows<Band> Bands(Sway sway, double lean, double height)
    {
        double push = Math.Max(0, Math.Abs(lean) - (sway.Least ?? 0));
        double side = lean < 0 ? -1.0 : 1.0;
        double top = sway.Top, rows = sway.Rows, span = rows - top;
        // By quarters of a pixel, so that a picture leans in few enough ways to be kept
        double far = Math.Min(Furthest, Js.Round(push * sway.Reach * 4) / 4);
        double shoved = Math.Min(3, Js.Round(push * (sway.Slide ?? 0)));
        Rows<Band> all = new Rows<Band>();
        double from = 0;
        for (double shift = Js.Round(far); shift >= 1; shift--)
        {
            // The middle of row r leans far * (rows - r - 0.5) / span: this is
            // the last row to go `shift` pixels or more
            double to = Math.Min(rows, Math.Floor(rows - 0.5 - ((shift - 0.5) * span / far)) + 1);
            // Above `top` the picture is empty: no band for those rows alone
            if (to > top && to > from)
            {
                all.Add(new Band(from, to, side * (shift + shoved)));
                from = to;
            }
        }

        all.Add(new Band(from, height, shoved != 0 ? side * shoved : 0));
        return all;
    }

    private static Surface Leaned(Sprite sprite, Rows<Band> parts)
    {
        if (s_of != sprite.Image || s_leaning.Count > Kept)
        {
            s_leaning.Clear();
            s_of = sprite.Image;
        }

        string key = Js.Text(sprite.Sx) + "," + Js.Text(sprite.Sy) + ":";
        for (int i = 0; i < parts.Count; i++)
        {
            Band part = parts[i];
            key += Js.Text(part.From) + ">" + Js.Text(part.Shift) + ",";
        }

        Surface? canvas = s_leaning.Get(key);
        if (canvas == null)
        {
            canvas = Lean(sprite, parts);
            s_leaning.Set(key, canvas);
        }

        return canvas;
    }

    private static Surface Lean(Sprite sprite, Rows<Band> parts)
    {
        double width = sprite.Sw + (2 * Beside), height = sprite.Sh;
        Surface canvas = WorldPage.Offscreen(width, height);
        Canvas ctx = canvas.Pen();
        for (int i = 0; i < parts.Count; i++)
        {
            double from = parts[i].From, high = parts[i].To - from;
            ctx.DrawImage(sprite.Image, sprite.Sx, sprite.Sy + from, sprite.Sw, high, Beside + parts[i].Shift, from, sprite.Sw, high);
        }

        return canvas;
    }

    /// <summary>
    /// Draws a picture that sways, where the engine would draw it still (`x`,
    /// `y`, `width`, `height`, in the canvas's own units). Answers false when
    /// nothing leans at this moment: the picture is then left to the engine,
    /// drawn as any other.
    ///
    /// It is drawn whole, its rows moved beforehand in the picture's own pixels:
    /// its foot is where the engine puts it, and no band is scaled apart from
    /// the others, which would show as a line between two of them.
    /// </summary>
    public static bool DrawSwaying(Canvas ctx, Sprite sprite, double x, double y, double width, double height, Sway sway, double lean)
    {
        Rows<Band> parts = Bands(sway, lean, sprite.Sh);
        if (parts.Count < 2 && parts[0].Shift == 0)
        {
            return false;
        }

        double pixel = width / sprite.Sw, more = Beside * pixel;
        ctx.DrawTo(Leaned(sprite, parts), x - more, y, width + (2 * more), height);
        return true;
    }

    /// <summary>How far what lies on the ground is shoved, in pixels of the artwork: it rolls with the gusts of a storm, and back.</summary>
    public static double Shoved(double now, double x, double y)
    {
        double lean = Blow(now, x, y);
        return Sign(lean) * Math.Min(3, Js.Round(Math.Max(0, Math.Abs(lean) - 1.1) * 1.3));
    }
}
