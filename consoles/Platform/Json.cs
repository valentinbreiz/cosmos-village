using System;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;

namespace Village;

/// <summary>An object of JSON, of which the code knows no type: its fields by their names.</summary>
public sealed class PlainObject
{
    internal readonly Table<string, object?> Fields = new Table<string, object?>();
    /// <summary>The same object once read as one of a type (Js.As), or null.</summary>
    internal object? Seen;

    public object? this[string key]
    {
        get => Fields.Get(key);
        set
        {
            Fields.Set(key, value);
            Seen = null;
        }
    }

    public void Drop(string key)
    {
        Fields.Drop(key);
        Seen = null;
    }
}

/// <summary>How an [ObjectLiteral] is read, copied, and asked for a field by its name. Literals.g.cs has one for each.</summary>
internal abstract class Shape
{
    public abstract string[] Names { get; }
    public abstract object New();
    public abstract object? Get(object item, string key);
    /// <summary>False when there is no such field.</summary>
    public abstract bool Set(object item, string key, object? value);
    public abstract object Copy(object item);
}

/// <summary>How a T is made of what JSON has. Set for each type the code asks for, by Literals.g.cs.</summary>
internal static class Maker<T>
{
    public static Func<object, T>? Make;
}

/// <summary>What is done to plain objects, whether of a type or not.</summary>
internal static partial class Plains
{
    /// <summary>The fields a file had that its type has not.</summary>
    private static readonly ConditionalWeakTable<object, PlainObject> s_rest = new ConditionalWeakTable<object, PlainObject>();
    private static readonly System.Collections.Generic.Dictionary<Type, Shape> s_shapes = new System.Collections.Generic.Dictionary<Type, Shape>();

    static Plains()
    {
        Ready();
    }

    /// <summary>Written by make-literals.py.</summary>
    static partial void Ready();

    private static void Know<T>(Shape shape) where T : class
    {
        s_shapes[typeof(T)] = shape;
        Maker<T>.Make = item => item is PlainObject plain ? (T)Read(shape, plain) : throw Unlike<T>(item);
    }

    private static void KnowRows<T>()
    {
        Maker<Rows<T>>.Make = item => item is IRows rows ? RowsOf<T>(rows) : throw Unlike<Rows<T>>(item);
    }

    private static Rows<T> RowsOf<T>(IRows from)
    {
        T[] items = new T[from.Count];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = Js.As<T>(from.ItemAt(i));
        }

        return new Rows<T>(items);
    }

    private static object Read(Shape shape, PlainObject from)
    {
        object made = shape.New();
        from.Fields.Each((value, key) =>
        {
            if (!shape.Set(made, key, value))
            {
                s_rest.GetOrCreateValue(made)[key] = value;
            }
        });
        return made;
    }

    private static InvalidCastException Unlike<T>(object item) => new InvalidCastException("A " + item.GetType() + " is no " + typeof(T) + ".");

    internal static T To<T>(object? item)
    {
        if (item == null)
        {
            return default!;
        }

        object? seen = item is PlainObject known ? known.Seen : item is Rows<object?> rows ? rows.Seen : null;
        if (seen is T there)
        {
            return there;
        }

        if (Maker<T>.Make != null && (item is PlainObject || item is IRows))
        {
            T made = Maker<T>.Make(item);
            if (item is PlainObject plain)
            {
                plain.Seen = made;
            }
            else if (item is Rows<object?> raw)
            {
                raw.Seen = made;
            }

            return made;
        }

        // An object of one type seen as another: what the live server said, handed on to whoever knows more of it
        if (Maker<T>.Make != null && s_shapes.TryGetValue(item.GetType(), out Shape? shape))
        {
            return Maker<T>.Make(PlainOf(item, shape));
        }

        if (typeof(T) == typeof(double) || typeof(T) == typeof(double?))
        {
            return (T)(object)Js.Number(item);
        }

        if (typeof(T) == typeof(int))
        {
            return (T)(object)Js.Int(Js.Number(item));
        }

        if (typeof(T) == typeof(string))
        {
            return (T)(object)Js.TextOf(item);
        }

        if (typeof(T) == typeof(bool) || typeof(T) == typeof(bool?))
        {
            return (T)(object)Js.Truthy(item);
        }

        throw Unlike<T>(item);
    }

    /// <summary>All the fields it has, those its type does not know too.</summary>
    private static PlainObject PlainOf(object item, Shape shape)
    {
        PlainObject made = new PlainObject();
        foreach (string name in shape.Names)
        {
            object? value = shape.Get(item, name);
            if (value != null)
            {
                made[name] = value;
            }
        }

        if (s_rest.TryGetValue(item, out PlainObject? rest))
        {
            rest.Fields.Each((value, key) => made[key] = value);
        }

        return made;
    }

    /// <summary>As a plain object, for whoever writes it: what is one, or an object of a known type.</summary>
    internal static PlainObject Opened(object item) => item as PlainObject ?? PlainOf(item, ShapeOf(item));

    private static Shape ShapeOf(object item) => s_shapes.TryGetValue(item.GetType(), out Shape? shape) ? shape : throw new InvalidCastException(item.GetType() + " has no shape: is it an [ObjectLiteral]?");

    internal static object? Field(object item, string key)
    {
        if (item is PlainObject plain)
        {
            return plain.Fields.Get(key);
        }

        if (item is IRows rows)
        {
            return int.TryParse(key, out int at) ? rows.ItemAt(at) : null;
        }

        return ShapeOf(item).Get(item, key) ?? (s_rest.TryGetValue(item, out PlainObject? rest) ? rest[key] : null);
    }

    internal static void SetField(object item, string key, object? value)
    {
        if (item is PlainObject plain)
        {
            plain[key] = value;
        }
        else if (!ShapeOf(item).Set(item, key, value))
        {
            s_rest.GetOrCreateValue(item)[key] = value;
        }
    }

    internal static bool Has(object item, string key) => item is PlainObject plain ? plain.Fields.Has(key) : Field(item, key) != null;

    /// <summary>The names of its fields. As in JavaScript, those that are whole numbers come first, the smallest first.</summary>
    internal static Rows<string> Keys(object item)
    {
        Rows<string> keys;
        if (item is PlainObject plain)
        {
            keys = plain.Fields.Keys();
        }
        else if (item is IRows rows)
        {
            keys = new Rows<string>();
            for (int i = 0; i < rows.Count; i++)
            {
                keys.Add(Js.Text(i));
            }

            return keys;
        }
        else
        {
            Shape shape = ShapeOf(item);
            keys = new Rows<string>(shape.Names).Where(name => shape.Get(item, name) != null);
        }

        return keys.Any(IsPlace) ? keys.Sort((a, b) => IsPlace(a) ? IsPlace(b) ? double.Parse(a) - double.Parse(b) : -1 : IsPlace(b) ? 1 : 0) : keys;
    }

    private static bool IsPlace(string key)
    {
        if (key == "" || key.Length > 9 || (key[0] == '0' && key.Length > 1))
        {
            return false;
        }

        foreach (char letter in key)
        {
            if (letter is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>{ ...item }: another with the same fields.</summary>
    internal static object Copy(object item) => item is PlainObject plain ? Both(plain, null) : ShapeOf(item).Copy(item);

    /// <summary>structuredClone: another, down to the last field.</summary>
    internal static object? Clone(object? item)
    {
        if (item is null or string or double or int or bool)
        {
            return item;
        }

        if (item is PlainObject plain)
        {
            PlainObject made = new PlainObject();
            plain.Fields.Each((value, key) => made[key] = Clone(value));
            return made;
        }

        if (item is IRows rows)
        {
            return CloneRows(rows);
        }

        Shape shape = ShapeOf(item);
        object copy = shape.New();
        foreach (string name in shape.Names)
        {
            shape.Set(copy, name, Clone(shape.Get(item, name)));
        }

        return copy;
    }

    /// <summary>As rows of anything: whoever asks for a type gets them read into it (Js.As).</summary>
    private static Rows<object?> CloneRows(IRows rows)
    {
        object?[] items = new object?[rows.Count];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = Clone(rows.ItemAt(i));
        }

        return new Rows<object?>(items);
    }

    /// <summary>{ ...a, ...b }.</summary>
    internal static PlainObject Both(object? a, object? b)
    {
        PlainObject both = new PlainObject();
        foreach (object? one in new[] { a, b })
        {
            if (one == null)
            {
                continue;
            }

            Rows<string> keys = Keys(one);
            for (int i = 0; i < keys.Count; i++)
            {
                both[keys[i]] = Field(one, keys[i]);
            }
        }

        return both;
    }
}

/// <summary>Reads JSON: into PlainObject, Rows of anything, text, double, bool and null. And writes it.</summary>
public static partial class Json
{
    /// <summary>The short texts of the last small ones that were read: what a server says has the same names each time.</summary>
    private static readonly string?[] s_usual = new string?[256];
    private const int Small = 65536;

    public static object? Read(ReadOnlySpan<byte> text)
    {
        if (text.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
        {
            text = text.Slice(3);
        }

        Reader reader = new Reader(text);
        object? value = reader.Value(0);
        return reader.IsOver() ? value : throw reader.Wrong();
    }

    private ref struct Reader
    {
        private const int Deepest = 200, Places = 4096, LongestKnown = 80;
        private readonly ReadOnlySpan<byte> _text;
        private int _at;
        /// <summary>The short texts there were, by their hash: the last of each place.</summary>
        private readonly string?[] _known;

        public Reader(ReadOnlySpan<byte> text)
        {
            _text = text;
            _at = 0;
            _known = text.Length < Small ? s_usual : new string?[Places];
        }

        public readonly FormatException Wrong() => new FormatException("No JSON at " + _at + ".");

        private byte Next()
        {
            while (_at < _text.Length && _text[_at] is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t')
            {
                _at++;
            }

            return _at < _text.Length ? _text[_at] : throw Wrong();
        }

        public bool IsOver()
        {
            while (_at < _text.Length && _text[_at] is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t')
            {
                _at++;
            }

            return _at == _text.Length;
        }

        public object? Value(int deep)
        {
            if (deep > Deepest)
            {
                throw Wrong();
            }

            switch (Next())
            {
                case (byte)'{':
                    return Object(deep);
                case (byte)'[':
                    return Array(deep);
                case (byte)'"':
                    return Text();
                case (byte)'t':
                    return Word("true"u8, true);
                case (byte)'f':
                    return Word("false"u8, false);
                case (byte)'n':
                    return Word("null"u8, null);
                default:
                    if (Short(out object? simple))
                    {
                        return simple;
                    }

                    if (!Utf8Parser.TryParse(_text.Slice(_at), out double number, out int length))
                    {
                        throw Wrong();
                    }

                    _at += length;
                    return number;
            }
        }

        private object? Word(ReadOnlySpan<byte> word, object? value)
        {
            if (!_text.Slice(_at).StartsWith(word))
            {
                throw Wrong();
            }

            _at += word.Length;
            return value;
        }

        private PlainObject Object(int deep)
        {
            PlainObject made = new PlainObject();
            _at++;
            if (Next() == (byte)'}')
            {
                _at++;
                return made;
            }

            while (true)
            {
                if (Next() != (byte)'"')
                {
                    throw Wrong();
                }

                string key = Text();
                if (Next() != (byte)':')
                {
                    throw Wrong();
                }

                _at++;
                made.Fields.Set(key, Value(deep + 1));
                byte then = Next();
                _at++;
                if (then == (byte)'}')
                {
                    return made;
                }

                if (then != (byte)',')
                {
                    throw Wrong();
                }
            }
        }

        private Rows<object?> Array(int deep)
        {
            Rows<object?> made = new Rows<object?>();
            _at++;
            if (Next() == (byte)']')
            {
                _at++;
                return made;
            }

            while (true)
            {
                made.Add(Value(deep + 1));
                byte then = Next();
                _at++;
                if (then == (byte)']')
                {
                    return made;
                }

                if (then != (byte)',')
                {
                    throw Wrong();
                }
            }
        }

        /// <summary>
        /// A number of few digits: a whole one divided by a power of ten, that a double both has exactly, is
        /// the nearest there is. False, and one is where one was, for any other.
        /// </summary>
        private bool Short(out object? number)
        {
            int at = _at, digits = 0, after = -1;
            bool isLess = _text[at] == (byte)'-';
            at += isLess ? 1 : 0;
            int first = at;
            long whole = 0;
            for (; at < _text.Length; at++)
            {
                int digit = _text[at] - '0';
                if ((uint)digit <= 9)
                {
                    whole = (whole * 10) + digit;
                    digits++;
                }
                else if (digit == '.' - '0' && after < 0 && digits > 0)
                {
                    after = digits;
                }
                else
                {
                    break;
                }
            }

            number = null;
            bool isLonger = at < _text.Length && (_text[at] | 32) == (byte)'e';
            if (digits == 0 || digits > 15 || isLonger || after == digits || (_text[first] == (byte)'0' && digits > 1 && after != 1) || (isLess && whole == 0))
            {
                return false;
            }

            _at = at;
            if (after < 0 && whole < Boxes)
            {
                number = isLess ? -(double)whole : s_boxes[(int)whole] ??= (double)whole;
                return true;
            }

            double made = after < 0 ? whole : whole / s_tens[digits - after];
            number = isLess ? -made : made;
            return true;
        }

        private const int Boxes = 1024;
        private static readonly object?[] s_boxes = new object?[Boxes];
        private static readonly double[] s_tens = { 1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15 };

        /// <summary>One text for all that are the same, when they are short: names of fields, of pictures, of places.</summary>
        private string Text()
        {
            int from = ++_at, end = from;
            uint hash = 0, all = 0;
            for (; end < _text.Length; end++)
            {
                uint letter = _text[end];
                if (letter is '"' or '\\')
                {
                    break;
                }

                all |= letter;
                hash = (hash * 31) + letter;
            }

            if (end == _text.Length)
            {
                throw Wrong();
            }

            if (_text[end] == (byte)'"')
            {
                ReadOnlySpan<byte> plain = _text.Slice(from, end - from);
                _at = end + 1;
                if (all > 127)
                {
                    return Encoding.UTF8.GetString(plain);
                }

                if (plain.Length > LongestKnown)
                {
                    return Of(plain);
                }

                ref string? known = ref _known[(hash ^ (hash >> 12)) & (_known.Length - 1)];
                return known != null && IsSame(known, plain) ? known : known = Of(plain);
            }

            StringBuilder made = new StringBuilder();
            while (true)
            {
                end = _text.Slice(_at).IndexOfAny((byte)'"', (byte)'\\');
                if (end < 0)
                {
                    throw Wrong();
                }

                made.Append(Encoding.UTF8.GetString(_text.Slice(_at, end)));
                _at += end + 1;
                if (_text[_at - 1] == (byte)'"')
                {
                    return made.ToString();
                }

                byte escaped = _at < _text.Length ? _text[_at++] : throw Wrong();
                if (escaped != (byte)'u')
                {
                    made.Append(escaped switch { (byte)'n' => '\n', (byte)'t' => '\t', (byte)'r' => '\r', (byte)'b' => '\b', (byte)'f' => '\f', (byte)'"' or (byte)'\\' or (byte)'/' => (char)escaped, _ => throw Wrong() });
                    continue;
                }

                if (_at + 4 > _text.Length || !Utf8Parser.TryParse(_text.Slice(_at, 4), out int code, out int length, 'x') || length != 4)
                {
                    throw Wrong();
                }

                made.Append((char)code);
                _at += 4;
            }
        }

        private static bool IsSame(string known, ReadOnlySpan<byte> plain)
        {
            if (known.Length != plain.Length)
            {
                return false;
            }

            for (int i = 0; i < plain.Length; i++)
            {
                if (known[i] != plain[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The text these letters make, all of them below 128.</summary>
        private static unsafe string Of(ReadOnlySpan<byte> plain)
        {
            if (plain.Length == 0)
            {
                return "";
            }

            fixed (byte* first = plain)
            {
                return string.Create(plain.Length, (nint)first, static (letters, at) =>
                {
                    byte* from = (byte*)at;
                    for (int i = 0; i < letters.Length; i++)
                    {
                        letters[i] = (char)from[i];
                    }
                });
            }
        }
    }
}
