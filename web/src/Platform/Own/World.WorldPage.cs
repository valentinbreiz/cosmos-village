using Transpose;

namespace Village;

/// <summary>What the files of the world ask of the page: whether to hold still.</summary>
internal static class WorldPage
{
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
