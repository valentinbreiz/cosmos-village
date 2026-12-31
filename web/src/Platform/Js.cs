using System;
using Transpose;

namespace Village;

/// <summary>What the C# of the BCL has no fast or no exact form of in a browser. Each is one JavaScript expression.</summary>
public static class Js
{
    /// <summary>The page's clock (ms), as performance.now().</summary>
    [Template("performance.now()")] public static extern double Now();
    /// <summary>The time of day (ms since 1970), as Date.now().</summary>
    [Template("Date.now()")] public static extern double Date();
    /// <summary>From 0 to 1, as Math.random().</summary>
    [Template("Math.random()")] public static extern double Random();
    /// <summary>JavaScript's rounding, halves up. Math.Round of C# rounds halves to even: never use it here.</summary>
    [Template("Math.round({x})")] public static extern double Round(double x);
    [Template("Math.hypot({x}, {y})")] public static extern double Hypot(double x, double y);
    /// <summary>A number cut to 32 bits, as `x | 0`: much faster than (int)x.</summary>
    [Template("(({x}) | 0)")] public static extern int Int(double x);
    [Template("(({x}) >>> 0)")] public static extern double Unsigned(int x);
    [Template("Math.imul({a}, {b})")] public static extern int Imul(int a, int b);
    /// <summary>A number as JavaScript writes it, for a key or a colour: much faster than $"{x}".</summary>
    [Template("(\"\" + ({x}))")] public static extern string Text(double x);
    /// <summary>Anything as JavaScript writes it, as String(x).</summary>
    [Template("String({x})")] public static extern string TextOf(object? x);
    [Template("Number({x})")] public static extern double Number(object? x);
    [Template("Number.isFinite({x})")] public static extern bool IsFinite(object? x);
    [Template("Number.isInteger({x})")] public static extern bool IsInteger(object? x);
    [Template("Array.isArray({x})")] public static extern bool IsArray(object? x);
    [Template("(typeof ({x}) === \"string\")")] public static extern bool IsString(object? x);
    [Template("(typeof ({x}) === \"number\")")] public static extern bool IsNumber(object? x);
    [Template("(({x}) !== null && typeof ({x}) === \"object\")")] public static extern bool IsObject(object? x);
    [Template("(!!({x}))")] public static extern bool Truthy(object? x);
    /// <summary>A flat copy of a plain object, as { ...item }.</summary>
    [Template("Object.assign({}, {item})")] public static extern T Copy<T>(T item);
    /// <summary>Object.assign(item, more): `more` is an anonymous object or a plain one.</summary>
    [Template("Object.assign({item}, {more})")] public static extern T Assign<T>(T item, object more);
    [Template("structuredClone({item})")] public static extern T Clone<T>(T item);
    /// <summary>JSON.parse, seen as a plain object of that type.</summary>
    [Template("JSON.parse({text})")] public static extern T Parse<T>(string text);
    [Template("JSON.stringify({item})")] public static extern string Json(object? item);
    /// <summary>The same thing seen as another type: no check, no code.</summary>
    [Template("{item}")] public static extern T As<T>(object? item);
    [Template("Object.keys({item})")] public static extern Rows<string> Keys(object item);
    /// <summary>A field of a plain object by its name: undefined, which is null here, when there is none.</summary>
    [Template("{item}[{key}]")] public static extern T? Field<T>(object item, string key);
    [Template("({item}[{key}] = {value})")] public static extern void SetField(object item, string key, object? value);
    [Template("({key} in {item})")] public static extern bool Has(object item, string key);
    [Template("delete {item}[{key}]")] public static extern void Drop(object item, string key);
    [Template("{text}.startsWith({start})")] public static extern bool Starts(string text, string start);
    [Template("{text}.split({by})")] public static extern Rows<string> Split(string text, string by);
    /// <summary>The letters of a text, as Array.from(text): an emoji is one.</summary>
    [Template("Array.from({text})")] public static extern Rows<string> Letters(string text);
    [Template("{letter}.codePointAt(0)")] public static extern int Code(string letter);
    [Template("setTimeout({then}, {ms})")] public static extern int Later(Action then, double ms);
    [Template("clearTimeout({id})")] public static extern void Forget(int? id);
    [Template("setInterval({then}, {ms})")] public static extern int Every(Action then, double ms);
    [Template("clearInterval({id})")] public static extern void Stop(int? id);
    /// <summary>A number as it is, for what takes anything: C# would wrap it in an object of its own.</summary>
    [Template("{x}")] public static extern object Any(double x);
    [Template("console.warn({words}, {what})")] public static extern void Warn(string words, object? what);
    [Template("console.error({words})")] public static extern void Error(string words);
    /// <summary>Whether whoever is there asked their system for less movement. False where there is no window.</summary>
    [Template("(globalThis.matchMedia?.(\"(prefers-reduced-motion: reduce)\").matches ?? false)")] public static extern bool LessMovement();
}
