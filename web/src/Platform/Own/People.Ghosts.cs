using System;
using Transpose;

namespace Village;

public static partial class Ghosts
{
    /// <summary>A number known to be there: `.Value` would cost a call.</summary>
    [Template("{x}")] private static extern double Sure(double? x);
}
