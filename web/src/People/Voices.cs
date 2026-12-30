using System;

namespace Village;

/// <summary>
/// The pieces that say something (voices.js): the old tree, the mushroom, the
/// backpacks, and what a member reads aloud from a book.
///
/// The live server picks the line and tells everyone on the map. The page pushes
/// it as a bubble of the engine, whose speaker is no member: the engine asks here
/// where that one is, and has the bubble drawn here too. Its own would cut a line
/// after three rows, in letters of 10 pixels, and these are there to be read.
/// </summary>
public static class Voices
{
    /// <summary>How high above its foot a piece speaks from, in tiles: a tree from its branches, a house from under its roof.</summary>
    public const double Mouth = 3.4;
    /// <summary>Its letters and its widest row, in pixels of the page whatever the zoom.</summary>
    public const double Size = 13, Wide = 250;
    /// <summary>How near it comes to the sides of the window, and to its top, where the page's own bar is (village.css).</summary>
    public const double Edge = 8, Under = 72;
    /// <summary>
    /// The engine puts the foot of a bubble this much above the place it is given
    /// (drawBubbles: 0.42 of a tile over the middle of a head, which is at 0.35).
    /// </summary>
    private const double Raised = 0.07;
    /// <summary>How high a member's line may start over the window and still be kept in it, in tiles.</summary>
    private const double Head = 1;

    /// <summary>Speaker -> where they speak.</summary>
    private static readonly Table<string, Voice> s_voices = new Table<string, Voice>();
    /// <summary>User id -> the lines they read aloud, the last one at the end.</summary>
    private static readonly Table<string, Rows<string>> s_readers = new Table<string, Rows<string>>();

    private sealed class Voice
    {
        public readonly string Map;
        public readonly Func<Spot?> Where;
        public Voice(string map, Func<Spot?> where) { Map = map; Where = where; }
    }

    /// <summary>Who says it, for the engine: no Matrix id begins so.</summary>
    public static string SpeakerOf(string id) => "piece " + Js.TextOf(id);

    /// <summary>
    /// The place the engine is given for a piece: over the middle of its ground,
    /// at the top of its picture (`high` tiles) or at Mouth when that is lower.
    /// </summary>
    public static Spot MouthOf(Piece piece, double high)
    {
        return Spot.Of(piece.X + (piece.Width / 2) - 0.5, piece.Y + piece.Height - Math.Min(high, Mouth) + Raised);
    }

    /// <summary>`where()` is asked at each picture, as a piece may be moved meanwhile: a place, or null once it is gone.</summary>
    public static void Speak(string speaker, string map, Func<Spot?> where)
    {
        s_voices.Set(speaker, new Voice(Js.TextOf(map), where));
    }

    /// <summary>A member reads that line: it is drawn as a piece's, over them, whom the engine knows where to find.</summary>
    public static void Recite(string userId, string text)
    {
        string key = Js.TextOf(userId);
        Rows<string>? before = s_readers.Get(key);
        Rows<string> lines = before == null ? new Rows<string>() : before.From(-4);
        lines.Add(text);
        s_readers.Set(key, lines);
    }

    /// <summary>Where that speaker is on a map, for the engine. Null for anyone else.</summary>
    public static Spot? VoiceAt(string speaker, string map)
    {
        Voice? voice = s_voices.Get(speaker);
        return voice != null && voice.Map == Js.TextOf(map) ? voice.Where() : null;
    }

    /// <summary>Words into rows, all of them: a row may be one word wider than `most`.</summary>
    private static Rows<string> RowsOf(Canvas ctx, string text, double most)
    {
        Rows<string> rows = new Rows<string>(), words = Js.Split(text, " ");
        string row = words[0];
        for (int i = 1; i < words.Count; i++)
        {
            string longer = row + " " + words[i];
            if (ctx.MeasureText(longer).Width > most)
            {
                rows.Add(row);
                row = words[i];
            }
            else
            {
                row = longer;
            }
        }

        rows.Add(row);
        return rows;
    }

    /// <summary>
    /// Draws what a piece says, the foot of its bubble at `bottom` and its middle at
    /// `center`, and says how high it is. Null, and nothing drawn, for any other
    /// speaker, and for what a member says that they do not read. A piece says one
    /// thing at a time: only its `last` line shows, and of what a member reads the
    /// last one too, whatever they said since. `across` is the width of the window:
    /// the bubble stays inside it, and under the bar at its top for as long as the
    /// foot of the piece shows. The box is drawn as the engine draws one (drawBubble).
    /// </summary>
    public static double? DrawSaid(Canvas ctx, string speaker, string text, double px, double center, double bottom, double across, double alpha, bool last)
    {
        Rows<string>? reads = s_readers.Get(Js.TextOf(speaker));
        if (!s_voices.Has(speaker) && (reads == null || !reads.Has(text)))
        {
            return null;
        }

        if (reads != null ? reads[reads.Count - 1] != text : !last)
        {
            return 0;
        }

        ctx.Save();
        ctx.GlobalAlpha = Math.Max(0, Math.Min(1, alpha));
        ctx.Font = "500 " + Js.Text(Size) + "px sans-serif";
        double beside = Size * 0.7, over = Size * 0.5, row = Size * 1.3;
        Rows<string> rows = RowsOf(ctx, text, Math.Min(Wide, across - (2 * (Edge + beside))));
        double widest = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            widest = Math.Max(widest, ctx.MeasureText(rows[i]).Width);
        }

        double width = widest + (2 * beside), height = (rows.Count * row) + (2 * over);
        bool seen = center >= 0 && center <= across && bottom + ((reads != null ? Head : Mouth) * px) > 0;
        double left = seen ? Math.Max(Edge, Math.Min(center - (width / 2), across - Edge - width)) : center - (width / 2);
        double top = seen ? Math.Max(Under, bottom - height) : bottom - height;

        ctx.FillStyle = "rgba(16, 18, 26, 0.88)";
        ctx.StrokeStyle = "rgba(255, 255, 255, 0.18)";
        ctx.LineWidth = 1;
        ctx.BeginPath();
        ctx.RoundRect(left, top, width, height, Size * 0.5);
        ctx.Fill();
        ctx.Stroke();
        // Its tail, from the box to the piece, clear of the rounded corners
        double tail = Math.Max(left + Size, Math.Min(center, left + width - Size));
        ctx.BeginPath();
        ctx.MoveTo(tail - (Size * 0.4), top + height);
        ctx.LineTo(tail, top + height + (Size * 0.55));
        ctx.LineTo(tail + (Size * 0.4), top + height);
        ctx.ClosePath();
        ctx.Fill();

        ctx.FillStyle = "#f2f4f8";
        ctx.TextAlign = "center";
        ctx.TextBaseline = "top";
        for (int i = 0; i < rows.Count; i++)
        {
            ctx.FillText(rows[i], left + (width / 2), top + over + ((row - Size) / 2) + (i * row));
        }

        ctx.Restore();
        return height;
    }
}
