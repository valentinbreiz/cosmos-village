using System;
using Transpose;

namespace Village;

public static partial class Parcels
{
    private static class Own
    {
        [Template("{text}.trimEnd()")] public static extern string TrimEnd(string text);
    }
}
