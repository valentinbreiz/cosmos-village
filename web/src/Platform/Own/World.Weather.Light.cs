using System;
using Transpose;

namespace Village;

public static partial class Weather
{
    [Template("(({x}) ** ({y}))")] private static extern double Power(double x, double y);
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
