using System;
using System.Collections.Generic;

namespace Village;

/// <summary>
/// The canvas of one surface, drawn by the artist. Here how it is set, its
/// rectangles and its pictures; paths, letters and pixels are in the other files.
/// </summary>
internal sealed partial class SdlCanvas : Canvas
{
    private readonly SdlArtist _artist;
    private readonly Brush _brush;
    private readonly Print _print;

    // The last value of each that was understood: another changes nothing, as in a browser
    private string _fillStyle, _strokeStyle, _way, _join, _cap;
    private double _width, _alpha;

    /// <summary>What the texts above were read as, for as long as they are the same.</summary>
    private uint _fill, _stroke;
    private Blend _blend;
    private Face? _face;
    private string _faceOf = "";

    /// <summary>The clips in use, the later ones made of the earlier: those of a state one has left are taken again.</summary>
    private readonly List<ClipShape> _clips = new List<ClipShape>();

    public SdlCanvas(SdlArtist artist, Surface surface) : base(surface)
    {
        _artist = artist;
        _brush = artist.Brush;
        _print = surface.Backing as Print ?? artist.PrintOf(surface, WideOf(surface), HighOf(surface));
        (_fillStyle, _strokeStyle, _way, _join, _cap, _width, _alpha) = (Set.FillStyle, Set.StrokeStyle, Set.GlobalCompositeOperation, Set.LineJoin, Set.LineCap, Set.LineWidth, Set.GlobalAlpha);
        Understand();
    }

    private static int WideOf(Surface surface) => Whole(surface.Width);
    private static int HighOf(Surface surface) => Whole(surface.Height);
    private static int Whole(double size) => size > 0 && size < 32768 ? (int)size : 0;

    // --- how it is set ---

    protected override void Resized()
    {
        // Its plate stays: the same size comes again at every change of the window. But for one of no size, which is how a
        // surface is given back at once: its memory would wait for a collection, and a 3DS has none to wait with
        _print.IsBlank = true;
        if (WideOf(Surface) == 0 || HighOf(Surface) == 0)
        {
            _artist.Empty(_print);
        }

        _artist.DrawOutReaders(_print);
        _path.Clear();
        Understand();
    }

    protected override bool Takes(string font) => _artist.Letters.FaceOf(font) != null;

    protected override void Changed(string name, string value)
    {
        switch (name)
        {
            case "fillStyle":
                if (!Colours.Read(value, out uint fill))
                {
                    Set.FillStyle = _fillStyle;
                    return;
                }

                (_fillStyle, _fill) = (value, fill);
                break;
            case "strokeStyle":
                if (!Colours.Read(value, out uint stroke))
                {
                    Set.StrokeStyle = _strokeStyle;
                    return;
                }

                (_strokeStyle, _stroke) = (value, stroke);
                break;
            case "globalCompositeOperation":
                if (!Blends.Read(value, out Blend blend))
                {
                    Set.GlobalCompositeOperation = _way;
                    return;
                }

                (_way, _blend) = (value, blend);
                break;
            case "lineJoin":
                _join = Set.LineJoin = value is "miter" or "round" or "bevel" ? value : _join;
                break;
            case "lineCap":
                _cap = Set.LineCap = value is "butt" or "round" or "square" ? value : _cap;
                break;
        }
    }

    protected override void Changed(string name, double value)
    {
        if (name == "globalAlpha")
        {
            _alpha = Set.GlobalAlpha = value is >= 0 and <= 1 ? value : _alpha;
        }
        else if (name == "lineWidth")
        {
            _width = Set.LineWidth = value > 0 && double.IsFinite(value) ? value : _width;
        }
    }

    public override void Restore()
    {
        base.Restore();
        Understand();
    }

    /// <summary>Reads again what changed all at once.</summary>
    private void Understand()
    {
        if (!ReferenceEquals(_fillStyle, Set.FillStyle))
        {
            _fillStyle = Set.FillStyle;
            Colours.Read(_fillStyle, out _fill);
        }

        if (!ReferenceEquals(_strokeStyle, Set.StrokeStyle))
        {
            _strokeStyle = Set.StrokeStyle;
            Colours.Read(_strokeStyle, out _stroke);
        }

        if (!ReferenceEquals(_way, Set.GlobalCompositeOperation))
        {
            _way = Set.GlobalCompositeOperation;
            Blends.Read(_way, out _blend);
        }

        (_join, _cap, _width, _alpha) = (Set.LineJoin, Set.LineCap, Set.LineWidth, Set.GlobalAlpha);
        if (_stroke == 0 && _fill == 0)
        {
            Colours.Read(_fillStyle, out _fill);
            Colours.Read(_strokeStyle, out _stroke);
        }
    }

    // --- before each drawing ---

    /// <summary>Whether there is anything to draw on: it is made the first time.</summary>
    private bool Ready()
    {
        if (_print.IsBlank)
        {
            int width = WideOf(Surface), height = HighOf(Surface);
            if (width == 0 || height == 0)
            {
                return false;
            }

            _artist.Prepare(_print, width, height, Surface == Stage.Screen);
        }

        if (_print.Store != null)
        {
            _artist.Paint(_print);
        }

        return true;
    }

    /// <summary>What a large surface is told as, where little is kept, as long as this can be told: no turn, no clip, no blend.</summary>
    private Recipe? Told()
    {
        if (!Textures.KeepsLittle || (_print.Store == null && !_print.IsBlank) || !IsUpright || Set.Clip != null || _blend != Blend.Over)
        {
            return null;
        }

        if (_print.IsBlank)
        {
            int width = WideOf(Surface), height = HighOf(Surface);
            if (width == 0 || height == 0)
            {
                return null;
            }

            _artist.Prepare(_print, width, height, Surface == Stage.Screen);
        }

        return _print.Store as Recipe;
    }

    private bool Dip(uint colour) => Ready() && _brush.On(_print, _blend, Set.Clip as ClipShape) && _brush.Dip(colour, Set.GlobalAlpha);

    private bool IsUpright => Set.B == 0 && Set.C == 0;

    private double AtX(double x, double y) => (Set.A * x) + (Set.C * y) + Set.E;
    private double AtY(double x, double y) => (Set.B * x) + (Set.D * y) + Set.F;

    private static bool IsNumber(double a, double b, double c, double d) => double.IsFinite(a + b + c + d);

    // --- rectangles ---

    public override void ClearRect(double x, double y, double width, double height)
    {
        if (!IsNumber(x, y, width, height) || _print.IsBlank || !Ready() || !_brush.On(_print, Blend.KeepOut, Set.Clip as ClipShape))
        {
            return;
        }

        _brush.Dip(0xff000000, 1);
        if (!IsUpright)
        {
            Box(x, y, width, height);
            return;
        }

        // Whole pixels only, as Skia clears
        double x0 = (Set.A * x) + Set.E, x1 = (Set.A * (x + width)) + Set.E, y0 = (Set.D * y) + Set.F, y1 = (Set.D * (y + height)) + Set.F;
        _brush.Rect(Math.Floor(Math.Min(x0, x1) + 0.5), Math.Floor(Math.Min(y0, y1) + 0.5), Math.Floor(Math.Max(x0, x1) + 0.5), Math.Floor(Math.Max(y0, y1) + 0.5));
    }

    public override void FillRect(double x, double y, double width, double height)
    {
        if (!IsNumber(x, y, width, height))
        {
            return;
        }

        // Rain is hundreds of them a frame: small, and on top of what is there
        if (_blend == Blend.Over && IsUpright && Set.Clip == null && !_print.IsBlank && _print.Store == null)
        {
            double left = (Set.A * x) + Set.E, right = left + (Set.A * width), top = (Set.D * y) + Set.F, bottom = top + (Set.D * height);
            if (Math.Max(left, right) < -1 || Math.Max(top, bottom) < -1 || Math.Min(left, right) > _print.Width + 1 || Math.Min(top, bottom) > _print.Height + 1)
            {
                return;
            }
        }

        if (Told() is Recipe recipe)
        {
            double x0 = AtX(x, y), y0 = AtY(x, y), x1 = AtX(x + width, y + height), y1 = AtY(x + width, y + height);
            if (recipe.Rectangle(Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0), Math.Abs(y1 - y0), _fill, Set.GlobalAlpha))
            {
                return;
            }
        }

        if (_blend is Blend.Colour or Blend.SoftLight)
        {
            BlendRect(x, y, width, height);
        }
        else if (Dip(_fill))
        {
            Box(x, y, width, height);
        }
    }

    private void Box(double x, double y, double width, double height)
    {
        if (IsUpright)
        {
            double x0 = (Set.A * x) + Set.E, x1 = (Set.A * (x + width)) + Set.E, y0 = (Set.D * y) + Set.F, y1 = (Set.D * (y + height)) + Set.F;
            _brush.Rect(Math.Min(x0, x1), Math.Min(y0, y1), Math.Max(x0, x1), Math.Max(y0, y1));
            return;
        }

        _shape.Clear();
        Trace(_shape, x, y, width, height);
        _brush.Fill(_shape, false);
    }

    private void Trace(Outline to, double x, double y, double width, double height)
    {
        to.MoveTo(AtX(x, y), AtY(x, y));
        to.LineTo(AtX(x + width, y), AtY(x + width, y));
        to.LineTo(AtX(x + width, y + height), AtY(x + width, y + height));
        to.LineTo(AtX(x, y + height), AtY(x, y + height));
        to.Close();
    }

    public override void StrokeRect(double x, double y, double width, double height)
    {
        if (!IsNumber(x, y, width, height) || !Dip(_stroke))
        {
            return;
        }

        // The outlines of all the parcels are asked for, and hardly one is on the screen
        double half = Set.LineWidth / 2;
        if (IsUpright && Set.Dash == null && Set.LineJoin == "miter" && width != 0 && height != 0)
        {
            double x0 = AtX(x, y), y0 = AtY(x, y), x1 = AtX(x + width, y + height), y1 = AtY(x + width, y + height);
            _brush.Frame(Math.Min(x0, x1), Math.Min(y0, y1), Math.Max(x0, x1), Math.Max(y0, y1), half * Math.Abs(Set.A), half * Math.Abs(Set.D));
            return;
        }

        _shape.Clear();
        Trace(_shape, x, y, width, height);
        Line(_shape);
    }

    // --- pictures ---

    public override void DrawAt(Picture picture, double x, double y) => DrawImage(picture, 0, 0, picture.Width, picture.Height, x, y, picture.Width, picture.Height);

    public override void DrawTo(Picture picture, double x, double y, double width, double height) => DrawImage(picture, 0, 0, picture.Width, picture.Height, x, y, width, height);

    public override void DrawImage(Picture picture, double sx, double sy, double sw, double sh, double x, double y, double width, double height)
    {
        Print? from = picture.Backing as Print;
        if (from == null || from.IsBlank || !IsNumber(sx, sy, sw, sh) || !IsNumber(x, y, width, height) || sw == 0 || sh == 0)
        {
            // Nothing there: some blends empty the canvas all the same
            if (from != null || picture is Surface)
            {
                DrawNothing();
            }

            return;
        }

        // A size under zero goes the other way from its corner, the picture is not turned over
        (sx, sw) = sw < 0 ? (sx + sw, -sw) : (sx, sw);
        (sy, sh) = sh < 0 ? (sy + sh, -sh) : (sy, sh);
        (x, width) = width < 0 ? (x + width, -width) : (x, width);
        (y, height) = height < 0 ? (y + height, -height) : (y, height);
        double across = width / sw, down = height / sh, left = Math.Max(0, sx), top = Math.Max(0, sy), right = Math.Min(from.Width, sx + sw), bottom = Math.Min(from.Height, sy + sh);
        if (left >= right || top >= bottom || across == 0 || down == 0)
        {
            return;
        }

        if (from.Store != null && Set.A > 0 && Set.D > 0 && Told() is Recipe recipe)
        {
            double wide = Set.A * across, high = Set.D * down, toX = AtX(x + ((left - sx) * across), 0), toY = AtY(0, y + ((top - sy) * down));
            if (recipe.Takes(from, left, top, toX, toY, wide, high, Set.GlobalAlpha) && recipe.Picture(from, left, top, right - left, bottom - top, toX, toY, wide, high, Set.ImageSmoothingEnabled, Set.GlobalAlpha))
            {
                return;
            }
        }

        if (!Ready())
        {
            return;
        }

        from = Apart(from);
        if (!_brush.On(_print, _blend is Blend.Colour or Blend.SoftLight ? Blend.Over : _blend, Set.Clip as ClipShape) || (Set.GlobalAlpha <= 0 && !Blends.IsWhole(_blend)))
        {
            return;
        }

        // From a place in the picture to a pixel: moved to the corner, scaled, then the transform of the canvas
        double e = x - (sx * across), f = y - (sy * down);
        _brush.Picture(from, left, top, right - left, bottom - top, Set.A * across, Set.B * across, Set.C * down, Set.D * down, AtX(e, f), AtY(e, f), Set.ImageSmoothingEnabled, Set.ImageSmoothingQuality != "low", Set.GlobalAlpha);
    }

    private void DrawNothing()
    {
        if (Blends.IsWhole(_blend) && Ready() && _brush.On(_print, Blend.KeepOut, Set.Clip as ClipShape) && _brush.Dip(0xff000000, 1))
        {
            _brush.Rect(0, 0, _print.Width, _print.Height);
        }
    }

    private Print? _copy;

    /// <summary>
    /// No texture is read while it is drawn on. A surface drawn from another of
    /// its page leaves the page, for good; one drawn from itself is copied first.
    /// </summary>
    private Print Apart(Print from)
    {
        if (from != _print)
        {
            if (from.Page != null && _print.Page == from.Page)
            {
                _artist.MoveOut(_print);
            }

            return from;
        }

        if (_copy == null || _copy.Width != from.Width || _copy.Height != from.Height)
        {
            if (_copy != null)
            {
                _artist.Empty(_copy);
            }

            _copy = new Print(from.Width, from.Height);
        }

        if (from.Page != null)
        {
            _artist.MoveOut(from);
        }

        if (_copy.Parts.Length == 0)
        {
            _copy.Cut(_artist, true);
        }

        _copy.IsBlank = false;
        _copy.IsOpaque = false;
        _brush.On(_copy, Blend.Copy, null);
        _brush.Picture(from, 0, 0, from.Width, from.Height, 1, 0, 0, 1, 0, 0, false, false, 1);
        return _copy;
    }
}
