using System;
using Transpose;

namespace Village;

/// <summary>
/// A picture sent in the room of a map, above the head of whoever sent it
/// (bubbles.js). The engine asks here before it writes a bubble: when the page
/// has the picture of that message, it is drawn in the bubble, with what was
/// written along under it.
///
/// The page hands over the image its log shows, once it has come: nothing is
/// asked of the network here. A canvas only ever draws the first picture of a
/// GIF. So for one that moves the page hands over what shows it behind the
/// canvas. It is told here where, each time the bubble is drawn, and the canvas
/// is cut open there: what is drawn after the bubble goes over the GIF.
/// </summary>
public static class Bubbles
{
    /// <summary>The most a picture takes above a head, in tiles.</summary>
    public const double Wide = 4, High = 3;
    /// <summary>
    /// And in pixels of the page. No less from afar, as on a phone, where it would
    /// be a stamp. No more from near: it hides what is behind it, and a ghost
    /// leaves 150 above its head (Ghosts.Sight).
    /// </summary>
    public const double LessWide = 120, LessHigh = 90, MostWide = 240, MostHigh = 132;
    /// <summary>The least of each side, in tiles: a strip is cut to it, from its middle.</summary>
    public const double Least = 0.75;
    /// <summary>Several from one person pile up: the last is whole, those before it smaller.</summary>
    public const double Before = 0.5;
    /// <summary>A pixel of a small picture is no larger than one of the artwork, 16 to a tile.</summary>
    private const double Grid = 16;
    /// <summary>Longer than any bubble stays (ms): past it a picture is let go at the next one.</summary>
    private const double KeptMs = 60000;

    /// <summary>Message id -> its picture, the last sent last.</summary>
    private static readonly Table<string, Kept> s_pictures = new Table<string, Kept>();

    /// <summary>
    /// What a bubble shows: an &lt;img&gt;, or a plain object with the picture to
    /// draw, or one of the page for a picture that moves. Then `Place` is told where it goes, in pixels of the page: left,
    /// top, width, height.
    /// </summary>
    [ObjectLiteral]
    public sealed class Shown
    {
        [Name("naturalWidth")] public double NaturalWidth;
        [Name("naturalHeight")] public double NaturalHeight;
        [Name("place")] public Action<double, double, double, double>? Place;
        [Name("picture")] public Picture? Picture;
    }

    private sealed class Kept
    {
        public readonly string Who, Words;
        public readonly Shown Image;
        public readonly double At;
        public Kept(string who, Shown image, string words, double at) { Who = who; Image = image; Words = words; At = at; }
    }

    /// <summary>The size a picture is drawn at, and the part of it that is.</summary>
    public sealed class Size
    {
        public readonly double Width, Height, Sw, Sh;
        public Size(double width, double height, double sw, double sh) { Width = width; Height = height; Sw = sw; Sh = sh; }
    }

    /// <summary>
    /// Has the bubble of a message show `image`, which is loaded, with `words`
    /// under it. One with a `place` of its own is not drawn but told where it goes,
    /// and shows through the canvas.
    /// </summary>
    public static void KeepPicture(string id, string who, object image, string words = "", double? now = null)
    {
        double at = now ?? Js.Now();
        s_pictures.Each((picture, other) =>
        {
            if (at - picture.At > KeptMs)
            {
                s_pictures.Drop(other);
            }
        });

        s_pictures.Set(Js.TextOf(id), new Kept(Js.TextOf(who), Js.As<Shown>(image), Js.TextOf(words), at));
    }

    /// <summary>The room there is for a picture, and for the lines under it, at `px` pixels a tile.</summary>
    private static double RoomWide(double px) => Math.Min(MostWide, Math.Max(LessWide, Wide * px));

    private static double RoomHigh(double px) => Math.Min(MostHigh, Math.Max(LessHigh, High * px));

    /// <summary>The size a picture is drawn at, and the part of it that is: all but for a strip.</summary>
    public static Size Fit(double wide, double high, double px, double share = 1)
    {
        double scale = Math.Min(Math.Min(RoomWide(px) * share / wide, RoomHigh(px) * share / high), px / Grid);
        double width = Math.Max(Least * share * px, wide * scale), height = Math.Max(Least * share * px, high * scale);
        double cover = Math.Max(width / wide, height / high);
        return new Size(width, height, width / cover, height / cover);
    }

    /// <summary>A line that fits: `wrap` leaves whole a word longer than a line, as an address is.</summary>
    private static string Cut(Canvas ctx, string text, double most)
    {
        if (ctx.MeasureText(text).Width <= most)
        {
            return text;
        }

        Rows<string> letters = Js.Letters(text);
        while (letters.Count > 0 && ctx.MeasureText(letters.Join("") + "\u2026").Width > most)
        {
            letters.Pop();
        }

        return letters.Join("") + "\u2026";
    }

    /// <summary>
    /// Draws the bubble of a message that has a picture, its foot at `bottom` and
    /// its middle at `center`, and says how high it is. Draws nothing and says null
    /// for any other message. `tail` for the bubble nearest the head, `wrap` the
    /// engine's own way of cutting words into lines. The box is drawn as the engine
    /// draws one of words (drawBubble).
    /// </summary>
    public static double? DrawPictured(Canvas ctx, string? id, double px, double center, double bottom, double alpha, bool tail, Func<Canvas, string, double, Rows<string>> wrap)
    {
        Kept? picture = s_pictures.Get(Js.TextOf(id));
        if (picture == null)
        {
            return null;
        }

        Shown image = picture.Image;
        double wide = image.NaturalWidth, high = image.NaturalHeight;
        Size fit = Fit(wide, high, px, IsLast(picture) ? 1 : Before);
        double width = fit.Width, height = fit.Height;

        ctx.Save();
        ctx.GlobalAlpha = Math.Max(0, Math.Min(1, alpha));
        double size = Math.Min(15, Math.Max(10, Js.Round(px * 0.24)));
        ctx.Font = "500 " + Js.Text(size) + "px sans-serif";
        Rows<string> lines = new Rows<string>();
        double widest = width;
        if (picture.Words != "")
        {
            double most = RoomWide(px);
            Rows<string> wrapped = wrap(ctx, picture.Words, most);
            for (int i = 0; i < wrapped.Count; i++)
            {
                string text = Cut(ctx, wrapped[i], most);
                lines.Add(text);
                widest = Math.Max(widest, ctx.MeasureText(text).Width);
            }
        }

        double edge = size * 0.35, line = size * 1.25;
        double boxWidth = widest + (edge * 2);
        double boxHeight = height + (edge * 2) + (lines.Count > 0 ? (lines.Count * line) + edge : 0);
        double left = center - (boxWidth / 2), top = bottom - boxHeight;

        ctx.FillStyle = "rgba(16, 18, 26, 0.88)";
        ctx.StrokeStyle = "rgba(255, 255, 255, 0.18)";
        ctx.LineWidth = 1;
        ctx.BeginPath();
        ctx.RoundRect(left, top, boxWidth, boxHeight, size * 0.5);
        ctx.Fill();
        ctx.Stroke();
        if (tail)
        {
            ctx.BeginPath();
            ctx.MoveTo(center - (size * 0.32), bottom);
            ctx.LineTo(center, bottom + (size * 0.45));
            ctx.LineTo(center + (size * 0.32), bottom);
            ctx.ClosePath();
            ctx.Fill();
        }

        ctx.FillStyle = "#f2f4f8";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "top";
        for (int i = 0; i < lines.Count; i++)
        {
            ctx.FillText(lines[i], center, top + (edge * 2) + height + (i * line));
        }

        double x = center - (width / 2), y = top + edge;
        ctx.BeginPath();
        ctx.RoundRect(x, y, width, height, size * 0.3);
        if (image.Place != null)
        {
            image.Place(x, y, width, height);
            // Of a bubble that fades, the canvas is only half open
            ctx.GlobalCompositeOperation = "destination-out";
            ctx.Fill();
        }
        else
        {
            // The engine draws its pixels sharp. A photograph made small so is noise
            ctx.ImageSmoothingEnabled = true;
            ctx.ImageSmoothingQuality = "high";
            ctx.Clip();
            ctx.DrawImage(image.Picture ?? Js.As<Picture>(image), (wide - fit.Sw) / 2, (high - fit.Sh) / 2, fit.Sw, fit.Sh, x, y, width, height);
        }

        ctx.Restore();
        return boxHeight;
    }

    /// <summary>Whether it is the last picture of whoever sent it.</summary>
    private static bool IsLast(Kept picture)
    {
        Rows<Kept> all = s_pictures.Values();
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i].Who == picture.Who)
            {
                return all[i] == picture;
            }
        }

        return false;
    }
}
