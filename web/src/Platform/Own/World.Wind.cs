using System;
using Transpose;

namespace Village;

public static partial class Wind
{
    [Template("Math.sign({x})")] private static extern double Sign(double x);
}
