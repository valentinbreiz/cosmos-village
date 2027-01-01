using System;

namespace Village;

/// <summary>
/// Something that has the whole screen, over the village, the same on the three consoles: a drawing of 400 by 240, made as
/// large as the screen takes. It is drawn again when it changed alone: a keyboard takes a 3DS half a frame.
/// </summary>
internal abstract class Overlay
{
    protected const double Wide = 400, High = 240;
    protected const string Light = "#ffffff", Dim = "#aab2d0", Gold = "#ffd58a", Dark = "#1b1e2b";

    private Surface? _sheet;
    private string _drawn = "";

    public bool IsOpen { get; protected set; }
    /// <summary>What the buttons do, in the words of this console.</summary>
    public string Hints = "";

    public abstract void Do(Controls.Pressed pressed);

    /// <summary>A finger there, on the drawing.</summary>
    protected abstract void Touched(double x, double y);

    /// <summary>All that it looks like: another text, and it is drawn again.</summary>
    protected abstract string Now { get; }

    protected abstract void Sheet(Canvas pen);

    protected void Hide()
    {
        IsOpen = false;
        if (_sheet != null)
        {
            _sheet.Width = 0;
            _sheet = null;
        }
    }

    private static double Size() => Math.Min(Stage.Box.Width / Wide, Stage.Box.Height / High);

    /// <summary>A finger there, in units of the canvas.</summary>
    public void Touch(double x, double y)
    {
        double size = Size();
        Touched((x - ((Stage.Box.Width - (Wide * size)) / 2)) / size, (y - ((Stage.Box.Height - (High * size)) / 2)) / size);
    }

    public void Draw(Canvas screen)
    {
        string now = Now;
        if (_sheet == null || now != _drawn || _sheet.Width != Stage.Box.Width || _sheet.Height != Stage.Box.Height)
        {
            _sheet ??= new Surface(Stage.Box.Width, Stage.Box.Height);
            _sheet.Width = Stage.Box.Width;
            _sheet.Height = Stage.Box.Height;
            _drawn = now;
            double size = Size();
            Canvas pen = _sheet.Pen();
            pen.Save();
            pen.FillStyle = "rgba(16, 18, 30, 0.86)";
            pen.FillRect(0, 0, Stage.Box.Width, Stage.Box.Height);
            pen.Translate((Stage.Box.Width - (Wide * size)) / 2, (Stage.Box.Height - (High * size)) / 2);
            pen.Scale(size, size);
            pen.TextBaseline = "middle";
            Sheet(pen);
            Write(pen, Hints, Wide / 2, 230, "9px sans-serif", Dim, "center");
            pen.Restore();
        }

        screen.DrawImage(_sheet, 0, 0, _sheet.Width, _sheet.Height, 0, 0, _sheet.Width, _sheet.Height);
    }

    // --- what it is made of ---

    internal static void Write(Canvas pen, string text, double x, double y, string font, string colour, string align)
    {
        pen.Font = font;
        pen.FillStyle = colour;
        pen.TextAlign = align;
        pen.FillText(text, x, y);
    }

    internal static void Plate(Canvas pen, double x, double y, double wide, double high, string colour, string? rim = null)
    {
        pen.BeginPath();
        pen.RoundRect(x, y, wide, high, 3);
        pen.FillStyle = colour;
        pen.Fill();
        if (rim != null)
        {
            pen.StrokeStyle = rim;
            pen.LineWidth = 1.5;
            pen.Stroke();
        }
    }

    /// <summary>What one writes in, that high.</summary>
    protected static void Field(Canvas pen, double x, double y, double wide, double high, bool isOn) => Plate(pen, x, y, wide, high, "#262a3d", isOn ? Gold : "#4a5070");

    /// <summary>Something to press, the one that one is on in gold.</summary>
    internal static void Key(Canvas pen, string words, double x, double y, double wide, double high, string font, bool isOn, bool isMain = false)
    {
        Plate(pen, x, y, wide, high, isOn ? Gold : isMain ? "#3f5f8f" : "#343a55");
        Write(pen, words, x + (wide / 2), y + (high / 2), font, isOn ? Dark : Light, "center");
    }

    /// <summary>Where the next letter goes, half of the time.</summary>
    protected static bool Blinks => Stage.Now() % 1000 < 600;

    protected static void Cursor(Canvas pen, double x, double y)
    {
        if (Blinks)
        {
            pen.FillStyle = Gold;
            pen.FillRect(x, y, 1, 10);
        }
    }
}
