using System;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>Where an element is on the page, in its pixels: DOMRect.</summary>
[External, Name("DOMRect")]
internal sealed class Bounds
{
    private extern Bounds();
    [Name("left")] public extern double Left { get; }
    [Name("top")] public extern double Top { get; }
    [Name("bottom")] public extern double Bottom { get; }
    [Name("width")] public extern double Width { get; }
    [Name("height")] public extern double Height { get; }
}

/// <summary>An element beside the canvas that covers the foot of it.</summary>
[External, Name("HTMLElement")]
internal sealed class HudPiece
{
    private extern HudPiece();
    [Name("isConnected")] public extern bool IsConnected { get; }
    [Name("getBoundingClientRect")] public extern Bounds GetBounds();
}

/// <summary>What `getBottomHudInset` found beside the canvas, for as long as it is there.</summary>
internal sealed class BottomHud
{
    public readonly object Host;
    public readonly Rows<HudPiece?> List;
    public BottomHud(object host, Rows<HudPiece?> list) { Host = host; List = list; }
}

/// <summary>A ResizeObserver or an IntersectionObserver.</summary>
[External, Name("Object")]
internal sealed class Watcher
{
    private extern Watcher();
    [Name("observe")] public extern void Observe(Surface canvas);
    [Name("disconnect")] public extern void Disconnect();
}

/// <summary>IntersectionObserverEntry.</summary>
[External, Name("IntersectionObserverEntry")]
internal sealed class Sight
{
    private extern Sight();
    [Name("isIntersecting")] public extern bool IsIntersecting { get; }
}

/// <summary>The answer to a fetch: Response.</summary>
[External, Name("Response")]
internal sealed class Reply
{
    private extern Reply();
    [Name("ok")] public extern bool Ok { get; }
    [Name("json")] public extern es5.Promise<TilesetFile> Json();
}

/// <summary>A file of tilesets/, as JSON.parse gives it.</summary>
[ObjectLiteral]
internal sealed class TilesetFile
{
    [Name("image")] public string? Image;
    [Name("tileSize")] public double TileSize;
    [Name("definitions")] public object? Definitions;
    [Name("terrains")] public object? Terrains;
    [Name("frames")] public object? Frames;
    [Name("sway")] public object? Sway;
    [Name("lamps")] public object? Lamps;
    [Name("panes")] public object? Panes;
}

/// <summary>What the engine asks of the browser that Js.cs has no word for. Each is one JavaScript expression.</summary>
internal static class EnginePage
{
    [Template("document.getElementById({id})")] public static extern Surface CanvasOf(string id);
    [Template("window")] public static extern object Window();
    [Template("document.hidden")] public static extern bool IsHidden();
    [Template("(window.devicePixelRatio || 1)")] public static extern double PixelRatio();

    [Template("{target}.addEventListener({type}, {then})")] public static extern void Listen(object target, string type, object then);
    [Template("{target}.addEventListener({type}, {then}, { passive: {passive} })")] public static extern void ListenAs(object target, string type, object then, bool passive);
    [Template("{target}.removeEventListener({type}, {then})")] public static extern void Unlisten(object target, string type, object then);
    [Template("requestAnimationFrame({then})")] public static extern double NextFrame(Action<double> then);
    [Template("cancelAnimationFrame({id})")] public static extern void ForgetFrame(double id);

    [Template("(typeof ResizeObserver !== \"undefined\")")] public static extern bool CanWatchSize();
    [Template("new ResizeObserver({then})")] public static extern Watcher WatchSize(Action then);
    [Template("(typeof IntersectionObserver !== \"undefined\")")] public static extern bool CanWatchSight();
    [Template("new IntersectionObserver({then})")] public static extern Watcher WatchSight(Action<Rows<Sight>> then);

    [Template("{canvas}.getBoundingClientRect()")] public static extern Bounds BoundsOf(Surface canvas);
    [Template("({canvas}.isConnected && {canvas}.offsetParent !== null)")] public static extern bool IsShown(Surface canvas);
    [Template("{canvas}.classList.toggle({name}, {on})")] public static extern void Toggle(Surface canvas, string name, bool on);
    [Template("{canvas}.focus({ preventScroll: true })")] public static extern void Focus(Surface canvas);
    [Template("{canvas}.setPointerCapture?.({id})")] public static extern void Capture(Surface canvas, double id);
    [Template("{canvas}.releasePointerCapture?.({id})")] public static extern void Release(Surface canvas, double id);
    [Template("{canvas}.parentElement")] public static extern object? ParentOf(Surface canvas);
    [Template("{host}.querySelector({selector})")] public static extern HudPiece? Find(object host, string selector);

    /// <summary>The definitions of a tileset. The page is where engine/village.js has "../": the site's own directory.</summary>
    [Template("fetch(new URL(\"tilesets/\" + encodeURIComponent({key}) + \".json\", document.baseURI), { cache: \"no-cache\" })")]
    public static extern es5.Promise<Reply> FetchTileset(string key);
    /// <summary>The whole address of something the scene or a tileset names from that directory.</summary>
    [Template("new URL({address}, document.baseURI).href")] public static extern string AddressOf(string address);

    [Template("{text}.toLowerCase()")] public static extern string Lower(string text);
    /// <summary>A number, or that one when it is 0 or none: Number(x) || otherwise.</summary>
    [Template("(Number({x}) || {otherwise})")] public static extern double NumberOr(double x, double otherwise);
}
