using Transpose;

namespace Village;

/// <summary>What the files of the world ask of the page: a canvas off it, and whether to hold still.</summary>
internal static class WorldPage
{
    /// <summary>A canvas off the page: an OffscreenCanvas where there is one. Its sizes are read twice: give it plain values.</summary>
    [Template("(typeof OffscreenCanvas !== \"undefined\" ? new OffscreenCanvas({width}, {height}) : Object.assign(document.createElement(\"canvas\"), { width: {width}, height: {height} }))")]
    public static extern Surface Offscreen(double width, double height);

    /// <summary>Whether whoever is there asked for less movement. It is asked once and stays right: `Matches` follows their system.</summary>
    [Template("(typeof matchMedia === \"function\" ? matchMedia(\"(prefers-reduced-motion: reduce)\") : { matches: false })")]
    public static extern WorldQuery LessMovement();

    // For what is there for sure. C#'s own `x!` will not do: Transpose leaves the ! in the JavaScript
    [Template("{item}")] public static extern T There<T>(T? item) where T : class;

    /// <summary>A field of a plain object that is there for sure.</summary>
    [Template("{item}[{key}]")] public static extern T Field<T>(object item, string key);
}

/// <summary>A question asked to the page about the screen: MediaQueryList.</summary>
[External, Name("Object")]
internal sealed class WorldQuery
{
    private extern WorldQuery();
    [Name("matches")] public extern bool Matches { get; }
}

/// <summary>A canvas off the page with what one draws on it with, kept from one picture to the next.</summary>
internal sealed class WorldSheet
{
    public readonly Surface Canvas;
    public readonly Canvas Ctx;

    public WorldSheet(double width, double height)
    {
        Canvas = WorldPage.Offscreen(width, height);
        Ctx = Canvas.Pen();
    }
}
