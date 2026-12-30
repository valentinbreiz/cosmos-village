using System;
using Transpose;

namespace Village;

public static partial class Walls
{
    private static class Own
    {
        [Template("/^[A-Za-z0-9._-]+$/.test({text})")] public static extern bool IsPlainWord(string text);
        [Template("/^\\d+$/.test({text})")] public static extern bool IsDigits(string text);
        /// <summary>As slice of JavaScript: nothing where `from` is past `to`.</summary>
        [Template("{text}.slice({from}, {to})")] public static extern string Slice(string text, int from, int to);
        [Template("{text}.slice({at} + 1)")] public static extern string After(string text, int at);
        [Template("{text}.lastIndexOf(\":\")")] public static extern int LastColon(string text);
    }
}
