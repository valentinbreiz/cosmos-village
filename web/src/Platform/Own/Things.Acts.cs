using System;
using Transpose;

namespace Village;

public static partial class Acts
{
    private static class Raw
    {
        /// <summary>A letter of a row, or null outside of it, and of no row.</summary>
        [Template("(({row}) ?? \"\")[{x}]")] public static extern string? Letter(string? row, int x);
        /// <summary>The same number, whole or not, for a place of a Rows: undefined when it is not one.</summary>
        [Template("{x}")] public static extern int Place(double x);
    }
}
