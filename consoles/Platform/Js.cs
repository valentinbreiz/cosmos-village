using System;
using System.Runtime.CompilerServices;
using System.Globalization;

namespace Village;

/// <summary>What the browser gives the common code in one expression each (src/Platform/Js.cs), in C#: with the same results.</summary>
public static class Js
{
    public static double Now() => Stage.Now();
    public static double Date() => Stage.Date();
    public static double Random() => Stage.Random();

    public static double Round(double x)
    {
        double low = Math.Floor(x);
        return x - low >= 0.5 ? low + 1 : low;
    }

    public static double Hypot(double x, double y) => Math.Sqrt((x * x) + (y * y));

    /// <summary>A number cut to 32 bits, as `x | 0`.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Int(double x)
    {
        int cut = (int)x;
        if (cut != int.MinValue && cut != int.MaxValue)
        {
            return cut;
        }

        // Up to 2^63 the lowest 32 bits are there: a remainder costs a hundred times that
        return Math.Abs(x) < 9e18 ? unchecked((int)(long)x) : Huge(x);
    }

    private static int Huge(double x)
    {
        if (!double.IsFinite(x))
        {
            return 0;
        }

        double rest = Math.Truncate(x) % 4294967296.0;
        return unchecked((int)(uint)(long)rest);
    }

    public static double Unsigned(int x) => (uint)x;
    public static double Sign(double x) => Math.Sign(x);
    public static double Hypot(double x, double y, double z) => Math.Sqrt((x * x) + (y * y) + (z * z));
    public static double Squared(double x) => x * x;
    public static double Power(double x, double y) => Math.Pow(x, y);
    public static int Sum(int a, int b, int c) => unchecked(a + b + c);
    /// <summary>The same number for a place of a Rows: -1, where there is nothing, for one that is not whole.</summary>
    public static int Place(double x) => IsInteger(x) ? Int(x) : -1;
    public static double NumberOr(double x, double otherwise) => Truthy(x) ? x : otherwise;
    public static double Default(double? x, double otherwise) => x ?? otherwise;
    public static int Imul(int a, int b) => unchecked(a * b);

    // --- text ---

    private static readonly string?[] s_small = new string?[2048];

    /// <summary>A number as JavaScript writes it.</summary>
    public static string Text(double x)
    {
        int whole = (int)x;
        if (whole == x)
        {
            return (uint)whole < (uint)s_small.Length ? s_small[whole] ??= whole.ToString(CultureInfo.InvariantCulture) : whole.ToString(CultureInfo.InvariantCulture);
        }

        if (double.IsNaN(x))
        {
            return "NaN";
        }

        if (double.IsInfinity(x))
        {
            return x > 0 ? "Infinity" : "-Infinity";
        }

        string said = x.ToString("R", CultureInfo.InvariantCulture);
        int at = said.IndexOf('E');
        return at < 0 ? said : Spelled(said, at);
    }

    /// <summary>1.5E-07 of .NET, as JavaScript has it: with an exponent only under 1e-6 and from 1e21.</summary>
    private static string Spelled(string said, int at)
    {
        string sign = said[0] == '-' ? "-" : "", digits = said.Substring(sign.Length, at - sign.Length).Replace(".", "");
        int power = int.Parse(said.AsSpan(at + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        if (power >= 21 || power < -6)
        {
            string head = digits.Length == 1 ? digits : digits[0] + "." + digits.Substring(1);
            return sign + head + "e" + (power < 0 ? "-" : "+") + Math.Abs(power).ToString(CultureInfo.InvariantCulture);
        }

        if (power < 0)
        {
            return sign + "0." + new string('0', -power - 1) + digits;
        }

        return digits.Length <= power + 1 ? sign + digits + new string('0', power + 1 - digits.Length) : sign + digits.Substring(0, power + 1) + "." + digits.Substring(power + 1);
    }

    /// <summary>Anything as JavaScript writes it. What is not there is "null": .NET has no undefined.</summary>
    public static string TextOf(object? x) => x switch
    {
        null => "null",
        string text => text,
        double number => Text(number),
        int number => Text(number),
        bool yes => yes ? "true" : "false",
        IRows rows => Joined(rows),
        _ => "[object Object]",
    };

    private static string Joined(IRows rows)
    {
        string[] all = new string[rows.Count];
        for (int i = 0; i < all.Length; i++)
        {
            object? item = rows.ItemAt(i);
            all[i] = item == null ? "" : TextOf(item);
        }

        return string.Join(",", all);
    }

    public static bool Starts(string text, string start) => text.StartsWith(start, StringComparison.Ordinal);

    public static Rows<string> Split(string text, string by) => by == "" ? new Rows<string>(Array.ConvertAll(text.ToCharArray(), letter => letter.ToString())) : new Rows<string>(text.Split(by));

    private static readonly string?[] s_letters = new string?[128];

    internal static string LetterOf(char letter) => letter < 128 ? s_letters[letter] ??= letter.ToString() : letter.ToString();

    public static Rows<string> Letters(string text)
    {
        Rows<string> letters = new Rows<string>();
        for (int i = 0; i < text.Length; i++)
        {
            bool two = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
            letters.Add(two ? text.Substring(i, 2) : LetterOf(text[i]));
            if (two)
            {
                i++;
            }
        }

        return letters;
    }

    public static int Code(string letter) => letter.Length > 1 && char.IsSurrogatePair(letter, 0) ? char.ConvertToUtf32(letter, 0) : letter[0];

    /// <summary>What JavaScript calls a space: `\s`, and what trim() takes off.</summary>
    public static bool IsSpace(char letter) => letter is (>= '\t' and <= '\r') or ' ' or '\u00a0' or '\u1680' or (>= '\u2000' and <= '\u200a') or '\u2028' or '\u2029' or '\u202f' or '\u205f' or '\u3000' or '\ufeff';

    public static string Trim(string text)
    {
        int from = 0;
        while (from < text.Length && IsSpace(text[from]))
        {
            from++;
        }

        return TrimEnd(text.Substring(from));
    }

    public static string TrimEnd(string text)
    {
        int end = text.Length;
        while (end > 0 && IsSpace(text[end - 1]))
        {
            end--;
        }

        return text.Substring(0, end);
    }

    public static string Lower(string text) => text.ToLowerInvariant();
    public static string From(string text, int from) => text.Substring(Place(text, from));

    public static string Slice(string text, int from, int to)
    {
        int start = Place(text, from), end = Place(text, to);
        return start < end ? text.Substring(start, end - start) : "";
    }

    /// <summary>A place of slice: one under 0 counts from the end.</summary>
    private static int Place(string text, int at) => at < 0 ? Math.Max(0, text.Length + at) : Math.Min(at, text.Length);
    public static bool Holds(string text, string part) => text.Contains(part, StringComparison.Ordinal);
    public static int LastOf(string text, string part) => text.LastIndexOf(part, StringComparison.Ordinal);

    /// <summary>The first `what` alone becomes `by`.</summary>
    public static string Put(string text, string what, string by)
    {
        int at = text.IndexOf(what, StringComparison.Ordinal);
        return at < 0 ? text : string.Concat(text.AsSpan(0, at), by, text.AsSpan(at + what.Length));
    }

    public static string LetterAt(string text, int at) => (uint)at < (uint)(text?.Length ?? 0) ? LetterOf(text![at]) : null!;
    public static bool Before(string a, string b) => string.CompareOrdinal(a, b) < 0;
    public static string Or(string? text, string otherwise) => string.IsNullOrEmpty(text) ? otherwise : text;
    public static Rows<string> Words(string text) => new Rows<string>(text.Split((char[]?)null));

    public static bool IsPlainWord(string text)
    {
        foreach (char letter in text)
        {
            if (!char.IsAsciiLetterOrDigit(letter) && letter is not ('.' or '_' or '-'))
            {
                return false;
            }
        }

        return text != "";
    }

    public static bool IsDigits(string text)
    {
        foreach (char letter in text)
        {
            if (!char.IsAsciiDigit(letter))
            {
                return false;
            }
        }

        return text != "";
    }

    // --- what is it ---

    public static double Number(double x) => x;

    public static double Number(object? x) => x switch
    {
        null => 0,
        double number => number,
        int number => number,
        bool yes => yes ? 1 : 0,
        string text => NumberIn(text),
        _ => double.NaN,
    };

    private static double NumberIn(string text)
    {
        string trimmed = text.Trim();
        return trimmed == "" ? 0 : double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : double.NaN;
    }

    public static bool IsFinite(double x) => double.IsFinite(x);
    public static bool IsFinite(object? x) => x is double number ? double.IsFinite(number) : x is int;
    public static bool IsInteger(double x) => Math.Floor(x) == x && double.IsFinite(x);
    public static bool IsInteger(object? x) => x is double number ? IsInteger(number) : x is int;
    public static bool IsArray(object? x) => x is IRows;
    public static bool IsString(object? x) => x is string;
    public static bool IsNumber(object? x) => x is double || x is int;
    public static bool IsObject(object? x) => x != null && x is not (string or double or int or bool);
    public static bool IsYes(object? x) => x is true or 1.0 or 1;
    public static bool IsNo(object? x) => x is false or 0.0 or 0;
    public static bool IsSaid(object? x) => x != null;
    public static string? Said(object? x) => x == null ? null : TextOf(x);
    public static T Sure<T>(T? item) where T : class => item!;
    public static T Sure<T>(T? item) where T : struct => item.GetValueOrDefault();
    public static bool Truthy(string? x) => !string.IsNullOrEmpty(x);
    public static bool Truthy(double x) => x != 0 && !double.IsNaN(x);
    public static bool Truthy(double? x) => x != null && Truthy(x.Value);
    public static bool Truthy(bool x) => x;
    public static bool Truthy(bool? x) => x == true;
    public static bool Truthy(object? x) => x switch { null => false, string text => text != "", double number => Truthy(number), int number => number != 0, bool yes => yes, _ => true };

    // --- plain objects ---

    /// <summary>The same thing seen as another type. What comes from JSON is read into that type, once.</summary>
    public static T As<T>(object? item) => item is T same ? same : Plains.To<T>(item);
    public static T As<T>(T? item) where T : struct => item.GetValueOrDefault();
    /// <summary>{ ...item }. Of nothing, one with nothing in it, as there.</summary>
    public static T Copy<T>(T item) => item == null ? Nothing<T>() : (T)Plains.Copy(item);
    public static T Clone<T>(T item) => (T)Plains.Clone(item)!;
    public static T Parse<T>(string text) => As<T>(Village.Json.Read(System.Text.Encoding.UTF8.GetBytes(text)));
    public static string Json(object? item) => Village.Json.Text(item);
    public static Rows<string> Keys(object item) => Plains.Keys(item);
    public static T? Field<T>(object item, string key) => As<T>(Plains.Field(item, key));
    public static T SureField<T>(object item, string key) => Field<T>(item, key)!;
    public static T? FieldOf<T>(object? item, string key) => item == null ? default : Field<T>(item, key);
    public static object Nothing() => new PlainObject();
    public static T Nothing<T>() => As<T>(new PlainObject());
    public static object Both(object? a, object? b) => Plains.Both(a, b);
    public static void SetField(object item, string key, object? value) => Plains.SetField(item, key, value);
    public static bool Has(object item, string key) => Plains.Has(item, key);
    public static void Drop(object item, string key) => ((PlainObject)item).Drop(key);

    // --- later ---

    public static void Soon(Action then) => Stage.Soon(then);
    public static int Later(Action then, double ms) => Stage.Later(then, ms, false);
    public static void Forget(int? id) => Stage.Forget(id ?? 0);
    public static int Every(Action then, double ms) => Stage.Later(then, ms, true);
    public static void Stop(int? id) => Stage.Forget(id ?? 0);
    public static object Any(double x) => x;
    public static void Warn(string words, object? what) => Stage.Say("warning: " + words + " " + what);
    public static void Error(string words) => Stage.Say("error: " + words);
    public static bool LessMovement() => Stage.LessMovement;
}
