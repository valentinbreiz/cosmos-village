using System;
using System.Globalization;

namespace Village;

/// <summary>The colours of CSS, as red, green, blue and alpha in one number, red the lowest byte. Each text is read once and kept, up to a limit.</summary>
internal static class Colours
{
    /// <summary>A place for each text, by its sum: one that comes later takes the place of the one there. Nothing is ever allocated.</summary>
    private const int Places = 1024;

    private struct Place
    {
        public string? Text;
        public uint Colour;
        public bool IsOne;
    }

    private static readonly Place[] s_places = new Place[Places];

    /// <summary>The colour of that text, or false when it is none.</summary>
    public static bool Read(string text, out uint colour)
    {
        uint sum = 2166136261;
        for (int i = 0; i < text.Length; i++)
        {
            sum = (sum ^ text[i]) * 16777619;
        }

        ref Place place = ref s_places[(sum ^ (sum >> 13)) & (Places - 1)];
        if (!ReferenceEquals(place.Text, text) && place.Text != text)
        {
            place.IsOne = Parse(text.AsSpan().Trim(), out place.Colour);
            place.Text = text;
        }

        colour = place.Colour;
        return place.IsOne;
    }

    private static bool Parse(ReadOnlySpan<char> text, out uint colour)
    {
        colour = 0;
        if (text.Length > 0 && text[0] == '#')
        {
            return ParseHexadecimal(text.Slice(1), out colour);
        }

        int open = text.IndexOf('(');
        if (open < 0 || text[text.Length - 1] != ')')
        {
            return ParseName(text, out colour);
        }

        ReadOnlySpan<char> kind = text.Slice(0, open), rest = text.Slice(open + 1, text.Length - open - 2);
        bool isHue = kind.Equals("hsl", StringComparison.OrdinalIgnoreCase) || kind.Equals("hsla", StringComparison.OrdinalIgnoreCase);
        if (!isHue && !kind.Equals("rgb", StringComparison.OrdinalIgnoreCase) && !kind.Equals("rgba", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Span<double> parts = stackalloc double[4];
        parts[3] = 1;
        int count = 0;
        while (rest.Length > 0)
        {
            if (count == 4 || !Next(ref rest, count, isHue, out parts[count]))
            {
                return false;
            }

            count++;
        }

        if (count < 3)
        {
            return false;
        }

        if (isHue)
        {
            FromHue(parts);
        }

        colour = Pack(parts[0], parts[1], parts[2], Math.Clamp(parts[3], 0, 1) * 255);
        return true;
    }

    /// <summary>The next number, taken off with what parts it from the one after: a comma, spaces, a slash.</summary>
    private static bool Next(ref ReadOnlySpan<char> rest, int at, bool isHue, out double number)
    {
        rest = rest.TrimStart();
        int end = rest.IndexOfAny(',', ' ', '/');
        ReadOnlySpan<char> word = end < 0 ? rest : rest.Slice(0, end);
        rest = end < 0 ? default : rest.Slice(end).TrimStart();
        if (rest.Length > 0 && rest[0] is ',' or '/')
        {
            rest = rest.Slice(1).TrimStart();
            if (rest.Length == 0)
            {
                number = 0;
                return false;
            }
        }

        bool isPart = word.Length > 0 && word[word.Length - 1] == '%';
        if (isPart)
        {
            word = word.Slice(0, word.Length - 1);
        }
        else if (word.EndsWith("deg", StringComparison.OrdinalIgnoreCase))
        {
            word = word.Slice(0, word.Length - 3);
        }

        if (!double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out number) || !double.IsFinite(number))
        {
            return false;
        }

        // A part of 255 in rgb(), of 1 for an alpha and in hsl()
        number = isPart ? number * (at == 3 || isHue ? 0.01 : 2.55) : number;
        return true;
    }

    private static void FromHue(Span<double> parts)
    {
        double hue = (((parts[0] % 360) + 360) % 360) / 30, full = Math.Clamp(parts[1], 0, 1), light = Math.Clamp(parts[2], 0, 1), much = full * Math.Min(light, 1 - light);
        for (int i = 0; i < 3; i++)
        {
            double k = ((i == 0 ? 0 : i == 1 ? 8 : 4) + hue) % 12;
            parts[i] = 255 * (light - (much * Math.Max(-1, Math.Min(k - 3, Math.Min(9 - k, 1)))));
        }
    }

    private static uint Pack(double red, double green, double blue, double alpha) => One(red) | (One(green) << 8) | (One(blue) << 16) | (One(alpha) << 24);

    private static uint One(double part) => (uint)Math.Floor(Math.Clamp(part, 0, 255) + 0.5);

    private static bool ParseHexadecimal(ReadOnlySpan<char> digits, out uint colour)
    {
        colour = 0;
        if (digits.Length is not (3 or 4 or 6 or 8) || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint number))
        {
            return false;
        }

        bool isShort = digits.Length < 6;
        int parts = isShort ? digits.Length : digits.Length / 2, bits = isShort ? 4 : 8;
        colour = parts == 3 ? 0xff000000 : 0;
        for (int i = 0; i < parts; i++)
        {
            uint part = (number >> ((parts - 1 - i) * bits)) & (isShort ? 15u : 255u);
            colour |= (isShort ? part * 17 : part) << (i * 8);
        }

        return true;
    }

    /// <summary>The names of the first CSS, and the few the artwork may use.</summary>
    private static bool ParseName(ReadOnlySpan<char> name, out uint colour)
    {
        Span<char> small = stackalloc char[16];
        colour = 0;
        if (name.Length == 0 || name.Length > small.Length)
        {
            return false;
        }

        name.ToLowerInvariant(small);
        uint? number = small.Slice(0, name.Length) switch
        {
            "transparent" => 0u,
            "black" => 0xff000000,
            "white" => 0xffffffff,
            "red" => 0xff0000ff,
            "lime" => 0xff00ff00,
            "blue" => 0xffff0000,
            "yellow" => 0xff00ffff,
            "cyan" or "aqua" => 0xffffff00,
            "magenta" or "fuchsia" => 0xffff00ff,
            "gray" or "grey" => 0xff808080,
            "silver" => 0xffc0c0c0,
            "maroon" => 0xff000080,
            "green" => 0xff008000,
            "navy" => 0xff800000,
            "olive" => 0xff008080,
            "purple" => 0xff800080,
            "teal" => 0xff808000,
            "orange" => 0xff00a5ff,
            "gold" => 0xff00d7ff,
            "pink" => 0xffcbc0ff,
            "brown" => 0xff2a2aa5,
            _ => null,
        };
        colour = number.GetValueOrDefault();
        return number != null;
    }
}
