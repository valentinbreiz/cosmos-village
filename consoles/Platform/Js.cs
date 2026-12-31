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
    public static T Copy<T>(T item) => (T)Plains.Copy(item!);
    public static T Clone<T>(T item) => (T)Plains.Clone(item)!;
    public static T Parse<T>(string text) => As<T>(Village.Json.Read(System.Text.Encoding.UTF8.GetBytes(text)));
    public static string Json(object? item) => Village.Json.Text(item);
    public static Rows<string> Keys(object item) => Plains.Keys(item);
    public static T? Field<T>(object item, string key) => As<T>(Plains.Field(item, key));
    public static void SetField(object item, string key, object? value) => Plains.SetField(item, key, value);
    public static bool Has(object item, string key) => Plains.Has(item, key);
    public static void Drop(object item, string key) => ((PlainObject)item).Drop(key);

    // --- later ---

    public static int Later(Action then, double ms) => Stage.Later(then, ms, false);
    public static void Forget(int? id) => Stage.Forget(id ?? 0);
    public static int Every(Action then, double ms) => Stage.Later(then, ms, true);
    public static void Stop(int? id) => Stage.Forget(id ?? 0);
    public static object Any(double x) => x;
    public static void Warn(string words, object? what) => Stage.Say("warning: " + words + " " + what);
    public static void Error(string words) => Stage.Say("error: " + words);
    public static bool LessMovement() => Stage.LessMovement;
}
