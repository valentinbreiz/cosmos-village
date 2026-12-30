using System;
using Transpose;

namespace Village;

internal static partial class Raw
{
    [Template("Math.hypot({x}, {y}, {z})")] internal static extern double Hypot(double x, double y, double z);
    [Template("Math.sign({x})")] internal static extern double Sign(double x);
    [Template("(({x}) ** 2)")] internal static extern double Squared(double x);
    /// <summary>The letter at that place, as a text.</summary>
    [Template("{text}[{index}]")] internal static extern string LetterAt(string text, int index);
    [Template("{text}.includes({part})")] internal static extern bool Holds(string text, string part);
    /// <summary>The first `what` alone becomes `by`.</summary>
    [Template("{text}.replace({what}, {by})")] internal static extern string Put(string text, string what, string by);
    /// <summary>The order of JavaScript, letter by letter.</summary>
    [Template("({a} < {b})")] internal static extern bool Before(string a, string b);
    /// <summary>Whether a field is there at all: null is not undefined here.</summary>
    [Template("({x} !== undefined)")] internal static extern bool IsSaid(object? x);
    /// <summary>A plain object with the fields of both, those of `b` over those of `a`.</summary>
    [Template("({ ...{a}, ...{b} })")] internal static extern object Both(object? a, object? b);
    [Template("({})")] internal static extern object Nothing();
    /// <summary>What is known to be there. Not `item!`: Transpose writes that ! in the JavaScript, which is an error there.</summary>
    [Template("{item}")] internal static extern T Sure<T>(T? item) where T : class;
    [Template("{item}")] internal static extern T Sure<T>(T? item) where T : struct;
}
