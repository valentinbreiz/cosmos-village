using System;
using Transpose;

namespace Village;

public partial class Spot
{
    /// <summary>A new one, written { x, y } in place: `new Spot { ... }` makes a function each time.</summary>
    [Template("({ x: {x}, y: {y} })")] public static extern Spot Of(double x, double y);
}

public partial class Box
{
    [Template("({ x: {x}, y: {y}, width: {width}, height: {height} })")] public static extern Box Of(double x, double y, double width, double height);
}
