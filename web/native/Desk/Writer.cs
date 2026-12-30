using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Village;

/// <summary>A canvas that writes down what is drawn on it, in the words of pen() of the tests of the web (work/engine/tests/village.mjs).</summary>
public sealed class WritingCanvas : Canvas
{
    /// <summary>What was drawn, a line for each call and for each setting that changed.</summary>
    public readonly List<string> Lines = new List<string>();
    private uint _sum = 2166136261;
    private bool _any;

    public WritingCanvas(Surface surface) : base(surface) { }

    public static string Near(double x) => Js.IsInteger(x) || !double.IsFinite(x) ? Js.Text(x) : Js.Text(double.Parse(x.ToString("E11", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));

    private void Say(string line)
    {
        Lines.Add(line);
        if (_any)
        {
            Sum('\n');
        }

        _any = true;
        foreach (char letter in line)
        {
            Sum(letter);
        }
    }

    private void Sum(char letter) => _sum = unchecked((_sum ^ letter) * 16777619);

    private void Call(string name, params ReadOnlySpan<double> given)
    {
        StringBuilder text = new StringBuilder(name).Append('(');
        for (int i = 0; i < given.Length; i++)
        {
            text.Append(i == 0 ? "" : ", ").Append(Near(given[i]));
        }

        Say(text.Append(')').ToString());
    }

    private static string Name(Picture picture)
    {
        if (picture is Photo photo)
        {
            return "picture " + photo.Source;
        }

        WritingCanvas pen = (WritingCanvas)((Surface)picture).Pen();
        return "canvas " + Near(picture.Width) + "x" + Near(picture.Height) + " " + pen._sum.ToString("x");
    }

    // The canvas of the tests does not forget its settings when it is given a size
    protected internal override void Renew() { }
    protected override void Resized() { }
    protected override void Changed(string name, string value) => Say(name + " = " + value);
    protected override void Changed(string name, double value) => Say(name + " = " + Near(value));
    protected override void Changed(string name, bool value) => Say(name + " = " + (value ? "true" : "false"));

    public override void Save()
    {
        base.Save();
        Say("save");
    }

    public override void Restore()
    {
        base.Restore();
        Say("restore");
    }

    public override double Ratio() => 1;
    public override void Translate(double x, double y) => Call("translate", x, y);
    public override void Rotate(double angle) => Call("rotate", angle);
    public override void Scale(double x, double y) => Call("scale", x, y);
    public override void SetTransform(double a, double b, double c, double d, double e, double f) => Call("setTransform", a, b, c, d, e, f);

    public override void SetLineDash(Rows<double> dash)
    {
        string[] all = new string[dash.Count];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = Near(dash[i]);
        }

        Say("setLineDash([" + string.Join(",", all) + "])");
    }

    public override void ClearRect(double x, double y, double width, double height) => Call("clearRect", x, y, width, height);
    public override void FillRect(double x, double y, double width, double height) => Call("fillRect", x, y, width, height);
    public override void StrokeRect(double x, double y, double width, double height) => Call("strokeRect", x, y, width, height);
    public override void BeginPath() => Call("beginPath");
    public override void ClosePath() => Call("closePath");
    public override void MoveTo(double x, double y) => Call("moveTo", x, y);
    public override void LineTo(double x, double y) => Call("lineTo", x, y);
    public override void Arc(double x, double y, double radius, double from, double to) => Call("arc", x, y, radius, from, to);
    public override void ArcBack(double x, double y, double radius, double from, double to, bool back) =>
        Say("arc(" + Near(x) + ", " + Near(y) + ", " + Near(radius) + ", " + Near(from) + ", " + Near(to) + ", " + (back ? "true" : "false") + ")");
    public override void ArcTo(double x1, double y1, double x2, double y2, double radius) => Call("arcTo", x1, y1, x2, y2, radius);
    public override void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double from, double to) => Call("ellipse", x, y, radiusX, radiusY, rotation, from, to);
    public override void Rect(double x, double y, double width, double height) => Call("rect", x, y, width, height);
    public override void RoundRect(double x, double y, double width, double height, double radius) => Call("roundRect", x, y, width, height, radius);
    public override void QuadraticCurveTo(double cx, double cy, double x, double y) => Call("quadraticCurveTo", cx, cy, x, y);
    public override void Fill() => Call("fill");
    public override void FillBy(string rule) => Say("fill(" + rule + ")");
    public override void Stroke() => Call("stroke");
    public override void Clip() => Call("clip");
    public override void ClipBy(string rule) => Say("clip(" + rule + ")");
    public override void FillText(string text, double x, double y) => Say("fillText(" + text + ", " + Near(x) + ", " + Near(y) + ")");
    public override void StrokeText(string text, double x, double y) => Say("strokeText(" + text + ", " + Near(x) + ", " + Near(y) + ")");

    public override Measure MeasureText(string text)
    {
        double size = 10;
        int end = Font.IndexOf("px", StringComparison.Ordinal), start = end;
        while (start > 0 && (char.IsAsciiDigit(Font[start - 1]) || Font[start - 1] == '.'))
        {
            start--;
        }

        if (end > start)
        {
            size = double.Parse(Font.AsSpan(start, end - start), CultureInfo.InvariantCulture);
        }

        return new Measure(Js.Letters(text).Count * size * 0.55);
    }

    public override void DrawAt(Picture picture, double x, double y) => Say("drawImage(" + Name(picture) + ", " + Near(x) + ", " + Near(y) + ")");
    public override void DrawTo(Picture picture, double x, double y, double width, double height) =>
        Say("drawImage(" + Name(picture) + ", " + Near(x) + ", " + Near(y) + ", " + Near(width) + ", " + Near(height) + ")");
    public override void DrawImage(Picture picture, double sx, double sy, double sw, double sh, double x, double y, double width, double height) =>
        Say("drawImage(" + Name(picture) + ", " + Near(sx) + ", " + Near(sy) + ", " + Near(sw) + ", " + Near(sh) + ", " + Near(x) + ", " + Near(y) + ", " + Near(width) + ", " + Near(height) + ")");

    public override void PutImageData(Pixels pixels, double x, double y)
    {
        uint sum = 2166136261;
        for (int i = 0; i < pixels.Data.Count; i++)
        {
            foreach (char letter in (i == 0 ? "" : ",") + Js.Text(pixels.Data[i]))
            {
                sum = unchecked((sum ^ letter) * 16777619);
            }
        }

        Say("putImageData(pixels " + pixels.Width + "x" + pixels.Height + " " + sum.ToString("x") + ", " + Near(x) + ", " + Near(y) + ")");
    }

    public override Pixels GetImageData(double x, double y, double width, double height) => throw new NotSupportedException();
}

/// <summary>Gives each surface a canvas that writes. A picture is there when the test says so.</summary>
public sealed class WritingArtist : IArtist
{
    public readonly List<Photo> Coming = new List<Photo>();

    public Canvas PenFor(Surface surface) => new WritingCanvas(surface);
    public void Develop(Photo photo, byte[] png) => Coming.Add(photo);
}
