using System;
using Transpose;

namespace Village;

public static partial class Sky
{
    [Template("Number.isFinite({x})")] private static extern bool IsFinite(double x);
}
