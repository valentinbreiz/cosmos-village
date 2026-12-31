using System;
using Transpose;

namespace Village;

/// <summary>
/// A JavaScript Array. Read and written in place, without the check of bounds a
/// C# array has here. Outside its length it gives undefined, which is null.
/// Go through it by index: foreach on it costs several times more.
/// </summary>
[External, Name("Array")]
public sealed class Rows<T>
{
    [Template("[]")] public extern Rows();
    [Template("new Array({size})")] public extern Rows(int size);
    [Name("length")] public extern int Count { get; set; }
    public extern T this[int index] { get; set; }
    [Name("push")] public extern void Add(T item);
    [Template("{this}.push(...{items})")] public extern void AddAll(Rows<T> items);
    [Template("{this}.pop()")] public extern T? Pop();
    [Template("{this}.at(-1)")] public extern T? Last();
    [Name("includes")] public extern bool Has(T item);
    [Name("indexOf")] public extern int IndexOf(T item);
    [Template("{this}.splice({from}, {many})")] public extern Rows<T> Cut(int from, int many);
    [Template("{this}.slice()")] public extern Rows<T> Copy();
    [Template("{this}.slice({from})")] public extern Rows<T> From(int from);
    [Template("{this}.slice({from}, {to})")] public extern Rows<T> Slice(int from, int to);
    [Template("{this}.reverse()")] public extern Rows<T> Reverse();
    [Name("fill")] public extern Rows<T> Fill(T item);
    [Name("join")] public extern string Join(string by);
    /// <summary>In place and stable, as Array.prototype.sort: under 0 when `a` comes first.</summary>
    [Template("{this}.sort({order})")] public extern Rows<T> Sort(Func<T, T, double> order);
    [Template("{this}.filter(({keep}))")] public extern Rows<T> Where(Func<T, bool> keep);
    [Template("{this}.map((item) => ({make})(item))"), IgnoreGeneric] public extern Rows<U> Map<U>(Func<T, U> make);
    [Template("{this}.map((item, n) => ({make})(item, n))"), IgnoreGeneric] public extern Rows<U> MapN<U>(Func<T, int, U> make);
    [Template("{this}.some(({test}))")] public extern bool Any(Func<T, bool> test);
    [Template("{this}.every(({test}))")] public extern bool All(Func<T, bool> test);
    [Template("{this}.find(({test}))")] public extern T? Find(Func<T, bool> test);
    [Template("{this}.findIndex(({test}))")] public extern int FindIndex(Func<T, bool> test);
}

public static class Rows
{
    /// <summary>[a, b, c] of JavaScript.</summary>
    [Template("[{*items}]"), ExpandParams, IgnoreGeneric] public static extern Rows<T> Of<T>(params T[] items);
}

/// <summary>A JavaScript Map. A missing key gives undefined, which is null.</summary>
[External, Name("Map")]
public sealed class Table<K, V>
{
    [Template("new Map()")] public extern Table();
    [Template("new Map({other})")] public extern Table(Table<K, V> other);
    [Name("size")] public extern int Count { get; }
    [Name("get")] public extern V? Get(K key);
    [Name("set")] public extern void Set(K key, V value);
    [Name("has")] public extern bool Has(K key);
    [Name("delete")] public extern bool Drop(K key);
    [Name("clear")] public extern void Clear();
    /// <summary>A copy of the keys, in the order they came: one may drop some while going through it.</summary>
    [Template("Array.from({this}.keys())")] public extern Rows<K> Keys();
    [Template("Array.from({this}.values())")] public extern Rows<V> Values();
    /// <summary>Goes through it without a copy: the value first, then its key.</summary>
    [Name("forEach")] public extern void Each(Action<V, K> then);
}

/// <summary>A JavaScript Set.</summary>
[External, Name("Set")]
public sealed class Group<T>
{
    [Template("new Set()")] public extern Group();
    [Template("new Set({items})")] public extern Group(Rows<T> items);
    [Name("size")] public extern int Count { get; }
    [Name("add")] public extern void Add(T item);
    [Name("has")] public extern bool Has(T item);
    [Name("delete")] public extern bool Drop(T item);
    [Name("clear")] public extern void Clear();
    [Template("Array.from({this})")] public extern Rows<T> Items();
}

/// <summary>A JavaScript Set too, of whole numbers in long runs, whose order nobody asks: elsewhere, a bit each.</summary>
[External, Name("Set")]
public sealed class Marks
{
    [Template("new Set()")] public extern Marks();
    [Name("add")] public extern void Add(double item);
    [Name("has")] public extern bool Has(double item);
    [Name("delete")] public extern bool Drop(double item);
}

/// <summary>A JavaScript WeakMap: what was worked out of an object, for as long as the object is there.</summary>
[External, Name("WeakMap")]
public sealed class Notes<K, V> where K : class
{
    [Template("new WeakMap()")] public extern Notes();
    [Name("get")] public extern V? Get(K key);
    [Name("set")] public extern void Set(K key, V value);
    [Name("has")] public extern bool Has(K key);
}

/// <summary>A Uint8ClampedArray, as the pixels of an ImageData.</summary>
[External, Name("Uint8ClampedArray")]
public sealed class Bytes
{
    [Template("new Uint8ClampedArray({size})")] public extern Bytes(int size);
    [Name("length")] public extern int Count { get; }
    public extern double this[int index] { get; set; }
    [Template("{this}.set([{r}, {g}, {b}, {a}], {at})")] public extern void SetPixel(double at, double r, double g, double b, double a);
}
