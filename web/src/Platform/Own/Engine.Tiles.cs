using System;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

public static partial class Tiles
{
    /// <summary>What only the browser has, one expression each.</summary>
    private static class Own
    {
        [Template("({value} === true || {value} === 1)")] public static extern bool IsYes(object? value);
        [Template("({value} === false || {value} === 0)")] public static extern bool IsNo(object? value);
        /// <summary>What toString gives, or null for what has none.</summary>
        [Template("{value}?.toString?.()")] public static extern string? Said(object? value);
        [Template("{text}.trim().toLowerCase()")] public static extern string Lower(string text);
        /// <summary>Read by a number that is not cut to 32 bits: nothing is there between two places.</summary>
        [Template("{rows}[{at}]")] public static extern T? At<T>(Rows<T> rows, double at);
        [Template("({element} instanceof HTMLElement)")] public static extern bool IsElement(object? element);
        [Template("queueMicrotask({then})")] public static extern void Soon(Action then);
        [Template("({image}.referrerPolicy = \"no-referrer\")")] public static extern void NoReferrer(Photo image);
        [Template("({image}.onload = {then})")] public static extern void OnLoad(Photo image, Action then);
        [Template("({image}.onerror = {then})")] public static extern void OnError(Photo image, Action then);
        [Template("({image}.src = {source})")] public static extern void Load(Photo image, string source);
        /// <summary>`a` comes before `b`, letter by letter, as `<` of JavaScript.</summary>
        [Template("({a} < {b})")] public static extern bool Before(string a, string b);
    }
}

public static partial class Tiles
{
    /// <summary>Whether one writes in that: the keys are then not for the game.</summary>
    public static bool IsTextInput(object? element)
    {
        if (!Own.IsElement(element))
        {
            return false;
        }

        Dom.HTMLElement there = Js.As<Dom.HTMLElement>(element);
        string tag = there.tagName.ToLower();
        return tag == "input" || tag == "textarea" || tag == "select" || there.isContentEditable;
    }
}
