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

    private const string Wood = "#c07850", Paper = "#d0be9c", LowPaper = "#c3ac90", Gold = "#daa463";

    /// <summary>Something wide or high as one likes, out of one picture: its corners stay as they are, the rest is stretched.</summary>
    private sealed class Cut
    {
        /// <summary>How much of the picture is its edge, across and down.</summary>
        public readonly double Across, Down;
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

    /// <summary>A line of words whose box begins there. Of `font` as the pen has it.</summary>
    public static void Write(Canvas pen, string words, double x, double y, string colour)
    {
        pen.FillStyle = colour;
        pen.FillText(words, x, y + Foot);
    }
}
