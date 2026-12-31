using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace Village;

// Each small class of src/Platform/Own, in C#: under the same names, with the same results.

public partial class Spot
{
    public static Spot Of(double x, double y) => new Spot { X = x, Y = y };
}

public partial class Box
{
    public static Box Of(double x, double y, double width, double height) => new Box { X = x, Y = y, Width = width, Height = height };
}

public static partial class Atlas
{
    /// <summary>Bytes: a Uint8Array.</summary>
    public sealed class Octets
    {
        internal readonly byte[] Data;
        public Octets(int size) { Data = new byte[size]; }
        internal Octets(byte[] data) { Data = data; }
        public int Count => Data.Length;
        public int this[int index] { get => Data[index]; set => Data[index] = (byte)value; }
    }

    private static class Own
    {
        public static bool IsPacked(string? url) => !Stage.IsFolded && url != null && url.Split('?', '#')[0].EndsWith(".vtex.bin", StringComparison.Ordinal);
        public static double Unsigned(Octets bytes, int at) => BitConverter.ToUInt32(bytes.Data, at);
        public static async Task<object> Fetch(string url) => await Stage.Files(url) ?? (object)false;
        public static bool IsOk(object answer) => answer is byte[];
        public static double Status(object answer) => 404;
        public static Task<object> Buffer(object answer) => Task.FromResult(answer);
        public static Octets Bytes(object buffer) => new Octets((byte[])buffer);

        /// <summary>Kept under a name of its own, for the one picture that is loaded from there.</summary>
        public static string Address(Octets png)
        {
            string name = "blob:" + png.Count.ToString(CultureInfo.InvariantCulture);
            Tiles.Unpacked.Set(name, png.Data);
            return name;
        }
    }
}

public static partial class Tiles
{
    /// <summary>The pictures taken out of their package, by the name they were given.</summary>
    internal static readonly Table<string, byte[]> Unpacked = new Table<string, byte[]>();

    /// <summary>A console has nowhere to write.</summary>
    public static bool IsTextInput(object? element) => false;

    private static class Own
    {
        public static bool IsYes(object? value) => value is true or 1.0 or 1;
        public static bool IsNo(object? value) => value is false or 0.0 or 0;
        public static string? Said(object? value) => value == null ? null : Js.TextOf(value);
        public static string Lower(string text) => text.Trim().ToLowerInvariant();
        public static T? At<T>(Rows<T> rows, double at) => Js.IsInteger(at) ? rows[Js.Int(at)] : default;
        public static void Soon(Action then) => Stage.Soon(then);
        public static void NoReferrer(Photo image) { }
        public static void OnLoad(Photo image, Action then) => image.OnLoad = then;
        public static void OnError(Photo image, Action then) => image.OnError = then;

        public static async void Load(Photo image, string source)
        {
            image.Source = source;
            byte[]? png = Unpacked.Get(source) ?? await Stage.Files(source);
            // Never in the turn it was asked in, as from a network
            Stage.Soon(() =>
            {
                if (png == null)
                {
                    image.Lost();
                    return;
                }

                Stage.Artist.Develop(image, png);
            });
        }

        public static bool Before(string a, string b) => string.CompareOrdinal(a, b) < 0;
    }
}

public static partial class Walls
{
    private static class Own
    {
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

        public static string Slice(string text, int from, int to)
        {
            int start = Place(text, from), end = Place(text, to);
            return start < end ? text.Substring(start, end - start) : "";
        }

        private static int Place(string text, int at) => at < 0 ? Math.Max(0, text.Length + at) : Math.Min(at, text.Length);
        public static string After(string text, int at) => text.Substring(Place(text, at + 1));
        public static int LastColon(string text) => text.LastIndexOf(':');
    }
}

public sealed partial class Engine
{
    private static class DrawJs
    {
        public static string Or(string? text, string otherwise) => string.IsNullOrEmpty(text) ? otherwise : text;
        public static string PaneId(string? id, double x, double y) => id == null ? "NaN" : id + Js.Text(x) + Js.Text(y);
        public static Piece InHand(string key, double x, double y, double width, double height, double zIndex) =>
            new Piece { Id = null!, DefinitionKey = key, X = x, Y = y, Width = width, Height = height, ZIndex = zIndex };
        public static Surface Offscreen(double width, double height) => new Surface(width, height);
        public static T? For<T>(object? book, string key) => book == null ? default : Js.Field<T>(book, key);
        public static Rows<string> Words(string text) => new Rows<string>(text.Split((char[]?)null));
    }
}

public static partial class Woods
{
    private static Piece Rooted(string key, double x, double y, double width, double height) =>
        new Piece { Id = "forest", Kind = key, DefinitionKey = key, X = x, Y = y, Width = width, Height = height, ZIndex = 1, Color = "#2f6f45" };
    private static string Mark(string row, int x) => (uint)x < (uint)(row?.Length ?? 0) ? Js.LetterOf(row![x]) : null!;
}

public static partial class Weather
{
    private static object NoLamps() => new PlainObject();
    private static double Power(double x, double y) => Math.Pow(x, y);

    private sealed partial class Lit
    {
        public static Lit On(Piece piece) => Of(piece.DefinitionKey, piece.X, piece.Y, piece.Width, piece.Height);
        public static Lit Of(string key, double x, double y, double width, double height) => new Lit { DefinitionKey = key, X = x, Y = y, Width = width, Height = height };
    }
}

public static partial class Wind
{
    private static double Sign(double x) => Math.Sign(x);
}

public static partial class Sky
{
    private static bool IsFinite(double x) => double.IsFinite(x);
}

public static partial class Castle
{
    private static int Sum(int a, int b, int c) => unchecked(a + b + c);

    private static void SetPixel(Bytes data, double at, double r, double g, double b, double a)
    {
        int from = (int)at;
        data[from] = r;
        data[from + 1] = g;
        data[from + 2] = b;
        data[from + 3] = a;
    }
}

public static partial class Ghosts
{
    private static double Sure(double? x) => x.GetValueOrDefault();

    private static class Offscreen
    {
        public static bool Is() => true;
        public static Surface Make(double width, double height) => new Surface(width, height);
    }
}

public static partial class Bases
{
    private static class Own
    {
        public static bool IsByQuarters(object? value) => value is double x && Js.IsInteger(x * 4);
    }
}

public static partial class Parcels
{
    private static class Own
    {
        public static string TrimEnd(string text) => text.TrimEnd();
    }
}

public static partial class Cinema
{
    /// <summary>The title of a film as the letters of the canopy have it: capitals, without what is over them.</summary>
    private static string Capitals(object title)
    {
        StringBuilder text = new StringBuilder();
        foreach (char accented in Js.TextOf(title))
        {
            char letter = Bare.Letter(accented);
            if (letter is >= '\u0300' and <= '\u036f')
            {
                continue;
            }

            text.Append(letter is '\u2018' or '\u2019' ? '\'' : letter is '\u2013' or '\u2014' or '|' ? '-' : letter);
        }

        return text.ToString().ToUpperInvariant();
    }

    private static string Tidy(string text)
    {
        StringBuilder tidy = new StringBuilder();
        foreach (char letter in text)
        {
            if (letter != ' ' || tidy.Length == 0 || tidy[tidy.Length - 1] != ' ')
            {
                tidy.Append(letter);
            }
        }

        string all = tidy.ToString().Trim(' ', '-');
        return all.Length > 120 ? all.Substring(0, 120) : all;
    }
}

internal static partial class PieceMaker
{
    public static Piece Make(string id, string? key, double x, double y, double? width, double? height, double zIndex, bool blocks) =>
        new Piece { Id = id, Kind = key!, DefinitionKey = key!, X = x, Y = y, Width = width.GetValueOrDefault(), Height = height.GetValueOrDefault(), ZIndex = zIndex, Color = "#4e7a43", BlocksMovement = blocks };
}

public static partial class Acts
{
    private static class Raw
    {
        public static string? Letter(string? row, int x) => (uint)x < (uint)(row?.Length ?? 0) ? Js.LetterOf(row![x]) : null;
        public static int Place(double x) => Js.IsInteger(x) ? Js.Int(x) : -1;
    }
}

public static partial class Items
{
    private static double HighOf(double? high, double otherwise) => high ?? otherwise;
}

internal static partial class Plain
{
    public static object Empty() => new PlainObject();
}

internal static partial class Raw
{
    internal static double Hypot(double x, double y, double z) => Math.Sqrt((x * x) + (y * y) + (z * z));
    internal static double Sign(double x) => Math.Sign(x);
    internal static double Squared(double x) => x * x;
    internal static string LetterAt(string text, int index) => (uint)index < (uint)text.Length ? Js.LetterOf(text[index]) : null!;
    internal static bool Holds(string text, string part) => text.Contains(part, StringComparison.Ordinal);

    internal static string Put(string text, string what, string by)
    {
        int at = text.IndexOf(what, StringComparison.Ordinal);
        return at < 0 ? text : string.Concat(text.AsSpan(0, at), by, text.AsSpan(at + what.Length));
    }

    internal static bool Before(string a, string b) => string.CompareOrdinal(a, b) < 0;
    internal static bool IsSaid(object? x) => x != null;
    internal static object Both(object? a, object? b) => Plains.Both(a, b);
    internal static object Nothing() => new PlainObject();
    internal static T Sure<T>(T? item) where T : class => item!;
    internal static T Sure<T>(T? item) where T : struct => item.GetValueOrDefault();
}
