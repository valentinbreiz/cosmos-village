using System;

namespace Village;

/// <summary>
/// How the panels look: LimeZu's frames, slots and buttons (gui/, which gui.py
/// cuts out of the pack), and the colours and the letters the page has too
/// (village.css). A picture that is not there, as in a build without the pack,
/// leaves plain colours.
/// </summary>
public sealed class Skin
{
    public const string Ink = "#3a3a50", Dim = "#4f3a3e", Wrong = "#7a1a1f", Light = "#fbf6ea", Chosen = "rgba(218, 164, 99, 0.55)";
    /// <summary>12 pixels high, or its pixels are not all as large.</summary>
    public const string Font = "12px \"Fusion Pixel\", system-ui, sans-serif";
    /// <summary>How high a line is, and where its letters stand in it.</summary>
    public const double Line = 16, Foot = 13;

    public const string Wood = "#c07850", LowPaper = "#c3ac90";
    private const string Paper = "#d0be9c", Gold = "#daa463";

    /// <summary>Something wide or high as one likes, out of one picture: its corners stay as they are, the rest is stretched.</summary>
    private sealed class Cut
    {
        /// <summary>How much of the picture is its edge, across and down.</summary>
        public readonly double Across, Down;
        /// <summary>Its colour while it is not there, or "" for nothing.</summary>
        public readonly string Ground;
        public Photo? Image;
        public Cut(double across, double down, string ground) { Across = across; Down = down; Ground = ground; }
    }

    private readonly Table<string, Cut> _cuts = new Table<string, Cut>();
    private readonly Action _changed;

    /// <summary>`changed`: another picture is there.</summary>
    public Skin(Action changed)
    {
        _changed = changed;
        Know("frame", 16, 16, LowPaper);
        Know("card", 8, 8, Paper);
        Know("slot", 8, 8, LowPaper);
        Know("button", 6, 10, LowPaper);
        Know("button-over", 6, 10, LowPaper);
        Know("button-down", 6, 10, LowPaper);
        Know("main", 6, 10, Gold);
        Know("main-over", 6, 10, Gold);
        Know("main-down", 6, 10, Gold);
        Know("field", 4, 4, LowPaper);
        Know("arrow", 0, 0, "");
    }

    private void Know(string name, double across, double down, string ground)
    {
        Cut cut = new Cut(across, down, ground);
        _cuts.Set(name, cut);
        Photo image = new Photo();
        image.WhenLoaded(() =>
        {
            cut.Image = image;
            _changed();
        });
        image.Load(EnginePage.AddressOf("gui/" + name + ".png"));
    }

    /// <summary>That picture, made as large as this.</summary>
    public void Frame(Canvas pen, string name, double x, double y, double width, double height)
    {
        Cut cut = Js.Sure(_cuts.Get(name));
        Photo? image = cut.Image;
        double across = cut.Across, down = cut.Down;
        if (image == null)
        {
            if (cut.Ground == "")
            {
                return;
            }

            pen.FillStyle = Wood;
            pen.FillRect(x, y, width, height);
            pen.FillStyle = cut.Ground;
            pen.FillRect(x + 2, y + 2, width - 4, height - 4);
            return;
        }

        double midWide = image.Width - (2 * across), midHigh = image.Height - (2 * down);
        Rows<double> fromX = Rows.Of(0, across, image.Width - across), fromY = Rows.Of(0, down, image.Height - down);
        Rows<double> toX = Rows.Of(x, x + across, x + width - across), toY = Rows.Of(y, y + down, y + height - down);
        Rows<double> wides = Rows.Of(across, midWide, across), highs = Rows.Of(down, midHigh, down);
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                double wide = column == 1 ? width - (2 * across) : across, high = row == 1 ? height - (2 * down) : down;
                if (wide > 0 && high > 0)
                {
                    pen.DrawImage(image, fromX[column], fromY[row], wides[column], highs[row], toX[column], toY[row], wide, high);
                }
            }
        }
    }

    /// <summary>Those words on lines no wider than that, one that is too long by itself cut where the line ends. With `most`, on no more than so many, each cut short with dots where it must be.</summary>
    public static Rows<string> Wrap(Canvas pen, string text, double room, int most = 0)
    {
        Rows<string> lines = new Rows<string>(), words = Js.Split(text, " ");
        string line = "";
        for (int i = 0; i < words.Count; i++)
        {
            string longer = line == "" ? words[i] : line + " " + words[i];
            if (line != "" && pen.MeasureText(longer).Width > room)
            {
                lines.Add(line);
                line = words[i];
            }
            else
            {
                line = longer;
            }

            if (line == words[i] && pen.MeasureText(line).Width > room)
            {
                line = Break(pen, line, room, lines);
            }
        }

        if (line != "")
        {
            lines.Add(line);
        }

        if (most == 0)
        {
            return lines;
        }

        Rows<string> kept = new Rows<string>();
        for (int i = 0; i < Math.Min(most, lines.Count); i++)
        {
            bool goesOn = i == most - 1 && lines.Count > most;
            kept.Add(Shorten(pen, goesOn ? lines[i] + " " + lines[i + 1] : lines[i], room));
        }

        return kept;
    }

    /// <summary>Puts on lines what fills some, and gives what is left for the next one.</summary>
    private static string Break(Canvas pen, string word, double room, Rows<string> lines)
    {
        Rows<string> letters = Js.Letters(word);
        string line = "";
        for (int i = 0; i < letters.Count; i++)
        {
            if (line != "" && pen.MeasureText(line + letters[i]).Width > room)
            {
                lines.Add(line);
                line = "";
            }

            line += letters[i];
        }

        return line;
    }

    private static string Shorten(Canvas pen, string line, double room)
    {
        if (pen.MeasureText(line).Width <= room)
        {
            return line;
        }

        while (line.Length > 1 && pen.MeasureText(line + "…").Width > room)
        {
            line = Js.Slice(line, 0, line.Length - 1);
        }

        return Js.TrimEnd(line) + "…";
    }

    /// <summary>A line of words whose box begins there. Of `font` as the pen has it.</summary>
    public static void Write(Canvas pen, string words, double x, double y, string colour)
    {
        pen.FillStyle = colour;
        pen.FillText(words, x, y + Foot);
    }
}
