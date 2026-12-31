using System;
using Transpose;

namespace Village;

/// <summary>Anything a canvas can draw: an image, a surface.</summary>
[External, Name("Object")]
public class Picture
{
    protected extern Picture();
    [Name("width")] public extern double Width { get; }
    [Name("height")] public extern double Height { get; }
}

/// <summary>An image of the network: HTMLImageElement.</summary>
[External, Name("HTMLImageElement")]
public class Photo : Picture
{
    [Template("new Image()")] public extern Photo();
    [Name("naturalWidth")] public extern double NaturalWidth { get; }
    [Name("naturalHeight")] public extern double NaturalHeight { get; }
    [Template("({this}.onload = {then})")] public extern void WhenLoaded(Action then);
    [Template("({this}.onerror = {then})")] public extern void WhenLost(Action then);
    /// <summary>Whoever has the picture is not told where it is asked from.</summary>
    [Template("({this}.referrerPolicy = \"no-referrer\")")] public extern void AskUnnamed();
    [Template("({this}.src = {source})")] public extern void Load(string source);
}

/// <summary>A canvas, on the page or off it: HTMLCanvasElement.</summary>
[External, Name("HTMLCanvasElement")]
public sealed class Surface : Picture
{
    private extern Surface();
    [Name("width")] public new extern double Width { get; set; }
    [Name("height")] public new extern double Height { get; set; }
    /// <summary>What one draws on it with. The same one each time.</summary>
    [Template("{this}.getContext(\"2d\")")] public extern Canvas Pen();
    /// <summary>A new one, as an element of the page.</summary>
    [Template("Object.assign(document.createElement(\"canvas\"), { width: {width}, height: {height} })")]
    public static extern Surface Make(double width, double height);
    /// <summary>Whether there are canvases off the page here.</summary>
    [Template("(typeof OffscreenCanvas !== \"undefined\")")] public static extern bool HasOffscreen();
    /// <summary>A new one, off the page, by the way that costs least where there is one. Its sizes are read twice: give it plain values.</summary>
    [Template("(typeof OffscreenCanvas !== \"undefined\" ? new OffscreenCanvas({width}, {height}) : Object.assign(document.createElement(\"canvas\"), { width: {width}, height: {height} }))")]
    public static extern Surface Offscreen(double width, double height);
}

/// <summary>The width of a text: TextMetrics.</summary>
[External, Name("TextMetrics")]
public sealed class Measure
{
    private extern Measure();
    [Name("width")] public extern double Width { get; }
}

/// <summary>Pixels one writes by hand: ImageData.</summary>
[External, Name("ImageData")]
public sealed class Pixels
{
    private extern Pixels();
    [Name("width")] public extern int Width { get; }
    [Name("height")] public extern int Height { get; }
    [Name("data")] public extern Bytes Data { get; }
}

/// <summary>What one draws with: CanvasRenderingContext2D, under its own words. A console gives the same class over SDL.</summary>
[External, Name("CanvasRenderingContext2D")]
public sealed class Canvas
{
    private extern Canvas();
    [Name("canvas")] public extern Surface Surface { get; }
    /// <summary>A colour as CSS writes it.</summary>
    [Name("fillStyle")] public extern string FillStyle { get; set; }
    [Name("strokeStyle")] public extern string StrokeStyle { get; set; }
    [Name("lineWidth")] public extern double LineWidth { get; set; }
    [Name("lineJoin")] public extern string LineJoin { get; set; }
    [Name("lineCap")] public extern string LineCap { get; set; }
    [Name("globalAlpha")] public extern double GlobalAlpha { get; set; }
    [Name("globalCompositeOperation")] public extern string GlobalCompositeOperation { get; set; }
    [Name("imageSmoothingEnabled")] public extern bool ImageSmoothingEnabled { get; set; }
    [Name("imageSmoothingQuality")] public extern string ImageSmoothingQuality { get; set; }
    [Name("font")] public extern string Font { get; set; }
    [Name("textAlign")] public extern string TextAlign { get; set; }
    [Name("textBaseline")] public extern string TextBaseline { get; set; }
    [Name("save")] public extern void Save();
    [Name("restore")] public extern void Restore();
    [Name("translate")] public extern void Translate(double x, double y);
    [Name("rotate")] public extern void Rotate(double angle);
    [Name("scale")] public extern void Scale(double x, double y);
    [Name("setTransform")] public extern void SetTransform(double a, double b, double c, double d, double e, double f);
    /// <summary>How many pixels of the canvas one unit is now: getTransform().a.</summary>
    [Template("({this}.getTransform().a || 1)")] public extern double Ratio();
    [Name("clearRect")] public extern void ClearRect(double x, double y, double width, double height);
    [Name("fillRect")] public extern void FillRect(double x, double y, double width, double height);
    [Name("strokeRect")] public extern void StrokeRect(double x, double y, double width, double height);
    [Name("beginPath")] public extern void BeginPath();
    [Name("closePath")] public extern void ClosePath();
    [Name("moveTo")] public extern void MoveTo(double x, double y);
    [Name("lineTo")] public extern void LineTo(double x, double y);
    [Name("arc")] public extern void Arc(double x, double y, double radius, double from, double to);
    [Template("{this}.arc({x}, {y}, {radius}, {from}, {to}, {back})")] public extern void ArcBack(double x, double y, double radius, double from, double to, bool back);
    [Name("arcTo")] public extern void ArcTo(double x1, double y1, double x2, double y2, double radius);
    [Name("ellipse")] public extern void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double from, double to);
    [Name("rect")] public extern void Rect(double x, double y, double width, double height);
    [Name("roundRect")] public extern void RoundRect(double x, double y, double width, double height, double radius);
    [Name("quadraticCurveTo")] public extern void QuadraticCurveTo(double cx, double cy, double x, double y);
    [Name("fill")] public extern void Fill();
    [Template("{this}.fill({rule})")] public extern void FillBy(string rule);
    [Name("stroke")] public extern void Stroke();
    [Name("clip")] public extern void Clip();
    [Template("{this}.clip({rule})")] public extern void ClipBy(string rule);
    [Name("setLineDash")] public extern void SetLineDash(Rows<double> dash);
    [Name("fillText")] public extern void FillText(string text, double x, double y);
    [Name("strokeText")] public extern void StrokeText(string text, double x, double y);
    [Name("measureText")] public extern Measure MeasureText(string text);
    [Template("{this}.drawImage({picture}, {x}, {y})")] public extern void DrawAt(Picture picture, double x, double y);
    [Template("{this}.drawImage({picture}, {x}, {y}, {width}, {height})")] public extern void DrawTo(Picture picture, double x, double y, double width, double height);
    /// <summary>The part (sx, sy, sw, sh) of a picture, drawn at (x, y) as large as that.</summary>
    [Name("drawImage")] public extern void DrawImage(Picture picture, double sx, double sy, double sw, double sh, double x, double y, double width, double height);
    [Name("createImageData")] public extern Pixels CreateImageData(double width, double height);
    [Name("putImageData")] public extern void PutImageData(Pixels pixels, double x, double y);
    [Name("getImageData")] public extern Pixels GetImageData(double x, double y, double width, double height);
}
