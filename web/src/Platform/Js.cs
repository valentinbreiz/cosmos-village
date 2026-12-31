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
    /// <summary>A number, or that one when it is 0 or none: Number(x) || otherwise.</summary>
    [Template("(Number({x}) || {otherwise})")] public static extern double NumberOr(double x, double otherwise);
    /// <summary>A default parameter of JavaScript: a null the server says is no missing one.</summary>
    [Template("({x} === undefined ? {otherwise} : {x})")] public static extern double Default(double? x, double otherwise);
    [Template("Math.sign({x})")] public static extern double Sign(double x);
    [Template("Math.hypot({x}, {y}, {z})")] public static extern double Hypot(double x, double y, double z);
    [Template("(({x}) ** 2)")] public static extern double Squared(double x);
    [Template("(({x}) ** ({y}))")] public static extern double Power(double x, double y);
    /// <summary>The sum of three, cut to 32 bits: a + b of C# is a call for each + here.</summary>
    [Template("(({a} + {b} + {c}) | 0)")] public static extern int Sum(int a, int b, int c);
    /// <summary>The same number, whole or not, for a place of a Rows: there is nothing at one that is not whole.</summary>
    [Template("{x}")] public static extern int Place(double x);
    [Template("Number.isFinite({x})")] public static extern bool IsFinite(object? x);
    [Template("Number.isInteger({x})")] public static extern bool IsInteger(object? x);
    [Template("Array.isArray({x})")] public static extern bool IsArray(object? x);
    [Template("(typeof ({x}) === \"string\")")] public static extern bool IsString(object? x);
    [Template("(typeof ({x}) === \"number\")")] public static extern bool IsNumber(object? x);
    [Template("(({x}) !== null && typeof ({x}) === \"object\")")] public static extern bool IsObject(object? x);
    [Template("(!!({x}))")] public static extern bool Truthy(object? x);
    /// <summary>true, or 1.</summary>
    [Template("({x} === true || {x} === 1)")] public static extern bool IsYes(object? x);
    /// <summary>false, or 0.</summary>
    [Template("({x} === false || {x} === 0)")] public static extern bool IsNo(object? x);
    /// <summary>What toString gives, or null for what has none.</summary>
    [Template("{x}?.toString?.()")] public static extern string? Said(object? x);
    /// <summary>Whether a field is there at all: null is not undefined here.</summary>
    [Template("({x} !== undefined)")] public static extern bool IsSaid(object? x);
    /// <summary>What is known to be there. Not `item!`: Transpose writes that ! in the JavaScript, which is an error there.</summary>
    [Template("{item}")] public static extern T Sure<T>(T? item) where T : class;
    [Template("{item}")] public static extern T Sure<T>(T? item) where T : struct;
    /// <summary>{}: a plain object with nothing in it.</summary>
    [Template("({})")] public static extern object Nothing();
    [Template("({})")] public static extern T Nothing<T>();
    /// <summary>A plain object with the fields of both, those of `b` over those of `a`.</summary>
    [Template("({ ...{a}, ...{b} })")] public static extern object Both(object? a, object? b);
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
    /// <summary>One that is there for sure.</summary>
    [Template("{item}[{key}]")] public static extern T SureField<T>(object item, string key);
    /// <summary>A field of something that may not be there: item?.[key].</summary>
    [Template("{item}?.[{key}]")] public static extern T? FieldOf<T>(object? item, string key);
    [Template("({item}[{key}] = {value})")] public static extern void SetField(object item, string key, object? value);
    [Template("({key} in {item})")] public static extern bool Has(object item, string key);
    [Template("delete {item}[{key}]")] public static extern void Drop(object item, string key);
    [Template("{text}.startsWith({start})")] public static extern bool Starts(string text, string start);
    [Template("{text}.split({by})")] public static extern Rows<string> Split(string text, string by);
    [Template("{text}.trim()")] public static extern string Trim(string text);
    [Template("{text}.trimEnd()")] public static extern string TrimEnd(string text);
    [Template("{text}.toLowerCase()")] public static extern string Lower(string text);
    [Template("{text}.slice({from})")] public static extern string From(string text, int from);
    /// <summary>As slice of JavaScript: nothing where `from` is past `to`.</summary>
    [Template("{text}.slice({from}, {to})")] public static extern string Slice(string text, int from, int to);
    [Template("{text}.includes({part})")] public static extern bool Holds(string text, string part);
    [Template("{text}.lastIndexOf({part})")] public static extern int LastOf(string text, string part);
    /// <summary>The first `what` alone becomes `by`.</summary>
    [Template("{text}.replace({what}, {by})")] public static extern string Put(string text, string what, string by);
    /// <summary>One unit of a text, as text[at]: null outside of it.</summary>
    [Template("{text}[{at}]")] public static extern string LetterAt(string text, int at);
    /// <summary>`a` comes before `b`, letter by letter, as `<` of JavaScript.</summary>
    [Template("({a} < {b})")] public static extern bool Before(string a, string b);
    [Template("({text} || {otherwise})")] public static extern string Or(string? text, string otherwise);
    [Template("{text}.split(/\\s+/)")] public static extern Rows<string> Words(string text);
    [Template("/^\\d+$/.test({text})")] public static extern bool IsDigits(string text);
    /// <summary>Letters of the alphabet, digits, `.`, `_` and `-`, and no other.</summary>
    [Template("/^[A-Za-z0-9._-]+$/.test({text})")] public static extern bool IsPlainWord(string text);
    /// <summary>The letters of a text, as Array.from(text): an emoji is one.</summary>
    [Template("Array.from({text})")] public static extern Rows<string> Letters(string text);
    [Template("{letter}.codePointAt(0)")] public static extern int Code(string letter);
    /// <summary>Once what runs now is done.</summary>
    [Template("queueMicrotask({then})")] public static extern void Soon(Action then);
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
