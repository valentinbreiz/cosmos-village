using System;
using Transpose;

namespace Village;

public static partial class Items
{
    /// <summary>A default parameter of JavaScript: a null the server says is no missing one.</summary>
    [Template("({high} === undefined ? {otherwise} : {high})")] private static extern double HighOf(double? high, double otherwise);
}
