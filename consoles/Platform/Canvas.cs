using System;
using System.Collections.Generic;

namespace Village;

/// <summary>Anything a canvas can draw: an image, a surface.</summary>
public abstract class Picture
{
    protected double WideOf, HighOf;
    public double Width => WideOf;
    public double Height => HighOf;
    /// <summary>What the artist keeps of it: its pixels, its texture.</summary>
    public object? Backing;
}

/// <summary>A picture of a file.</summary>
public sealed class Photo : Picture
{
    private static int s_many;
    /// <summary>The pictures that are in no file of the game (out of a package, or of the network), by the name they were given.</summary>
    internal static readonly Table<string, byte[]> Unpacked = new Table<string, byte[]>();
    private Action? _whenLoaded, _whenLost;
    /// <summary>The how manieth it is: they are asked for in that order.</summary>
    public readonly int Turn = ++s_many;
    /// <summary>Where it is from.</summary>
    public string Source = "";
    public double NaturalWidth => WideOf;
    public double NaturalHeight => HighOf;

    /// <summary>It is there now, that large.</summary>
    public void Came(double width, double height)
    {
        WideOf = width;
        HighOf = height;
        _whenLoaded?.Invoke();
    }

    public void Lost() => _whenLost?.Invoke();
    public void WhenLoaded(Action then) => _whenLoaded = then;
    public void WhenLost(Action then) => _whenLost = then;
    public void AskUnnamed() { }

    public async void Load(string source)
    {
        Source = source;
        byte[]? png = Unpacked.Get(source) ?? await Stage.Files(source);
        // Never in the turn it was asked in, as from a network
        Stage.Soon(() =>
        {
            if (png == null)
            {
                Lost();
                return;
            }

            Stage.Artist.Develop(this, png);
        });
    }
}

/// <summary>A canvas, the one of the screen or one beside it.</summary>
public sealed class Surface : Picture
{
    private Canvas? _pen;

    public Surface(double width, double height)
    {
        WideOf = width;
        HighOf = height;
    }

    /// <summary>Set, even to what it was: all that was drawn is gone, and the pen is as new.</summary>
    public new double Width
    {
        get => WideOf;
        set
        {
            WideOf = value;
            _pen?.Renew();
        }
    }

    public new double Height
    {
        get => HighOf;
        set
        {
            HighOf = value;
            _pen?.Renew();
        }
    }

    public Canvas Pen() => _pen ??= Stage.Artist.PenFor(this);

    public static Surface Make(double width, double height) => new Surface(width, height);
    public static bool HasOffscreen() => true;
    public static Surface Offscreen(double width, double height) => new Surface(width, height);
}

/// <summary>The width of a text.</summary>
public sealed class Measure
{
    public double Width { get; }
    public Measure(double width) { Width = width; }
}

/// <summary>Pixels one writes by hand: red, green, blue and how much of it, a byte each.</summary>
public sealed class Pixels
{
    public int Width { get; }
    public int Height { get; }
    public Bytes Data { get; }

    public Pixels(int width, int height)
    {
        Width = width;
        Height = height;
        Data = new Bytes(width * height * 4);
    }
}

/// <summary>
/// What one draws with, under the words of the browser's canvas. This half keeps
/// how it is set, save and restore included; what draws is of who inherits it.
/// </summary>
public abstract class Canvas
{
    /// <summary>How it is set: all that save() keeps.</summary>
    public struct Settings
    {
        public string FillStyle, StrokeStyle, LineJoin, LineCap, GlobalCompositeOperation, ImageSmoothingQuality, Font, TextAlign, TextBaseline;
        public double LineWidth, GlobalAlpha;
        public bool ImageSmoothingEnabled;
        /// <summary>Where (x, y) is on the surface: (A x + C y + E, B x + D y + F).</summary>
        public double A, B, C, D, E, F;
        /// <summary>Whatever clips it, or null: of who draws.</summary>
        public object? Clip;
        public Rows<double>? Dash;
    }

    private static readonly Settings s_new = new Settings
    {
        FillStyle = "#000000", StrokeStyle = "#000000", LineJoin = "miter", LineCap = "butt", GlobalCompositeOperation = "source-over", ImageSmoothingQuality = "low",
        Font = "10px sans-serif", TextAlign = "start", TextBaseline = "alphabetic", LineWidth = 1, GlobalAlpha = 1, ImageSmoothingEnabled = true, A = 1, D = 1,
    };

    private readonly Stack<Settings> _kept = new Stack<Settings>();
    protected Settings Set = s_new;

    protected Canvas(Surface surface) { Surface = surface; }

    public Surface Surface { get; }

    /// <summary>The surface was given a size: it is empty, and the pen as new.</summary>
    protected internal virtual void Renew()
    {
        _kept.Clear();
        Set = s_new;
        Resized();
    }

    protected abstract void Resized();

    /// <summary>Whether a font is one it can write with.</summary>
    protected virtual bool Takes(string font) => true;

    // What changed of how it is set, for who wants to know
    protected virtual void Changed(string name, string value) { }
    protected virtual void Changed(string name, double value) { }
    protected virtual void Changed(string name, bool value) { }

    private void Put(ref string at, string value, string name)
    {
        if (at != value)
        {
            at = value;
            Changed(name, value);
        }
    }

    private void Put(ref double at, double value, string name)
    {
        if (at != value)
        {
            at = value;
            Changed(name, value);
        }
    }

    public string FillStyle { get => Set.FillStyle; set => Put(ref Set.FillStyle, value, "fillStyle"); }
    public string StrokeStyle { get => Set.StrokeStyle; set => Put(ref Set.StrokeStyle, value, "strokeStyle"); }
    public double LineWidth { get => Set.LineWidth; set => Put(ref Set.LineWidth, value, "lineWidth"); }
    public string LineJoin { get => Set.LineJoin; set => Put(ref Set.LineJoin, value, "lineJoin"); }
    public string LineCap { get => Set.LineCap; set => Put(ref Set.LineCap, value, "lineCap"); }
    public double GlobalAlpha { get => Set.GlobalAlpha; set => Put(ref Set.GlobalAlpha, value, "globalAlpha"); }
    public string GlobalCompositeOperation { get => Set.GlobalCompositeOperation; set => Put(ref Set.GlobalCompositeOperation, value, "globalCompositeOperation"); }
    public string ImageSmoothingQuality { get => Set.ImageSmoothingQuality; set => Put(ref Set.ImageSmoothingQuality, value, "imageSmoothingQuality"); }

    /// <summary>One that is not understood changes nothing, as in a browser.</summary>
    public string Font
    {
        get => Set.Font;
        set
        {
            if (Takes(value))
            {
                Put(ref Set.Font, value, "font");
            }
        }
    }

    public string TextAlign { get => Set.TextAlign; set => Put(ref Set.TextAlign, value, "textAlign"); }
    public string TextBaseline { get => Set.TextBaseline; set => Put(ref Set.TextBaseline, value, "textBaseline"); }

    public bool ImageSmoothingEnabled
    {
        get => Set.ImageSmoothingEnabled;
        set
        {
            if (Set.ImageSmoothingEnabled != value)
            {
                Set.ImageSmoothingEnabled = value;
                Changed("imageSmoothingEnabled", value);
            }
        }
    }

    public virtual void Save() => _kept.Push(Set);

    public virtual void Restore()
    {
        if (_kept.Count > 0)
        {
            Set = _kept.Pop();
        }
    }

    public virtual void Translate(double x, double y)
    {
        Set.E += (Set.A * x) + (Set.C * y);
        Set.F += (Set.B * x) + (Set.D * y);
    }

    public virtual void Rotate(double angle)
    {
        double cos = Math.Cos(angle), sin = Math.Sin(angle);
        (Set.A, Set.B, Set.C, Set.D) = ((Set.A * cos) + (Set.C * sin), (Set.B * cos) + (Set.D * sin), (Set.C * cos) - (Set.A * sin), (Set.D * cos) - (Set.B * sin));
    }

    public virtual void Scale(double x, double y)
    {
        Set.A *= x;
        Set.B *= x;
        Set.C *= y;
        Set.D *= y;
    }

    public virtual void SetTransform(double a, double b, double c, double d, double e, double f)
    {
        Set.A = a;
        Set.B = b;
        Set.C = c;
        Set.D = d;
        Set.E = e;
        Set.F = f;
    }

    public virtual double Ratio() => Set.A != 0 ? Set.A : 1;

    public virtual void SetLineDash(Rows<double> dash) => Set.Dash = dash.Count == 0 ? null : dash;

    public virtual Pixels CreateImageData(double width, double height) => new Pixels((int)width, (int)height);

    public abstract void ClearRect(double x, double y, double width, double height);
    public abstract void FillRect(double x, double y, double width, double height);
    public abstract void StrokeRect(double x, double y, double width, double height);
    public abstract void BeginPath();
    public abstract void ClosePath();
    public abstract void MoveTo(double x, double y);
    public abstract void LineTo(double x, double y);
    public abstract void Arc(double x, double y, double radius, double from, double to);
    public abstract void ArcBack(double x, double y, double radius, double from, double to, bool back);
    public abstract void ArcTo(double x1, double y1, double x2, double y2, double radius);
    public abstract void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double from, double to);
    public abstract void Rect(double x, double y, double width, double height);
    public abstract void RoundRect(double x, double y, double width, double height, double radius);
    public abstract void QuadraticCurveTo(double cx, double cy, double x, double y);
    public abstract void Fill();
    public abstract void FillBy(string rule);
    public abstract void Stroke();
    public abstract void Clip();
    public abstract void ClipBy(string rule);
    public abstract void FillText(string text, double x, double y);
    public abstract void StrokeText(string text, double x, double y);
    public abstract Measure MeasureText(string text);
    public abstract void DrawAt(Picture picture, double x, double y);
    public abstract void DrawTo(Picture picture, double x, double y, double width, double height);
    public abstract void DrawImage(Picture picture, double sx, double sy, double sw, double sh, double x, double y, double width, double height);
    public abstract void PutImageData(Pixels pixels, double x, double y);
    public abstract Pixels GetImageData(double x, double y, double width, double height);
}
