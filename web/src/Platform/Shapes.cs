using System;
using Transpose;

namespace Village;

// The small shapes that are made thousands of times a second: each version makes them the way that costs it least.

public partial class Spot
{
    /// <summary>A new one, written { x, y } in place: `new Spot { ... }` makes a function each time.</summary>
    [Template("({ x: {x}, y: {y} })")] public static extern Spot Of(double x, double y);
}

public partial class Box
{
    [Template("({ x: {x}, y: {y}, width: {width}, height: {height} })")] public static extern Box Of(double x, double y, double width, double height);
}

public static partial class Weather
{
    private sealed partial class Lit
    {
        /// <summary>A piece of a map, as it is.</summary>
        [Template("{piece}")] public static extern Lit On(Piece piece);
        [Template("({ definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height} })")]
        public static extern Lit Of(string key, double x, double y, double width, double height);
    }
}
