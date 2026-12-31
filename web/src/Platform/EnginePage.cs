using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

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

/// <summary>A ResizeObserver or an IntersectionObserver.</summary>
[External, Name("Object")]
internal sealed class Watcher
{
    private extern Watcher();
    [Name("observe")] public extern void Observe(object element);
    [Name("unobserve")] public extern void Unobserve(object element);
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

    /// <summary>Whether whoever is there asked for less movement. It is asked once and stays right: `Matches` follows their system.</summary>
    [Template("(typeof matchMedia === \"function\" ? matchMedia(\"(prefers-reduced-motion: reduce)\") : { matches: false })")]
    public static extern WorldQuery LessMovement();

    /// <summary>The definitions of a tileset. The page is where engine/village.js has "../": the site's own directory.</summary>
    [Template("fetch(new URL(\"tilesets/\" + encodeURIComponent({key}) + \".json\", document.baseURI), { cache: \"no-cache\" })")]
    public static extern es5.Promise<Reply> FetchTileset(string key);
    /// <summary>The whole address of something the scene or a tileset names from that directory.</summary>
    [Template("new URL({address}, document.baseURI).href")] public static extern string AddressOf(string address);
}

/// <summary>A key, down or up: KeyboardEvent.</summary>
[External, Name("KeyboardEvent")]
public sealed class KeyEvent
{
    private extern KeyEvent();
    [Name("key")] public extern string Key { get; }
    [Name("code")] public extern string Code { get; }
    [Name("shiftKey")] public extern bool ShiftKey { get; }
    [Name("target")] public extern object? Target { get; }
    [Name("preventDefault")] public extern void PreventDefault();
}

/// <summary>A mouse or a finger: PointerEvent, of which a click is one too.</summary>
[External, Name("PointerEvent")]
public sealed class PointerEvent
{
    private extern PointerEvent();
    [Name("type")] public extern string Type { get; }
    [Name("clientX")] public extern double ClientX { get; }
    [Name("clientY")] public extern double ClientY { get; }
    [Name("button")] public extern double Button { get; }
    [Name("pointerId")] public extern double PointerId { get; }
    /// <summary>"mouse", "pen" or "touch".</summary>
    [Name("pointerType")] public extern string PointerType { get; }
    [Name("shiftKey")] public extern bool ShiftKey { get; }
    [Name("preventDefault")] public extern void PreventDefault();
}

/// <summary>The wheel of a mouse: WheelEvent.</summary>
[External, Name("WheelEvent")]
public sealed class WheelEvent
{
    private extern WheelEvent();
    [Name("deltaY")] public extern double DeltaY { get; }
    /// <summary>1 when it counts in lines.</summary>
    [Name("deltaMode")] public extern double DeltaMode { get; }
    [Name("preventDefault")] public extern void PreventDefault();
}

/// <summary>A question asked to the page about the screen: MediaQueryList.</summary>
[External, Name("Object")]
internal sealed class WorldQuery
{
    private extern WorldQuery();
    [Name("matches")] public extern bool Matches { get; }
}

public static partial class Tiles
{
    [Template("({element} instanceof HTMLElement)")] private static extern bool IsElement(object? element);

    /// <summary>Whether one writes in that: the keys are then not for the game.</summary>
    public static bool IsTextInput(object? element)
    {
        if (!IsElement(element))
        {
            return false;
        }

        Dom.HTMLElement there = Js.As<Dom.HTMLElement>(element);
        string tag = there.tagName.ToLower();
        return tag == "input" || tag == "textarea" || tag == "select" || there.isContentEditable;
    }
}
