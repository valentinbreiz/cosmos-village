using System;
using Transpose;

namespace Village;

public static partial class Castle
{
    /// <summary>The sum of three, cut to 32 bits: a + b of C# is a call for each + here.</summary>
    [Template("(({a} + {b} + {c}) | 0)")] private static extern int Sum(int a, int b, int c);
    [Template("{data}.set([{r}, {g}, {b}, {a}], {at})")] private static extern void SetPixel(Bytes data, double at, double r, double g, double b, double a);
}
