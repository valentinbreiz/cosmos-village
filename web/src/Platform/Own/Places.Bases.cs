using System;
using Transpose;

namespace Village;

public static partial class Bases
{
    private static class Own
    {
        [Template("(typeof {value} === \"number\" && Number.isInteger({value} * 4))")] public static extern bool IsByQuarters(object? value);
    }
}
